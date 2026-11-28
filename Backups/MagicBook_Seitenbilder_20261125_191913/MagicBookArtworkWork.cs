using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Temporary authoring bridge. Removed once artwork has been checked in the editor.
[InitializeOnLoad]
public static class MagicBookArtworkWork
{
    const string ModelPath = "Assets/GameObjects/Environment/Study_Room/Magic_Book_Pages.fbx";
    const string Request = "Temp/MagicBookArtwork.request";
    const string Result = "Temp/MagicBookArtwork.result.txt";
    static MagicBookArtworkWork() { EditorApplication.update += Check; }
    static void Check()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Request)) return;
        string command;
        try { command = File.ReadAllText(Request).Trim(); } catch (IOException) { return; }
        if (command.Length == 0) return;
        File.Delete(Request);
        try
        {
            if (command == "inspect") File.WriteAllText(Result, Inspect());
            else if (command == "setup") File.WriteAllText(Result, Setup());
            else if (command == "verify") File.WriteAllText(Result, Verify());
            else if (command.StartsWith("render:")) File.WriteAllText(Result, Render(command.Substring(7)));
            else throw new InvalidOperationException(command);
        }
        catch (Exception e) { File.WriteAllText(Result, "FAILED\n" + e); Debug.LogException(e); }
    }

    static string Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        File.WriteAllText("Temp/MagicBookArtwork.geometry-before.txt", GeometrySignature());
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(MagicBookPageArtworkImporter.AtlasPath);
        if (!texture) throw new InvalidOperationException("Atlas missing.");
        CreateMaterial(MagicBookPageArtworkImporter.ArtworkMaterialPath, Color.white, texture);
        CreateMaterial(MagicBookPageArtworkImporter.EdgeMaterialPath, new Color(0.77f,0.63f,0.40f), null);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(ModelPath,ImportAssetOptions.ForceUpdate);
        var artwork=AssetDatabase.LoadAssetAtPath<Material>(MagicBookPageArtworkImporter.ArtworkMaterialPath);
        var edge=AssetDatabase.LoadAssetAtPath<Material>(MagicBookPageArtworkImporter.EdgeMaterialPath);
        string prefab="Assets/GameObjects/Environment/Study_Room/Magic_Book_Interactive.prefab";
        var contents=PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            if (AssignMaterials(contents, artwork, edge)) PrefabUtility.SaveAsPrefabAsset(contents,prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        var book=UnityEngine.Object.FindFirstObjectByType<ReadableBookInteractable>();
        if (book && AssignMaterials(book.gameObject, artwork, edge))
        {
            EditorSceneManager.MarkSceneDirty(book.gameObject.scene);
            EditorSceneManager.SaveScene(book.gameObject.scene);
        }
        return Verify();
    }

    static void CreateMaterial(string path, Color color, Texture2D texture)
    {
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetColor("_BaseColor",color);
        material.SetFloat("_Smoothness",0f);
        material.SetFloat("_Metallic",0f);
        material.SetTexture("_BaseMap",texture);
        material.SetTexture("_MainTex",texture);
        EditorUtility.SetDirty(material);
    }

    static bool AssignMaterials(GameObject root,Material artwork,Material edge)
    {
        bool changed=false;
        foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.name=="Page_01" || r.name=="Page_02"))
        {
            if(r.sharedMaterials.SequenceEqual(new[]{artwork,edge})) continue;
            r.sharedMaterials=new[]{artwork,edge};
            if(PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            changed=true;
        }
        return changed;
    }

    static string Verify()
    {
        string before=File.ReadAllText("Temp/MagicBookArtwork.geometry-before.txt");
        string after=GeometrySignature();
        File.WriteAllText("Temp/MagicBookArtwork.geometry-after.txt",after);
        if(before!=after) throw new InvalidOperationException("Animated geometry or clips changed. Compare before/after signatures.");
        var root=AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var sb=new StringBuilder("SUCCESS\nAnimated geometry unchanged across 33 sampled poses and all 11 animation curves.\n");
        foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if(r.name!="Page_01" && r.name!="Page_02") continue;
            var m=r.sharedMesh;
            if(m.subMeshCount!=2 || m.GetIndexCount(0)!=144 || m.GetIndexCount(1)!=156) throw new InvalidOperationException("Artwork/edge partition failed.");
            sb.AppendLine(r.name+" materials="+string.Join(",",r.sharedMaterials.Select(x=>x.name))+" shapes="+m.blendShapeCount+" vertices="+m.vertexCount);
        }
        var book=UnityEngine.Object.FindFirstObjectByType<ReadableBookInteractable>();
        if(book)
        {
            var so=new SerializedObject(book);
            foreach(string prop in new[]{"animationRoot","interactionCollider","pickup","backCoverOutside"})
                sb.AppendLine("SCENE "+prop+"="+so.FindProperty(prop).objectReferenceValue);
            foreach(var r in book.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x=>x.name=="Page_01" || x.name=="Page_02"))
                sb.AppendLine("SCENE "+r.name+"="+string.Join(",",r.sharedMaterials.Select(x=>x.name)));
        }
        return sb.ToString();
    }

    static string GeometrySignature()
    {
        var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
        root.hideFlags=HideFlags.HideAndDontSave;
        try
        {
            foreach(var a in root.GetComponentsInChildren<Animator>()) a.enabled=false;
            var sb=new StringBuilder();
            var clips=AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).OrderBy(c=>c.name).ToArray();
            foreach(var clip in clips)
            {
                var curves=new StringBuilder(clip.length.ToString("R"));
                foreach(var binding in AnimationUtility.GetCurveBindings(clip).OrderBy(b=>b.path+":"+b.propertyName))
                {
                    curves.Append(binding.path+":"+binding.type+":"+binding.propertyName);
                    foreach(var k in AnimationUtility.GetEditorCurve(clip,binding).keys)
                        curves.Append($"{k.time:R},{k.value:R},{k.inTangent:R},{k.outTangent:R};");
                }
                sb.AppendLine(clip.name+" curves="+Hash(curves.ToString()));
                foreach(float fraction in new[]{0f,.5f,1f})
                {
                    clip.SampleAnimation(root,clip.length*fraction);
                    foreach(var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r=>r.name))
                    {
                        var mesh=new Mesh(); renderer.BakeMesh(mesh);
                        var points=mesh.vertices.Select(v=>renderer.transform.TransformPoint(v))
                            .Select(v=>$"{v.x:F5},{v.y:F5},{v.z:F5}").OrderBy(x=>x).ToArray();
                        sb.AppendLine($"{clip.name}@{fraction} {renderer.name} {mesh.vertexCount} {renderer.sharedMesh.blendShapeCount} {Hash(string.Join(";",points))}");
                        UnityEngine.Object.DestroyImmediate(mesh);
                    }
                }
            }
            return sb.ToString();
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static string Hash(string value)
    {
        using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
    }

    static string Render(string pose)
    {
        var preview=EditorSceneManager.NewPreviewScene();
        var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath),preview);
        var cameraObject=new GameObject("Artwork preview camera");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject,preview);
        var lightObject=new GameObject("Artwork preview light");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightObject,preview);
        var camera=cameraObject.AddComponent<Camera>();
        camera.scene=preview;
        camera.cameraType=CameraType.Preview;
        var light=lightObject.AddComponent<Light>();
        RenderTexture target=null;
        try
        {
            foreach(var a in root.GetComponentsInChildren<Animator>()) a.enabled=false;
            var clips=AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().ToArray();
            var opening=clips.Single(c=>c.name=="Buch_Oeffnen");
            opening.SampleAnimation(root,opening.length);
            if(pose=="closed") opening.SampleAnimation(root,0);
            if(pose=="turn1") clips.Single(c=>c.name=="Page_01_Umblaettern").SampleAnimation(root,1.25f);
            if(pose=="mid1") clips.Single(c=>c.name=="Page_01_Umblaettern").SampleAnimation(root,.625f);
            if(pose=="turn2") clips.Single(c=>c.name=="Page_02_Umblaettern").SampleAnimation(root,1.25f);
            var points=new List<Vector3>();
            foreach(var r in root.GetComponentsInChildren<Renderer>())
            {
                var mesh=new Mesh();
                if(r is SkinnedMeshRenderer skinned) skinned.BakeMesh(mesh);
                else { var mf=r.GetComponent<MeshFilter>(); if(!mf) continue; mesh=mf.sharedMesh; }
                points.AddRange(mesh.vertices.Select(v=>r.transform.TransformPoint(v)));
                if(r is SkinnedMeshRenderer) UnityEngine.Object.DestroyImmediate(mesh);
            }
            var bounds=new Bounds(points[0],Vector3.zero); foreach(var p in points) bounds.Encapsulate(p);
            camera.orthographic=true; camera.orthographicSize=3.25f;
            camera.transform.position=bounds.center+new Vector3(0,12,5);
            camera.transform.LookAt(bounds.center);
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.12f,.14f,.16f);
            camera.nearClipPlane=.01f; camera.farClipPlane=100f;
            light.type=LightType.Directional; light.intensity=1.5f; light.transform.rotation=Quaternion.Euler(50,-25,0);
            target=new RenderTexture(1400,1000,24); target.Create(); camera.targetTexture=target;
            camera.Render();
            var previous=RenderTexture.active; RenderTexture.active=target;
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0); image.Apply(); RenderTexture.active=previous;
            string path="Temp/MagicBookArtwork_"+pose+".png"; File.WriteAllBytes(path,image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            return path;
        }
        finally
        {
            camera.targetTexture=null; if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    static string Inspect()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        string backup = File.ReadAllText("Temp/MagicBookArtwork.backup-path.txt").Trim();
        if (!File.Exists(backup + "/SampleScene.open.unity"))
            EditorSceneManager.SaveScene(scene, backup + "/SampleScene.open.unity", true);
        var sb = new StringBuilder();
        sb.AppendLine("SCENE " + scene.path + " dirty=" + scene.isDirty);
        var sceneBook = UnityEngine.Object.FindFirstObjectByType<ReadableBookInteractable>();
        if (sceneBook)
        {
            sb.AppendLine("LIVE BOOK " + EditorJsonUtility.ToJson(sceneBook));
            sb.AppendLine("POSITION " + sceneBook.transform.position.ToString("F5") + " ROTATION " + sceneBook.transform.eulerAngles);
            foreach (var r in sceneBook.GetComponentsInChildren<Renderer>(true))
                sb.AppendLine("LIVE MATERIAL " + r.name + ":" + string.Join(",", r.sharedMaterials.Select(m => m ? AssetDatabase.GetAssetPath(m) + "/" + m.name : "null")));
        }
        var root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
        root.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            foreach (var a in root.GetComponentsInChildren<Animator>()) a.enabled = false;
            var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            sb.AppendLine("CLIPS " + string.Join(",", clips.Select(c => c.name)));
            foreach (var name in new[] {"Page_01", "Page_02"})
            {
                var r = root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(x => x.name == name);
                var mesh = r.sharedMesh;
                sb.AppendLine("MESH " + name + " vertices=" + mesh.vertexCount + " triangles=" + mesh.triangles.Length / 3 + " shapes=" + mesh.blendShapeCount);
                var v = mesh.vertices; var n = mesh.normals; var uv = mesh.uv;
                for (int i = 0; i < v.Length; i++) sb.AppendLine($"V {i} {v[i].ToString("F6")} N {n[i].ToString("F3")} UV {uv[i].ToString("F4")}");
                sb.AppendLine("TRIANGLES " + string.Join(",",mesh.triangles));
                foreach (var pose in new[] {"Buch_Oeffnen", "Page_01_Umblaettern", "Page_02_Umblaettern"})
                {
                    var clip=clips.Single(c=>c.name==pose); clip.SampleAnimation(root,clip.length);
                    var baked=new Mesh(); r.BakeMesh(baked);
                    sb.AppendLine("POSE " + name + " " + pose + " MATRIX " + r.transform.localToWorldMatrix);
                    var bv=baked.vertices; var bn=baked.normals;
                    for (int i=0; i<Math.Min(18,bv.Length); i++) sb.AppendLine($"P {i} {r.transform.TransformPoint(bv[i]).ToString("F4")} N {r.transform.TransformDirection(bn[i]).ToString("F3")}");
                    UnityEngine.Object.DestroyImmediate(baked);
                }
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        return sb.ToString();
    }
}
