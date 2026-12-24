using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
static class Turmstieg24{
[InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Run;}
static void Run(){
if(!File.Exists("Library/Turmauftrag"))return;
if(EditorApplication.isPlaying){EditorApplication.playModeStateChanged+=x=>{if(x==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Run;};EditorApplication.isPlaying=false;return;}
var sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if(sc.name!="SampleScene")return;
var t=GameObject.Find("Turmterrasse").GetComponent<MeshFilter>();
var log="Library/Turmprobe";
File.WriteAllText(log,"");
void L(object x)=>File.AppendAllText(log,x+"\n");
foreach(var m in t.transform.root.GetComponentsInChildren<MeshRenderer>().Where(m=>!m.name.StartsWith("Stufe")||m.name.EndsWith("090")||m.name.EndsWith("061")))L(m.name+" "+m.bounds+" "+m.sharedMaterial+" "+m.GetComponent<Collider>());
var v=t.sharedMesh.vertices.Select(p=>t.transform.TransformPoint(p)).ToArray();
File.WriteAllLines("Library/terrasse.txt",v.Select(p=>p.ToString("F5")));
foreach(var a in Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None))L(a.name+" "+a.radius+" "+a.height+" "+a.stepOffset+" "+a.transform.lossyScale);
var wall=t.transform.root.GetComponentsInChildren<MeshRenderer>().Single(x=>x.name=="Mauerring_Reihe_02");
var center=wall.bounds.center;center.y=80.3867f;
Vector3 D(float a)=>new Vector3(Mathf.Cos(a*Mathf.Deg2Rad),0,Mathf.Sin(a*Mathf.Deg2Rad));
string Hit(Vector3 p)=>string.Join(" ",Physics.RaycastAll(p+Vector3.up*6,Vector3.down,12).OrderBy(h=>h.distance).Take(2).Select(h=>h.collider.name+":"+h.point.y.ToString("F3")));
foreach(int a in new[]{30,40,45,50,60,160,170,180,185,190,195,200,205,210})L(a+" "+Hit(center+D(a)*6.6f)+" wall "+Hit(center+D(a)*7.98f));
var root=GameObject.Find("Maueraufstieg");if(!root)return;
var up=Vector3.up;
var ramp=new GameObject("Lauffläche");
ramp.transform.SetParent(root.transform);
var dir=D(108.85f);
float angle=Mathf.Atan2(1.326f,2.35f);
ramp.transform.rotation=Quaternion.LookRotation(dir)*Quaternion.Euler(-angle*Mathf.Rad2Deg,0,0);
ramp.transform.position=center+D(198.85f)*6.98f+up*.663f-ramp.transform.up*.11f;
var box=ramp.AddComponent<BoxCollider>();box.size=new Vector3(1.12f,.22f,2.35f/Mathf.Cos(angle));
for(int i=0;i<6;i++)root.transform.GetChild(i).GetComponent<BoxCollider>().enabled=false;
EditorSceneManager.MarkSceneDirty(sc);
Physics.SyncTransforms();
var player=GameObject.Find("Player").GetComponentInChildren<CharacterController>();
var test=new GameObject("Stufentest");
try{
test.transform.position=center+D(213)*7.08f+up*.06f;
test.transform.localScale=player.transform.lossyScale;
var cc=test.AddComponent<CharacterController>();
cc.height=player.height;cc.radius=player.radius;cc.center=player.center;cc.stepOffset=player.stepOffset;cc.skinWidth=player.skinWidth;cc.slopeLimit=player.slopeLimit;
test.transform.position+=up*(center.y+.06f-cc.bounds.min.y);
Physics.SyncTransforms();
for(int k=0;k<160;k++){
 var goal=k<120?center+D(213-23.6f*k/119)*7.08f:center+D(189.4f)*(7.08f+.023f*(k-119));
 var delta=goal-test.transform.position;delta.y=0;
 cc.Move(Vector3.ClampMagnitude(delta,.035f));cc.Move(-up*.04f);
 if(k%20==19)L("Spieler "+k+" "+cc.bounds.min.y+" "+delta.magnitude);
}
}finally{Object.DestroyImmediate(test);}
File.Delete("Library/Turmauftrag");
L("Fertig");
}}
