
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GardenPlacementSystem : MonoBehaviour
{
    private enum ToolType
    {
        None,
        Hammer,
        Shovel,
        Saw
    }

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Collider gardenGround;
    [SerializeField] private GardenBuildArea buildArea;
    [SerializeField] private Transform placedObjectsParent;

    [Header("Garden Tools")]
    [SerializeField] private PickupInteractable hammerPickup;
    [SerializeField] private HammerTool hammerTool;
    [SerializeField] private ShovelTool shovelTool;
    [SerializeField] private SawTool sawTool;

    [Header("Stone Variants")]
    [SerializeField] private GameObject[] stonePrefabs;

    [Header("Preview Materials")]
    [SerializeField] private Material validMaterial;
    [SerializeField] private Material invalidMaterial;

    [Header("Placement Settings - Stones")]
    [SerializeField] private float maxDistance = 2f;
    [SerializeField] private float groundOffset = -0.06f;
    [SerializeField] private LayerMask obstacleLayers = ~0;

    [Header("Stone Spacing")]
    [SerializeField, Min(0f)]
    private float stoneOverlapTolerance = 0.04f;

    [Header("Rotation Settings")]
    [SerializeField] private float rotationStep = 15f;

    [Header("Absolute Stone Sizes")]
    [SerializeField, Min(0.01f)]
    private float smallStoneSize = 0.30f;

    [SerializeField, Min(0.01f)]
    private float largeStoneSize = 0.60f;

    [SerializeField, Min(0.001f)]
    private float stoneSizeStep = 0.02f;

    [SerializeField, Min(0.01f)]
    private float rightClickMaxDuration = 0.3f;

    [Header("Build Animation - Hammer")]
    [SerializeField, Min(0.01f)]
    private float buildDuration = 2f;

    // =============================================
    // BEETE
    // =============================================

    [Header("Bed Variants")]
    [SerializeField] private GameObject[] bedPrefabs;
    [SerializeField] private Transform placedBedsParent;

    [Header("Placement Settings - Beds")]
    [SerializeField, Min(0.1f)]
    private float bedReach = 2.5f;

    [SerializeField]
    private float bedGroundOffset = -0.02f;

    [SerializeField, Range(0f, 1f)]
    private float minimumBedGroundNormalY = 0.85f;

    [SerializeField, Min(0f)]
    private float bedOverlapTolerance = 0.15f;

    [Header("Absolute Bed Sizes")]
    [SerializeField, Min(0.01f)]
    private float smallBedSize = 0.50f;

    [SerializeField, Min(0.01f)]
    private float largeBedSize = 2.50f;

    [SerializeField, Min(0.01f)]
    private float defaultBedSize = 1.75f;

    [SerializeField, Min(0.001f)]
    private float bedSizeStep = 0.10f;

    [SerializeField]
    private float bedRotationStep = 15f;

    [Header("Build Animation - Shovel")]
    [SerializeField, Min(0.01f)]
    private float bedBuildDuration = 3f;

    // =============================================
    // NEU: ZÄUNE
    // =============================================

    [Header("Fence Prefab")]
    [SerializeField] private GameObject fencePrefab;
    [SerializeField] private Transform placedFencesParent;

    [Header("Placement Settings - Fences")]
    [SerializeField, Min(0.1f)]
    private float fenceReach = 2.5f;

    [SerializeField]
    private float fenceGroundOffset = -0.02f;

    [SerializeField]
    private float fenceRotationStep = 15f;

    [SerializeField, Min(0f)]
    private float fenceOverlapTolerance = 0.02f;

    [Header("Build Animation - Saw")]
    [SerializeField, Min(0.01f)]
    private float fenceBuildDuration = 3f;

    // =============================================
    // INTERNE VARIABLEN
    // =============================================

    private ToolType activeTool = ToolType.None;

    private GameObject previewObject;
    private BoxCollider previewCollider;
    private Renderer[] previewRenderers;

    private Material currentPreviewMaterial;

    private int currentStoneIndex;
    private int currentBedIndex;

    private float currentStoneSize;
    private float currentBedSize;

    private float currentRotation;
    private float currentScale = 1f;

    private bool canPlace;
    private bool isBuilding;
    private bool initialized;
    private bool bedsReady;
    private bool fencesReady;

    private Vector3 lockedGroundPoint;

    private bool rightMouseTracking;
    private bool rightMouseUsedForScaling;
    private float rightMousePressedTime;

    public bool IsBuilding => isBuilding;

    public float CurrentStoneSize =>
        currentStoneSize;

    public float CurrentBedSize =>
        currentBedSize;

    public bool IsBuildModeActive =>
        GetHeldTool() != ToolType.None;

    public bool IsShovelBuildModeActive =>
        GetHeldTool() == ToolType.Shovel;

    public bool IsSawBuildModeActive =>
        GetHeldTool() == ToolType.Saw;

    // =============================================
    // INITIALISIERUNG
    // =============================================

    private void Start()
    {
        if (playerCamera == null ||
            gardenGround == null ||
            buildArea == null ||
            placedObjectsParent == null ||
            hammerPickup == null ||
            hammerTool == null ||
            validMaterial == null ||
            invalidMaterial == null ||
            !ValidatePrefabs(stonePrefabs))
        {
            Debug.LogError(
                "Garden: Missing or invalid stone references.");

            enabled = false;
            return;
        }

        bedsReady =
            shovelTool != null &&
            placedBedsParent != null &&
            AreSeparateParents(
                placedBedsParent,
                placedObjectsParent) &&
            ValidatePrefabs(bedPrefabs);

        fencesReady =
            sawTool != null &&
            placedFencesParent != null &&
            AreSeparateParents(
                placedFencesParent,
                placedObjectsParent) &&
            (placedBedsParent == null ||
             AreSeparateParents(
                 placedFencesParent,
                 placedBedsParent)) &&
            ValidatePrefab(fencePrefab);

        if (!bedsReady)
        {
            Debug.LogWarning(
                "Garden: Bed system not configured.");
        }

        if (!fencesReady)
        {
            Debug.LogWarning(
                "Garden: Fence system not configured.");
        }

        currentStoneSize = smallStoneSize;

        currentBedSize = Mathf.Clamp(
            defaultBedSize,
            smallBedSize,
            Mathf.Max(smallBedSize, largeBedSize));

        currentStoneIndex = 0;
        currentBedIndex = 0;

        initialized = true;
    }

    private bool AreSeparateParents(
        Transform a,
        Transform b)
    {
        return a != null &&
               b != null &&
               a != b &&
               !a.IsChildOf(b) &&
               !b.IsChildOf(a);
    }

    private bool ValidatePrefab(GameObject prefab)
    {
        return prefab != null &&
               prefab.GetComponent<BoxCollider>() != null &&
               GetOriginalSize(prefab) > 0.0001f;
    }

    private bool ValidatePrefabs(GameObject[] prefabs)
    {
        if (prefabs == null || prefabs.Length == 0)
            return false;

        foreach (GameObject prefab in prefabs)
        {
            if (!ValidatePrefab(prefab))
                return false;
        }

        return true;
    }

    // =============================================
    // WERKZEUG ERKENNEN
    // =============================================

    private ToolType GetHeldTool()
    {
        if (!initialized ||
            !isActiveAndEnabled ||
            playerCamera == null ||
            buildArea == null)
        {
            return ToolType.None;
        }

        if (!buildArea.ContainsPoint(
            playerCamera.transform.position))
        {
            return ToolType.None;
        }

        if (hammerPickup != null &&
            hammerPickup.IsHeld &&
            hammerTool != null &&
            hammerTool.isActiveAndEnabled)
        {
            return ToolType.Hammer;
        }

        if (bedsReady &&
            shovelTool != null &&
            shovelTool.isActiveAndEnabled &&
            shovelTool.IsHeld)
        {
            return ToolType.Shovel;
        }

        if (fencesReady &&
            sawTool != null &&
            sawTool.isActiveAndEnabled &&
            sawTool.IsHeld)
        {
            return ToolType.Saw;
        }

        return ToolType.None;
    }

    private void SwitchTool(ToolType tool)
    {
        if (previewObject != null)
        {
            previewObject.SetActive(false);
            Destroy(previewObject);
            previewObject = null;
        }

        activeTool = tool;
        currentRotation = 0f;

        ResetRightMouseState();

        if (activeTool != ToolType.None)
        {
            CreatePreview();
        }
    }

    // =============================================
    // PREFABS UND EINSTELLUNGEN
    // =============================================

    private GameObject GetCurrentPrefab()
    {
        switch (activeTool)
        {
            case ToolType.Shovel:
                return bedPrefabs[currentBedIndex];

            case ToolType.Saw:
                return fencePrefab;

            default:
                return stonePrefabs[currentStoneIndex];
        }
    }

    private Transform GetPlacedParent()
    {
        switch (activeTool)
        {
            case ToolType.Shovel:
                return placedBedsParent;

            case ToolType.Saw:
                return placedFencesParent;

            default:
                return placedObjectsParent;
        }
    }

    private float GetReach()
    {
        switch (activeTool)
        {
            case ToolType.Shovel:
                return bedReach;

            case ToolType.Saw:
                return fenceReach;

            default:
                return maxDistance;
        }
    }

    private float GetGroundOffset()
    {
        switch (activeTool)
        {
            case ToolType.Shovel:
                return bedGroundOffset;

            case ToolType.Saw:
                return fenceGroundOffset;

            default:
                return groundOffset * currentScale;
        }
    }

    private float GetRotationStep()
    {
        switch (activeTool)
        {
            case ToolType.Shovel:
                return bedRotationStep;

            case ToolType.Saw:
                return fenceRotationStep;

            default:
                return rotationStep;
        }
    }

    private float GetOverlapTolerance()
    {
        switch (activeTool)
        {
            case ToolType.Shovel:
                return bedOverlapTolerance;

            case ToolType.Saw:
                return fenceOverlapTolerance;

            default:
                return stoneOverlapTolerance *
                    currentStoneSize /
                    Mathf.Max(0.01f, smallStoneSize);
        }
    }

    // =============================================
    // VORSCHAU
    // =============================================

    private void CreatePreview()
    {
        if (previewObject != null)
        {
            previewObject.SetActive(false);
            Destroy(previewObject);
        }

        GameObject staging =
            new GameObject("Garden_Preview_Staging");

        staging.SetActive(false);

        previewObject = Instantiate(
            GetCurrentPrefab(),
            staging.transform,
            false);

        previewObject.SetActive(false);

        previewObject.name =
            "Garden_Placement_Preview";

        // Gameplay-Scripts der Vorschau deaktivieren.
        foreach (MonoBehaviour behaviour in
                 previewObject.GetComponentsInChildren
                     <MonoBehaviour>(true))
        {
            behaviour.enabled = false;
        }

        // Vorschau besitzt keine aktive Kollision.
        foreach (Collider col in
                 previewObject.GetComponentsInChildren
                     <Collider>(true))
        {
            col.enabled = false;
        }

        previewObject.transform.SetParent(
            null,
            false);

        Destroy(staging);

        previewCollider =
            previewObject.GetComponent<BoxCollider>();

        previewRenderers =
            previewObject.GetComponentsInChildren
                <Renderer>(true);

        currentPreviewMaterial = null;
        canPlace = false;

        ApplyAbsoluteSize();
    }

    private void HidePreview()
    {
        canPlace = false;

        if (previewObject != null)
            previewObject.SetActive(false);
    }

    // =============================================
    // UPDATE
    // =============================================

    private void Update()
    {
        if (!initialized)
            return;

        ToolType heldTool = GetHeldTool();

        if (isBuilding)
        {
            ResetRightMouseState();
            UpdateBuilding(heldTool);
            return;
        }

        if (heldTool != activeTool)
        {
            SwitchTool(heldTool);
        }

        if (activeTool == ToolType.None)
        {
            HidePreview();
            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f));

        float scroll = GetScrollInput();

        bool rightMouseAction = HandleRightMouse(
            ray,
            scroll,
            out bool removeAttempted);

        if (removeAttempted)
            return;

        // ROTATION
        if (!rightMouseAction)
        {
            float rotationInput =
                GetRotationInput(scroll);

            currentRotation = Mathf.Repeat(
                currentRotation +
                rotationInput * GetRotationStep(),
                360f);
        }

        // BODENPOSITION
        if (!gardenGround.Raycast(
            ray,
            out RaycastHit hit,
            GetReach()))
        {
            HidePreview();
            return;
        }

        previewObject.transform.position =
            hit.point +
            Vector3.up * GetGroundOffset();

        previewObject.transform.rotation =
            Quaternion.Euler(
                0f,
                currentRotation,
                0f);

        bool groundValid = true;

        if (activeTool == ToolType.Shovel)
        {
            groundValid =
                hit.normal.y >= minimumBedGroundNormalY &&
                HasClearGroundRay(ray, hit.distance);
        }

        if (activeTool == ToolType.Saw)
        {
            groundValid =
                HasClearGroundRay(ray, hit.distance);
        }

        // BAUGRENZE UND KOLLISION
        canPlace =
            groundValid &&
            buildArea.ContainsFootprint(previewCollider) &&
            !HasObstacle();

        UpdatePreviewMaterial();

        previewObject.SetActive(true);

        if (canPlace &&
            !rightMouseAction &&
            PlacePressed())
        {
            StartBuilding(hit.point);
        }
    }

    // =============================================
    // ABSOLUTE GRÖSSE
    // =============================================

    private float GetOriginalSize(GameObject prefab)
    {
        BoxCollider box =
            prefab.GetComponent<BoxCollider>();

        Vector3 scale =
            prefab.transform.localScale;

        float width =
            box.size.x * Mathf.Abs(scale.x);

        float length =
            box.size.z * Mathf.Abs(scale.z);

        return Mathf.Max(width, length);
    }

    private void ApplyAbsoluteSize()
    {
        if (previewObject == null)
            return;

        GameObject prefab = GetCurrentPrefab();

        Vector3 originalScale =
            prefab.transform.localScale;

        // Zaun behält seine Originalgrösse.
        if (activeTool == ToolType.Saw)
        {
            currentScale = 1f;

            previewObject.transform.localScale =
                originalScale;

            return;
        }

        float originalSize =
            GetOriginalSize(prefab);

        if (originalSize <= 0.0001f)
            return;

        if (activeTool == ToolType.Shovel)
        {
            currentScale =
                currentBedSize / originalSize;

            // Nur Länge und Breite verändern.
            previewObject.transform.localScale =
                new Vector3(
                    originalScale.x * currentScale,
                    originalScale.y,
                    originalScale.z * currentScale);
        }
        else
        {
            currentScale =
                currentStoneSize / originalSize;

            previewObject.transform.localScale =
                originalScale * currentScale;
        }
    }

    private void AdjustSize(float scroll)
    {
        if (scroll == 0f ||
            activeTool == ToolType.Saw)
        {
            return;
        }

        float direction = Mathf.Sign(scroll);

        if (activeTool == ToolType.Shovel)
        {
            currentBedSize = Mathf.Clamp(
                currentBedSize +
                direction * bedSizeStep,
                smallBedSize,
                Mathf.Max(
                    smallBedSize,
                    largeBedSize));
        }
        else
        {
            currentStoneSize = Mathf.Clamp(
                currentStoneSize +
                direction * stoneSizeStep,
                smallStoneSize,
                Mathf.Max(
                    smallStoneSize,
                    largeStoneSize));
        }

        ApplyAbsoluteSize();
    }

    // =============================================
    // RECHTE MAUSTASTE
    // =============================================

    private bool HandleRightMouse(
        Ray ray,
        float scroll,
        out bool removeAttempted)
    {
        removeAttempted = false;

        GetRightMouseState(
            out bool pressed,
            out bool held,
            out bool released);

        if (pressed)
        {
            rightMouseTracking = true;
            rightMouseUsedForScaling = false;

            rightMousePressedTime =
                Time.unscaledTime;
        }

        // Rechtsklick + Mausrad:
        // Grössenanpassung für Steine und Beete.
        if (rightMouseTracking &&
            (held || released) &&
            scroll != 0f)
        {
            rightMouseUsedForScaling = true;
            AdjustSize(scroll);
        }

        // Kurzer Rechtsklick entfernt das Objekt.
        if (released && rightMouseTracking)
        {
            float heldDuration =
                Time.unscaledTime -
                rightMousePressedTime;

            bool shouldRemove =
                !rightMouseUsedForScaling &&
                heldDuration <= rightClickMaxDuration;

            ResetRightMouseState();

            if (shouldRemove)
            {
                removeAttempted = true;
                RemoveObject(ray);
            }

            return true;
        }

        if (!held && rightMouseTracking)
        {
            ResetRightMouseState();
        }

        return held ||
               pressed ||
               released ||
               rightMouseTracking;
    }

    private void ResetRightMouseState()
    {
        rightMouseTracking = false;
        rightMouseUsedForScaling = false;
    }

    // =============================================
    // BAUVORGANG
    // =============================================

    private void StartBuilding(Vector3 groundPoint)
    {
        if (isBuilding || !canPlace)
            return;

        bool started = false;

        switch (activeTool)
        {
            case ToolType.Hammer:

                started =
                    hammerTool.TryStartGardenBuild(
                        buildDuration);
                break;

            case ToolType.Shovel:

                started =
                    shovelTool.TryStartGardenBuild(
                        bedBuildDuration);
                break;

            case ToolType.Saw:

                started =
                    sawTool.TryStartGardenBuild(
                        fenceBuildDuration);
                break;
        }

        if (started)
        {
            isBuilding = true;
            lockedGroundPoint = groundPoint;

            Debug.Log(
                "Garden: Building started - " +
                activeTool);
        }
    }

    private void UpdateBuilding(ToolType heldTool)
    {
        // Werkzeug abgelegt oder gewechselt.
        if (heldTool != activeTool ||
            heldTool == ToolType.None)
        {
            CancelBuilding();
            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f));

        // Baustelle weiterhin in Reichweite?
        if (Vector3.Distance(
            ray.origin,
            lockedGroundPoint) > GetReach() + 0.01f)
        {
            CancelBuilding();
            return;
        }

        bool animationRunning = false;
        bool animationSucceeded = false;

        switch (activeTool)
        {
            case ToolType.Hammer:

                animationRunning =
                    hammerTool.IsGardenBuilding;

                animationSucceeded =
                    hammerTool.GardenBuildSucceeded;
                break;

            case ToolType.Shovel:

                animationRunning =
                    shovelTool.IsGardenBuilding;

                animationSucceeded =
                    shovelTool.GardenBuildSucceeded;
                break;

            case ToolType.Saw:

                animationRunning =
                    sawTool.IsGardenBuilding;

                animationSucceeded =
                    sawTool.GardenBuildSucceeded;
                break;
        }

        if (animationRunning)
            return;

        isBuilding = false;

        if (!animationSucceeded)
        {
            HidePreview();
            return;
        }

        Physics.SyncTransforms();

        // Abschliessende Platzierungsprüfung.
        canPlace =
            buildArea.ContainsFootprint(previewCollider) &&
            !HasObstacle();

        if (canPlace)
        {
            PlaceObject();

            Debug.Log(
                "Garden: Building completed - " +
                activeTool);
        }
        else
        {
            UpdatePreviewMaterial();

            Debug.Log(
                "Garden: Position blocked.");
        }
    }

    private void CancelBuilding()
    {
        if (isBuilding)
        {
            switch (activeTool)
            {
                case ToolType.Hammer:

                    if (hammerTool != null)
                        hammerTool.CancelGardenBuild();
                    break;

                case ToolType.Shovel:

                    if (shovelTool != null)
                        shovelTool.CancelGardenBuild();
                    break;

                case ToolType.Saw:

                    if (sawTool != null)
                        sawTool.CancelGardenBuild();
                    break;
            }
        }

        isBuilding = false;

        HidePreview();
    }

    // =============================================
    // KOLLISIONSPRÜFUNG
    // =============================================

    private bool HasObstacle()
    {
        Transform t =
            previewCollider.transform;

        Vector3 center =
            t.TransformPoint(previewCollider.center);

        Vector3 scale = t.lossyScale;

        scale = new Vector3(
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.y),
            Mathf.Abs(scale.z));

        Vector3 halfExtents = Vector3.Scale(
            previewCollider.size * 0.5f,
            scale);

        Transform sameTypeParent =
            GetPlacedParent();

        // Vollständige Kollisionsprüfung.
        Collider[] hits = Physics.OverlapBox(
            center,
            halfExtents,
            t.rotation,
            obstacleLayers,
            QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            if (hit == gardenGround)
                continue;

            if (hit.transform.IsChildOf(
                previewObject.transform))
            {
                continue;
            }

            // Objekte desselben Typs werden
            // separat geprüft.
            if (hit.transform.IsChildOf(
                sameTypeParent))
            {
                continue;
            }

            // Alle anderen Hindernisse blockieren.
            return true;
        }

        // Individuelle Überlappungstoleranz.
        float tolerance =
            Mathf.Max(0f, GetOverlapTolerance());

        Vector3 reducedExtents = new Vector3(
            Mathf.Max(
                0.005f,
                halfExtents.x - tolerance),

            halfExtents.y,

            Mathf.Max(
                0.005f,
                halfExtents.z - tolerance));

        Collider[] sameTypeHits = Physics.OverlapBox(
            center,
            reducedExtents,
            t.rotation,
            obstacleLayers,
            QueryTriggerInteraction.Ignore);

        foreach (Collider hit in sameTypeHits)
        {
            if (hit == gardenGround)
                continue;

            if (hit.transform.IsChildOf(
                sameTypeParent))
            {
                return true;
            }
        }

        return false;
    }

    // =============================================
    // BLICKSTRAHL PRÜFEN
    // =============================================

    private bool HasClearGroundRay(
        Ray ray,
        float groundDistance)
    {
        Transform toolTransform =
            activeTool == ToolType.Saw
                ? sawTool.transform
                : shovelTool.transform;

        Transform sameTypeParent =
            GetPlacedParent();

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            groundDistance,
            ~0,
            QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            // Terrain ignorieren.
            if (hit.collider == gardenGround)
                continue;

            // Gehaltenes Werkzeug ignorieren.
            if (hit.transform.IsChildOf(toolTransform))
                continue;

            // Spieler ignorieren.
            if (hit.transform.IsChildOf(
                playerCamera.transform.root))
            {
                continue;
            }

            // Bereits platzierte Objekte desselben
            // Typs ignorieren.
            // Überlappung wird in HasObstacle geprüft.
            if (hit.transform.IsChildOf(
                sameTypeParent))
            {
                continue;
            }

            return false;
        }

        return true;
    }

    // =============================================
    // OBJEKT PLATZIEREN
    // =============================================

    private void PlaceObject()
    {
        GameObject placedObject = Instantiate(
            GetCurrentPrefab(),
            previewObject.transform.position,
            previewObject.transform.rotation,
            GetPlacedParent());

        placedObject.transform.localScale =
            previewObject.transform.localScale;

        Physics.SyncTransforms();

        // Automatische Variation nur bei Steinen.
        if (activeTool == ToolType.Hammer &&
            stonePrefabs.Length > 1)
        {
            int offset = Random.Range(
                1,
                stonePrefabs.Length);

            currentStoneIndex =
                (currentStoneIndex + offset)
                % stonePrefabs.Length;
        }

        CreatePreview();
    }

    // =============================================
    // OBJEKT ENTFERNEN
    // =============================================

    private void RemoveObject(Ray ray)
    {
        if (!Physics.Raycast(
            ray,
            out RaycastHit hit,
            GetReach(),
            ~0,
            QueryTriggerInteraction.Ignore))
        {
            return;
        }

        Transform allowedParent =
            GetPlacedParent();

        Transform target =
            hit.collider.transform;

        // Jedes Werkzeug darf nur seinen
        // eigenen Objekttyp entfernen.
        if (target == allowedParent ||
            !target.IsChildOf(allowedParent))
        {
            return;
        }

        while (target.parent != allowedParent)
        {
            target = target.parent;
        }

        target.gameObject.SetActive(false);

        Destroy(target.gameObject);

        Physics.SyncTransforms();

        HidePreview();
    }

    // =============================================
    // INPUT
    // =============================================

    private float GetScrollInput()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null
            ? Mouse.current.scroll.ReadValue().y
            : 0f;
#else
        return Input.mouseScrollDelta.y;
#endif
    }

    private float GetRotationInput(float scroll)
    {
        if (scroll > 0f)
            return 1f;

        if (scroll < 0f)
            return -1f;

#if ENABLE_INPUT_SYSTEM

        if (Mouse.current != null &&
            Mouse.current.middleButton.wasPressedThisFrame)
        {
            return 1f;
        }

        if (Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            return 1f;
        }

#else

        if (Input.GetKeyDown(KeyCode.R) ||
            Input.GetMouseButtonDown(2))
        {
            return 1f;
        }

#endif

        return 0f;
    }

    private bool PlacePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null &&
               Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    private void GetRightMouseState(
        out bool pressed,
        out bool held,
        out bool released)
    {
#if ENABLE_INPUT_SYSTEM

        if (Mouse.current != null)
        {
            pressed =
                Mouse.current.rightButton.wasPressedThisFrame;

            held =
                Mouse.current.rightButton.isPressed;

            released =
                Mouse.current.rightButton.wasReleasedThisFrame;
        }
        else
        {
            pressed = false;
            held = false;
            released = false;
        }

#else

        pressed = Input.GetMouseButtonDown(1);
        held = Input.GetMouseButton(1);
        released = Input.GetMouseButtonUp(1);

#endif
    }

    // =============================================
    // PREVIEW MATERIALS
    // =============================================

    private void UpdatePreviewMaterial()
    {
        Material targetMaterial = canPlace
            ? validMaterial
            : invalidMaterial;

        if (currentPreviewMaterial == targetMaterial)
            return;

        foreach (Renderer rend in previewRenderers)
        {
            Material[] materials =
                rend.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = targetMaterial;
            }

            rend.sharedMaterials = materials;
        }

        currentPreviewMaterial = targetMaterial;
    }

    private void OnDisable()
    {
        ResetRightMouseState();

        CancelBuilding();
    }

    private void OnDestroy()
    {
        if (previewObject != null)
        {
            Destroy(previewObject);
        }
    }
}
