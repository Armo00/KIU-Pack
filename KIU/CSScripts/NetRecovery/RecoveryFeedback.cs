using System;
using System.Linq;
using UnityEngine;
namespace KIU.NetRecovery {
 [Serializable] public class RecoveryFeedbackEvidence {
  public bool visible,activeTarget;public string target,reason,lastRejection,text;public int contacts,poweredEngines;
   public float height,relativeSpeed,downwardSpeed,tilt,thrust,apertureX,apertureZ,offsetX,offsetZ,eta;public int installedHooks;
   public string targetName,hookText;public float[][] hookPositions;public bool[] hookContacts;
 }
 public partial class LHZNetController {
  [KSPField(isPersistant=true)] public string lastRejectReason="";
  [KSPField(guiActive=true,guiName="#LHZ_LastReject")] public string displayedReason;
  Vessel feedbackTarget;float feedbackUntil;string feedbackReason="";int feedbackContacts;
  RecoveryFeedbackEvidence feedbackCache;float feedbackNext;
  void InvalidateFeedback(){feedbackNext=0;}
  static bool ObsoleteRejection(string reason){switch(reason){case "EngineThrust":case "EngineCount":case "EngineType":case "EngineOffRequired":case "EngineActive":case "outside tracking envelope":return true;default:return false;}}
  void ClearObsoleteRejection(){if(ObsoleteRejection(lastRejectReason))lastRejectReason="";const string prefix="Rejected: ";if(recoveryState!=null&&recoveryState.StartsWith(prefix)&&ObsoleteRejection(recoveryState.Substring(prefix.Length)))recoveryState=automatic?"Armed":"Ready";}
  void ClearFeedback(){lastRejectReason="";feedbackReason="";feedbackTarget=null;feedbackUntil=0;feedbackContacts=0;InvalidateFeedback();}
  void NoticeTarget(Vessel target,string reason){feedbackTarget=target;feedbackUntil=Time.time+8;feedbackReason=reason;}
  void NoticeActiveTarget(string reason){var v=FlightGlobals.ActiveVessel;if(v==null||v==vessel||!v.loaded||v.packed||Vector3.Distance(v.transform.position,part.transform.position)>500)return;if(v.parts.Any(p=>p.FindModuleImplementing<LHZHookProbe>()!=null))NoticeTarget(v,reason);}
  void RejectApproach(string reason){lastRejectReason=reason;feedbackReason=reason;feedbackUntil=Time.time+8;recoveryState="Rejected: "+reason;UnityEngine.Debug.Log("[KIUNetRecovery] rejected="+reason+" contacts="+(tracked==null?0:tracked.contacts.Count)+" target="+(trackedVessel==null?"none":trackedVessel.id.ToString()));}
  static string ReasonText(string reason){
   string key;
   switch(reason??""){
    case "":key="None";break;case "contact window":key="ContactWindow";break;case "contact stroke":key="ContactStroke";break;
    case "outside tracking envelope":key="Envelope";break;case "Armed: target lost":key="TargetLost";break;
    default:key=reason;break;
   }
   return KSP.Localization.Localizer.Format("#LHZ_Reason_"+key);
  }
  public RecoveryFeedbackEvidence FeedbackState(){
   if(feedbackCache!=null&&Time.unscaledTime<feedbackNext)return feedbackCache;
   feedbackNext=Time.unscaledTime+.2f;
   if(lockedHook==null&&trackedVessel==null&&Time.time>feedbackUntil){feedbackTarget=null;feedbackReason="";}
   var v=lockedHook!=null?vessel:trackedVessel??feedbackTarget;var hs=v==null?new Part[0]:v.parts.Where(p=>p.FindModuleImplementing<LHZHookProbe>()!=null&&Tip(p)!=null&&p.rb!=null).ToArray();
    var e=new RecoveryFeedbackEvidence{target=v==null?"":v.id.ToString(),targetName=lockedHook!=null?lockedHook.sourceName:v==null?Loc("NoTarget"):v.vesselName,reason=feedbackReason,lastRejection=lastRejectReason,contacts=lockedHook!=null?4:feedbackContacts,activeTarget=v!=null&&FlightGlobals.ActiveVessel==v};
   e.visible=recoveryWindowOpen&&recoveryUiVisible&&selectedReceiver==this;
   InitTracking();e.apertureX=part.transform.TransformVector(Vector3.right*(float)(axes[3].position-axes[2].position)).magnitude;e.apertureZ=part.transform.TransformVector(Vector3.forward*(float)(axes[1].position-axes[0].position)).magnitude;e.installedHooks=hs.Length;
   if(hs.Length>0){e.height=hs.Average(p=>Local(p).y-Plane);e.relativeSpeed=hs.Max(p=>{var w=p.transform.TransformPoint(Mouth(p));return (p.rb.GetPointVelocity(w)-part.rb.GetPointVelocity(w)).magnitude;});e.downwardSpeed=hs.Average(p=>(float)-Velocity(p).y);e.tilt=hs.Max(p=>Vector3.Angle(p.transform.up,part.transform.up));}
   if(v!=null){var engines=PoweredEngines(v);e.poweredEngines=engines.Length;e.thrust=engines.Sum(x=>x.finalThrust);}
    var selected=tracked!=null?tracked.hooks:hookPoses!=null?hookPoses.OrderBy(h=>h.rope).Select(h=>h.part).ToArray():hs;
    if(selected.Length>0){var ps=lockedHook!=null&&hookPoses!=null&&hookPoses.Count==4
      ?hookPoses.OrderBy(h=>h.rope).Select(BufferedMouth).ToArray():selected.Select(Local).ToArray();if(lockedHook!=null)e.height=ps.Average(p=>p.y-Plane);e.offsetX=ps.Average(p=>p.x);e.offsetZ=ps.Average(p=>p.z)-CenterZ;e.eta=e.downwardSpeed>.5f?Math.Max(0,e.height/e.downwardSpeed):0;e.hookPositions=ps.Select(p=>new[]{p.x,p.z-CenterZ}).ToArray();}
    e.hookContacts=new bool[4];if(lockedHook!=null)for(int i=0;i<4;i++)e.hookContacts[i]=true;else if(tracked!=null)for(int i=0;i<4;i++)e.hookContacts[i]=tracked.contacts.hit[i];
    e.hookText=String.Join("  ",Enumerable.Range(0,4).Select(i=>(i+1)+":"+(e.hookContacts[i]?Loc("ContactYes"):Loc("ContactWait"))).ToArray());
    string state=KSP.Localization.Localizer.Format("#LHZ_State_"+(releaseRequested?"Releasing":recoveryState=="Locked"?"Locked":tracked!=null?"Tracking":automatic?"Armed":"Ready"));
   e.text=KSP.Localization.Localizer.Format("#LHZ_HudStatus",state,e.contacts.ToString())+"\n"+KSP.Localization.Localizer.Format("#LHZ_HudMotion",e.height.ToString("F1"),e.downwardSpeed.ToString("F1"),e.relativeSpeed.ToString("F1"),e.tilt.ToString("F1"),maxCaptureSpeed.ToString("F0"))+"\n"+KSP.Localization.Localizer.Format("#LHZ_HudAperture",e.installedHooks.ToString(),e.apertureX.ToString("F2"),e.apertureZ.ToString("F2"));
   e.text+="\n"+KSP.Localization.Localizer.Format("#LHZ_HudEngine",e.poweredEngines.ToString(),e.thrust.ToString("F0"));
    if(lockedHook!=null){float angle=hookPoses==null?0:hookPoses.Max(h=>Quaternion.Angle(h.deployed,h.hinge.localRotation));e.text+="\n"+KSP.Localization.Localizer.Format("#LHZ_HudBuffer",bufferElapsed.ToString("F2"),angle.ToString("F1"),visualSink.ToString("F2"),hookPoses!=null?"OK":"pending",bufferError,BufferDuration.ToString("F2"))+"\n"+Loc("Secure_"+stabilizationState);}if(feedbackReason!="")e.text+="\n"+ReasonText(feedbackReason);
   if(lastRejectReason!=""&&lastRejectReason!=feedbackReason)e.text+="\n"+KSP.Localization.Localizer.Format("#LHZ_HudLast",ReasonText(lastRejectReason));
    feedbackCache=e;return e;
  }
 }
}
