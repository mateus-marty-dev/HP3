
using System.Collections.Generic;
using UnityEngine;

public class SpellTargetHighlight : MonoBehaviour
{
    [Header("Plant Meshes Only")]
    [SerializeField]
    private Transform[] highlightRoots;

    [Header("Blue Glow")]
    [ColorUsage(true, true)]
    [SerializeField]
    private Color glowColor =
        new Color(0.25f, 0.65f, 1f, 1f);

    [SerializeField, Min(0f)]
    private float glowIntensity = 1.8f;

    [Header("Pulsing")]
    [SerializeField] private bool pulse = true;
    [SerializeField] private float pulseSpeed = 4f;

    [SerializeField, Range(0f, 1f)]
    private float minPulse = 0.55f;

    [SerializeField, Range(0f, 1f)]
    private float maxPulse = 1f;

    private class MaterialState
    {
        public Material material;
        public Color originalEmission;
        public bool emissionWasEnabled;
    }

    private readonly List<MaterialState> materials = new();

    private bool isHighlighted;

    private void Awake()
    {
        CacheMaterials();
    }

    private void CacheMaterials()
    {
        materials.Clear();

        if (highlightRoots == null ||
            highlightRoots.Length == 0)
        {
            Debug.LogWarning(
                "[SpellHighlight] Keine Pflanzenmodelle zugewiesen.",
                this
            );
            return;
        }

        HashSet<Renderer> uniqueRenderers = new();

        foreach (Transform root in highlightRoots)
        {
            if (root == null)
                continue;

            // Auch momentan unsichtbare
            // Wachstumsstufen erfassen.
            Renderer[] renderers =
                root.GetComponentsInChildren<Renderer>(true);

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null ||
                    !uniqueRenderers.Add(renderer))
                {
                    continue;
                }

                // Materialinstanzen:
                // Andere Szenenobjekte bleiben unverändert.
                Material[] rendererMaterials =
                    renderer.materials;

                foreach (Material mat in rendererMaterials)
                {
                    if (mat == null ||
                        !mat.HasProperty("_EmissionColor"))
                    {
                        continue;
                    }

                    materials.Add(new MaterialState
                    {
                        material = mat,
                        originalEmission =
                            mat.GetColor("_EmissionColor"),
                        emissionWasEnabled =
                            mat.IsKeywordEnabled("_EMISSION")
                    });
                }
            }
        }

        if (materials.Count == 0)
        {
            Debug.LogWarning(
                "[SpellHighlight] Kein Material mit " +
                "Emission gefunden. URP/Lit verwenden.",
                this
            );
        }
    }

    public void SetHighlighted(bool active)
    {
        if (isHighlighted == active)
            return;

        isHighlighted = active;

        if (isHighlighted)
        {
            foreach (MaterialState state in materials)
            {
                if (state.material != null)
                    state.material.EnableKeyword("_EMISSION");
            }
        }
        else
        {
            RestoreMaterials();
        }
    }

    private void Update()
    {
        if (!isHighlighted)
            return;

        float pulseFactor = 1f;

        if (pulse)
        {
            float t =
                (Mathf.Sin(Time.time * pulseSpeed) + 1f)
                * 0.5f;

            pulseFactor = Mathf.Lerp(
                minPulse,
                maxPulse,
                t
            );
        }

        Color emission =
            glowColor * glowIntensity * pulseFactor;

        foreach (MaterialState state in materials)
        {
            if (state.material == null)
                continue;

            state.material.SetColor(
                "_EmissionColor",
                emission
            );
        }
    }

    private void RestoreMaterials()
    {
        foreach (MaterialState state in materials)
        {
            if (state.material == null)
                continue;

            state.material.SetColor(
                "_EmissionColor",
                state.originalEmission
            );

            if (state.emissionWasEnabled)
                state.material.EnableKeyword("_EMISSION");
            else
                state.material.DisableKeyword("_EMISSION");
        }
    }

    private void OnDisable()
    {
        isHighlighted = false;
        RestoreMaterials();
    }
}
