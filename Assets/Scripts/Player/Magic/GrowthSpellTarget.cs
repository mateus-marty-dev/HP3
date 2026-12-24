using System.Collections;
using UnityEngine;

// One target per plant, even when its individual leaves have no colliders.
[DisallowMultipleComponent]
public sealed class GrowthSpellTarget : MonoBehaviour
{
    private static readonly float[] Sizes = { 1f, 1.15f, 1.30f, 1.45f };
    private GrowablePlant staged;
    private PlantGrowth crop;
    private Renderer[] visuals;
    private Vector3 baseScale;
    private int sizeIndex;
    private bool animating;

    public bool CanGrow
    {
        get
        {
            if (!isActiveAndEnabled) return false;
            if (crop != null) return crop.CanGrowBySpell;
            if (staged != null)
                return staged.isActiveAndEnabled && !staged.IsGrowing && !staged.IsFullyGrown;
            return !animating && sizeIndex < Sizes.Length - 1;
        }
    }

    public static bool IsDecorativePlant(string objectName)
    {
        // Unity appends a number to duplicated prefab instances.
        int suffix = objectName.LastIndexOf(" (", System.StringComparison.Ordinal);
        if (suffix >= 0 && objectName.EndsWith(")") &&
            int.TryParse(objectName.Substring(suffix + 2, objectName.Length - suffix - 3), out _))
            objectName = objectName.Substring(0, suffix);

        return objectName is "Water_Rose" or "Rohrkolben" or "Grass_Wide_Tall" or
            "Grass_Common_Tall" or "Bush_Large" or "Bush_Common_Flowers" or
            "Fern_1" or "Plant_5" or "Flower_1_Group" or
            "Grave_Flowers_1" or "Grave_Flowers_2" or "Grave_Flowers_3" or
            "Grave_Grass_1" or "Grave_Grass_2" or "Grave_Grass_3" or "Grave_Grass_4";
    }

    private void Awake()
    {
        staged = GetComponent<GrowablePlant>();
        crop = GetComponent<PlantGrowth>();
        visuals = GetComponentsInChildren<Renderer>(true);
        baseScale = transform.localScale;
    }

    public bool TryGetBounds(LayerMask layers, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (Renderer visual in visuals)
        {
            if (visual == null || !visual.enabled || !visual.gameObject.activeInHierarchy ||
                (layers.value & (1 << visual.gameObject.layer)) == 0 ||
                !visual.transform.IsChildOf(transform)) continue;

            if (!found) bounds = visual.bounds;
            else bounds.Encapsulate(visual.bounds);
            found = true;
        }
        return found;
    }

    public void GrowOneStage()
    {
        if (!CanGrow) return;
        if (crop != null) crop.GrowOneStageBySpell();
        else if (staged != null) staged.GrowOneStage();
        else StartCoroutine(AnimateSize());
    }

    private IEnumerator AnimateSize()
    {
        animating = true;
        Vector3 from = transform.localScale;
        Vector3 to = baseScale * Sizes[++sizeIndex];
        const float duration = 2f;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }
        transform.localScale = to;
        animating = false;
    }

    private void OnDisable()
    {
        if (!animating) return;
        StopAllCoroutines();
        transform.localScale = baseScale * Sizes[sizeIndex];
        animating = false;
    }
}
