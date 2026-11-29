
using UnityEngine;

public class MagicWandSpin : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PickupInteractable pickup;
    [SerializeField] private Transform wandPivot;
    [SerializeField] private AudioSource spellVoice;
    [SerializeField] private BookSpellGate spellGate;

    [Header("Circular Movement")]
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
    private float phase;
    private float blend;

    private bool isCasting;
    private int castingStartFrame;

    private void Awake()
    {
        if (pickup == null)
            pickup = GetComponent<PickupInteractable>();

        if (spellVoice == null)
            spellVoice = GetComponent<AudioSource>();

        if (spellGate == null)
            spellGate = GetComponent<BookSpellGate>();

        // Wichtig: Nur ein Child-Pivot darf gedreht werden.
        if (wandPivot == null ||
            wandPivot == transform ||
            !wandPivot.IsChildOf(transform))
        {
            Debug.LogError(
                "MagicWandSpin: WandPivot muss ein Child " +
                "des Zauberstabs sein.",
                this
            );

            enabled = false;
            return;
        }

        restingRotation = wandPivot.localRotation;
    }

    private void Update()
    {
        if (pickup == null || wandPivot == null)
            return;

        // Zauberstab wurde abgelegt.
        if (!pickup.IsHeld)
        {
            if (isCasting)
                CancelSpell();

            blend = 0f;
            phase = 0f;
            wandPivot.localRotation = restingRotation;
            return;
        }

        // Ein Linksklick versucht, einen Zauber zu starten.
        if (Input.GetMouseButtonDown(0) && !isCasting)
        {
            TryStartSpell();
        }

        // Zauber endet, sobald die Sprachaufnahme endet.
        // Nicht bereits im Start-Frame prüfen.
        if (isCasting &&
            Time.frameCount > castingStartFrame &&
            spellVoice != null &&
            !spellVoice.isPlaying)
        {
            FinishSpell();
        }

        // Kreisbewegung sanft ein- und ausblenden.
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
    }

    private void LateUpdate()
    {
        if (wandPivot == null || pickup == null)
            return;

        if (!pickup.IsHeld)
            return;

        // Umlaufende Kippachse.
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

        // Nur das Child drehen.
        // Das Hauptobjekt folgt weiterhin dem Player.
        wandPivot.localRotation =
            restingRotation * circularTilt;
    }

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

        // Prüfen, ob Petrusilius auf eine gültige
        // Zauberseite blickt.
        if (!spellGate.TryGetVisibleSpell(out string spellId))
            return;

        // Vorerst nur Wachstumszauber unterstützen.
        if (spellId != growthSpellId)
            return;

        StartSpell(spellId);
    }

    private void StartSpell(string spellId)
    {
        if (spellVoice == null || spellVoice.clip == null)
        {
            Debug.LogWarning(
                "[MagicWand] Keine Sprachaufnahme zugewiesen.",
                this
            );
            return;
        }

        spellVoice.Play();

        isCasting = true;
        castingStartFrame = Time.frameCount;
        phase = 0f;

        Debug.Log(
            "[MagicWand] Zauber gestartet: " + spellId,
            this
        );
    }

    private void FinishSpell()
    {
        isCasting = false;

        Debug.Log(
            "[MagicWand] Zauberformel beendet.",
            this
        );

        // Später:
        // Hier wird der eigentliche Zaubereffekt
        // ausgelöst, z.B. Pflanzenwachstum.
    }

    private void CancelSpell()
    {
        if (spellVoice != null)
            spellVoice.Stop();

        isCasting = false;

        Debug.Log(
            "[MagicWand] Zauber abgebrochen.",
            this
        );
    }

    private void OnDisable()
    {
        if (isCasting && spellVoice != null)
            spellVoice.Stop();

        isCasting = false;

        if (wandPivot != null && wandPivot != transform)
            wandPivot.localRotation = restingRotation;
    }
}
