
using System.Collections.Generic;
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

    [SerializeField, Min(0.01f)]
    private float terrainGrowthRadius = 0.5f;

    private TerrainPlantGrowth terrainPreview;
    private Vector3 previewPoint;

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

    private readonly List<GrowthSpellTarget> growthTargets = new();

    private void Start()
    {
        // Register scene instances once. Leave the imported assets and terrain untouched.
        foreach (Transform item in FindObjectsByType<Transform>(
            FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (item.gameObject.scene != gameObject.scene) continue;
            if (!item.TryGetComponent(out GrowthSpellTarget target))
            {
                if (!item.TryGetComponent<GrowablePlant>(out _) &&
                    !item.TryGetComponent<PlantGrowth>(out _) &&
                    !GrowthSpellTarget.IsDecorativePlant(item.name))
                    continue;

                target = item.gameObject.AddComponent<GrowthSpellTarget>();
            }
            growthTargets.Add(target);
        }
    }

    private bool TryGetGrowthTarget(out GrowthSpellTarget plant,
        out TerrainPlantGrowth painted, out Vector3 groundPoint)
    {
        plant = null;
        painted = null;
        groundPoint = default;
        if (playerCamera == null || pickup == null || !pickup.IsHeld)
            return false;

        Transform cameraTransform = playerCamera.transform;
        Ray aim = new Ray(cameraTransform.position, cameraTransform.forward);
        float bestDistance = float.PositiveInfinity;
        bool directHit = false;

        foreach (GrowthSpellTarget candidate in growthTargets)
        {
            if (candidate == null || !candidate.CanGrow ||
                !candidate.TryGetBounds(spellTargetLayers, out Bounds bounds))
                continue;

            // Prefer a direct hit to a neighbouring plant inside the aiming tolerance.
            Bounds expanded = bounds;
            expanded.Expand(2f * spellAimRadius);
            if (!expanded.IntersectRay(aim, out float entry) || entry > spellRange) continue;
            bool direct = bounds.IntersectRay(aim, out float hit) && hit <= spellRange;
            if (directHit && !direct) continue;

            float depth = Vector3.Dot(bounds.center - aim.origin, aim.direction);
            if (depth <= 0f) continue;
            Vector3 point = direct ? aim.GetPoint(hit) :
                bounds.ClosestPoint(aim.GetPoint(Mathf.Min(depth, spellRange)));
            float distance = Vector3.Distance(aim.origin, point);
            if (distance > spellRange ||
                (direct == directHit && distance >= bestDistance) ||
                !HasClearSightToPlant(point, candidate)) continue;

            directHit = direct;
            bestDistance = distance;
            plant = candidate;
        }
        // A directly aimed model wins. A ground hit takes precedence over aim assist.
        if (directHit) return true;
        RaycastHit nearest = default;
        float limit = float.PositiveInfinity;
        foreach (RaycastHit hit in Physics.RaycastAll(aim, spellRange, spellTargetLayers,
                     QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= limit || ShouldIgnoreCollider(hit.collider)) continue;
            nearest = hit;
            limit = hit.distance;
        }

        if (nearest.collider is TerrainCollider ground && ground.TryGetComponent<Terrain>(out var terrain)
            && terrain.terrainData != null && terrain.terrainData == ground.terrainData)
        {
            if (!ground.TryGetComponent<TerrainPlantGrowth>(out var area))
                area = ground.gameObject.AddComponent<TerrainPlantGrowth>();

            if (area.CanGrowAt(nearest.point, terrainGrowthRadius))
            {
                plant = null;
                painted = area;
                groundPoint = nearest.point;
                return true;
            }
        }
        return plant != null;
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

    private bool HasClearSightToPlant(Vector3 point, GrowthSpellTarget target)
    {
        Vector3 origin = playerCamera.transform.position;
        Vector3 direction = point - origin;
        float distance = direction.magnitude;
        if (distance < 0.001f) return true;

        foreach (RaycastHit hit in Physics.RaycastAll(origin, direction / distance,
                     distance, spellTargetLayers, QueryTriggerInteraction.Ignore))
        {
            if (ShouldIgnoreCollider(hit.collider) ||
                hit.collider.transform.IsChildOf(target.transform)) continue;
            return false;
        }
        return true;
    }

    // =========================================
    // BLUE TARGET HIGHLIGHT
    // =========================================

    private void UpdateSpellHighlight()
    {
        SpellTargetHighlight nextHighlight = null;
        TerrainPlantGrowth nextTerrain = null;
        Vector3 point = default;
        if (isCasting && activeSpellId == growthSpellId &&
            TryGetGrowthTarget(out var plant, out nextTerrain, out point) && plant != null)
        {
            if (!plant.TryGetComponent(out nextHighlight))
                nextHighlight = plant.gameObject.AddComponent<SpellTargetHighlight>();
        }

        if (currentHighlight != nextHighlight)
        {
            ClearHighlight();
            currentHighlight = nextHighlight;
            if (currentHighlight != null) currentHighlight.SetHighlighted(true);
        }
        terrainPreview = nextTerrain;
        previewPoint = point;
    }

    // Terrain instances share materials. Mark the ground area without tinting the whole layer.
    private void OnGUI()
    {
        if (terrainPreview == null || playerCamera == null || Event.current.type != EventType.Repaint)
            return;

        Color previous = GUI.color;
        GUI.color = new Color(0.38f, 0.82f, 1f, 0.8f);
        float size = Mathf.Clamp(Screen.height / 300f, 2f, 6f);
        for (int i = 0; i < 32; i++)
        {
            float angle = i * (2f * Mathf.PI / 32f);
            Vector3 world = previewPoint +
                new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * terrainGrowthRadius;
            Vector3 pixel = playerCamera.WorldToScreenPoint(world);
            if (pixel.z <= playerCamera.nearClipPlane) continue;
            GUI.DrawTexture(new Rect(pixel.x - size * 0.5f, Screen.height - pixel.y - size * 0.5f,
                size, size), Texture2D.whiteTexture);
        }
        GUI.color = previous;
    }

    private void ClearHighlight()
    {
        terrainPreview = null;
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
        if (!TryGetGrowthTarget(out var plant, out var painted, out var point))
        {
            Debug.Log(
                "[MagicWand] Kein gültiges Wachstumsziel.",
                this
            );
            return;
        }

        if (painted != null)
        {
            painted.GrowAt(point, terrainGrowthRadius);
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

        phase = 0f;
        blend = 0f;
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
