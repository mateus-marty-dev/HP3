
using System.Collections;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(PickupInteractable))]
public class SawTool : MonoBehaviour
{
    [Header("Saw Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip sawSound;

    [SerializeField, Range(0f, 1f)]
    private float soundVolume = 0.8f;

    [SerializeField]
    private Vector2 pitchRange = new Vector2(0.9f, 1.1f);

    [SerializeField]
    private Vector2 volumeRange = new Vector2(0.85f, 1f);

    [SerializeField]
    private bool playOnReturn = true;

    [Header("References")]
    [SerializeField] private PickupInteractable pickup;
    [SerializeField] private GardenPlacementSystem gardenPlacementSystem;

    [Header("Movement (Hold Point Local Axes)")]
    [SerializeField]
    private Vector3 forwardOffset =
        new Vector3(0f, 0f, 0.20f);

    [SerializeField, Min(0.01f)]
    private float forwardTime = 0.20f;

    [SerializeField, Min(0.01f)]
    private float returnTime = 0.20f;

    private Coroutine movement;

    private bool isGardenBuilding;
    private bool gardenBuildSucceeded;

    public bool IsHeld =>
        pickup != null && pickup.IsHeld;

    public bool IsSawing =>
        movement != null;

    public bool IsGardenBuilding =>
        isGardenBuilding;

    public bool GardenBuildSucceeded =>
        gardenBuildSucceeded;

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

        if (gardenPlacementSystem != null &&
            gardenPlacementSystem.IsSawBuildModeActive)
        {
            return;
        }

        // Normales Sägen ausserhalb des Gartens.
        if (ActionHeld() && movement == null)
        {
            movement = StartCoroutine(SawMovement());
        }
    }

    // =============================================
    // NORMALES SÄGEN
    // =============================================

    private IEnumerator SawMovement()
    {
        do
        {
            yield return MoveOffset(
                Vector3.zero,
                forwardOffset,
                forwardTime);

            if (!IsHeld)
                break;

            yield return MoveOffset(
                forwardOffset,
                Vector3.zero,
                returnTime);
        }
        while (IsHeld &&
               ActionHeld() &&
               !CanGardenBuild());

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
               gardenPlacementSystem.IsSawBuildModeActive;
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
            GardenSawAnimation(
                Mathf.Max(0.01f, duration)));

        return true;
    }

    private IEnumerator GardenSawAnimation(float duration)
    {
        float endTime = Time.time + duration;

        while (Time.time < endTime &&
               CanGardenBuild())
        {
            // Geräusch beim Vorwärtssägen.
            PlaySawSound();

            yield return MoveOffset(
                Vector3.zero,
                forwardOffset,
                forwardTime);

            if (!CanGardenBuild())
                break;

            // Optionales Geräusch beim Zurückziehen.
            if (playOnReturn)
            {
                PlaySawSound();
            }

            yield return MoveOffset(
                forwardOffset,
                Vector3.zero,
                returnTime);
        }

        gardenBuildSucceeded =
            CanGardenBuild() &&
            Time.time >= endTime;

        StopSawSound();

        ResetPosition();

        isGardenBuilding = false;
        movement = null;
    }

    public void CancelGardenBuild()
    {
        if (isGardenBuilding)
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

            if (isGardenBuilding &&
                !CanGardenBuild())
            {
                yield break;
            }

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

        if (IsHeld &&
            (!isGardenBuilding || CanGardenBuild()))
        {
            pickup.SetActionPosition(to);
        }
    }

    private void ResetPosition()
    {
        if (pickup != null)
            pickup.SetActionPosition(Vector3.zero);
    }

    private void CancelMovement()
    {
        if (movement == null && !isGardenBuilding)
            return;

        if (movement != null)
        {
            StopCoroutine(movement);
            movement = null;
        }

        if (isGardenBuilding)
            gardenBuildSucceeded = false;

        isGardenBuilding = false;

        StopSawSound();

        ResetPosition();
    }

    // =============================================
    // AUDIO
    // =============================================

    private void PlaySawSound()
    {
        if (audioSource == null || sawSound == null)
            return;

        // Keine überlappenden Geräusche.
        audioSource.Stop();

        audioSource.clip = sawSound;

        audioSource.pitch = Random.Range(
            pitchRange.x,
            pitchRange.y);

        audioSource.volume =
            soundVolume * Random.Range(
                volumeRange.x,
                volumeRange.y);

        audioSource.loop = false;

        audioSource.Play();
    }

    private void StopSawSound()
    {
        if (audioSource != null)
            audioSource.Stop();
    }

    // =============================================
    // INPUT
    // =============================================

    private bool ActionHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null &&
               Mouse.current.leftButton.isPressed;
#else
        return Input.GetMouseButton(0);
#endif
    }

    private void OnDisable()
    {
        CancelMovement();
        StopSawSound();
    }
}
