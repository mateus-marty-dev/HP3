using UnityEngine;
using UnityEditor;
using System.Linq;
using System.IO;
using UnityEditor.SceneManagement;
static class RoofTiles2412 {
 const string dir="Assets/GameObjects/Environment/Castle/TowerJoin/";
 const string flag="Library/Roof2412.run";
 [InitializeOnLoadMethod] static void Init(){if(File.Exists(flag)) EditorApplication.delayCall+=Apply;}
 [MenuItem("HP3/Dachziegel einsetzen")]
 static void Apply(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)return;
 var sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
 if(sc.name!="SampleScene")return;
 var targets=sc.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).Where(x=>x.name=="Cone.002"&&AssetDatabase.GetAssetPath(x.sharedMesh)==dir+"Roof.fbx").ToArray();
 File.WriteAllText("Library/Roof2412.log","Targets "+targets.Length);
 if(targets.Length!=1)return;
 var t=targets[0];var r=t.GetComponent<MeshRenderer>();
 var src=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Roof_Ziegel.fbx").GetComponentsInChildren<MeshFilter>().Single(x=>x.name=="Cone.002");
 var mesh=src.sharedMesh;
 if(mesh.subMeshCount!=4||Vector3.Distance(mesh.bounds.size,t.sharedMesh.bounds.size)>0.01f*t.sharedMesh.bounds.size.magnitude)return;
 var mats=src.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>{
 var hex=m.name.Split('_').Last();
 if(!ColorUtility.TryParseHtmlString("#"+hex,out var c))throw new System.Exception(m.name);
 var path=dir+"Turmziegel_"+hex+".mat";
 var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
 if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.SetColor("_BaseColor",c);mat.SetFloat("_Smoothness",0.19f);AssetDatabase.CreateAsset(mat,path);}
 return mat;}).ToArray();
 if(mats.Distinct().Count()!=4)return;
 if(!EditorSceneManager.SaveScene(sc,"Assets/RoofBackup2412.unity",true))return;
 Undo.RecordObjects(new Object[]{t,r},"Turmziegel");
 t.sharedMesh=mesh;r.sharedMaterials=mats;
 foreach(var x in new Component[]{t,r})if(PrefabUtility.IsPartOfPrefabInstance(x))PrefabUtility.RecordPrefabInstancePropertyModifications(x);
 EditorSceneManager.MarkSceneDirty(sc);
 SceneView.RepaintAll();
 File.Delete(flag);
 File.WriteAllText("Library/Roof2412.log","OK "+t.sharedMesh.vertexCount+" "+string.Join(",",r.sharedMaterials.Select(m=>m.name)));
 }
}
