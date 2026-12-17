using UnityEngine;

public partial class ZombieBehaviour
{
    [Header("Zufaellige Idle-Gesten")]
    [SerializeField] private bool randomIdleGestures = true;
    [Tooltip("Pause zwischen zwei Gesten in Sekunden.")]
    [SerializeField] private Vector2 idleGesturePause = new Vector2(3f, 7f);
    [SerializeField, Range(0.2f, 1f)] private float idleGestureStrength = 0.75f;
    [SerializeField] private string currentIdleGesture = "Warten";

    private static readonly string[] IdleGestureNames = {
        "Rechts schauen", "Links schauen", "Nach oben schauen", "Boden betrachten",
        "Kopf schief legen", "Arme locker schwingen", "Schultern bewegen",
        "Oberkoerper nach rechts neigen", "Oberkoerper nach links neigen",
        "Am Kopf kratzen"
    };
    private Transform idleHead;
    private Quaternion idleHeadNeutral;
    private readonly System.Collections.Generic.List<int> idleBag = new System.Collections.Generic.List<int>();
    private Transform[] idleBones;
    private Quaternion[] idleBasePose, idleAppliedPose;
    private bool idlePoseApplied;
    private int idleGesture = -1, lastIdleGesture = -1;
    private float idleGestureTime, idleNextGesture, idleGestureLength;

    private void InitializeIdleGestures()
    {
        if (idleBones != null) return;
        if (animator.isHuman) idleHead = animator.GetBoneTransform(HumanBodyBones.Head);
        if (idleHead == null)
            foreach (Transform bone in GetComponentsInChildren<Transform>())
                if (string.Equals(bone.name, "head", System.StringComparison.OrdinalIgnoreCase))
                { idleHead = bone; break; }
        if (idleHead != null) idleHeadNeutral = idleHead.localRotation;
        idleBones = new[] { interactionSpine, idleHead, leftUpperArm, leftForearm, leftHand,
            rightUpperArm, rightForearm, rightHand };
        idleBasePose = new Quaternion[idleBones.Length];
        idleAppliedPose = new Quaternion[idleBones.Length];
        ScheduleIdleGesture();
    }

    private void ScheduleIdleGesture()
    {
        float min = Mathf.Max(0.5f, Mathf.Min(idleGesturePause.x, idleGesturePause.y));
        float max = Mathf.Max(min, Mathf.Max(idleGesturePause.x, idleGesturePause.y));
        idleNextGesture = Time.time + Random.Range(min, max);
    }

    // Generic rigs do not always rewrite every bone each frame.
    private void RestoreIdleGesturePose()
    {
        if (!idlePoseApplied) return;
        for (int i = 0; i < idleBones.Length; i++)
            if (idleBones[i] != null && Quaternion.Angle(idleBones[i].localRotation, idleAppliedPose[i]) < 0.01f)
                idleBones[i].localRotation = idleBasePose[i];
        idlePoseApplied = false;
    }

    private void UpdateIdleGestures()
    {
        InitializeIdleGestures();
        bool free = randomIdleGestures && initialized && animator.enabled && !travelling && !harvesting &&
            !reaching && !groundPickupReaching && !potReaching && !potHeld && carriedBasket == null &&
            heldTomato == null && basketReachTarget == null &&
            (!taskStarted || deliveryStep == DeliveryStep.Finished) &&
            (agent == null || !agent.isOnNavMesh || agent.velocity.sqrMagnitude < 0.0025f);
        if (!free)
        {
            idleGesture = -1;
            currentIdleGesture = "Warten";
            ScheduleIdleGesture();
            return;
        }
        if (idleGesture < 0)
        {
            if (Time.time < idleNextGesture) return;
            // Every gesture occurs once per shuffled cycle, including both look directions.
            if (idleBag.Count == 0)
                for (int i = 0; i < IdleGestureNames.Length; i++) idleBag.Add(i);
            int index = Random.Range(0, idleBag.Count);
            if (idleBag.Count > 1 && idleBag[index] == lastIdleGesture) index = (index + 1) % idleBag.Count;
            int choice = idleBag[index];
            idleBag.RemoveAt(index);
            idleGesture = lastIdleGesture = choice;
            idleGestureTime = Time.time;
            idleGestureLength = Random.Range(2.5f, 4f);
            currentIdleGesture = IdleGestureNames[choice];
        }
        float t = (Time.time - idleGestureTime) / idleGestureLength;
        if (t >= 1f)
        {
            idleGesture = -1;
            currentIdleGesture = "Warten";
            ScheduleIdleGesture();
            return;
        }
        float weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) / 0.22f) * idleGestureStrength;
        float oscillation = Mathf.Sin(t * Mathf.PI * 6f);
        for (int i = 0; i < idleBones.Length; i++)
            if (idleBones[i] != null) idleBasePose[i] = idleBones[i].localRotation;
        switch (idleGesture)
        {
            case 0: LookIdleSide(40f, weight); break;
            case 1: LookIdleSide(-40f, weight); break;
            case 2: RotateIdleBone(idleHead, transform.right, -18f * weight); break;
            case 3: RotateIdleBone(idleHead, transform.right, 22f * weight); break;
            case 4: RotateIdleBone(idleHead, transform.forward, 16f * weight); break;
            case 5:
                RotateIdleBone(leftUpperArm, transform.right, oscillation * 24f * weight);
                RotateIdleBone(rightUpperArm, transform.right, -oscillation * 24f * weight);
                break;
            case 6:
                RotateIdleBone(leftUpperArm, transform.forward, -12f * weight);
                RotateIdleBone(rightUpperArm, transform.forward, 12f * weight);
                RotateIdleBone(idleHead, transform.right, 8f * weight);
                break;
            case 7: RotateIdleBone(interactionSpine, transform.forward, -7f * weight); break;
            case 8: RotateIdleBone(interactionSpine, transform.forward, 7f * weight); break;
            case 9:
                if (idleHead != null && leftUpperArm != null && rightUpperArm != null && rightForearm != null && rightHand != null)
                {
                    Vector3 side = (rightUpperArm.position - leftUpperArm.position).normalized;
                    float arm = Vector3.Distance(rightUpperArm.position, rightForearm.position) +
                        Vector3.Distance(rightForearm.position, rightHand.position);
                    Vector3 target = idleHead.position + side * arm * 0.38f;
                    target += transform.up * (oscillation * arm * 0.035f);
                    PoseIdleArm(rightUpperArm, rightForearm, rightHand, target, side, weight);
                }
                break;
        }
        for (int i = 0; i < idleBones.Length; i++)
            if (idleBones[i] != null) idleAppliedPose[i] = idleBones[i].localRotation;
        idlePoseApplied = true;
    }

    private void LookIdleSide(float angle, float weight)
    {
        if (idleHead == null) return;
        Quaternion neutral = idleHead.parent != null ? idleHead.parent.rotation * idleHeadNeutral : idleHeadNeutral;
        idleHead.rotation = Quaternion.Slerp(idleHead.rotation, Quaternion.AngleAxis(angle, transform.up) * neutral, weight);
    }

    private void PoseIdleArm(Transform upper, Transform forearm, Transform hand, Vector3 target, Vector3 side, float weight)
    {
        if (upper == null || forearm == null || hand == null) return;
        float length = Vector3.Distance(upper.position, forearm.position) + Vector3.Distance(forearm.position, hand.position);
        Vector3 offset = target - upper.position;
        target = upper.position + offset.normalized * Mathf.Clamp(offset.magnitude, length * 0.4f, length * 0.9f);
        Quaternion a = upper.localRotation, b = forearm.localRotation, c = hand.localRotation;
        PoseCarryingArm(upper, forearm, hand, target, side + transform.forward * 0.3f - transform.up * 0.6f);
        // Blend joint rotations rather than dragging the target through the shoulder.
        Quaternion solvedA = upper.localRotation, solvedB = forearm.localRotation;
        upper.localRotation = Quaternion.Slerp(a, solvedA, weight);
        forearm.localRotation = Quaternion.Slerp(b, solvedB, weight);
        hand.localRotation = c;
    }

    private static void RotateIdleBone(Transform bone, Vector3 axis, float angle)
    {
        if (bone != null) bone.rotation = Quaternion.AngleAxis(angle, axis) * bone.rotation;
    }
}
