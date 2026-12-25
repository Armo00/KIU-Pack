using UnityEngine;
namespace KIU.NetRecovery {
 // A lightweight round cable; one material, one submesh, no physics bodies.
 public sealed class CableVisual {
  public readonly GameObject gameObject;readonly Mesh mesh;readonly MeshRenderer renderer;
  readonly Vector3[] positions=new Vector3[33];
  readonly Vector3[] vertices,normals;
  readonly int rings;
  // Preserve all 33 logical contact samples. The short winch feeds are
  // parabolic, with a 6 mm bow. Four intervals miss the curve by <=0.375 mm.
  static readonly float[] cosine={1f,.70710678f,0,-.70710678f,-1f,-.70710678f,0,.70710678f};
  static readonly float[] sine={0,.70710678f,1,.70710678f,0,-.70710678f,-1,-.70710678f};
  public bool enabled {get{return renderer.enabled;}set{renderer.enabled=value;}}
  public CableVisual(Transform parent,string name,Material material,int ringCount=33){
   if(ringCount!=33&&ringCount!=5&&ringCount!=17)throw new System.ArgumentOutOfRangeException("ringCount");
   rings=ringCount;vertices=new Vector3[rings*8];normals=new Vector3[rings*8];
   gameObject=new GameObject(name);gameObject.layer=parent.gameObject.layer;gameObject.transform.SetParent(parent,false);
   mesh=new Mesh();mesh.name=name;mesh.MarkDynamic();var f=gameObject.AddComponent<MeshFilter>();f.sharedMesh=mesh;
   renderer=gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
   var triangles=new int[(rings-1)*8*6];int k=0;
   for(int j=0;j<rings-1;j++)for(int s=0;s<8;s++){int a=j*8+s,b=j*8+(s+1)%8,c=(j+1)*8+s,d=(j+1)*8+(s+1)%8;triangles[k++]=a;triangles[k++]=b;triangles[k++]=c;triangles[k++]=b;triangles[k++]=d;triangles[k++]=c;}
   mesh.vertices=vertices;mesh.triangles=triangles;
  }
  public Vector3 GetPosition(int i){return positions[i];}
  public void SetPositions(Vector3[] input,float radius){
   for(int i=0;i<33;i++)positions[i]=input[i];
   int stride=32/(rings-1);
   Vector3 lo=input[0],hi=lo,prior=Vector3.zero;
   for(int ring=0;ring<rings;ring++){
    int i=ring*stride;
    // An exactly diagonal approach can put the crossing at the hook.
    // Use the nearest distinct samples on each side of that repeated point.
    int left=Mathf.Max(0,i-stride),right=Mathf.Min(32,i+stride);
    while(left>0 && (input[left]-input[i]).sqrMagnitude<1e-9f)left-=stride;
    while(right<32 && (input[right]-input[i]).sqrMagnitude<1e-9f)right+=stride;
    Vector3 tangent=input[right]-input[left];
    if(tangent.sqrMagnitude<1e-10f)tangent=input[32]-input[0];
    if(tangent.sqrMagnitude<1e-10f)tangent=Vector3.right;
    tangent.Normalize();
    Vector3 side=prior-tangent*Vector3.Dot(tangent,prior);
    if(side.sqrMagnitude<1e-8f)side=Vector3.Cross(tangent,Mathf.Abs(tangent.y)>.95f?Vector3.right:Vector3.up);
    side.Normalize();prior=side;Vector3 up=Vector3.Cross(tangent,side);
    lo=Vector3.Min(lo,input[i]);hi=Vector3.Max(hi,input[i]);
    for(int s=0;s<8;s++){
     Vector3 normal=side*cosine[s]+up*sine[s];
     normals[ring*8+s]=normal;vertices[ring*8+s]=input[i]+normal*radius;
    }
   }
   mesh.vertices=vertices;mesh.normals=normals;
   mesh.bounds=new Bounds((lo+hi)*.5f,hi-lo+Vector3.one*(2*radius));
  }
  public void Destroy(){Object.Destroy(mesh);Object.Destroy(gameObject);}
 }
}
