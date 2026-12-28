using UnityEngine;
using UnityEngine.AI;

public class DoorInteractable : Interactable
{
    public bool IsGardenGate => name == "GardenGate_NorthSouth" || name == "GardenGate_WestEast";
    private NavMeshObstacle openLeaf;
    private int navigationReadyFrame;
    public bool IsPassageReady => IsOpen && Time.frameCount >= navigationReadyFrame;

    private void CreateLeafObstacle(BoxCollider leaf)
    {
        var holder = new GameObject("Open door obstacle");
        holder.SetActive(false);
        holder.transform.SetParent(leaf.transform, false);
        holder.transform.localPosition = leaf.center;

        // The gates swing around an upright local Z. The cellar hatch rotates
        // around a horizontal Z, bringing its local X upright when opened.
        bool uprightHinge = Mathf.Abs(Vector3.Dot(transform.forward, Vector3.up)) > 0.707f;
        holder.transform.localRotation = uprightHinge
            ? Quaternion.Euler(90f, 0f, 0f)
            : Quaternion.Euler(0f, 0f, -90f);
        openLeaf = holder.AddComponent<NavMeshObstacle>();
        openLeaf.shape = NavMeshObstacleShape.Box;
        openLeaf.center = Vector3.zero;
        Vector3 size = leaf.size;
        openLeaf.size = uprightHinge
            ? new Vector3(size.x, size.z, size.y)
            : new Vector3(size.y, size.x, size.z);
        openLeaf.carving = true;
        openLeaf.carveOnlyStationary = false;
        openLeaf.enabled = false;
        holder.SetActive(true);
    }

    private void UpdateLeafObstacle()
    {
        if (openLeaf == null) return;
        openLeaf.enabled = IsOpen;
        // Allow the NavMesh update to run before agents recalculate their path.
        if (IsOpen) navigationReadyFrame = Time.frameCount + 2;
    }

    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float openSpeed = 2f;

    [Header("Door sound")]
    [SerializeField] private AudioClip doorSound;
    [SerializeField] private AudioClip closeSound;
    [Tooltip("Time within each clip at which the door reaches its end position.")]
    [SerializeField, Min(0.01f)] private float openArrivalTime = 0.85f;
    [SerializeField, Min(0.01f)] private float closeArrivalTime = 0.45f;
    [SerializeField] private AudioSource doorAudio;
    [SerializeField, Range(0f, 1f)] private float doorVolume = 0.75f;

    private void Awake()
    {
        // The cellar hatch has its collider on a child of the hinge.
        BoxCollider leaf = GetComponentInChildren<BoxCollider>();
        if (leaf != null)
            CreateLeafObstacle(leaf);
        else
            Debug.LogWarning($"[Zombie Tuer] {name}: BoxCollider fuer das offene Tuerblatt fehlt.", this);
        if (doorAudio == null)
        {
            doorAudio = gameObject.AddComponent<AudioSource>();
            doorAudio.spatialBlend = 1f;
            doorAudio.minDistance = 1.5f;
            doorAudio.maxDistance = 20f;
        }
        doorAudio.playOnAwake = false;
        doorAudio.loop = false;
    }

    private void OnDisable()
    {
        if (doorAudio != null) doorAudio.Stop();
        moving = false;
    }

    private bool isOpen = false;
    public bool IsOpen => isOpen && !moving;
    public void OpenForNpc()
    {
        if (!isOpen && !moving) Interact();
    }

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Quaternion targetRotation;
    private Quaternion movementStart;
    private bool moving;
    private float elapsed;
    private float duration;
    private bool followAudio;

    private void Start()
    {
        closedRotation = transform.localRotation;

        // Falls deine Tür um Z dreht:
        openRotation = closedRotation * Quaternion.Euler(0f, 0f, openAngle);

        targetRotation = closedRotation;
    }

    private void Update()
    {
        if (!moving) return;
        elapsed += Time.deltaTime;
        // Use the audio playback clock, including a delayed audio start.
        float clock = followAudio && doorAudio.isPlaying ? doorAudio.time : elapsed;
        float progress = Mathf.Clamp01(clock / duration);
        transform.localRotation = Quaternion.Slerp(movementStart, targetRotation,
            Mathf.SmoothStep(0f, 1f, progress));
        if (progress >= 1f)
        {
            moving = false;
            UpdateLeafObstacle();
        }
    }

    public override void Interact()
    {
        // Finish the current movement before accepting another command.
        if (moving) return;
        isOpen = !isOpen;

        targetRotation = isOpen
            ? openRotation
            : closedRotation;

        movementStart = transform.localRotation;
        elapsed = 0f;
        moving = true;
        UpdateLeafObstacle();
        AudioClip clip = isOpen ? doorSound : closeSound;
        followAudio = doorAudio != null && clip != null;
        duration = followAudio
            ? Mathf.Clamp(isOpen ? openArrivalTime : closeArrivalTime, 0.01f, clip.length)
            : 1f / Mathf.Max(0.01f, openSpeed);
        if (followAudio)
        {
            doorAudio.Stop();
            doorAudio.clip = clip;
            doorAudio.pitch = 1f;
            doorAudio.volume = doorVolume;
            doorAudio.Play();
        }
    }
}
