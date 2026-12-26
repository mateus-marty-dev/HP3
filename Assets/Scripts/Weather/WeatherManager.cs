using UnityEngine;

public class WeatherManager : MonoBehaviour
{
    public enum WeatherType
    {
        Sunny = 0,
        Cloudy = 1,
        Overcast = 4, // Preserve existing serialized weather values.
        OvercastStorm = 5,
        Rainy = 2,
        Stormy = 3
    }

    [Header("Current Weather")]
    public WeatherType currentWeather = WeatherType.Sunny;

    [Header("Weather Profiles")]
    [SerializeField] private WeatherProfile sunnyProfile;
    [SerializeField] private WeatherProfile cloudyProfile;
    [SerializeField] private WeatherProfile overcastProfile;
    [SerializeField] private WeatherProfile overcastStormProfile;
    [SerializeField] private WeatherProfile rainyProfile;
    [SerializeField] private WeatherProfile stormyProfile;

    [Header("Scene References")]
    public Light sun;
    [SerializeField] private MeshRenderer cloudRenderer;
    public ParticleSystem rain;
    public GameObject lightning;

    [Header("Rain Audio")]
    public AudioSource rainOutdoor;
    public AudioSource rainIndoor;

    [Header("Skyboxes")]
    public Material sunnySkybox;
    public Material cloudySkybox;

    private Material runtimeSkybox;
    private Material sourceSkybox;

    [Header("Bird Ambience")]
    [SerializeField] private AudioSource birds;
    [Min(0f)] [SerializeField] private float birdFadeSeconds = 4f;

    [Min(0f)] [SerializeField] private float birdDelayAfterRain = 10f;

    [Header("Indoor Audio")]
    [SerializeField] private IndoorRainZone indoorZone;
    [Range(0f, 1f)] [SerializeField] private float indoorBirdGain = 0.15f;
    [Range(10f, 22000f)] [SerializeField] private float indoorBirdCutoffHz = 3500f;
    [Range(0f, 1f)] [SerializeField] private float indoorCricketGain = 0.02f;
    [Range(10f, 22000f)] [SerializeField] private float indoorCricketCutoffHz = 600f;
    [Range(0f, 1f)] [SerializeField] private float indoorThunderGain = 0.4f;
    [Range(10f, 22000f)] [SerializeField] private float indoorThunderCutoffHz = 1200f;

    public float IndoorBlend => indoorZone != null && indoorZone.isActiveAndEnabled
        ? indoorZone.IndoorBlend : 0f;

    private AudioSource thunder;
    private AudioLowPassFilter thunderFilter;
    private AudioLowPassFilter cricketFilter;
    private float outdoorThunderLevel;
    private float outdoorCricketLevel;
    private float outdoorHiveLevel;

    private AudioLowPassFilter birdFilter;
    private float outdoorBirdLevel;
    private bool wasRaining;
    private float birdResumeTime;

    [Header("Beehive Ambience")]
    [SerializeField] private AudioSource hiveAudio;
    [Min(0f)] [SerializeField] private float hiveFadeSeconds = 2f;
    private float hiveDryVolume;
    private bool hivePaused;

    private void SetupHiveAudio()
    {
        if (hiveAudio == null)
        {
            GameObject hive = GameObject.Find("beehive");
            if (hive != null)
            {
                foreach (AudioSource source in hive.GetComponentsInChildren<AudioSource>(true))
                {
                    if (source.clip != null && source.clip.name.StartsWith("53431__"))
                    {
                        hiveAudio = source;
                        break;
                    }
                }
            }
        }

        if (hiveAudio == null)
        {
            Debug.LogWarning("Assign the beehive Audio Source to WeatherManager > Hive Audio.", this);
            return;
        }

        hiveDryVolume = hiveAudio.volume;
        outdoorHiveLevel = HiveIsWet ? 0f : hiveDryVolume;
    }

    private bool HiveIsWet => currentWeather == WeatherType.Rainy || currentWeather == WeatherType.Stormy;

    private void UpdateHiveAudio()
    {
        if (hiveAudio == null || !hiveAudio.isActiveAndEnabled)
            return;

        bool wet = HiveIsWet;
        if (!wet && hivePaused)
        {
            hiveAudio.UnPause();
            hivePaused = false;
        }

        float target = wet ? 0f : hiveDryVolume;
        if (outdoorHiveLevel != target)
            outdoorHiveLevel = hiveFadeSeconds <= 0f ? target :
                Mathf.MoveTowards(outdoorHiveLevel, target, hiveDryVolume * Time.deltaTime / hiveFadeSeconds);

        if (wet && outdoorHiveLevel == 0f && hiveAudio.isPlaying)
        {
            hiveAudio.Pause();
            hivePaused = true;
        }
    }

    [Header("Pond Crickets")]
    [SerializeField] private AudioSource crickets;
    [SerializeField, Range(0f, 1f)] private float sunnyCrickets = 0.25f;
    [SerializeField, Range(0f, 1f)] private float cloudyCrickets = 0.15f;
    [SerializeField, Range(0f, 1f)] private float rainyCrickets = 0.05f;
    [SerializeField, Min(0f)] private float cricketRainFade = 8f;
    [SerializeField, Min(0f)] private float cricketStormFade = 3f;
    [SerializeField, Min(0f)] private float cricketDelayAfterRain = 20f;
    [SerializeField, Min(0f)] private float cricketRecoveryFade = 15f;

    private WeatherType cricketWeather;
    private float cricketStartLevel;
    private float cricketChangeTime;
    private float cricketResumeTime;
    private float cricketFadeDuration;

    private float CricketLevel(WeatherType weather)
    {
        switch (weather)
        {
            case WeatherType.Sunny: return sunnyCrickets;
            case WeatherType.Overcast:
            case WeatherType.OvercastStorm:
            case WeatherType.Cloudy: return cloudyCrickets;
            case WeatherType.Rainy: return rainyCrickets;
            default: return 0f;
        }
    }

    private void SetupCrickets()
    {
        if (crickets == null && transform.parent != null)
        {
            Transform group = transform.parent.Find("Ambience/Pond/Ambient_Crickets");
            if (group != null)
                crickets = group.GetComponentInChildren<AudioSource>(true);
        }
        if (crickets == null)
        {
            Debug.LogWarning("Assign the pond Audio Source to WeatherManager > Crickets.", this);
            return;
        }
        cricketWeather = currentWeather;
        outdoorCricketLevel = CricketLevel(currentWeather);
    }

    private void UpdateCrickets()
    {
        if (crickets == null) return;
        float now = Time.time;
        bool waitingInDryWeather = now < cricketResumeTime &&
            IsDry(currentWeather);
        if (waitingInDryWeather) cricketWeather = currentWeather;
        if (currentWeather != cricketWeather)
        {
            bool wasWet = cricketWeather == WeatherType.Rainy || cricketWeather == WeatherType.Stormy;
            cricketWeather = currentWeather;
            cricketStartLevel = outdoorCricketLevel;
            cricketChangeTime = now;
            if (currentWeather == WeatherType.Rainy || currentWeather == WeatherType.Stormy)
            {
                cricketResumeTime = 0f;
                cricketFadeDuration = currentWeather == WeatherType.Rainy ? cricketRainFade : cricketStormFade;
            }
            else if (wasWet)
            {
                cricketResumeTime = now + cricketDelayAfterRain;
                cricketFadeDuration = cricketRecoveryFade;
            }
            else if (now >= cricketResumeTime)
            {
                // A change between sun and clouds must not restart the post-rain wait.
                cricketFadeDuration = 4f;
                cricketResumeTime = 0f;
            }
        }

        float target = CricketLevel(currentWeather);
        if (cricketResumeTime > 0f)
        {
            // Fade out any remaining rain-level chirps during the first second.
            float quieting = Mathf.Min(1f, cricketDelayAfterRain);
            float remaining = quieting > 0f ?
                Mathf.Clamp01(1f - (now - cricketChangeTime) / quieting) : 0f;
            if (now < cricketResumeTime)
            {
                outdoorCricketLevel = cricketStartLevel * remaining;
                return;
            }
            cricketStartLevel = 0f;
            cricketChangeTime = cricketResumeTime;
            cricketResumeTime = 0f;
        }
        float t = cricketFadeDuration > 0f ? (now - cricketChangeTime) / cricketFadeDuration : 1f;
        outdoorCricketLevel = Mathf.SmoothStep(cricketStartLevel, target, t);
    }

    private void Awake()
    {
#if UNITY_EDITOR
        if (overcastProfile == null)
            overcastProfile = UnityEditor.AssetDatabase.LoadAssetAtPath<WeatherProfile>("Assets/Settings/Weather/WeatherProfile_Overcast.asset");
#endif
        if (indoorZone == null)
            indoorZone = FindFirstObjectByType<IndoorRainZone>();

        SetupHiveAudio();
        SetupCrickets();
        // The scene stores its looping source on a child of Birds.
        if (birds == null && transform.parent != null)
        {
            Transform group = transform.parent.Find("Ambience/Birds");
            if (group != null)
                birds = group.GetComponentInChildren<AudioSource>(true);
        }

        if (birds != null)
            outdoorBirdLevel = BirdVolume();

        var controller = lightning != null ? lightning.GetComponentInChildren<LightningController>(true) : null;
        thunder = controller != null ? controller.ThunderAudio : null;
        if (thunder != null)
            outdoorThunderLevel = thunder.volume;

        birdFilter = GetFilter(birds);
        cricketFilter = GetFilter(crickets);
        thunderFilter = GetFilter(thunder);
        ApplyIndoorMix();
    }

    private AudioLowPassFilter GetFilter(AudioSource source)
    {
        if (source == null || indoorZone == null) return null;
        return source.TryGetComponent(out AudioLowPassFilter filter)
            ? filter : source.gameObject.AddComponent<AudioLowPassFilter>();
    }

    private void ApplyIndoorMix()
    {
        float blend = IndoorBlend;
        if (hiveAudio != null)
            hiveAudio.volume = outdoorHiveLevel * (1f - blend);
        Mix(birds, birdFilter, outdoorBirdLevel * CallGain(), indoorBirdGain, indoorBirdCutoffHz, blend);
        Mix(crickets, cricketFilter, outdoorCricketLevel, indoorCricketGain, indoorCricketCutoffHz, blend);
        Mix(thunder, thunderFilter, outdoorThunderLevel, indoorThunderGain, indoorThunderCutoffHz, blend);
    }

    private static void Mix(AudioSource source, AudioLowPassFilter filter, float level,
        float gain, float cutoff, float blend)
    {
        if (source == null) return;
        source.volume = level * Mathf.Lerp(1f, gain, blend);
        if (filter == null) return;
        const float open = 22000f;
        filter.cutoffFrequency = open * Mathf.Pow(cutoff / open, blend);
        filter.enabled = blend > 0f;
    }

    // Peak windows in the existing stereo mix, grouped by how often calls should remain audible.
    private static readonly Vector2[] QuietInClouds = {
        new(14,20), new(36,40), new(94,99), new(122,125), new(154,157),
        new(197,201), new(277,281), new(319,323)
    };
    private static readonly Vector2[] QuietInOvercast = {
        new(9,13), new(30,35), new(49,52), new(104,107), new(134,136),
        new(142,146), new(287,291), new(327,329.8f)
    };

    private static float PhraseWeight(Vector2[] windows, float time)
    {
        foreach (var w in windows)
            if (time >= w.x && time <= w.y)
                return Mathf.SmoothStep(0f, 1f, Mathf.Min(time - w.x, w.y - time) / 0.32f);
        return 0f;
    }

    private float haze, callReduction;
    private Material horizon, cloudEdgeBlend;
    private Mesh horizonCube;

    private float CallGain()
    {
        if (callReduction <= 0 || birds.clip == null || birds.clip.name != "Sunny_Garten_Loop_V2_5m30s")
            return 1f;
        float time = birds.timeSamples / (float)birds.clip.frequency;
        float weight = PhraseWeight(QuietInClouds, time) * Mathf.Clamp01(callReduction)
            + PhraseWeight(QuietInOvercast, time) * Mathf.Clamp01(callReduction - 1f);
        return Mathf.Lerp(1f, 0.08f, weight);
    }

    private float BirdVolume()
    {
        if (!IsDry(currentWeather) || Time.time < birdResumeTime) return 0f;
        if (blending) return birdLevel;
        var profile = GetProfile(currentWeather);
        return profile != null ? profile.birdVolume : 0.65f;
    }

    // Draw only over sky pixels. Keep the original procedural sky for Sunny.
    private void DrawHorizon()
    {
        if (haze <= 0f) return;
        if (horizon == null)
        {
            var shader = Resources.Load<Shader>("WeatherHorizon");
            if (shader == null) return;
            horizon = new Material(shader) { hideFlags = HideFlags.DontSave };
            horizonCube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        }
        horizon.SetFloat("_Strength", haze);
        var args = new RenderParams(horizon) {
            worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f),
            shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
            receiveShadows = false
        };
        Graphics.RenderMesh(args, horizonCube, 0, Matrix4x4.identity);
        // A second sky-only pass after the cloud card conceals its distant edge.
        if (nimbostratusFade <= 0f) return;
        if (cloudEdgeBlend == null)
        {
            cloudEdgeBlend = new Material(horizon) { hideFlags = HideFlags.DontSave, renderQueue = 3005 };
            cloudEdgeBlend.SetFloat("_CloudEdge", 1f);
        }
        cloudEdgeBlend.SetFloat("_Strength", haze * nimbostratusFade);
        args.material = cloudEdgeBlend;
        Graphics.RenderMesh(args, horizonCube, 0, Matrix4x4.identity);
    }
    private void Start()
    {
        ApplyWeather();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) SetWeather(WeatherType.Sunny);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetWeather(WeatherType.Cloudy);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SetWeather(WeatherType.Overcast);
        if (Input.GetKeyDown(KeyCode.Alpha4)) SetWeather(WeatherType.OvercastStorm);
        if (currentWeather == WeatherType.Overcast && Input.GetKeyDown(KeyCode.Alpha5)) SetWeather(WeatherType.Rainy);
        if (currentWeather == WeatherType.OvercastStorm && Input.GetKeyDown(KeyCode.Alpha6)) SetWeather(WeatherType.Stormy);


        UpdateHiveAudio();
        UpdateCrickets();
        // Play On Awake keeps the same loop running, even during storms.
        if (birds != null)
        {
            float target = BirdVolume();
            outdoorBirdLevel = birdFadeSeconds <= 0f ? target :
                Mathf.MoveTowards(outdoorBirdLevel, target, 0.65f * Time.deltaTime / birdFadeSeconds);
        }
        ApplyIndoorMix();
    }

    private void ApplyWeather()
    {
        bool raining = currentWeather == WeatherType.Rainy || currentWeather == WeatherType.Stormy;
        if (raining)
            birdResumeTime = 0f;
        else if (wasRaining)
            birdResumeTime = Time.time + birdDelayAfterRain;
        wasRaining = raining;

        ReleaseRuntimeSkybox();
        // -------------------------
        // Erst alles zurücksetzen
        // -------------------------

        rain.Stop();

        rainOutdoor.Stop();
        rainIndoor.Stop();

        lightning.SetActive(false);


        // -------------------------
        // Gewünschtes Wetter setzen
        // -------------------------

        switch (currentWeather)
        {
            // 1 - SONNE
            case WeatherType.Sunny:

                RenderSettings.skybox = sunnySkybox;
                sun.intensity = 2f;

                break;


            // 2 - BEWÖLKT
            case WeatherType.Cloudy:

                RenderSettings.skybox = cloudySkybox;
                sun.intensity = 0.7f;

                break;


            // 3 - OVERCAST
            case WeatherType.Overcast:
            case WeatherType.OvercastStorm:
                RenderSettings.skybox = cloudySkybox;
                sun.intensity = 0.4f;
                break;

            // 5 - REGEN
            case WeatherType.Rainy:

                RenderSettings.skybox = cloudySkybox;
                sun.intensity = 0.4f;

                rain.Play();

                StartRainAudio();

                break;


            // 6 - GEWITTER
            case WeatherType.Stormy:

                RenderSettings.skybox = cloudySkybox;
                sun.intensity = 0.4f;

                rain.Play();

                StartRainAudio();

                lightning.SetActive(true);

                break;
        }

        var profile = GetProfile(currentWeather);
        ApplyProfile(profile);
        SetCloud(profile != null ? profile.cloudMaterial : cloudyProfile?.cloudMaterial);
        DynamicGI.UpdateEnvironment();
    }

    private WeatherProfile GetProfile(WeatherType weather)
    {
        switch (weather)
        {
            case WeatherType.Sunny: return sunnyProfile;
            case WeatherType.Cloudy: return cloudyProfile;
            case WeatherType.Overcast: return overcastProfile;
            case WeatherType.OvercastStorm: return overcastStormProfile != null ? overcastStormProfile : overcastProfile;
            case WeatherType.Rainy: return rainyProfile != null ? rainyProfile : overcastProfile;
            case WeatherType.Stormy: return stormyProfile != null ? stormyProfile : overcastStormProfile;
            default: return null;
        }
    }

    private void ApplyProfile(WeatherProfile profile)
    {
        nimbostratusFade = UsesRainClouds ? 1f : 0f;
        haze = profile != null ? profile.horizonHaze : 0f;
        callReduction = profile != null ? profile.callReduction : 0f;
        // Keep the existing weather behavior until a profile is assigned.
        if (profile == null)
            return;

        sun.intensity = profile.sunIntensity;
        sun.color = profile.sunColor;
        sun.shadowStrength = profile.shadowStrength;

        RenderSettings.fog = profile.fogEnabled;
        RenderSettings.fogColor = profile.fogColor;
        RenderSettings.fogDensity = profile.fogDensity;

        sourceSkybox = profile.skybox != null ? profile.skybox : RenderSettings.skybox;
        if (sourceSkybox == null)
            return;

        // Only modify a runtime copy, never the saved skybox material.
        runtimeSkybox = new Material(sourceSkybox) { hideFlags = HideFlags.DontSave };
        ConfigureSky(runtimeSkybox, profile);
        RenderSettings.skybox = runtimeSkybox;
    }

    private static void ConfigureSky(Material sky, WeatherProfile profile)
    {
        if (sky.HasProperty("_Exposure"))
            sky.SetFloat("_Exposure", profile.skyExposure);
        if (sky.HasProperty("_AtmosphereThickness"))
            sky.SetFloat("_AtmosphereThickness", profile.atmosphereThickness);
        if (sky.HasProperty("_SkyTint"))
            sky.SetColor("_SkyTint", profile.skyTint);
        if (sky.HasProperty("_GroundColor"))
            sky.SetColor("_GroundColor", profile.groundColor);
    }

    private void ReleaseRuntimeSkybox()
    {
        if (runtimeSkybox == null)
            return;

        if (RenderSettings.skybox == runtimeSkybox)
            RenderSettings.skybox = sourceSkybox;

        Destroy(runtimeSkybox);
        runtimeSkybox = null;
    }

    private void OnDestroy()
    {
        CancelBlend();
        if (cloudRenderer != null && cloudRenderer.sharedMaterial == cloud)
            cloudRenderer.sharedMaterial = originalCloud;
        foreach (var volume in nimbostratusRenderers)
        {
            if (volume == null) continue;
            volume.forceRenderingOff = false;
            SetTowerHeight(volume, false);
            SetStormMaterial(volume, false);
            volume.SetPropertyBlock(null);
        }
        if (cloudEdgeBlend != null) Destroy(cloudEdgeBlend);
        if (horizon != null) Destroy(horizon);
        if (cloud != null) Destroy(cloud);
        ReleaseRuntimeSkybox();
    }


    private void StartRainAudio()
    {
        // Beide starten gleichzeitig.
        // Die IndoorRainZone regelt anschließend,
        // welches davon hörbar ist.

        if (!rainOutdoor.isPlaying)
        {
            rainOutdoor.Play();
        }

        if (!rainIndoor.isPlaying)
        {
            rainIndoor.Play();
        }
    }
    public void SetWeather(WeatherType newWeather)
    {
        if (currentWeather == newWeather)
            return;

        var from = GetProfile(currentWeather);
        var to = GetProfile(newWeather);
        bool dry = IsDry(currentWeather) && IsDry(newWeather);
        float previousBird = blending ? birdLevel : from != null ? from.birdVolume : 0f;
        CancelBlend();
        currentWeather = newWeather;
        if (dry && from != null && to != null && to.transitionDuration > 0f)
            transition = StartCoroutine(BlendDryWeather(to, previousBird));
        else
            ApplyWeather();
    }

    private static bool IsDry(WeatherType type) =>
        type == WeatherType.Sunny || type == WeatherType.Cloudy || type == WeatherType.Overcast || type == WeatherType.OvercastStorm;

    private Material originalCloud, cloud, startCloud, startSky, endSky;
    private Vector4 velocity, offset;
    private static readonly int Speed = Shader.PropertyToID("_CloudSpeed");
    private bool blending;
    private float birdLevel;
    private Coroutine transition;

    private Material endCloud;

    // A uniform sky is the special case where both ends of the cloud gradient match.
    private static void UseLayeredShader(Material material, Shader shader)
    {
        if (material.shader == shader) return;
        Color color = material.GetColor("_CloudColor");
        material.shader = shader;
        material.SetColor("_CloudShadowColor", color);
        material.SetColor("_CloudLightColor", color);
    }

    private void PrepareCloudBlend(Material target)
    {
        if (cloud == null || target == null || !target.HasProperty(Speed)) return;
        if (cloud.shader != target.shader)
        {
            if (!cloud.HasProperty("_CloudColor") || !target.HasProperty("_CloudColor")) return;
            Shader layered = cloud.HasProperty("_CloudShadowColor") ? cloud.shader : target.shader;
            if (layered.FindPropertyIndex("_CloudLightColor") < 0) return;
            UseLayeredShader(cloud, layered);
            endCloud = new Material(target) { hideFlags = HideFlags.DontSave };
            UseLayeredShader(endCloud, layered);
        }
        startCloud = new Material(cloud) { hideFlags = HideFlags.DontSave };
    }

    private void SetCloud(Material preset)
    {
        if (cloudRenderer == null || preset == null || !preset.HasProperty(Speed)) return;
        if (cloud == null)
        {
            originalCloud = cloudRenderer.sharedMaterial;
            cloud = new Material(preset) { hideFlags = HideFlags.DontSave };
            cloudRenderer.sharedMaterial = cloud;
            offset = preset.GetVector(Speed) * Time.time;
        }
        else
        {
            if (cloud.shader != preset.shader) cloud.shader = preset.shader;
            cloud.CopyPropertiesFromMaterial(preset);
        }
        velocity = preset.GetVector(Speed);
    }

    [Header("Sunny Cloud Cycle")]
    [Min(1f)] [SerializeField] private float sunnyIntervalSeconds = 180f;
    [Min(0.1f)] [SerializeField] private float sunnyFadeSeconds = 30f;
    private float sunnyElapsed;
    private static readonly int Edge1 = Shader.PropertyToID("_CloudEdge1");
    private static readonly int Edge2 = Shader.PropertyToID("_CloudEdge2");

    private void UpdateSunnyClouds()
    {
        if (currentWeather != WeatherType.Sunny || blending)
        {
            sunnyElapsed = 0f;
            return;
        }

        var preset = sunnyProfile != null ? sunnyProfile.cloudMaterial : null;
        if (cloud == null || preset == null || !preset.HasProperty(Edge1) || !preset.HasProperty(Edge2))
            return;

        float interval = Mathf.Max(1f, sunnyIntervalSeconds);
        float fade = Mathf.Clamp(sunnyFadeSeconds, 0.1f, interval);
        sunnyElapsed += Time.deltaTime;
        if (sunnyElapsed < interval) return;

        float phase = Mathf.Repeat(sunnyElapsed - interval, 2f * interval);
        float clear = phase < interval
            ? Mathf.SmoothStep(0f, 1f, phase / fade)
            : Mathf.SmoothStep(1f, 0f, (phase - interval) / fade);

        // Move both Smoothstep edges beyond the noise maximum, preserving the soft edge.
        float first = preset.GetFloat(Edge1);
        float shift = clear * (1.01f - first);
        cloud.SetFloat(Edge1, first + shift);
        cloud.SetFloat(Edge2, preset.GetFloat(Edge2) + shift);
    }

    [Header("Overcast - Nimbostratus")]
    [SerializeField] private bool showNimbostratus = true;
    [SerializeField] private MeshRenderer[] nimbostratusRenderers = System.Array.Empty<MeshRenderer>();
    private MaterialPropertyBlock cloudVolumeProperties;
    private float nimbostratusFade;

    private float lastVolumeFade = -1f;
    private bool UsesStormClouds => currentWeather == WeatherType.OvercastStorm || currentWeather == WeatherType.Stormy;
    private bool UsesRainClouds => UsesStormClouds || currentWeather == WeatherType.Overcast || currentWeather == WeatherType.Rainy;
    [SerializeField] private Material cumulonimbusMaterial;
    private readonly System.Collections.Generic.Dictionary<MeshRenderer, Material> originalMaterials = new();

    private void SetStormMaterial(MeshRenderer volume, bool storm)
    {
        if (storm && cumulonimbusMaterial != null)
        {
            if (originalMaterials.ContainsKey(volume)) return;
            originalMaterials.Add(volume, volume.sharedMaterial);
            volume.sharedMaterial = cumulonimbusMaterial;
        }
        else if (originalMaterials.TryGetValue(volume, out var original))
        {
            volume.sharedMaterial = original;
            originalMaterials.Remove(volume);
        }
    }
    [SerializeField, Range(1f, 6f)] private float stormHeightMultiplier = 4f;
    private bool lastStormShape;
    private float lastHeightMultiplier;
    private readonly System.Collections.Generic.Dictionary<MeshRenderer, (Vector3 position, Vector3 scale)> towerBases = new();

    private bool SetTowerHeight(MeshRenderer volume, bool storm)
    {
        var tr = volume.transform;
        if (!towerBases.TryGetValue(volume, out var original))
        {
            if (!storm || tr.localScale.y < 13f) return false;
            original = (tr.localPosition, tr.localScale);
            towerBases.Add(volume, original);
        }
        var size = original.scale;
        if (storm) size.y *= stormHeightMultiplier;
        tr.localScale = size;
        // Keep the lower face at its original altitude.
        tr.localPosition = original.position + Vector3.up * ((size.y - original.scale.y) * .5f);
        if (!storm) towerBases.Remove(volume);
        return storm;
    }

    private void UpdateNimbostratus()
    {
        float fade = showNimbostratus && cloudRenderer != null && cloudRenderer.enabled &&
            cloudRenderer.gameObject.activeInHierarchy ? nimbostratusFade : 0f;
        // Only update renderers during transitions or when visibility changes.
        bool storm = fade > 0f && UsesStormClouds;
        if (fade == lastVolumeFade && lastStormShape == storm && lastHeightMultiplier == stormHeightMultiplier) return;
        lastStormShape = storm;
        lastHeightMultiplier = stormHeightMultiplier;
        lastVolumeFade = fade;
        cloudVolumeProperties ??= new MaterialPropertyBlock();
        foreach (var volume in nimbostratusRenderers)
        {
            if (volume == null) continue;
            volume.forceRenderingOff = fade <= 0f;
            SetStormMaterial(volume, storm);
            bool tower = SetTowerHeight(volume, storm);
            if (fade <= 0f) continue;
            volume.GetPropertyBlock(cloudVolumeProperties);
            cloudVolumeProperties.SetFloat("_Tower", tower ? 1f : 0f);
            cloudVolumeProperties.SetFloat("_Fade", fade);
            volume.SetPropertyBlock(cloudVolumeProperties);
        }
    }

    private void LateUpdate()
    {
        UpdateSunnyClouds();
        UpdateCloudMotion();
        DrawHorizon();
        UpdateNimbostratus();
    }

    private void UpdateCloudMotion()
    {
        // Shader Graph multiplies speed by Time. Integrate the wind to avoid UV jumps.
        if (cloud == null || Time.time <= 0f) return;
        offset += velocity * Time.deltaTime;
        cloud.SetVector(Speed, offset / Time.time);
    }

    private System.Collections.IEnumerator BlendDryWeather(WeatherProfile to, float previousBird)
    {
        blending = true;
        birdLevel = previousBird;
        float initialCover = nimbostratusFade;
        float targetCover = UsesRainClouds ? 1f : 0f;
        float initialHaze = haze, initialReduction = callReduction;
        float light = sun.intensity;
        float shadow = sun.shadowStrength;
        Color tint = sun.color;
        float fog = RenderSettings.fog ? RenderSettings.fogDensity : 0f;
        Color fogTint = RenderSettings.fog ? RenderSettings.fogColor : to.fogColor;
        Vector4 wind = velocity;
        PrepareCloudBlend(to.cloudMaterial);
        if (runtimeSkybox != null)
        {
            startSky = new Material(runtimeSkybox);
            endSky = new Material(to.skybox != null ? to.skybox : runtimeSkybox);
            ConfigureSky(endSky, to);
        }

        float duration = to.transitionDuration;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            sun.intensity = Mathf.Lerp(light, to.sunIntensity, t);
            sun.color = Color.Lerp(tint, to.sunColor, t);
            sun.shadowStrength = Mathf.Lerp(shadow, to.shadowStrength, t);
            nimbostratusFade = Mathf.Lerp(initialCover, targetCover, t);
            haze = Mathf.Lerp(initialHaze, to.horizonHaze, t);
            callReduction = Mathf.Lerp(initialReduction, to.callReduction, t);
            birdLevel = Mathf.Lerp(previousBird, to.birdVolume, t);
            RenderSettings.fogDensity = Mathf.Lerp(fog, to.fogEnabled ? to.fogDensity : 0f, t);
            RenderSettings.fogColor = Color.Lerp(fogTint, to.fogColor, t);
            RenderSettings.fog = fog > 0f || to.fogEnabled;
            if (startSky != null && startSky.shader == endSky.shader)
                runtimeSkybox.Lerp(startSky, endSky, t);
            if (startCloud != null)
            {
                cloud.Lerp(startCloud, endCloud != null ? endCloud : to.cloudMaterial, t);
                velocity = Vector4.Lerp(wind, to.cloudMaterial.GetVector(Speed), t);
            }
            yield return null;
        }
        ReleaseRuntimeSkybox();
        ApplyProfile(to);
        SetCloud(to.cloudMaterial);
        ClearBlend();
        DynamicGI.UpdateEnvironment();
    }

    private void CancelBlend()
    {
        if (transition != null) StopCoroutine(transition);
        ClearBlend();
    }

    private void ClearBlend()
    {
        transition = null;
        blending = false;
        if (endCloud != null) Destroy(endCloud);
        endCloud = null;
        if (startCloud != null) Destroy(startCloud);
        if (startSky != null) Destroy(startSky);
        if (endSky != null) Destroy(endSky);
        startCloud = startSky = endSky = null;
    }
}