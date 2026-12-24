using UnityEngine;

[DefaultExecutionOrder(-100)]
public class IndoorRainZone : MonoBehaviour
{
    [Header("Rain Audio")]
    [SerializeField] private AudioSource outdoorRain;
    [SerializeField] private AudioSource indoorRain;

    [Header("Volume")]
    [SerializeField] private float outdoorVolume = 0.5f;
    [SerializeField] private float indoorVolume = 0.5f;

    [Header("Transition")]
    [SerializeField] private float fadeDuration = 1.5f;

    [Header("Tower footprint in local XZ (zero radius uses the box)")]
    [SerializeField] private Vector2 towerCenter = new Vector2(0.551f, -0.174f);
    [SerializeField, Min(0f)] private float towerRadius = 7.15f;

    private BoxCollider zone;
    private Transform player;
    private CharacterController controller;
    public float IndoorBlend { get; private set; }

    private void Awake()
    {
        zone = GetComponent<BoxCollider>();
        SetBlend(IsInside() ? 1f : 0f);
    }

    private bool IsInside()
    {
        if (zone == null || !zone.enabled) return false;
        if (player == null || !player.gameObject.activeInHierarchy)
        {
            GameObject target = GameObject.FindGameObjectWithTag("Player");
            if (target == null) return false;
            player = target.transform;
            controller = target.GetComponent<CharacterController>();
        }

        Vector3 point = controller != null ? player.TransformPoint(controller.center) : player.position;
        Vector3 local = transform.InverseTransformPoint(point);
        Vector3 delta = local - zone.center;
        Vector3 half = zone.size * 0.5f;
        if (Mathf.Abs(delta.y) > half.y) return false;
        if (towerRadius <= 0f)
            return Mathf.Abs(delta.x) <= half.x && Mathf.Abs(delta.z) <= half.z;

        // The stairwell extends beyond the original trigger on the south side.
        Vector2 offset = new Vector2(local.x, local.z) - towerCenter;
        return offset.sqrMagnitude <= towerRadius * towerRadius;
    }

    private void Update()
    {
        float target = IsInside() ? 1f : 0f;
        if (target == IndoorBlend) return;
        SetBlend(fadeDuration <= 0f ? target :
            Mathf.MoveTowards(IndoorBlend, target, Time.deltaTime / fadeDuration));
    }

    private void OnDisable()
    {
        SetBlend(0f);
    }

    private void SetBlend(float blend)
    {
        IndoorBlend = blend;
        if (outdoorRain != null) outdoorRain.volume = outdoorVolume * (1f - blend);
        if (indoorRain != null) indoorRain.volume = indoorVolume * blend;
    }
}
