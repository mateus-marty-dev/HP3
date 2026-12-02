
using System;
using UnityEngine;

public class MagicWandSpin : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PickupInteractable pickup;
    [SerializeField] private Transform wandPivot;
    [SerializeField] private AudioSource spellVoice;
    [SerializeField] private BookSpellGate spellGate;
    [SerializeField] private Camera playerCamera;

    [Header("Spell Targeting")]
    [SerializeField, Min(0.1f)]
    private float spellRange = 6f;

    [SerializeField, Range(0.05f, 0.6f)]
    private float spellAimRadius = 0.25f;

    [SerializeField]
    private LayerMask spellTargetLayers = ~0;

    [Header("Circular Wand Movement")]
    [SerializeField] private float circlesPerSecond = 1.2f;
    [SerializeField] private float circleAngle = 18f;
    [SerializeField] private float transitionSpeed = 5f;

    [Header("Wand Length Axis")]
    [SerializeField] private RotationAxis wandAxis = RotationAxis.Y;

    private enum RotationAxis
    {
        X,
        Y,
        Z
    }

    [Header("Current Spell")]
    [SerializeField] private string growthSpellId = "Growth";

    private Quaternion restingRotation;
    private bool hasRestingRotation;

    private float phase;
    private float blend;

    private bool isCasting;
    private int castingStartFrame;
    private string activeSpellId;

    private SpellTargetHighlight currentHighlight;

    private void Awake()
    {
        if (pickup == null)
            pickup = GetComponent<PickupInteractable>();

        if (spellVoice == null)
            spellVoice = GetComponent<AudioSource>();

        if (spellGate == null)
            spellGate = GetComponent<BookSpellGate>();

        if (playerCamera == null)
            playerCamera = Camera.main;

        // Niemals den Haupt-Transform drehen.
        if (wandPivot == null ||
            wandPivot == transform ||
            !wandPivot.IsChildOf(transform))
        {
            Debug.LogError(
                "[MagicWand] WandPivot muss ein " +
                "separates Child-Objekt sein.",
                this
            );

            enabled = false;
            return;
        }

        restingRotation = wandPivot.localRotation;
        hasRestingRotation = true;
    }

    private void Update()
    {
        if (pickup == null || wandPivot == null)
            return;

        // Zauberstab abgelegt.
        if (!pickup.IsHeld)
        {
            if (isCasting)
                CancelSpell();

            ClearHighlight();

            blend = 0f;
            phase = 0f;
            wandPivot.localRotation = restingRotation;
            return;
        }

        // Linksklick startet die Formel,
        // sofern die richtige Buchseite anvisiert wird.
        if (Input.GetMouseButtonDown(0) && !isCasting)
        {
            TryStartSpell();
        }

        // Sprachaufnahme vollständig abgespielt?
        if (isCasting &&
            Time.frameCount > castingStartFrame &&
            spellVoice != null &&
            !spellVoice.isPlaying)
        {
            FinishSpell();
        }

        // Kreisbewegung ein- und ausblenden.
        blend = Mathf.MoveTowards(
            blend,
            isCasting ? 1f : 0f,
            transitionSpeed * Time.deltaTime
        );

        if (isCasting)
        {
            phase += circlesPerSecond *
                     Mathf.PI * 2f *
                     Time.deltaTime;

            phase = Mathf.Repeat(
                phase,
                Mathf.PI * 2f
            );
        }

        // Zielbereich laufend kontrollieren.
        UpdateSpellHighlight();
    }

    private void LateUpdate()
    {
        if (pickup == null ||
            wandPivot == null ||
            !pickup.IsHeld)
        {
            return;
        }

        Vector3 tiltAxis;

        switch (wandAxis)
        {
            case RotationAxis.X:
                tiltAxis = new Vector3(
                    0f,
                    Mathf.Cos(phase),
                    Mathf.Sin(phase)
                );
                break;

            case RotationAxis.Z:
                tiltAxis = new Vector3(
                    Mathf.Cos(phase),
                    Mathf.Sin(phase),
                    0f
                );
                break;

            default:
                tiltAxis = new Vector3(
                    Mathf.Cos(phase),
                    0f,
                    Mathf.Sin(phase)
                );
                break;
        }

        Quaternion circularTilt = Quaternion.AngleAxis(
            circleAngle * blend,
            tiltAxis
        );

        // Nur Child-Pivot drehen.
        // Das Hauptobjekt folgt weiterhin dem Player.
        wandPivot.localRotation =
            restingRotation * circularTilt;
    }

    // =========================================
    // SPELL CASTING
    // =========================================

    private void TryStartSpell()
    {
        if (spellGate == null)
        {
            Debug.LogWarning(
                "[MagicWand] BookSpellGate fehlt.",
                this
            );
            return;
        }

        // Nur die gerade sichtbare Buchseite
        // kann einen Zauber starten.
        if (!spellGate.TryGetVisibleSpell(
            out string spellId))
        {
            return;
        }

        // Derzeit nur Wachstum implementiert.
        if (spellId != growthSpellId)
            return;

        StartSpell(spellId);
    }

    private void StartSpell(string spellId)
    {
        if (spellVoice == null ||
            spellVoice.clip == null)
        {
            Debug.LogWarning(
                "[MagicWand] Keine Sprachaufnahme.",
                this
            );
            return;
        }

        activeSpellId = spellId;
        isCasting = true;

        castingStartFrame = Time.frameCount;
        phase = 0f;

        spellVoice.Play();

        Debug.Log(
            "[MagicWand] Zauber gestartet: " + spellId,
            this
        );
    }

    private void FinishSpell()
    {
        string finishedSpell = activeSpellId;

        // Ziel noch prüfen, während die Formel
        // als aktiver Zauber gilt.
        if (finishedSpell == growthSpellId)
        {
            TryGrowPlant();
        }

        isCasting = false;
        activeSpellId = null;

        ClearHighlight();

        Debug.Log(
            "[MagicWand] Zauberformel beendet.",
            this
        );
    }

    private void CancelSpell()
    {
        if (spellVoice != null)
            spellVoice.Stop();

        isCasting = false;
        activeSpellId = null;

        ClearHighlight();

        Debug.Log(
            "[MagicWand] Zauber abgebrochen.",
            this
        );
    }

    // =========================================
    // TARGET DETECTION
    // =========================================

    private bool TryGetGrowthTarget(
        out GrowablePlant plant)
    {
        plant = null;

        if (playerCamera == null ||
            pickup == null ||
            !pickup.IsHeld)
        {
            return false;
        }

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        // Breiterer Zielbereich als ein Raycast.
        RaycastHit[] hits = Physics.SphereCastAll(
            ray,
            spellAimRadius,
            spellRange,
            spellTargetLayers,
            QueryTriggerInteraction.Ignore
        );

        Array.Sort(
            hits,
            (a, b) => a.distance.CompareTo(b.distance)
        );

        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;

            if (ShouldIgnoreCollider(col))
                continue;

            GrowablePlant candidate =
                col.GetComponentInParent<GrowablePlant>();

            if (candidate == null ||
                !candidate.isActiveAndEnabled ||
                candidate.IsFullyGrown)
            {
                continue;
            }

            // Keine Wirkung durch Wände
            // oder andere massive Hindernisse.
            if (!HasClearSightToPlant(col, candidate))
                continue;

            plant = candidate;
            return true;
        }

        return false;
    }

    private bool ShouldIgnoreCollider(Collider col)
    {
        if (col == null)
            return true;

        // Eigenen Zauberstab ignorieren.
        if (col.transform.IsChildOf(transform))
            return true;

        // Player ignorieren.
        if (playerCamera != null &&
            col.transform.IsChildOf(
                playerCamera.transform.root))
        {
            return true;
        }

        return false;
    }

    private bool HasClearSightToPlant(
        Collider targetCollider,
        GrowablePlant targetPlant)
    {
        Vector3 origin =
            playerCamera.transform.position;

        Vector3 target =
            targetCollider.bounds.center;

        Vector3 direction = target - origin;
        float distance = direction.magnitude;

        if (distance < 0.001f)
            return true;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            direction.normalized,
            distance,
            spellTargetLayers,
            QueryTriggerInteraction.Ignore
        );

        Array.Sort(
            hits,
            (a, b) => a.distance.CompareTo(b.distance)
        );

        foreach (RaycastHit hit in hits)
        {
            if (ShouldIgnoreCollider(hit.collider))
                continue;

            // Erstes sichtbares Objekt gehört
            // zur gewünschten Pflanze?
            GrowablePlant visiblePlant =
                hit.collider
                   .GetComponentInParent<GrowablePlant>();

            return visiblePlant == targetPlant;
        }

        // Kein Hindernis auf der Sichtlinie.
        return true;
    }

    // =========================================
    // BLUE TARGET HIGHLIGHT
    // =========================================

    private void UpdateSpellHighlight()
    {
        SpellTargetHighlight nextHighlight = null;

        // Leuchten nur während der
        // aktiven Wachstumsformel.
        if (isCasting &&
            activeSpellId == growthSpellId &&
            TryGetGrowthTarget(out GrowablePlant plant))
        {
            nextHighlight =
                plant.GetComponent<SpellTargetHighlight>();
        }

        if (currentHighlight == nextHighlight)
            return;

        ClearHighlight();

        currentHighlight = nextHighlight;

        if (currentHighlight != null)
            currentHighlight.SetHighlighted(true);
    }

    private void ClearHighlight()
    {
        if (currentHighlight != null)
        {
            currentHighlight.SetHighlighted(false);
            currentHighlight = null;
        }
    }

    // =========================================
    // GROWTH EFFECT
    // =========================================

    private void TryGrowPlant()
    {
        if (!TryGetGrowthTarget(
            out GrowablePlant plant))
        {
            Debug.Log(
                "[MagicWand] Kein gültiges Wachstumsziel.",
                this
            );
            return;
        }

        plant.GrowOneStage();

        Debug.Log(
            "[MagicWand] Pflanze gewachsen: " +
            plant.name,
            plant
        );
    }

    private void OnDisable()
    {
        if (isCasting && spellVoice != null)
            spellVoice.Stop();

        isCasting = false;
        activeSpellId = null;

        ClearHighlight();

        if (hasRestingRotation &&
            wandPivot != null &&
            wandPivot != transform)
        {
            wandPivot.localRotation = restingRotation;
        }
    }
}
