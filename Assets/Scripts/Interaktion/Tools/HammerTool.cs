
using System.Collections;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class HammerTool : MonoBehaviour
{
    [Header("Hammer Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hammerImpact;

    [SerializeField, Range(0f, 1f)]
    private float impactVolume = 0.8f;

    [SerializeField]
    private Vector2 pitchRange = new Vector2(0.9f, 1.1f);

    [SerializeField]
    private Vector2 volumeRange = new Vector2(0.85f, 1f);

    [Header("References")]
    [SerializeField] private PickupInteractable pickup;
    [SerializeField] private Transform impactPoint;
    [SerializeField] private Collider headCollider;
    [SerializeField] private GardenPlacementSystem gardenPlacementSystem;

    [Header("Swing")]
    [SerializeField] private float swingAngle = 70f;
    [SerializeField] private float swingForwardTime = 0.12f;
    [SerializeField] private float swingReturnTime = 0.18f;

    [Header("Hit Detection")]
    [SerializeField] private float impactRadius = 0.12f;

    [Header("Impact")]
    [SerializeField] private float impactForce = 1.5f;

    private bool isSwinging;
    private bool hasHit;
    private bool wasHeld;

    private bool isGardenBuilding;
    private bool gardenBuildSucceeded;

    private Vector3 previousImpactPosition;

    private Quaternion currentActionRotation =
        Quaternion.identity;

    public bool IsGardenBuilding => isGardenBuilding;

    public bool GardenBuildSucceeded =>
        gardenBuildSucceeded;

    // =============================================
    // INITIALISIERUNG
    // =============================================

    private void Awake()
    {
        if (pickup == null)
            pickup = GetComponent<PickupInteractable>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        wasHeld = pickup != null && pickup.IsHeld;

        if (headCollider != null)
        {
            headCollider.enabled = !wasHeld;
        }
    }

    private void Update()
    {
        if (pickup == null)
            return;

        // =========================================
        // COLLIDER JE NACH PICKUP-ZUSTAND
        // =========================================

        if (pickup.IsHeld != wasHeld)
        {
            wasHeld = pickup.IsHeld;

            if (headCollider != null)
            {
                headCollider.enabled = !pickup.IsHeld;
            }
        }

        if (!pickup.IsHeld)
        {
            if (isGardenBuilding)
                CancelGardenBuild();

            return;
        }

        // Während des Gartenbaus keinen normalen
        // Hammerschlag auslösen.
        if (isGardenBuilding)
            return;

        // Innerhalb des Baumodus übernimmt
        // GardenPlacementSystem die Eingabe.
        if (gardenPlacementSystem != null &&
            gardenPlacementSystem.IsBuildModeActive)
        {
            return;
        }

        if (impactPoint == null)
            return;

        if (AttackPressed() && !isSwinging)
        {
            StartCoroutine(Swing(true));
        }
    }

    // =============================================
    // GARTENBAU
    // =============================================

    private bool CanGardenBuild()
    {
        return isActiveAndEnabled &&
               pickup != null &&
               pickup.IsHeld &&
               gardenPlacementSystem != null &&
               gardenPlacementSystem.IsBuildModeActive;
    }

    public bool TryStartGardenBuild(float duration)
    {
        if (isSwinging ||
            isGardenBuilding ||
            !CanGardenBuild())
        {
            return false;
        }

        gardenBuildSucceeded = false;
        isGardenBuilding = true;

        StartCoroutine(
            GardenBuildAnimation(
                Mathf.Max(0.01f, duration)));

        return true;
    }

    private IEnumerator GardenBuildAnimation(
        float duration)
    {
        float endTime = Time.time + duration;

        while (Time.time < endTime &&
               CanGardenBuild())
        {
            // Hammeranimation ohne physische Treffer.
            yield return Swing(false);
        }

        gardenBuildSucceeded =
            CanGardenBuild() &&
            Time.time >= endTime;

        ResetActionRotation();

        isGardenBuilding = false;
    }

    public void CancelGardenBuild()
    {
        if (!isGardenBuilding)
            return;

        StopAllCoroutines();

        isGardenBuilding = false;
        gardenBuildSucceeded = false;

        ResetActionRotation();
    }

    private bool CanContinueSwing(bool applyImpact)
    {
        if (pickup == null || !pickup.IsHeld)
            return false;

        return applyImpact || CanGardenBuild();
    }

    // =============================================
    // HAMMERANIMATION
    // =============================================

    private IEnumerator Swing(bool applyImpact = true)
    {
        isSwinging = true;
        hasHit = false;

        Quaternion startRotation =
            Quaternion.identity;

        Quaternion targetRotation =
            Quaternion.Euler(
                swingAngle,
                0f,
                0f
            );

        currentActionRotation = startRotation;

        if (impactPoint != null)
        {
            previousImpactPosition =
                impactPoint.position;
        }

        float time = 0f;

        // =========================================
        // VORWÄRTSSCHLAG
        // =========================================

        while (time < swingForwardTime)
        {
            if (!CanContinueSwing(applyImpact))
            {
                ResetActionRotation();
                yield break;
            }

            time += Time.deltaTime;

            float t = Mathf.Clamp01(
                time / swingForwardTime);

            t = Mathf.SmoothStep(0f, 1f, t);

            currentActionRotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    t
                );

            pickup.SetActionRotation(
                currentActionRotation);

            yield return new WaitForFixedUpdate();

            if (!CanContinueSwing(applyImpact))
            {
                ResetActionRotation();
                yield break;
            }

            // Nur normale Hammerschläge
            // lösen physische Treffer aus.
            if (applyImpact)
            {
                CheckImpact();

                if (hasHit)
                    break;
            }
        }

        // =========================================
        // HAMMERGERÄUSCH
        // =========================================

        // Gartenbau:
        // Geräusch bei jedem Bauschlag.
        //
        // Normaler Hammerschlag:
        // Geräusch nur bei tatsächlichem Treffer.

        if (!applyImpact || hasHit)
        {
            PlayHammerSound();
        }

        // =========================================
        // KURZE PAUSE BEIM TREFFER
        // =========================================

        if (applyImpact && hasHit)
        {
            yield return new WaitForSeconds(0.04f);
        }

        // =========================================
        // RÜCKBEWEGUNG
        // =========================================

        Quaternion returnStart =
            currentActionRotation;

        time = 0f;

        while (time < swingReturnTime)
        {
            if (!CanContinueSwing(applyImpact))
            {
                ResetActionRotation();
                yield break;
            }

            time += Time.deltaTime;

            float t = Mathf.Clamp01(
                time / swingReturnTime);

            t = Mathf.SmoothStep(0f, 1f, t);

            currentActionRotation =
                Quaternion.Slerp(
                    returnStart,
                    Quaternion.identity,
                    t
                );

            pickup.SetActionRotation(
                currentActionRotation);

            yield return new WaitForFixedUpdate();
        }

        ResetActionRotation();
    }

    private void ResetActionRotation()
    {
        currentActionRotation =
            Quaternion.identity;

        if (pickup != null)
        {
            pickup.SetActionRotation(
                Quaternion.identity);
        }

        isSwinging = false;
        hasHit = false;
    }

    // =============================================
    // TREFFERPRÜFUNG
    // =============================================

    private void CheckImpact()
    {
        if (hasHit || impactPoint == null)
            return;

        Vector3 currentPosition =
            impactPoint.position;

        Vector3 movement =
            currentPosition -
            previousImpactPosition;

        float distance =
            movement.magnitude;

        if (distance <= 0.001f)
        {
            previousImpactPosition =
                currentPosition;

            return;
        }

        RaycastHit hit;

        bool didHit = Physics.SphereCast(
            previousImpactPosition,
            impactRadius,
            movement.normalized,
            out hit,
            distance
        );

        if (didHit)
        {
            // Eigenen Hammer ignorieren.
            if (!hit.collider.transform.IsChildOf(
                transform))
            {
                HandleHit(hit, movement);

                hasHit = true;
            }
        }

        previousImpactPosition =
            currentPosition;
    }

    private void HandleHit(
        RaycastHit hit,
        Vector3 hammerMovement)
    {
        Debug.Log(
            "Hammer trifft: " +
            hit.collider.gameObject.name);

        // =========================================
        // PHYSIKREAKTION
        // =========================================

        Rigidbody targetRb =
            hit.collider.GetComponentInParent<Rigidbody>();

        if (targetRb != null &&
            !targetRb.isKinematic)
        {
            Vector3 impactDirection =
                hammerMovement.normalized;

            targetRb.AddForceAtPosition(
                impactDirection * impactForce,
                hit.point,
                ForceMode.Impulse
            );
        }

        // =========================================
        // ZERSTÖRBARES OBJEKT
        // =========================================

        BreakableObject breakable =
            hit.collider
                .GetComponentInParent<BreakableObject>();

        if (breakable != null)
        {
            breakable.Hit();
        }
    }

    // =============================================
    // AUDIO
    // =============================================

    private void PlayHammerSound()
    {
        if (audioSource == null)
        {
            Debug.LogWarning(
                "Hammer: Audio Source fehlt!");
            return;
        }

        if (hammerImpact == null)
        {
            Debug.LogWarning(
                "Hammer: Audio Clip fehlt!");
            return;
        }

        // Vorherigen Sound stoppen,
        // damit keine Überlappung entsteht.
        audioSource.Stop();

        audioSource.clip = hammerImpact;

        // Zufällige Tonhöhe.
        audioSource.pitch = Random.Range(
            pitchRange.x,
            pitchRange.y);

        // Zufällige Lautstärke.
        audioSource.volume =
            impactVolume * Random.Range(
                volumeRange.x,
                volumeRange.y);

        audioSource.loop = false;

        // Einzelnen Hammerschlag abspielen.
        audioSource.Play();
    }

    // =============================================
    // INPUT
    // =============================================

    private bool AttackPressed()
    {
#if ENABLE_INPUT_SYSTEM

        return Mouse.current != null &&
               Mouse.current.leftButton.wasPressedThisFrame;

#else

        return Input.GetMouseButtonDown(0);

#endif
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        isGardenBuilding = false;
        gardenBuildSucceeded = false;

        ResetActionRotation();
    }

    private void OnDrawGizmosSelected()
    {
        if (impactPoint == null)
            return;

        Gizmos.DrawWireSphere(
            impactPoint.position,
            impactRadius
        );
    }
}
