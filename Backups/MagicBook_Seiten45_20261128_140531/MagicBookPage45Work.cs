using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Temporary, local authoring bridge; archived after the visual check.
[InitializeOnLoad]
public static class MagicBookPage45Work
{
    const string Model = MagicBookPageArtworkImporter.ModelPath;
    const string Request = "Temp/MagicBookPage45.request";
    const string Result = "Temp/MagicBookPage45.result.txt";
    static MagicBookPage45Work()
    {
        File.WriteAllText("Temp/MagicBookPage45.ready.txt", "6");
        EditorApplication.update += Check;
    }

    static void Check()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Request)) return;
        string command;
        try { command = File.ReadAllText(Request).Trim(); } catch (IOException) { return; }
        if (command.Length == 0) return;
        File.Delete(Request);
        try
        {
            if (command == "setup") File.WriteAllText(Result, Setup());
            else if (command == "verify") File.WriteAllText(Result, Verify());
            else if (command.StartsWith("render:")) File.WriteAllText(Result, Render(command.Substring(7)));
            else if (command == "reimport")
            {
                AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceUpdate);
                File.WriteAllText(Result, Verify());
            }
            else throw new InvalidOperationException(command);
        }
        catch (Exception e) { File.WriteAllText(Result, "FAILED\n" + e); Debug.LogException(e); }
    }

    static string Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        string backup = File.ReadAllText("Temp/MagicBookPage45.backup-path.txt").Trim();
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!EditorSceneManager.SaveScene(scene, backup + "/SampleScene.open.unity", true))
            throw new IOException("Could not back up the open scene.");
        File.WriteAllText(backup + "/geometry-before.txt", GeometrySignature());
        CreateMaterial(MagicBookPageArtworkImporter.GrowthMaterialPath, MagicBookPageArtworkImporter.GrowthTexturePath);
        CreateMaterial(MagicBookPageArtworkImporter.SpellMaterialPath, MagicBookPageArtworkImporter.SpellTexturePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceUpdate);

        var materials = ExpectedMaterials();
        const string prefab = "Assets/GameObjects/Environment/Study_Room/Magic_Book_Interactive.prefab";
        var contents = PrefabUtility.LoadPrefabContents(prefab);
        try { if (AssignMaterials(contents, materials)) PrefabUtility.SaveAsPrefabAsset(contents, prefab); }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        var book = UnityEngine.Object.FindFirstObjectByType<ReadableBookInteractable>();
        if (book && AssignMaterials(book.gameObject, materials))
        {
            EditorSceneManager.MarkSceneDirty(book.gameObject.scene);
            EditorSceneManager.SaveScene(book.gameObject.scene);
        }
        return Verify();
    }

    static void CreateMaterial(string path, string texturePath)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (!texture) throw new InvalidOperationException("Texture missing: " + texturePath);
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>(MagicBookPageArtworkImporter.ArtworkMaterialPath));
            material.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", texture);
        material.SetTexture("_MainTex", texture);
        EditorUtility.SetDirty(material);
    }

    static Material[] ExpectedMaterials() => new[]
    {
        AssetDatabase.LoadAssetAtPath<Material>(MagicBookPageArtworkImporter.ArtworkMaterialPath),
        AssetDatabase.LoadAssetAtPath<Material>(MagicBookPageArtworkImporter.GrowthMaterialPath),
        AssetDatabase.LoadAssetAtPath<Material>(MagicBookPageArtworkImporter.EdgeMaterialPath)
    };

    static Material[] Page5Materials() => new[]
    {
        AssetDatabase.LoadAssetAtPath<Material>(MagicBookPageArtworkImporter.SpellMaterialPath),
        AssetDatabase.LoadAssetAtPath<Material>(MagicBookPageArtworkImporter.BlankMaterialPath),
        AssetDatabase.LoadAssetAtPath<Material>(MagicBookPageArtworkImporter.EdgeMaterialPath)
    };

    static bool AssignMaterials(GameObject root, Material[] materials)
    {
        bool changed = false;
        foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name == "Page_02" || r.name == "Page_03"))
        {
            var expected = r.name == "Page_02" ? materials : Page5Materials();
            if (r.sharedMaterials.SequenceEqual(expected)) continue;
            r.sharedMaterials = expected;
            if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            changed = true;
        }
        return changed;
    }

    static string Verify()
    {
        string backup = File.ReadAllText("Temp/MagicBookPage45.backup-path.txt").Trim();
        string after = GeometrySignature();
        File.WriteAllText(backup + "/geometry-after.txt", after);
        Require(File.ReadAllText(backup + "/geometry-before.txt") == after, "Animated geometry changed.");
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        var page = root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "Page_02");
        var mesh = page.sharedMesh;
        Require(page.sharedMaterials.SequenceEqual(ExpectedMaterials()), "Model materials do not match.");
        Require(mesh.subMeshCount == 3 && mesh.GetIndexCount(0) == 72 && mesh.GetIndexCount(1) == 72
            && mesh.GetIndexCount(2) == 156, "Page face partition failed.");
        Require(AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Count(c => !c.name.StartsWith("__preview__")) == 11, "Animation clips changed.");
        var book = UnityEngine.Object.FindFirstObjectByType<ReadableBookInteractable>();
        Require(book, "Scene book missing.");
        var livePage = book.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "Page_02");
        Require(livePage.sharedMaterials.SequenceEqual(ExpectedMaterials()), "Scene materials do not match.");
        var thirdLeaf = root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "Page_03");
        var liveThirdLeaf = book.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "Page_03");
        Require(thirdLeaf.sharedMaterials.SequenceEqual(Page5Materials()) && liveThirdLeaf.sharedMaterials.SequenceEqual(Page5Materials()), "Page 5 materials do not match.");
        Require(thirdLeaf.sharedMesh.subMeshCount == 3 && thirdLeaf.sharedMesh.GetIndexCount(0) == 72
            && thirdLeaf.sharedMesh.GetIndexCount(1) == 72 && thirdLeaf.sharedMesh.GetIndexCount(2) == 156, "Page 5 face partition failed.");
        var firstPage = root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "Page_01");
        Require(firstPage.sharedMaterials[0] == AssetDatabase.LoadAssetAtPath<Material>(MagicBookPageArtworkImporter.ArtworkMaterialPath), "Title/foreword material changed.");
        return "SUCCESS\nPage 3: Rules restored.\nPage 4: Wachstum (Page_02 verso).\nPage 5: Zauberspruch (Page_03 recto).\nTitle and foreword retained.\nAll 11 clips and animated geometry unchanged in 33 sampled poses.\nScene and imported model use the corrected face materials.\n";
    }

    static string Render(string pose)
    {
        var preview=EditorSceneManager.NewPreviewScene();
        var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model),preview);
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
            var clips=AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().ToArray();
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
            string path="Temp/MagicBookPage45_"+pose+".png"; File.WriteAllBytes(path,image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            return path;
        }
        finally
        {
            camera.targetTexture=null; if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    static string GeometrySignature()
    {
        var root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
        root.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            foreach (var a in root.GetComponentsInChildren<Animator>()) a.enabled = false;
            var sb = new StringBuilder();
            var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).OrderBy(c => c.name).ToArray();
            foreach (var clip in clips)
            {
                var curves = new StringBuilder(clip.length.ToString("R"));
                foreach (var binding in AnimationUtility.GetCurveBindings(clip).OrderBy(b => b.path + ":" + b.propertyName))
                {
                    curves.Append(binding.path + ":" + binding.type + ":" + binding.propertyName);
                    foreach (var k in AnimationUtility.GetEditorCurve(clip, binding).keys)
                        curves.Append($"{k.time:R},{k.value:R},{k.inTangent:R},{k.outTangent:R};");
                }
                sb.AppendLine(clip.name + " curves=" + Hash(curves.ToString()));
                foreach (float fraction in new[] { 0f, .5f, 1f })
                {
                    clip.SampleAnimation(root, clip.length * fraction);
                    foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name))
                    {
                        var mesh = new Mesh(); renderer.BakeMesh(mesh);
                        var points = mesh.vertices.Select(v => renderer.transform.TransformPoint(v))
                            .Select(v => $"{v.x:F5},{v.y:F5},{v.z:F5}").OrderBy(x => x).ToArray();
                        sb.AppendLine($"{clip.name}@{fraction} {renderer.name} {mesh.vertexCount} {renderer.sharedMesh.blendShapeCount} {Hash(string.Join(";", points))}");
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
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}


