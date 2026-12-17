
using UnityEngine;

public class GardenBuildArea : MonoBehaviour
{
    [Header("Visualization")]
    [SerializeField] private Color areaColor = Color.green;
    [SerializeField] private float pointRadius = 0.15f;

    private readonly Vector3[] corners = new Vector3[4];

    public bool ContainsPoint(Vector3 worldPosition)
    {
        int count = transform.childCount;

        if (count < 3)
            return false;

        bool inside = false;

        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            Vector3 a = transform.GetChild(i).position;
            Vector3 b = transform.GetChild(j).position;

            bool intersects =
                ((a.z > worldPosition.z) !=
                 (b.z > worldPosition.z)) &&
                (worldPosition.x <
                 (b.x - a.x) *
                 (worldPosition.z - a.z) /
                 (b.z - a.z) + a.x);

            if (intersects)
                inside = !inside;
        }

        return inside;
    }

    public bool ContainsFootprint(BoxCollider box)
    {
        if (box == null || transform.childCount < 3)
            return false;

        Vector3 center = box.center;
        Vector3 half = box.size * 0.5f;

        corners[0] = box.transform.TransformPoint(
            center + new Vector3(-half.x, 0, -half.z));

        corners[1] = box.transform.TransformPoint(
            center + new Vector3(half.x, 0, -half.z));

        corners[2] = box.transform.TransformPoint(
            center + new Vector3(half.x, 0, half.z));

        corners[3] = box.transform.TransformPoint(
            center + new Vector3(-half.x, 0, half.z));

        // Check all four corners.
        foreach (Vector3 corner in corners)
        {
            if (!ContainsPoint(corner))
                return false;
        }

        // Check if any footprint edge intersects
        // the garden boundary.
        int count = transform.childCount;

        for (int i = 0; i < 4; i++)
        {
            Vector2 a = ToXZ(corners[i]);
            Vector2 b = ToXZ(corners[(i + 1) % 4]);

            for (int j = 0; j < count; j++)
            {
                Vector2 c = ToXZ(
                    transform.GetChild(j).position);

                Vector2 d = ToXZ(
                    transform.GetChild(
                        (j + 1) % count).position);

                if (SegmentsIntersect(a, b, c, d))
                    return false;
            }
        }

        return true;
    }

    private static Vector2 ToXZ(Vector3 point)
    {
        return new Vector2(point.x, point.z);
    }

    private static float Cross(
        Vector2 a, Vector2 b, Vector2 c)
    {
        Vector2 ab = b - a;
        Vector2 ac = c - a;

        return ab.x * ac.y - ab.y * ac.x;
    }

    private static bool SegmentsIntersect(
        Vector2 a, Vector2 b,
        Vector2 c, Vector2 d)
    {
        // Check bounding rectangles first.
        if (Mathf.Max(a.x, b.x) < Mathf.Min(c.x, d.x) ||
            Mathf.Max(c.x, d.x) < Mathf.Min(a.x, b.x) ||
            Mathf.Max(a.y, b.y) < Mathf.Min(c.y, d.y) ||
            Mathf.Max(c.y, d.y) < Mathf.Min(a.y, b.y))
        {
            return false;
        }

        float abC = Cross(a, b, c);
        float abD = Cross(a, b, d);
        float cdA = Cross(c, d, a);
        float cdB = Cross(c, d, b);

        return
            Mathf.Min(abC, abD) <= 0f &&
            Mathf.Max(abC, abD) >= 0f &&
            Mathf.Min(cdA, cdB) <= 0f &&
            Mathf.Max(cdA, cdB) >= 0f;
    }

    private void OnDrawGizmos()
    {
        int count = transform.childCount;

        if (count < 3)
            return;

        Gizmos.color = areaColor;

        for (int i = 0; i < count; i++)
        {
            Vector3 current =
                transform.GetChild(i).position;

            Vector3 next =
                transform.GetChild(
                    (i + 1) % count).position;

            Gizmos.DrawSphere(current, pointRadius);
            Gizmos.DrawLine(current, next);
        }
    }
}
