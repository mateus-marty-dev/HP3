using UnityEngine;

public class WeatherManager : MonoBehaviour
{
    public enum WeatherType
    {
        Sunny,
        Cloudy,
        Rainy,
        Stormy
    }

    [Header("Current Weather")]
    public WeatherType currentWeather = WeatherType.Sunny;

    [Header("Weather Profiles")]
    [SerializeField] private WeatherProfile sunnyProfile;
    [SerializeField] private WeatherProfile cloudyProfile;
    [SerializeField] private WeatherProfile rainyProfile;
    [SerializeField] private WeatherProfile stormyProfile;

    [Header("Scene References")]
    public Light sun;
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
            (currentWeather == WeatherType.Sunny || currentWeather == WeatherType.Cloudy);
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
        Mix(birds, birdFilter, outdoorBirdLevel, indoorBirdGain, indoorBirdCutoffHz, blend);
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

    // Quiet boundaries around complete phrases in Sunny_Garten_Loop_V2_5m30s.
    private static readonly Vector2[] RainBirdPhrases =
    {
        new Vector2(8f, 13.5f),
        new Vector2(54f, 60f),
        new Vector2(93.5f, 99f),
        new Vector2(141f, 147f),
        new Vector2(196f, 202f),
        new Vector2(243.9f, 249f),
        new Vector2(281.5f, 286f),
        new Vector2(318f, 324f)
    };

    private float BirdVolume()
    {
        if (Time.time < birdResumeTime)
            return 0f;

        WeatherProfile profile = GetProfile(currentWeather);
        if (currentWeather == WeatherType.Rainy)
        {
            AudioClip clip = birds.clip;
            if (clip == null)
                return 0f;

            float seconds = birds.timeSamples / (float)clip.frequency;
            foreach (Vector2 phrase in RainBirdPhrases)
            {
                if (seconds < phrase.x || seconds >= phrase.y)
                    continue;

                float edge = Mathf.Min(seconds - phrase.x, phrase.y - seconds);
                float volume = profile != null ? profile.birdVolume : 0.05f;
                return volume * Mathf.SmoothStep(0f, 1f, edge);
            }
            return 0f;
        }

        if (profile != null)
            return profile.birdVolume;

        switch (currentWeather)
        {
            case WeatherType.Sunny: return 0.65f;
            case WeatherType.Cloudy: return 0.1f;
            default: return 0f;
        }
    }

    private void Start()
    {
        ApplyWeather();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            currentWeather = WeatherType.Sunny;
            ApplyWeather();
        }

        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            currentWeather = WeatherType.Cloudy;
            ApplyWeather();
        }

        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            currentWeather = WeatherType.Rainy;
            ApplyWeather();
        }

        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            currentWeather = WeatherType.Stormy;
            ApplyWeather();
        }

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


            // 3 - REGEN
            case WeatherType.Rainy:

                RenderSettings.skybox = cloudySkybox;
                sun.intensity = 0.4f;

                rain.Play();

                StartRainAudio();

                break;


            // 4 - GEWITTER
            case WeatherType.Stormy:

                RenderSettings.skybox = cloudySkybox;
                sun.intensity = 0.4f;

                rain.Play();

                StartRainAudio();

                lightning.SetActive(true);

                break;
        }

        ApplyProfile(GetProfile(currentWeather));
        DynamicGI.UpdateEnvironment();
    }

    private WeatherProfile GetProfile(WeatherType weather)
    {
        switch (weather)
        {
            case WeatherType.Sunny: return sunnyProfile;
            case WeatherType.Cloudy: return cloudyProfile;
            case WeatherType.Rainy: return rainyProfile;
            case WeatherType.Stormy: return stormyProfile;
            default: return null;
        }
    }

    private void ApplyProfile(WeatherProfile profile)
    {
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
        if (runtimeSkybox.HasProperty("_Exposure"))
            runtimeSkybox.SetFloat("_Exposure", profile.skyExposure);
        if (runtimeSkybox.HasProperty("_AtmosphereThickness"))
            runtimeSkybox.SetFloat("_AtmosphereThickness", profile.atmosphereThickness);
        if (runtimeSkybox.HasProperty("_SkyTint"))
            runtimeSkybox.SetColor("_SkyTint", profile.skyTint);
        if (runtimeSkybox.HasProperty("_GroundColor"))
            runtimeSkybox.SetColor("_GroundColor", profile.groundColor);

        RenderSettings.skybox = runtimeSkybox;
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

        currentWeather = newWeather;
        ApplyWeather();

    }


}