using UnityEngine;

[CreateAssetMenu(fileName = "WeatherProfile", menuName = "HP3/Weather/Weather Profile")]
public class WeatherProfile : ScriptableObject
{
    [Header("Lighting")]
    [Min(0f)] public float sunIntensity = 2f;
    public Color sunColor = Color.white;
    [Range(0f, 1f)] public float shadowStrength = 1f;

    [Header("Skybox")]
    public Material skybox;
    [Range(0f, 8f)] public float skyExposure = 1.3f;
    [Range(0f, 5f)] public float atmosphereThickness = 1f;
    public Color skyTint = Color.gray;
    public Color groundColor = new Color(0.369f, 0.349f, 0.341f);

    [Header("Fog")]
    public bool fogEnabled;
    public Color fogColor = Color.gray;
    [Min(0f)] public float fogDensity = 0.01f;
    [Range(0f, 1f)] public float horizonHaze;

    [Header("Ambience")]
    [Range(0f, 1f)] public float birdVolume = 0.65f;
    [Range(0f, 2f)] public float callReduction;

    [Header("Clouds")]
    public Material cloudMaterial;

    [Header("Transition")]
    [Tooltip("Seconds to reach this profile when switching between Sunny, Cloudy and Overcast.")]
    [Min(0f)] public float transitionDuration = 15f;
}
