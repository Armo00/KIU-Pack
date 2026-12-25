using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace KIU.NetRecovery {
 [Serializable] public class TrackingEvidence {
  public string state,target,pairs;public bool selected,withinEnvelope;public int[] assignment;public uint[] hookIds;
  public float[] offsets,speeds,goals,center,predictedCenter;public float eta,maxError,railLimit,maxSpeed,maxAcceleration;public int guides;
 }
 public partial class LHZNetController {
  [KSPField(isPersistant=true)] public string hookRopePairs="",railPositions="";
  RailAxis[] axes;Approach tracked;Vessel trackedVessel;float[] trackingGoals=new float[4];bool trackingEnvelope,trackingGoalsReady;
  Dictionary<uint,int> savedPairs=new Dictionary<uint,int>();
  void InitTracking(){
   if(axes!=null)return;axes=Enumerable.Range(0,4).Select(i=>new RailAxis((i%2==0?-1:1)*Math.Max(5.4,minimumAperture)/2)).ToArray();
   var f=(railPositions??"").Split(',');if(f.Length==4)for(int i=0;i<4;i++){double n;if(Double.TryParse(f[i],NumberStyles.Float,CultureInfo.InvariantCulture,out n)&&!Double.IsNaN(n)&&Math.Abs(n)<=ActiveNetMath.RailLimit)axes[i].position=n;}
   savedPairs.Clear();foreach(var entry in (hookRopePairs??"").Split(',')){var q=entry.Split(':');uint id;int index;if(q.Length==2&&UInt32.TryParse(q[0],out id)&&Int32.TryParse(q[1],out index)&&index>=0&&index<4&&!savedPairs.ContainsKey(id))savedPairs[id]=index;}
  }
  void SaveRails(){railPositions=String.Join(",",axes.Select(a=>a.position.ToString("R",CultureInfo.InvariantCulture)).ToArray());}
  void ForgetTarget(){tracked=null;trackedVessel=null;trackingEnvelope=false;trackingGoalsReady=false;approaches.Clear();}
  void HomeTracking(float dt){InitTracking();ForgetTarget();bool moving=false;for(int i=0;i<4;i++)moving|=Math.Abs(axes[i].position-(i%2==0?-1:1)*Math.Max(5.4,minimumAperture)/2)>.0001||Math.Abs(axes[i].velocity)>.0001;if(!moving)return;var goals=new double[4];for(int i=0;i<4;i++)goals[i]=trackingGoals[i]=(float)((i%2==0?-1:1)*Math.Max(5.4,minimumAperture)/2);ActiveNetMath.StepRails(axes,goals,new double[4],dt,minimumAperture);SaveRails();DrawNet();}
  Point3 TrackingPoint(Vector3 p){return new Point3(p.x,p.y-Plane,p.z-CenterZ);}
  Point3 Velocity(Part p){var w=p.transform.TransformPoint(Mouth(p));var v=part.transform.InverseTransformVector(p.rb.GetPointVelocity(w)-part.rb.GetPointVelocity(w));return new Point3(v.x,v.y,v.z);}
  int SavedRope(Part p){InitTracking();int r;if(!savedPairs.TryGetValue(p.persistentId,out r))throw new Exception("Persistent hook/rope pair missing for "+p.persistentId);return r;}
  void SavePairs(Approach a){savedPairs.Clear();for(int i=0;i<4;i++)savedPairs.Add(a.hooks[i].persistentId,a.rope[i]);hookRopePairs=String.Join(",",savedPairs.OrderBy(x=>x.Value).Select(x=>x.Key+":"+x.Value).ToArray());SaveRails();}
  void RestorePairs(Part[] hs){
   InitTracking();if(hs.Length<4)throw new Exception("At least four recovered hooks required");
   if(savedPairs.Count==4&&savedPairs.Keys.All(id=>hs.Any(p=>p.persistentId==id))&&savedPairs.Values.Distinct().Count()==4)return;
   if(!String.IsNullOrEmpty(hookRopePairs))throw new Exception("Saved net pairing is invalid; refuse reassignment");
   // One-time migration for older center-only saves, based on stage-relative geometry.
   var ps=hs.Select(p=>TrackingPoint(Local(p))).ToArray();var indices=ActiveNetMath.SelectHooks(ps,minimumAperture);if(indices==null)throw new Exception("Legacy net pairing cannot be migrated");SavePairs(new Approach{hooks=indices.Select(i=>hs[i]).ToArray(),rope=new[]{0,1,2,3}});
  }
  readonly List<Vessel> nearbyCandidates=new List<Vessel>();
  readonly Point3[] approachPoints=new Point3[4],approachVelocities=new Point3[4],relativeBeforeStep=new Point3[4];
  readonly double[] goalPositions=new double[4],goalVelocities=new double[4],contactHeights=new double[4];
  void TickTracking(float dt){
   InitTracking();NoticeActiveTarget("TargetRange");var candidates=nearbyCandidates;candidates.Clear();
   var vessels=FlightGlobals.VesselsLoaded;
   for(int k=0;k<vessels.Count;k++){
    var other=vessels[k];
    if(other!=null&&other!=vessel&&other.loaded&&!other.packed&&(other.transform.position-part.transform.position).sqrMagnitude<180*180)candidates.Add(other);
   }
   if(tracked!=null&&(trackedVessel==null||!candidates.Contains(trackedVessel)||tracked.hooks.Any(p=>p==null||p.rb==null||p.vessel!=trackedVessel))){ForgetTarget();recoveryState="Armed: target lost";}
   if(tracked==null){
    float best=float.MaxValue;Approach chosen=null;Vessel target=null;string rejection="Armed";
    foreach(var v in candidates){
     var available=v.parts.Where(p=>p.FindModuleImplementing<LHZHookProbe>()!=null&&Tip(p)!=null&&p.rb!=null).OrderBy(p=>p.flightID).ToArray();if(available.Length<4){if(available.Length>0)NoticeTarget(v,"HookCount");continue;}
     var open=available.Where(Deployed).ToArray();if(open.Length<4){rejection="Rejected: HookClosed";NoticeTarget(v,"HookClosed");continue;}
     var selected=ActiveNetMath.SelectHooks(open.Select(p=>TrackingPoint(Local(p))).ToArray(),minimumAperture,axes.Select(x=>x.position).ToArray());var hs=selected.Select(i=>open[i]).ToArray();
     var ps=hs.Select(p=>TrackingPoint(Local(p))).ToArray();var vs=hs.Select(Velocity).ToArray();float height=(float)ps.Average(p=>p.y),down=(float)-vs.Average(p=>p.y);if(height<=0||height>140||down<=.5f){NoticeTarget(v,height<=0?"BelowPlane":height>140?"TooHigh":"NotDescending");continue;}
     var map=new[]{0,1,2,3};string envelopeReason=ActiveNetMath.EnvelopeReason(ps,map,captureThroatRadius);if(envelopeReason!=""){rejection="Rejected: "+envelopeReason;NoticeTarget(v,envelopeReason);continue;}
     float eta=height/down;if(eta<best){best=eta;target=v;chosen=new Approach{hooks=hs,previous=hs.Select(Local).ToArray(),rope=map,contacts=new CaptureLatch(contactRetentionSeconds,contactYieldStroke)};}
    }
    if(chosen==null){HomeTracking(dt);recoveryState=rejection;return;}tracked=chosen;trackedVessel=target;recoveryState="Tracking";NoticeTarget(target,"");
   }
   var a=tracked;var points=approachPoints;var velocities=approachVelocities;
   for(int k=0;k<4;k++){points[k]=TrackingPoint(Local(a.hooks[k]));velocities[k]=Velocity(a.hooks[k]);}
   string reachReason=ActiveNetMath.EnvelopeReason(points,a.rope,captureThroatRadius);trackingEnvelope=reachReason=="";
   if(!trackingEnvelope){RejectApproach(reachReason);HomeTracking(dt);return;}
   NoticeTarget(trackedVessel,"");feedbackContacts=a.contacts.Count;
   var priorRelative=relativeBeforeStep;for(int i=0;i<4;i++)priorRelative[i]=Relative(a.previous[i],a.rope[i],(float)axes[a.rope[i]].position);
   var goals=goalPositions;var feeds=goalVelocities;for(int i=0;i<4;i++){int r=a.rope[i];double goal=ActiveNetMath.Goal(points[i],velocities[i],r,a.contacts.hit[i]);
    feeds[r]=Math.Max(-ActiveNetMath.MaxSpeed,Math.Min(ActiveNetMath.MaxSpeed,trackingGoalsReady?(goal-trackingGoals[r])/dt:ActiveNetMath.Cross(velocities[i],r)));goals[r]=goal;trackingGoals[r]=(float)goal;}trackingGoalsReady=true;
   ActiveNetMath.StepRails(axes,goals,feeds,dt,minimumAperture);DrawNet();
   for(int i=0;i<4;i++){
    var p=a.hooks[i];var point=Local(p);int r=a.rope[i];var w=p.transform.TransformPoint(Mouth(p));var velocity=p.rb.GetPointVelocity(w)-part.rb.GetPointVelocity(w);
    var d=CaptureGate.Check(priorRelative[i],Relative(point,r,(float)axes[r].position),Deployed(p),Vector3.Dot(p.transform.up,part.transform.up),-Vector3.Dot(velocity,part.transform.up),Span,captureThroatRadius,maxCaptureSpeed,Math.Cos(maxCaptureTiltDegrees*Math.PI/180));
    if(d!=GateDecision.NoCrossing){string reason=velocity.magnitude>maxCaptureSpeed?"TooFast":d.ToString();if(lastContacts.Count>=64)lastContacts.RemoveAt(0);var evidence=new ContactEvidence{craftId=p.craftID,time=Time.time,decision=reason,engineReason="",rope=r,poweredEngines=PoweredEngines(trackedVessel).Length,relativeSpeed=velocity.magnitude,downwardSpeed=-Vector3.Dot(velocity,part.transform.up),alignment=Vector3.Dot(p.transform.up,part.transform.up),throatError=(float)Math.Abs(Relative(point,r,(float)axes[r].position).z),position=new[]{point.x,point.y,point.z}};lastContacts.Add(evidence);UnityEngine.Debug.Log("[KIUNetRecovery] hook="+p.flightID+" rope="+r+" gate="+reason+" relativeSpeed="+evidence.relativeSpeed.ToString("F3",CultureInfo.InvariantCulture)+" throatError="+evidence.throatError.ToString("F3",CultureInfo.InvariantCulture));if(reason=="Captured")a.contacts.Record(i,Time.time);else RejectApproach(reason);}
    a.previous[i]=point;
   }
   feedbackContacts=a.contacts.Count;
   // Every previously accepted contact must still be in its retained throat,
   // stroke and safe speed/attitude when the fourth hook arrives.
   for(int k=0;k<4;k++)contactHeights[k]=points[k].y-CableLayer(a.rope[k]);
   string expired=a.contacts.Expired(Time.time,contactHeights);
   for(int i=0;i<4&&expired==null;i++)if(a.contacts.hit[i]){var p=a.hooks[i];var v=velocities[i];if(!Deployed(p))expired="HookClosed";else if(Vector3.Dot(p.transform.up,part.transform.up)<Math.Cos(maxCaptureTiltDegrees*Math.PI/180))expired="BadOrientation";else if(v.x*v.x+v.y*v.y+v.z*v.z>maxCaptureSpeed*maxCaptureSpeed)expired="TooFast";else if(Math.Abs(ActiveNetMath.Cross(points[i],a.rope[i])-axes[a.rope[i]].position)>captureThroatRadius)expired="OutsideThroat";}
   if(expired!=null){RejectApproach(expired);ForgetTarget();SaveRails();DrawNet();return;}
   SaveRails();DrawNet();if(a.contacts.Complete){SavePairs(a);Capture(a.hooks[0]);ForgetTarget();return;}
    // Lower crossover planes can be reached after every hook has crossed the
    // nominal centre plane. Existing contacts own their stroke/time window.
    if(a.contacts.Count==0&&points.All(p=>p.y< -2)){RejectApproach(lastRejectReason==""?"MissedPlane":lastRejectReason);ForgetTarget();DrawNet();}
  }
  public TrackingEvidence TrackingState(){
   InitTracking();var ps=tracked==null?new Point3[0]:tracked.hooks.Select(p=>TrackingPoint(Local(p))).ToArray();var vs=tracked==null?new Point3[0]:tracked.hooks.Select(Velocity).ToArray();float err=0;
   if(tracked!=null)for(int i=0;i<4;i++)err=Math.Max(err,(float)Math.Abs(ActiveNetMath.Cross(ps[i],tracked.rope[i])-axes[tracked.rope[i]].position));
   return new TrackingEvidence{state=recoveryState,target=trackedVessel==null?"":trackedVessel.id.ToString(),pairs=hookRopePairs,selected=tracked!=null,withinEnvelope=trackingEnvelope,assignment=tracked==null?new int[0]:tracked.rope.ToArray(),hookIds=tracked==null?new uint[0]:tracked.hooks.Select(p=>p.persistentId).ToArray(),offsets=axes.Select(x=>(float)x.position).ToArray(),speeds=axes.Select(x=>(float)x.velocity).ToArray(),goals=trackingGoals.ToArray(),center=ps.Length==0?new float[0]:new[]{(float)ps.Average(p=>p.x),(float)ps.Average(p=>p.y),(float)ps.Average(p=>p.z)},predictedCenter=ps.Length==0?new float[0]:new[]{(float)ps.Select((p,i)=>p.x+vs[i].x*ActiveNetMath.Eta(p.y,-vs[i].y)).Average(),(float)ps.Select((p,i)=>p.z+vs[i].z*ActiveNetMath.Eta(p.y,-vs[i].y)).Average()},eta=ps.Length==0?0:(float)ActiveNetMath.Eta(ps.Average(p=>p.y),-vs.Average(p=>p.y)),maxError=err,railLimit=(float)ActiveNetMath.RailLimit,maxSpeed=(float)ActiveNetMath.MaxSpeed,maxAcceleration=(float)ActiveNetMath.MaxAcceleration,guides=guidePoses==null?0:guidePoses.Count};
  }
 }
}
