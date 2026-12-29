using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// A temporary, world-space cursor for placing scene objects independently of the camera.
[InitializeOnLoad]
internal static class ScenePlacementCursor
{
    private const string Menu = "HP3/3D Cursor/";
    private static Vector3 cursor;
    private static bool hasCursor;
    private static bool capturedRightClick;

    static ScenePlacementCursor()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        EditorSceneManager.activeSceneChangedInEditMode += (_, __) => ClearCursor();
    }

    private static void OnSceneGUI(SceneView view)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Event evt = Event.current;
        if (evt.type == EventType.MouseDown && evt.button == 1 && evt.shift && !evt.alt && !evt.control && !evt.command)
        {
            capturedRightClick = true;
            if (TryPickPoint(evt.mousePosition, out Vector3 point))
            {
                cursor = point;
                hasCursor = true;
                view.ShowNotification(new GUIContent("3D Cursor gesetzt"));
                SceneView.RepaintAll();
            }
            else
                view.ShowNotification(new GUIContent("Keine Oberflaeche getroffen"));
            evt.Use();
        }
        else if (capturedRightClick && evt.type == EventType.MouseUp && evt.button == 1)
        {
            capturedRightClick = false;
            evt.Use();
        }
        else if (capturedRightClick && evt.type == EventType.MouseDrag && evt.button == 1)
        {
            evt.Use();
        }

        if (hasCursor && evt.type == EventType.Repaint)
            DrawCursor();
    }

    private static bool TryPickPoint(Vector2 guiPoint, out Vector3 point)
    {
        // Prefer the visible static mesh, including imported meshes without a collider.
        GameObject picked = HandleUtility.PickGameObject(guiPoint, false);
        if (picked != null && picked.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(guiPoint);
            if (TryIntersectMesh(filter, ray, out point))
                return true;
        }

        // Terrain and other collider-based surfaces use Unity's standard placement API.
        return HandleUtility.PlaceObject(guiPoint, out point, out _);
    }

    private static bool TryIntersectMesh(MeshFilter filter, Ray ray, out Vector3 point)
    {
        float nearest = float.PositiveInfinity;
        using (var meshData = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh))
        {
            var mesh = meshData[0];
            using (var vertices = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp))
            {
                mesh.GetVertices(vertices);
                Matrix4x4 matrix = filter.transform.localToWorldMatrix;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var submesh = mesh.GetSubMesh(s);
                    if (submesh.topology != MeshTopology.Triangles)
                        continue;
                    using (var indices = new NativeArray<int>(submesh.indexCount, Allocator.Temp))
                    {
                        mesh.GetIndices(indices, s, true);
                        for (int i = 0; i + 2 < indices.Length; i += 3)
                        {
                            if (IntersectTriangle(ray, matrix.MultiplyPoint3x4(vertices[indices[i]]),
                                    matrix.MultiplyPoint3x4(vertices[indices[i + 1]]),
                                    matrix.MultiplyPoint3x4(vertices[indices[i + 2]]), out float distance) && distance < nearest)
                                nearest = distance;
                        }
                    }
                }
            }
        }

        point = float.IsPositiveInfinity(nearest) ? Vector3.zero : ray.GetPoint(nearest);
        return !float.IsPositiveInfinity(nearest);
    }

    // Two-sided ray/triangle intersection in world space; also works with scaled FBX meshes.
    private static bool IntersectTriangle(Ray ray, Vector3 a, Vector3 b, Vector3 c, out float distance)
    {
        distance = 0f;
        Vector3 e1 = b - a;
        Vector3 e2 = c - a;
        Vector3 p = Vector3.Cross(ray.direction, e2);
        float determinant = Vector3.Dot(e1, p);
        if (Mathf.Abs(determinant) < 1e-10f)
            return false;
        float inverse = 1f / determinant;
        Vector3 t = ray.origin - a;
        float u = Vector3.Dot(t, p) * inverse;
        if (u < 0f || u > 1f)
            return false;
        Vector3 q = Vector3.Cross(t, e1);
        float v = Vector3.Dot(ray.direction, q) * inverse;
        if (v < 0f || u + v > 1f)
            return false;
        distance = Vector3.Dot(e2, q) * inverse;
        return distance >= 0f;
    }

    private static void DrawCursor()
    {
        Color previousColor = Handles.color;
        CompareFunction previousDepth = Handles.zTest;
        Handles.zTest = CompareFunction.Always;
        float size = HandleUtility.GetHandleSize(cursor) * 0.11f;
        Handles.color = new Color(1f, 0.48f, 0.1f, 1f);
        Handles.DrawWireDisc(cursor, Vector3.up, size);
        Handles.DrawWireDisc(cursor, Vector3.right, size);
        Handles.DrawWireDisc(cursor, Vector3.forward, size);
        Handles.DrawLine(cursor - Vector3.right * size * 1.35f, cursor + Vector3.right * size * 1.35f);
        Handles.DrawLine(cursor - Vector3.up * size * 1.35f, cursor + Vector3.up * size * 1.35f);
        Handles.DrawLine(cursor - Vector3.forward * size * 1.35f, cursor + Vector3.forward * size * 1.35f);
        Handles.Label(cursor + Vector3.up * size * 1.5f, "3D Cursor");
        Handles.color = previousColor;
        Handles.zTest = previousDepth;
    }

    [MenuItem(Menu + "Move Selection to Cursor %#j")]
    private static void MoveSelection()
    {
        if (!CanMoveSelection())
            return;

        Transform[] objects = SceneSelection();
        Transform reference = Selection.activeTransform;
        // A single object goes to the cursor; a multi-selection keeps its relative layout.
        if (reference == null || EditorUtility.IsPersistent(reference) || !reference.gameObject.scene.IsValid())
            reference = objects[0];
        Vector3 delta = cursor - reference.position;
        Undo.RecordObjects(objects, "Move Selection to 3D Cursor");
        foreach (Transform obj in objects)
        {
            obj.position += delta;
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        }
        SceneView.RepaintAll();
        SceneView.lastActiveSceneView?.ShowNotification(new GUIContent("Auswahl zum 3D Cursor verschoben"));
    }

    [MenuItem(Menu + "Move Selection to Cursor %#j", true)]
    private static bool CanMoveSelection()
    {
        return hasCursor && !EditorApplication.isPlayingOrWillChangePlaymode &&
               SceneSelection().Length > 0;
    }

    private static Transform[] SceneSelection()
    {
        return Selection.GetTransforms(SelectionMode.TopLevel | SelectionMode.Editable)
            .Where(t => !EditorUtility.IsPersistent(t) && t.gameObject.scene.IsValid() && t.gameObject.scene.isLoaded)
            .ToArray();
    }

    [MenuItem(Menu + "Set Cursor from Selection")]
    private static void SetCursorFromSelection()
    {
        if (!CanSetCursorFromSelection())
            return;
        cursor = Selection.activeTransform.position;
        hasCursor = true;
        SceneView.RepaintAll();
    }

    [MenuItem(Menu + "Set Cursor from Selection", true)]
    private static bool CanSetCursorFromSelection()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode && Selection.activeTransform != null &&
               !EditorUtility.IsPersistent(Selection.activeTransform) && Selection.activeTransform.gameObject.scene.IsValid();
    }

    [MenuItem(Menu + "Clear Cursor")]
    private static void ClearCursor()
    {
        hasCursor = false;
        capturedRightClick = false;
        SceneView.RepaintAll();
    }
}
