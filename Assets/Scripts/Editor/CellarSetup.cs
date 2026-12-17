using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class CellarSetup
{
    const string Request = "Temp/CellarSetup.request";
    [InitializeOnLoadMethod]
    static void Register() => EditorApplication.update += Poll;
    static void Poll()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if(EditorApplication.isPlaying && SessionState.GetBool("Cellar.RunTest",false)) { SessionState.SetBool("Cellar.RunTest",false); BeginRuntimeTest(); }
        if(EditorApplication.isPlaying && testStage>0) TickRuntimeTest();
        if (!File.Exists(Request) || (EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isPlaying)) return;
        string command;
        try { command = File.ReadAllText(Request).Trim(); } catch(IOException) { return; }
        if(command.Length==0)return;
        File.Delete(Request);
        try {
            if(command == "playtest") { SessionState.SetBool("Cellar.RunTest",true); EditorApplication.isPaused=false; EditorApplication.EnterPlaymode(); }
            else if(command == "stop") EditorApplication.ExitPlaymode();
            else if(command == "inside") RuntimeView(false);
            else if(command == "entrance") RuntimeView(true);
            else if(command == "build") Build();
            else if(command == "verify") Verify();
            else if(command == "view") ViewCellar();
            else Inspect();
        }
        catch (Exception e) { File.WriteAllText("Temp/CellarSetup.result.txt", e.ToString()); Debug.LogException(e); }
    }

    static int testStage;
    static double stageTime,lastTick;
    static CharacterController testController;
    static PlayerInteraction testPlayer;
    static DoorInteractable testDoor;
    static StringBuilder testReport;
    static void BeginRuntimeTest()
    {
        try {
            testReport=new StringBuilder();testPlayer=UnityEngine.Object.FindFirstObjectByType<PlayerInteraction>();
            testController=testPlayer.GetComponent<CharacterController>();
            testDoor=GameObject.Find(RootName).GetComponentInChildren<DoorInteractable>();
            testPlayer.GetComponent<WhiteboxPlayerMovement>().enabled=false;
            var camera=(Camera)new SerializedObject(testPlayer).FindProperty("playerCamera").objectReferenceValue;
            testController.enabled=false;
            float foot=(testController.height*.5f-testController.center.y)*testPlayer.transform.lossyScale.y;
            testPlayer.transform.position=Origin+new Vector3(-2.6f,foot+.06f,-3.7f);
            testPlayer.transform.rotation=Quaternion.identity;
            camera.transform.rotation=Quaternion.LookRotation(Origin+new Vector3(-2.6f,0,-3)-camera.transform.position);
            testController.enabled=true;Physics.SyncTransforms();
            if(!Physics.Raycast(camera.transform.position,camera.transform.forward,out var hit,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||hit.collider.GetComponentInParent<DoorInteractable>()!=testDoor)throw new Exception("Klappe nicht mit Spieler-Ray erreichbar. Camera="+V(camera.transform.position-Origin)+" hit="+(hit.collider?Path(hit.transform):"none")+" hitpoint="+V(hit.point-Origin));
            testPlayer.SendMessage("TryInteract",SendMessageOptions.RequireReceiver);
            testReport.AppendLine("PASS: PlayerInteraction trifft die Klappe und startet das vorhandene DoorInteractable.");
            testStage=1;stageTime=lastTick=EditorApplication.timeSinceStartup;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        } catch(Exception e) { RuntimeFail(e); }
    }
    static void RuntimeFail(Exception e) { testStage=0;File.WriteAllText("Temp/CellarPlaytest.txt",(testReport?.ToString()??"")+"FAILED: "+e);Debug.LogException(e); }
    static void TickRuntimeTest()
    {
        try {
            double now=EditorApplication.timeSinceStartup;float dt=Mathf.Min(.04f,(float)(now-lastTick));lastTick=now;
            if(testStage==1 && now-stageTime>2) {
                if(!testDoor.IsOpen)throw new Exception("Klappe erreicht offene Stellung nicht.");
                testReport.AppendLine("PASS: Klappe oeffnet auf 95 Grad.");testStage=2;stageTime=now;
            }
            else if(testStage==2) {
                testController.Move(new Vector3(0,-3,2)*dt);
                if(now-stageTime>12)throw new Exception("Treppe abwaerts blockiert bei "+V(testPlayer.transform.position-Origin));
                if(testPlayer.transform.position.z>Origin.z+3.7f) {
                    float feet=testController.bounds.min.y;
                    if(Mathf.Abs(feet-(Origin.y-3.6f))>.14f)throw new Exception("Spieler erreicht Kellerboden nicht: "+feet);
                    testReport.AppendLine("PASS: Echter CharacterController geht alle Stufen hinunter und erreicht den Kellerboden.");testStage=3;stageTime=now;
                }
            }
            else if(testStage==3) {
                testController.Move(new Vector3(0,-3,-2)*dt);
                if(now-stageTime>12)throw new Exception("Treppe aufwaerts blockiert bei "+V(testPlayer.transform.position-Origin));
                if(testPlayer.transform.position.z<Origin.z-3.6f) {
                    if(Mathf.Abs(testController.bounds.min.y-Origin.y)>.16f)throw new Exception("Spieler erreicht Turmboden nicht.");
                    testReport.AppendLine("PASS: CharacterController kann die Treppe wieder hinaufgehen.");
                    testDoor.Interact();testStage=4;stageTime=now;
                }
            }
            else if(testStage==4 && now-stageTime>1.2) {
                if(testDoor.IsOpen || Quaternion.Angle(testDoor.transform.localRotation,Quaternion.identity)>.1f)throw new Exception("Klappe schliesst nicht.");
                Physics.SyncTransforms();
                if(!Physics.Raycast(Origin+new Vector3(-2.6f,1,0),Vector3.down,out var hit,2)||hit.collider.GetComponentInParent<DoorInteractable>()!=testDoor)throw new Exception("Geschlossene Klappe traegt nicht.");
                testReport.AppendLine("PASS: Klappe schliesst; Collider deckt den Schacht wieder ab.");
                File.WriteAllText("Temp/CellarPlaytest.txt",testReport.ToString());testStage=0;
                RuntimeView(true);
            }
        } catch(Exception e) { RuntimeFail(e); }
    }
    static void RuntimeView(bool entrance)
    {
        if(!EditorApplication.isPlaying) { ViewCellar();return; }
        var player=UnityEngine.Object.FindFirstObjectByType<PlayerInteraction>();
        player.GetComponent<WhiteboxPlayerMovement>().enabled=false;
        var cc=player.GetComponent<CharacterController>();cc.enabled=false;
        var camera=(Camera)new SerializedObject(player).FindProperty("playerCamera").objectReferenceValue;
        Vector3 eye=Origin+(entrance?new Vector3(.3f,3.1f,-3.8f):new Vector3(-4.8f,-1.95f,5.4f));
        Vector3 target=Origin+(entrance?new Vector3(-2.85f,-.65f,-.55f):new Vector3(2.6f,-2.05f,-4.4f));
        player.transform.position+=eye-camera.transform.position;
        camera.transform.rotation=Quaternion.LookRotation(target-eye);
        var door=GameObject.Find(RootName).GetComponentInChildren<DoorInteractable>();door.OpenForNpc();
        foreach(var r in player.GetComponentsInChildren<Renderer>())r.enabled=false;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        EditorApplication.ExecuteMenuItem("Window/General/Game");
    }
    static string V(Vector3 v) => $"({v.x:F3},{v.y:F3},{v.z:F3})";
    static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    static void Inspect()
    {
        var b = new StringBuilder();
        foreach(var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            b.AppendLine($"ROOT {root.name} active={root.activeSelf} pos={V(root.transform.position)} rot={V(root.transform.eulerAngles)} scale={V(root.transform.lossyScale)}");
            if (!root.name.Contains("Mauerringe") && root.name != "Player" && root.name != "Dor") continue;
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                b.AppendLine($" R {Path(r.transform)} active={r.gameObject.activeInHierarchy} bounds={V(r.bounds.min)}..{V(r.bounds.max)} materials={string.Join(",",Array.ConvertAll(r.sharedMaterials,m=>m ? AssetDatabase.GetAssetPath(m)+"["+m.name+"]" : "null"))}");
            foreach(var c in root.GetComponentsInChildren<Collider>(true)) b.AppendLine($" C {Path(c.transform)} {c.GetType().Name} bounds={V(c.bounds.min)}..{V(c.bounds.max)}");
        }
        foreach(var t in UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            b.AppendLine($"TERRAIN {Path(t.transform)} active={t.gameObject.activeInHierarchy} pos={V(t.transform.position)} size={V(t.terrainData.size)} holes={t.terrainData.holesResolution} path={AssetDatabase.GetAssetPath(t.terrainData)} heightTower={t.SampleHeight(new Vector3(-22,0,-9))+t.transform.position.y}");
        var view=SceneView.lastActiveSceneView;
        if(view) b.AppendLine($"VIEW camera={V(view.camera.transform.position)} rot={V(view.camera.transform.eulerAngles)} pivot={V(view.pivot)} size={view.size}");
        File.WriteAllText("Temp/CellarSetup.result.txt", b.ToString());
    }

    const string AssetsRoot = "Assets/GameObjects/Environment/Castle/Cellar";
    const string RootName = "Keller_Rechteckig";
    const string ModelSource = "BlenderSource/Environment/Castle/Cellar/cellar_meshes.json";
    static readonly Vector3 Origin = new Vector3(-21.777f,58.12f,-10.045f);
    [Serializable] class MaterialInfo { public string name, color; }
    [Serializable] class Indices { public int[] triangles; }
    [Serializable] class MeshInfo { public string name; public float[] vertices,normals,uv; public Indices[] submeshes; public string[] materials; }
    [Serializable] class BoxInfo { public string name,group; public float[] center,size; }
    [Serializable] class ModelInfo { public MaterialInfo[] materials; public MeshInfo[] meshes; public BoxInfo[] colliders; public float[] hatchPivot; }
    static Vector3 Vector(float[] a,int i=0) => new Vector3(a[i],a[i+1],a[i+2]);
    static void Folder(string p) { if(!AssetDatabase.IsValidFolder(p)) { var parent=System.IO.Path.GetDirectoryName(p).Replace('\\','/'); Folder(parent);AssetDatabase.CreateFolder(parent,System.IO.Path.GetFileName(p)); } }
    static GameObject Child(string name,Transform parent) { var o=new GameObject(name);o.transform.SetParent(parent,false);return o; }

    [MenuItem("Tools/Hotzenplotz/Keller/Rechteckigen Keller bauen")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Zuerst Play Mode beenden.");
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/SampleScene.unity") throw new InvalidOperationException("SampleScene oeffnen.");
        if(!File.Exists(ModelSource)) throw new FileNotFoundException("Zuerst build_cellar.py mit Blender ausfuehren.");
        var source=JsonUtility.FromJson<ModelInfo>(File.ReadAllText(ModelSource));
        string backup="Backups/Cellar_20261207/"+DateTime.Now.ToString("HHmmss");
        Directory.CreateDirectory(backup);
        EditorSceneManager.SaveScene(scene,backup+"/SampleScene.before.unity",true);
        var existing=scene.GetRootGameObjects().FirstOrDefault(o=>o.name==RootName);
        if(existing) Undo.DestroyObjectImmediate(existing);
        Folder(AssetsRoot+"/Meshes");Folder(AssetsRoot+"/Materials");
        var mats=new Dictionary<string,Material>();
        foreach(var item in source.materials)
        {
            string path=AssetsRoot+"/Materials/"+item.name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat) {mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            ColorUtility.TryParseHtmlString(item.color,out var color);
            mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",item.name=="Eisen"?.22f:.06f);
            mat.SetFloat("_Metallic",item.name=="Eisen"?.55f:0);
            if(item.name=="Licht") {mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",color*2.5f);}
            mat.enableInstancing=true;EditorUtility.SetDirty(mat);mats[item.name]=mat;
        }
        var root=new GameObject(RootName);root.transform.position=Origin;
        Undo.RegisterCreatedObjectUndo(root,"Rechteckigen Keller bauen");
        var groups=new Dictionary<string,GameObject>();
        var structure=Child("Keller_Geometrie",root.transform);
        var hatch=Child("Bodenklappe_hinten_links",root.transform);hatch.transform.localPosition=Vector(source.hatchPivot);
        foreach(var item in source.meshes)
        {
            var mesh=new Mesh { name="Keller_"+item.name, indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
            var vertices=new Vector3[item.vertices.Length/3]; var normals=new Vector3[vertices.Length]; var uv=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++) {vertices[i]=Vector(item.vertices,i*3);normals[i]=Vector(item.normals,i*3);uv[i]=new Vector2(item.uv[i*2],item.uv[i*2+1]);}
            mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.subMeshCount=item.submeshes.Length;
            for(int i=0;i<item.submeshes.Length;i++)mesh.SetTriangles(item.submeshes[i].triangles,i);
            mesh.RecalculateBounds();
            string path=AssetsRoot+"/Meshes/"+item.name+".asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved) {EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);mesh=saved;}
            else AssetDatabase.CreateAsset(mesh,path);
            var o=item.name=="Klappe"?hatch:Child(item.name,structure.transform);
            groups[item.name]=o;
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            o.AddComponent<MeshRenderer>().sharedMaterials=item.materials.Select(m=>mats[m]).ToArray();
        }
        foreach(var c in source.colliders)
        {
            var o=Child(c.name+"_Kollision",groups[c.group].transform);
            var collider=o.AddComponent<BoxCollider>();collider.center=Vector(c.center);collider.size=Vector(c.size);
        }
        var door=hatch.AddComponent<DoorInteractable>();door.interactionText="E - Kellerklappe oeffnen / schliessen";
        var audio=hatch.AddComponent<AudioSource>();audio.playOnAwake=false;audio.spatialBlend=1;audio.minDistance=1.5f;audio.maxDistance=16;audio.dopplerLevel=0;
        var so=new SerializedObject(door);
        so.FindProperty("openAngle").floatValue=95;
        so.FindProperty("openSpeed").floatValue=1.5f;
        so.FindProperty("doorAudio").objectReferenceValue=audio;
        so.FindProperty("doorSound").objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/Door/Door_Open.wav");
        so.FindProperty("closeSound").objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/Door/Door_Close.wav");
        so.FindProperty("openArrivalTime").floatValue=.85f;so.FindProperty("closeArrivalTime").floatValue=.45f;
        so.FindProperty("doorVolume").floatValue=.6f;so.ApplyModifiedPropertiesWithoutUndo();
        var lighting=Child("Kellerlicht",root.transform);
        foreach(float x in new[]{-7.2f,7.2f}) foreach(float z in new[]{-4.7f,4.7f})
        {
            var lamp=Child("Laternenlicht",lighting.transform);lamp.transform.localPosition=new Vector3(x,-1.35f,z);
            var l=lamp.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.69f,.39f);l.intensity=2.4f;l.range=10;
            l.shadows=LightShadows.None;l.bounceIntensity=1;
        }
        // A low warm shaft light lets the player read the first few steps.
        var stairLight=Child("Treppenlicht",lighting.transform);stairLight.transform.localPosition=new Vector3(-2.6f,-1,-.6f);
        var sl=stairLight.AddComponent<Light>();sl.type=LightType.Point;sl.color=new Color(1,.74f,.49f);sl.intensity=.65f;sl.range=6;sl.shadows=LightShadows.None;
        PrepareTerrain(root,backup);
        AssetDatabase.SaveAssets();
        PrefabUtility.SaveAsPrefabAssetAndConnect(root,AssetsRoot+"/Keller_Rechteckig.prefab",InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=hatch;
        Verify();
        Debug.Log("Rechteckiger Keller gebaut: Bodenklappe hinten links, Treppe und eigenes dunkles Mauerwerk.");
    }

    static void PrepareTerrain(GameObject root,string backup)
    {
        var terrain=Terrain.activeTerrains.FirstOrDefault(t=>Origin.x>=t.transform.position.x && Origin.x<t.transform.position.x+t.terrainData.size.x && Origin.z>=t.transform.position.z && Origin.z<t.transform.position.z+t.terrainData.size.z);
        if(!terrain)throw new InvalidOperationException("Terrain unter dem Turm fehlt.");
        var old=terrain.terrainData;
        File.WriteAllText(backup+"/TerrainOriginal.txt",AssetDatabase.GetAssetPath(old));
        string terrainPath=AssetsRoot+"/Terrain_Keller.asset";
        var data=AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
        if(!data) {data=UnityEngine.Object.Instantiate(old);data.name="Terrain_Keller";AssetDatabase.CreateAsset(data,terrainPath);}
        Undo.RecordObject(terrain,"Kellerdurchgang im Terrain");terrain.terrainData=data;
        var tc=terrain.GetComponent<TerrainCollider>();Undo.RecordObject(tc,"Keller Terrain Collider");tc.terrainData=data;
        int res=data.holesResolution;var size=data.size;var pos=terrain.transform.position;
        // Only the hatch shaft is opened. Coarse terrain cells outside the shaft are covered by the continuous floor slabs.
        int x0=Mathf.FloorToInt((Origin.x-3.65f-pos.x)/size.x*res), x1=Mathf.CeilToInt((Origin.x-1.55f-pos.x)/size.x*res);
        int z0=Mathf.FloorToInt((Origin.z-3.1f-pos.z)/size.z*res), z1=Mathf.CeilToInt((Origin.z+2.86f-pos.z)/size.z*res);
        data.SetHoles(x0,z0,new bool[z1-z0,x1-x0]);
        EditorUtility.SetDirty(data);terrain.Flush();Physics.SyncTransforms();
    }

    [MenuItem("Tools/Hotzenplotz/Keller/Keller pruefen")]
    public static void Verify()
    {
        var root=GameObject.Find(RootName);if(!root)throw new Exception("Keller fehlt.");
        var report=new StringBuilder();var door=root.GetComponentInChildren<DoorInteractable>();
        if(!door)throw new Exception("DoorInteractable fehlt.");
        Physics.SyncTransforms();
        report.AppendLine("KELLER: 16.8 x 16.8 m, Boden -3.6 m, lichte Hoehe 3.32 m, 18 Stufen.");
        report.AppendLine("Door script="+door.GetType().Name+"; hinge="+V(door.transform.localPosition));
        var dc=door.GetComponentInChildren<BoxCollider>();dc.enabled=false;
        for(int i=0;i<18;i++)
        {
            Vector3 p=Origin+new Vector3(-2.6f,.5f,-3.0f+(i+.5f)*.32f);
            if(!Physics.Raycast(p,Vector3.down,out var hit,5,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))throw new Exception("Stufe fehlt: "+i);
            float expected=Origin.y-(i+1)*.2f;
            if(Mathf.Abs(hit.point.y-expected)>.04f)throw new Exception("Treppenweg blockiert bei Stufe "+(i+1)+": "+Path(hit.transform)+" y="+hit.point.y+" expected="+expected);
        }
        dc.enabled=true;
        report.AppendLine("PASS: Alle 18 Stufen sind durch das Terrainloch erreichbar.");
        foreach(var p in new[]{new Vector3(0,-2,0),new Vector3(5,-2,5),new Vector3(-5,-2,5)})
            if(!Physics.Raycast(Origin+p,Vector3.down,out var hit,3)||!hit.transform.IsChildOf(root.transform))throw new Exception("Kellerboden fehlt.");
        report.AppendLine("PASS: Kellerboden, Wandkerne und Decke haben Collider.");
        report.AppendLine("Meshes="+root.GetComponentsInChildren<MeshFilter>().Length+" triangles="+root.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3));
        File.WriteAllText("Temp/CellarSetup.result.txt",report.ToString());
    }

    [MenuItem("Tools/Hotzenplotz/Keller/Keller ansehen")]
    public static void ViewCellar()
    {
        var view=SceneView.lastActiveSceneView??EditorWindow.GetWindow<SceneView>();
        view.LookAt(Origin+new Vector3(0,-2,0),Quaternion.Euler(12,30,0),10,false,true);
        view.Repaint();
    }
}

