using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GardenFenceLayoutBuilder
{
    private const string FenceAssetPath = "Assets/GameObjects/Environment/Garden/garden fenc.fbx";
    private const string GateAAssetPath = "Assets/GameObjects/Environment/Garden/GardenGate_A.fbx";
    private const string GateBAssetPath = "Assets/GameObjects/Environment/Garden/GardenGate_B.fbx";
    private const string LayoutRootName = "Garden_Fence_Layout";

    // Values reconstructed from the marked top-view screenshot and the existing tower position.
    private const float GroundY = 58.04798f;
    private const float FenceModelLength = 2.20f;
    private const float FenceUniformScale = 0.6818f;
    private const float GateModelWidth = 1.75f;
    private const float GateOpeningWidth = 1.20f;
    private const float TargetFenceSpan = 1.48f;

    private static readonly Vector3 VerticalStart = new Vector3(-26.01944f, GroundY, 15.57f);
    private static readonly Vector3 VerticalEnd = new Vector3(-26.01944f, GroundY, -3.65f);
    private static readonly Vector3 VerticalGateCenter = new Vector3(-26.01944f, GroundY, 7.45f);

    private static readonly Vector3 HorizontalStart = new Vector3(-38.00f, GroundY, -6.00f);
    private static readonly Vector3 HorizontalEnd = new Vector3(-28.35f, GroundY, -6.00f);
    private static readonly Vector3 HorizontalGateCenter = new Vector3(-31.55f, GroundY, -6.00f);

    [MenuItem("HP3/Garden/Build Garden Fence Layout")]
    public static void BuildGardenFenceLayout()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "SampleScene")
        {
            EditorUtility.DisplayDialog(
                "Garden Fence",
                "Bitte zuerst Assets/Scenes/SampleScene.unity öffnen.",
                "OK");
            return;
        }

        GameObject fenceAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FenceAssetPath);
        GameObject gateAAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GateAAssetPath);
        GameObject gateBAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GateBAssetPath);

        if (fenceAsset == null || gateAAsset == null || gateBAsset == null)
        {
            EditorUtility.DisplayDialog(
                "Garden Fence",
                "Mindestens eines der drei FBX-Modelle konnte nicht geladen werden. Warte kurz, bis Unity den Import abgeschlossen hat, und versuche es erneut.",
                "OK");
            return;
        }

        GameObject previousLayout = GameObject.Find(LayoutRootName);
        if (previousLayout != null)
        {
            Undo.DestroyObjectImmediate(previousLayout);
        }

        GameObject root = new GameObject(LayoutRootName);
        Undo.RegisterCreatedObjectUndo(root, "Build garden fence layout");

        System.Random random = new(314159);
        BuildLineWithGate(
            "Fence_North_South",
            VerticalStart,
            VerticalEnd,
            VerticalGateCenter,
            fenceAsset,
            gateAAsset,
            root.transform,
            random);

        BuildLineWithGate(
            "Fence_West_East",
            HorizontalStart,
            HorizontalEnd,
            HorizontalGateCenter,
            fenceAsset,
            gateBAsset,
            root.transform,
            random);

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("Garden fence layout created with two gates.", root);
        EditorUtility.DisplayDialog(
            "Garden Fence",
            "Der Gartenhag mit zwei Toren wurde als Garden_Fence_Layout angelegt und die Szene gespeichert.",
            "OK");
    }

    private static void BuildLineWithGate(
        string lineName,
        Vector3 start,
        Vector3 end,
        Vector3 gateCenter,
        GameObject fenceAsset,
        GameObject gateAsset,
        Transform parent,
        System.Random random)
    {
        GameObject lineRoot = new GameObject(lineName);
        lineRoot.transform.SetParent(parent, true);

        Vector3 direction = (end - start).normalized;
        Vector3 gateHalf = direction * (GateOpeningWidth * 0.5f);
        Vector3 firstFenceEnd = gateCenter - gateHalf;
        Vector3 secondFenceStart = gateCenter + gateHalf;

        BuildFenceSpan(start, firstFenceEnd, fenceAsset, lineRoot.transform, random);
        PlaceGate(gateCenter, direction, gateAsset, lineRoot.transform);
        BuildFenceSpan(secondFenceStart, end, fenceAsset, lineRoot.transform, random);
    }

    private static void BuildFenceSpan(
        Vector3 start,
        Vector3 end,
        GameObject fenceAsset,
        Transform parent,
        System.Random random)
    {
        Vector3 delta = end - start;
        float spanLength = delta.magnitude;
        if (spanLength < 0.05f)
        {
            return;
        }

        Vector3 direction = delta / spanLength;
        Vector3 side = Vector3.Cross(Vector3.up, direction);
        int count = Mathf.Max(1, Mathf.CeilToInt(spanLength / TargetFenceSpan));
        float segmentLength = spanLength / count;
        float baseYaw = DirectionToYaw(direction);

        for (int index = 0; index < count; index++)
        {
            GameObject segment = InstantiateModel(fenceAsset, parent);
            segment.name = $"Fence_Segment_{parent.childCount:00}";

            float along = (index + 0.5f) * segmentLength;
            float sideOffset = NextRange(random, -0.025f, 0.025f);
            float heightOffset = NextRange(random, -0.018f, 0.018f);
            float yawOffset = NextRange(random, -1.1f, 1.1f);
            float heightVariation = NextRange(random, 0.95f, 1.055f);

            segment.transform.position = start + direction * along + side * sideOffset + Vector3.up * heightOffset;
            segment.transform.rotation = Quaternion.Euler(0f, baseYaw + yawOffset + (index % 2 == 1 ? 180f : 0f), 0f);
            segment.transform.localScale = new Vector3(
                segmentLength / FenceModelLength,
                FenceUniformScale * heightVariation,
                FenceUniformScale);
        }
    }

    private static void PlaceGate(Vector3 position, Vector3 direction, GameObject gateAsset, Transform parent)
    {
        GameObject gate = InstantiateModel(gateAsset, parent);
        gate.name = gateAsset.name;
        gate.transform.position = position - direction * (GateOpeningWidth * 0.5f);
        gate.transform.rotation = Quaternion.Euler(0f, DirectionToYaw(direction), 0f);
        gate.transform.localScale = new Vector3(
            GateOpeningWidth / GateModelWidth,
            FenceUniformScale,
            FenceUniformScale);
    }

    private static GameObject InstantiateModel(GameObject asset, Transform parent)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        instance.transform.SetParent(parent, true);
        return instance;
    }

    private static float DirectionToYaw(Vector3 direction)
    {
        return Mathf.Atan2(-direction.z, direction.x) * Mathf.Rad2Deg;
    }

    private static float NextRange(System.Random random, float minimum, float maximum)
    {
        return minimum + (float)random.NextDouble() * (maximum - minimum);
    }
}
