using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// One-time editor setup. No runtime scripts or weather profiles are changed.
internal static class CastleSpatialLighting
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SetPath = "Assets/Scenes/SampleScene/Castle_APV_BakingSet.asset";
    private const string SettingsPath = "Assets/Scenes/SampleScene/Castle_APV_LightingSettings.lighting";
    private const string VolumeName = "Castle_Spatial_Lighting_APV";
    private const string Menu = "HP3/Lighting/";

    [MenuItem(Menu + "Setup Castle APV", priority = 10)]
    private static void Setup()
    {
        if (!Ready(out var scene)) return;
        var castle = scene.GetRootGameObjects().SingleOrDefault(g => g.name == "Castel");
        var pc = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if (!castle || !pc || GraphicsSettings.currentRenderPipeline != pc)
        {
            EditorUtility.DisplayDialog("Castle APV", "Open SampleScene and select the PC quality level first.", "OK");
            return;
        }

        // Only permanent, opaque shell geometry. Never bake the interactive doors, props or candles into sky occlusion.
        var structural = castle.transform.Cast<Transform>()
            .Where(t => t.name == "Tower" || t.name.StartsWith("Plane.") ||
                        t.name.StartsWith("Roof") || t.name.StartsWith("Keller_Rechteckig") ||
                        t.name == "Study_Room" || t.name == "Citchen" || t.name == "Kitchen").ToArray();
        var meshes = structural.SelectMany(t => t.GetComponentsInChildren<MeshRenderer>(false))
            .Where(m => m.enabled && m.GetComponent<MeshFilter>()?.sharedMesh != null &&
                !IsMovable(m.transform, castle.transform) &&
                m.sharedMaterials.All(mat => mat == null || mat.renderQueue < 2501)).Distinct().ToArray();
        var terrains = structural.SelectMany(t => t.GetComponentsInChildren<Terrain>(false))
            .Where(t => t.enabled && t.terrainData != null && !IsMovable(t.transform, castle.transform)).Distinct().ToArray();
        if (meshes.Length == 0)
        {
            EditorUtility.DisplayDialog("Castle APV", "No castle shell geometry found. Nothing changed.", "OK");
            return;
        }

        string sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath);
        var set = AssetDatabase.FindAssets("t:ProbeVolumeBakingSet")
            .Select(g => AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(AssetDatabase.GUIDToAssetPath(g)))
            .FirstOrDefault(s => s && s.sceneGUIDs.Contains(sceneGuid));
        if (set && AssetDatabase.GetAssetPath(set) != SetPath)
        {
            EditorUtility.DisplayDialog("Castle APV", "This scene already belongs to another baking set. Nothing changed.", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog("Castle APV",
            $"Prepare {meshes.Length} static castle renderers and {terrains.Length} cellar terrain(s), restore outdoor ambient, disable the old exposure volumes, and save the current scene? Weather and candle effects remain unchanged.",
            "Set up and save", "Cancel")) return;

        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Castle spatial lighting");
        // Save the user's existing scene before applying setup, without replacing their unsaved edits.
        if (!EditorSceneManager.SaveScene(scene)) return;

        // Bake only probes, not a full lightmap pass. Keep the scene's skybox as the environment source.
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.5f;
        foreach (var v in castle.GetComponentsInChildren<Volume>(true))
        {
            if (!InOldExposureZone(v.transform, castle.transform)) continue;
            Undo.RecordObject(v, "Disable old camera exposure");
            v.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(v);
            foreach (var col in v.GetComponents<Collider>())
            {
                Undo.RecordObject(col, "Disable old exposure collider");
                col.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(col);
            }
        }

        foreach (var m in meshes)
        {
            SetContribute(m.gameObject);
            Undo.RecordObject(m, "Receive APV lighting");
            m.receiveGI = ReceiveGI.LightProbes;
            m.lightProbeUsage = LightProbeUsage.BlendProbes;
            PrefabUtility.RecordPrefabInstancePropertyModifications(m);
        }
        foreach (var t in terrains) SetContribute(t.gameObject);

        Bounds bounds = meshes[0].bounds;
        foreach (var m in meshes) bounds.Encapsulate(m.bounds);
        foreach (var t in terrains)
        {
            var b = t.terrainData.bounds;
            b.center += t.transform.position;
            // Do not let an unexpectedly large terrain extend the local APV outside the castle.
            if (b.size.x <= 40 && b.size.z <= 40) bounds.Encapsulate(b);
        }
        bounds.Expand(new Vector3(8, 4, 8));

        var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == VolumeName);
        if (!go)
        {
            go = new GameObject(VolumeName);
            Undo.RegisterCreatedObjectUndo(go, "Create Castle APV");
            SceneManager.MoveGameObjectToScene(go, scene);
        }
        var probe = go.GetComponent<ProbeVolume>() ?? Undo.AddComponent<ProbeVolume>(go);
        Undo.RecordObject(go.transform, "Fit Castle APV");
        Undo.RecordObject(probe, "Configure Castle APV");
        go.transform.SetPositionAndRotation(bounds.center, Quaternion.identity);
        go.transform.localScale = Vector3.one;
        probe.mode = ProbeVolume.Mode.Local;
        probe.size = bounds.size;
        probe.fillEmptySpaces = true;

        var so = new SerializedObject(pc);
        so.FindProperty("m_LightProbeSystem").intValue = (int)LightProbeSystem.ProbeVolumes;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(pc);

        if (!set)
        {
            set = ScriptableObject.CreateInstance<ProbeVolumeBakingSet>();
            AssetDatabase.CreateAsset(set, SetPath);
            if (!set.TryAddScene(sceneGuid))
                throw new InvalidOperationException("Could not register scene with Castle APV baking set.");
        }
        set.minDistanceBetweenProbes = 0.5f;
        set.simplificationLevels = 3;
        set.skyOcclusion = true;
        set.skyOcclusionShadingDirection = true;
        set.skyOcclusionBakingSamples = 512;
        set.skyOcclusionBakingBounces = 2;
        EditorUtility.SetDirty(set);

        var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
        if (!settings)
        {
            settings = Lightmapping.TryGetLightingSettings(out var original) && original ?
                UnityEngine.Object.Instantiate(original) : new LightingSettings();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }
        settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        settings.bakedGI = true;
        Lightmapping.lightingSettings = settings;
        EditorUtility.SetDirty(settings);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Undo.CollapseUndoOperations(undo);
        Selection.activeGameObject = go;
        Debug.Log($"[Castle APV] Prepared {meshes.Length} renderers. Bounds: {bounds}. Use HP3 > Lighting > Bake Castle APV.");
        EditorUtility.DisplayDialog("Castle APV", "Setup saved. Next: HP3 > Lighting > Bake Castle APV. This bakes probes only, not the whole scene's lightmaps.", "OK");
    }

    [MenuItem(Menu + "Bake Castle APV", priority = 11)]
    private static void Bake()
    {
        if (!Ready(out var scene)) return;
        var set = AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(SetPath);
        if (!set || !set.skyOcclusion || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) ||
            urp.lightProbeSystem != LightProbeSystem.ProbeVolumes)
        {
            EditorUtility.DisplayDialog("Castle APV", "Run Setup Castle APV first (PC quality).", "OK");
            return;
        }
        if (!EditorSceneManager.SaveScene(scene)) return;
        if (!AdaptiveProbeVolumes.BakeAsync())
        {
            EditorUtility.DisplayDialog("Castle APV", "Unity could not start the probe bake yet. Open Window > Rendering > Lighting > Adaptive Probe Volumes and use Bake Probe Volumes, or check the Console.", "OK");
            return;
        }
        EditorApplication.update -= WatchBake;
        EditorApplication.update += WatchBake;
        Debug.Log("[Castle APV] Probe bake started.");
    }

    private static void WatchBake()
    {
        if (AdaptiveProbeVolumes.isRunning) return;
        EditorApplication.update -= WatchBake;
        var set = AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(SetPath);
        if (set && set.HasBakedData())
        {
            AssetDatabase.SaveAssets();
            if (SceneManager.GetActiveScene().path == ScenePath)
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[Castle APV] Baked data present. Test from garden, entrance and cellar, then switch weather.");
        }
        else Debug.LogWarning("[Castle APV] No baked data detected. Check the bake log.");
    }

    private static bool Ready(out Scene scene)
    {
        scene = SceneManager.GetActiveScene();
        if (!EditorApplication.isPlayingOrWillChangePlaymode && scene.path == ScenePath &&
            !AdaptiveProbeVolumes.isRunning && !Lightmapping.isRunning) return true;
        EditorUtility.DisplayDialog("Castle APV", "Stop Play Mode, open SampleScene and finish any active bake first.", "OK");
        return false;
    }

    private static void SetContribute(GameObject go)
    {
        Undo.RecordObject(go, "Contribute GI");
        GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(go) | StaticEditorFlags.ContributeGI);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go);
    }

    private static bool InOldExposureZone(Transform t, Transform root)
    {
        for (; t && t != root; t = t.parent)
            if (t.name == "Castle_Interior_Volume" || t.name == "Castle_Cellar_Volume") return true;
        return false;
    }

    private static bool IsMovable(Transform t, Transform root)
    {
        for (; t && t != root; t = t.parent)
        {
            string n = t.name.ToLowerInvariant();
            if (t.GetComponent<Rigidbody>() || t.GetComponent<Animator>() || n.Contains("door") ||
                n.Contains("tor") || n.Contains("tür") || n.Contains("tuer") || n.Contains("hatch") ||
                n.Contains("klappe") || n.Contains("chandelier") || n.Contains("candle") ||
                n.Contains("book") || n.Contains("seed") || n.Contains("pallet") ||
                n.Contains("basket") || n.Contains("window") || n.Contains("glass")) return true;
        }
        return false;
    }
}
