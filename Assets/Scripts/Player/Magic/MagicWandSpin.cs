
using UnityEngine;

public class MagicWandSpin : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PickupInteractable pickup;
    [SerializeField] private Transform wandPivot;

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

    private Quaternion restingRotation;
    private float phase;
    private float blend;

    private void Awake()
    {
        if (wandPivot == null || wandPivot == transform)
        {
            Debug.LogError(
                "MagicWandSpin: WandPivot muss ein separates Child-Objekt sein.",
                this
            );

            enabled = false;
            return;
        }

        restingRotation = wandPivot.localRotation;
    }

    private void LateUpdate()
    {
        if (pickup == null || wandPivot == null)
            return;

        // Stab nicht gehalten:
        // Zur ursprünglichen Position zurückkehren.
        if (!pickup.IsHeld)
        {
            blend = 0f;
            phase = 0f;
            wandPivot.localRotation = restingRotation;
            return;
        }

        bool isCasting = Input.GetMouseButton(0);

        // Bewegung sanft ein- und ausblenden.
        blend = Mathf.MoveTowards(
            blend,
            isCasting ? 1f : 0f,
            transitionSpeed * Time.deltaTime
        );

        // Winkel für die Kreisbewegung.
        if (isCasting)
        {
            phase += circlesPerSecond
                     * Mathf.PI * 2f
                     * Time.deltaTime;

            phase = Mathf.Repeat(phase, Mathf.PI * 2f);
        }

        // Eine umlaufende Kippachse erzeugen.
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

        // Gleichmässige Neigung statt zwei Euler-Rotationen.
        Quaternion circularTilt = Quaternion.AngleAxis(
            circleAngle * blend,
            tiltAxis
        );

        // Nur den Child-Pivot drehen!
        // Die Rotation des Hauptobjekts bleibt unangetastet.
        wandPivot.localRotation =
            restingRotation * circularTilt;
    }

    private void OnDisable()
    {
        if (wandPivot != null && wandPivot != transform)
        {
            wandPivot.localRotation = restingRotation;
        }
    }
}
