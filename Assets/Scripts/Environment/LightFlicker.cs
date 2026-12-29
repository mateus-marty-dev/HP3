using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Light))]
public sealed class LightFlicker : MonoBehaviour
{
    [Header("Flicker")]
    [SerializeField, Min(0f)] private float minIntensity = 1.85f;
    [SerializeField, Min(0f)] private float maxIntensity = 2.15f;
    [SerializeField, Min(0f)] private float flickerSpeed = 2.5f;

    private Light targetLight;
    private float originalIntensity;
    private float phase;
    private float elapsed;

    private void OnEnable()
    {
        targetLight = GetComponent<Light>();
        originalIntensity = targetLight.intensity;
        // Different lights flicker independently without changing Unity's random state.
        phase = (GetInstanceID() & 0xffff) * 0.03125f;
        elapsed = 0f;
    }

    private void Update()
    {
        elapsed += Time.deltaTime * flickerSpeed;
        float noise = Mathf.Clamp01(Mathf.PerlinNoise(phase, elapsed));
        targetLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, noise);
    }

    private void OnDisable()
    {
        if (targetLight != null)
            targetLight.intensity = originalIntensity;
    }

    private void OnValidate()
    {
        minIntensity = Mathf.Max(0f, minIntensity);
        maxIntensity = Mathf.Max(minIntensity, maxIntensity);
        flickerSpeed = Mathf.Max(0f, flickerSpeed);
    }
}
