
using System.Collections;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(PickupInteractable))]
public class ShovelTool : MonoBehaviour
{
    [Header("Shovel Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip shovelImpact;

    [SerializeField, Range(0f, 1f)]
    private float impactVolume = 0.8f;

    [SerializeField]
    private Vector2 pitchRange = new Vector2(0.9f, 1.1f);

    [SerializeField]
    private Vector2 volumeRange = new Vector2(0.85f, 1f);

    [Header("References")]
    [SerializeField] private PickupInteractable pickup;
    [SerializeField] private GardenPlacementSystem gardenPlacementSystem;

    [Header("Movement (Hold Point Local Axes)")]
    [SerializeField]
    private Vector3 forwardOffset =
        new Vector3(0f, 0f, 0.3f);

    [SerializeField, Min(0.01f)]
    private float forwardTime = 0.18f;

    [SerializeField, Min(0.01f)]
    private float returnTime = 0.25f;

    private Coroutine movement;

    private bool isGardenBuilding;
    private bool gardenBuildSucceeded;

    public bool IsHeld =>
        pickup != null && pickup.IsHeld;

    public bool IsGardenBuilding =>
        isGardenBuilding;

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

    private void Update()
    {
        if (!IsHeld)
        {
            CancelMovement();
            return;
        }

        if (isGardenBuilding)
            return;

        // Im Garten übernimmt das Platzierungssystem
        // die Steuerung der Schaufel.
        if (gardenPlacementSystem != null &&
            gardenPlacementSystem.IsShovelBuildModeActive)
        {
            return;
        }

        // Normale Bewegung ausserhalb des Baumodus.
        if (ActionPressed() && movement == null)
        {
            movement = StartCoroutine(
                NormalShovelMovement());
        }
    }

    // =============================================
    // NORMALE SCHAUFELBEWEGUNG
    // =============================================

    private IEnumerator NormalShovelMovement()
    {
        yield return MoveOffset(
            Vector3.zero,
            forwardOffset,
            forwardTime);

        // Ausserhalb des Gartenbaumodus
        // vorerst kein Grabgeräusch.

        yield return MoveOffset(
            forwardOffset,
            Vector3.zero,
            returnTime);

        ResetPosition();

        movement = null;
    }

    // =============================================
    // GARTENBAU
    // =============================================

    private bool CanGardenBuild()
    {
        return isActiveAndEnabled &&
               IsHeld &&
               gardenPlacementSystem != null &&
               gardenPlacementSystem
                   .IsShovelBuildModeActive;
    }

    public bool TryStartGardenBuild(float duration)
    {
        if (movement != null ||
            isGardenBuilding ||
            !CanGardenBuild())
        {
            return false;
        }

        gardenBuildSucceeded = false;
        isGardenBuilding = true;

        movement = StartCoroutine(
            GardenDigAnimation(
                Mathf.Max(0.01f, duration)));

        return true;
    }

    private IEnumerator GardenDigAnimation(float duration)
    {
        float endTime = Time.time + duration;

        while (Time.time < endTime &&
               CanGardenBuild())
        {
            // Schaufel nach vorne bewegen.
            yield return MoveOffset(
                Vector3.zero,
                forwardOffset,
                forwardTime);

            if (!CanGardenBuild())
                break;

            // =====================================
            // GRABGERÄUSCH ABSPIELEN
            // =====================================

            PlayShovelSound();

            // Schaufel zurückziehen.
            yield return MoveOffset(
                forwardOffset,
                Vector3.zero,
                returnTime);
        }

        gardenBuildSucceeded =
            CanGardenBuild() &&
            Time.time >= endTime;

        ResetPosition();

        isGardenBuilding = false;
        movement = null;
    }

    public void CancelGardenBuild()
    {
        if (!isGardenBuilding)
            return;

        CancelMovement();
    }

    // =============================================
    // BEWEGUNG
    // =============================================

    private IEnumerator MoveOffset(
        Vector3 from,
        Vector3 to,
        float duration)
    {
        float elapsed = 0f;

        float safeDuration =
            Mathf.Max(0.01f, duration);

        while (elapsed < safeDuration)
        {
            if (!IsHeld)
                yield break;

            if (isGardenBuilding && !CanGardenBuild())
                yield break;

            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(
                    elapsed / safeDuration));

            pickup.SetActionPosition(
                Vector3.Lerp(from, to, t));

            yield return null;
        }
    }

    private void ResetPosition()
    {
        if (pickup != null)
        {
            pickup.SetActionPosition(
                Vector3.zero);
        }
    }

    private void CancelMovement()
    {
        if (movement != null)
        {
            StopCoroutine(movement);
            movement = null;
        }

        if (isGardenBuilding)
        {
            gardenBuildSucceeded = false;
        }

        isGardenBuilding = false;

        ResetPosition();
    }

    // =============================================
    // AUDIO
    // =============================================

    private void PlayShovelSound()
    {
        if (audioSource == null)
        {
            Debug.LogWarning(
                "Shovel: Audio Source fehlt!");
            return;
        }

        if (shovelImpact == null)
        {
            Debug.LogWarning(
                "Shovel: Audio Clip fehlt!");
            return;
        }

        // Überlappende Geräusche verhindern.
        audioSource.Stop();

        audioSource.clip = shovelImpact;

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

        audioSource.Play();
    }

    // =============================================
    // INPUT
    // =============================================

    private bool ActionPressed()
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
        CancelMovement();
    }
}
