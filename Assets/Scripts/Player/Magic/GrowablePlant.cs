
using System.Collections;
using UnityEngine;

public class GrowablePlant : MonoBehaviour
{
    [Header("Growth Stages")]
    [SerializeField] private GameObject[] growthStages;

    [Header("Starting Stage")]
    [SerializeField, Min(0)]
    private int startingStage = 0;

    [Header("Growth Animation")]
    [SerializeField, Min(0.1f)]
    private float growthDuration = 2f;

    private int currentStage;

    private Vector3[] originalScales;
    private Vector3[] originalPositions;

    private Coroutine growthRoutine;

    public int CurrentStage => currentStage;

    public bool IsGrowing => growthRoutine != null;

    public bool IsFullyGrown =>
        growthStages != null &&
        growthStages.Length > 0 &&
        currentStage >= growthStages.Length - 1;

    private void Awake()
    {
        if (growthStages == null)
            return;

        originalScales = new Vector3[growthStages.Length];
        originalPositions = new Vector3[growthStages.Length];

        for (int i = 0; i < growthStages.Length; i++)
        {
            if (growthStages[i] == null)
                continue;

            Transform t = growthStages[i].transform;

            originalScales[i] = t.localScale;
            originalPositions[i] = t.localPosition;
        }
    }

    private void Start()
    {
        if (growthStages == null || growthStages.Length == 0)
        {
            Debug.LogWarning(
                "[GrowablePlant] Keine Wachstumsstufen vorhanden.",
                this
            );
            return;
        }

        currentStage = Mathf.Clamp(
            startingStage,
            0,
            growthStages.Length - 1
        );

        ApplyStage();
    }

    public void GrowOneStage()
    {
        if (!isActiveAndEnabled ||
            growthStages == null ||
            growthStages.Length == 0)
            return;

        if (IsGrowing || IsFullyGrown)
            return;

        int nextStage = currentStage + 1;

        if (growthStages[currentStage] == null ||
            growthStages[nextStage] == null)
            return;

        growthRoutine = StartCoroutine(
            AnimateGrowth(nextStage)
        );
    }

    private IEnumerator AnimateGrowth(int nextStage)
    {
        GameObject previousPlant =
            growthStages[currentStage];

        GameObject nextPlant =
            growthStages[nextStage];

        Transform nextTransform = nextPlant.transform;

        Vector3 finalScale = originalScales[nextStage];
        Vector3 finalPosition = originalPositions[nextStage];

        // Höhe der aktuell sichtbaren Pflanze.
        bool hasPreviousBounds =
            TryGetBounds(previousPlant, out Bounds previousBounds);

        // Neue Pflanze auf ihre Originalgrösse setzen.
        nextTransform.localScale = finalScale;
        nextTransform.localPosition = finalPosition;

        nextPlant.SetActive(true);

        // Höhe der neuen Wachstumsstufe ermitteln.
        bool hasNextBounds =
            TryGetBounds(nextPlant, out Bounds nextBounds);

        // Anfangsgrösse anhand der vorherigen
        // Pflanzenhöhe berechnen.
        float startFactor = 1f;

        if (hasPreviousBounds &&
            hasNextBounds &&
            nextBounds.size.y > 0.001f)
        {
            startFactor = Mathf.Clamp(
                previousBounds.size.y / nextBounds.size.y,
                0.01f,
                1f
            );
        }
        else
        {
            Debug.LogWarning(
                "[GrowablePlant] Pflanzenhöhe konnte " +
                "nicht zuverlässig bestimmt werden.",
                this
            );
        }

        Vector3 startScale = finalScale * startFactor;

        nextTransform.localScale = startScale;

        // Unteres Ende der neuen Pflanze
        // auf die bisherige Pflanzenbasis ausrichten.
        if (hasPreviousBounds &&
            TryGetBounds(nextPlant, out Bounds startBounds))
        {
            float heightOffset =
                previousBounds.min.y - startBounds.min.y;

            nextTransform.position +=
                Vector3.up * heightOffset;
        }

        Vector3 startPosition = nextTransform.localPosition;

        // Alte Pflanze sofort ausblenden.
        previousPlant.SetActive(false);

        float elapsed = 0f;

        while (elapsed < growthDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / growthDuration
            );

            float smoothProgress =
                Mathf.SmoothStep(0f, 1f, progress);

            // Von der vorherigen Höhe
            // zur neuen Endgrösse wachsen.
            nextTransform.localScale = Vector3.Lerp(
                startScale,
                finalScale,
                smoothProgress
            );

            nextTransform.localPosition = Vector3.Lerp(
                startPosition,
                finalPosition,
                smoothProgress
            );

            yield return null;
        }

        nextTransform.localScale = finalScale;
        nextTransform.localPosition = finalPosition;

        currentStage = nextStage;
        growthRoutine = null;

        Debug.Log(
            "[GrowablePlant] Wachstum abgeschlossen. Stufe " +
            (currentStage + 1),
            this
        );
    }

    private static bool TryGetBounds(
        GameObject stage,
        out Bounds bounds)
    {
        bounds = new Bounds();

        if (stage == null)
            return false;

        Renderer[] renderers =
            stage.GetComponentsInChildren<Renderer>();

        bool found = false;

        foreach (Renderer renderer in renderers)
        {
            if (!renderer.enabled)
                continue;

            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return found;
    }

    private void ApplyStage()
    {
        if (growthStages == null ||
            originalScales == null)
            return;

        for (int i = 0; i < growthStages.Length; i++)
        {
            if (growthStages[i] == null)
                continue;

            Transform t = growthStages[i].transform;

            t.localScale = originalScales[i];
            t.localPosition = originalPositions[i];

            growthStages[i].SetActive(i == currentStage);
        }
    }

    private void OnDisable()
    {
        if (growthRoutine != null)
        {
            StopCoroutine(growthRoutine);
            growthRoutine = null;
        }

        ApplyStage();
    }
}
