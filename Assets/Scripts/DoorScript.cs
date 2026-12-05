using UnityEngine;

public class DoorScript : MonoBehaviour, IInteractable
{
    [SerializeField] private float closeAngle = 0f;
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float openSpeed = 180f; // degrees per second
    [SerializeField] private string openDoorText = "[E] to open door";
    [SerializeField] private string closeDoorText = "[E] to close door";
    [Tooltip("Enable this only on the door that ends the game.")]
    [SerializeField] private bool isExitDoor;
    [SerializeField] private string lockedExitText = "Door locked - collect all keys";
    [SerializeField] private string exitDoorText = "[E] to escape";

    [Header("Hinge Axis")]
    [SerializeField] private bool autoDetectHingeAxis = true;
    [SerializeField] private Vector3 manualHingeAxis = Vector3.up;

    [Header("Hinge Side")]
    [Tooltip("Decide left/right automatically from where this pivot sits on the cabinet.")]
    [SerializeField] private bool autoDetectSide = true;
    [Tooltip("Only used when Auto Detect Side is off. True = swings like the original (left) door.")]
    [SerializeField] private bool isLeft = true;
    [Tooltip("The cabinet's root (its center should be the middle of the cabinet). Defaults to parent.")]
    [SerializeField] private Transform cabinetRoot;
    [Tooltip("Cabinet local axis that runs across its width.")]
    [SerializeField] private Vector3 cabinetWidthAxis = Vector3.right;
    [Tooltip("Tick if auto-detect picks the wrong side for both doors.")]
    [SerializeField] private bool flipAutoResult = false;

    private bool doorStatus;
    private Quaternion _closedRotation;
    private Quaternion _targetRotation;
    private Vector3 _localHingeAxis;

    void Start()
    {
        _closedRotation = transform.localRotation;
        _targetRotation = _closedRotation;

        _localHingeAxis = autoDetectHingeAxis
            ? transform.InverseTransformDirection(Vector3.up).normalized
            : manualHingeAxis.normalized;

        if (autoDetectSide)
        {
            if (cabinetRoot == null) cabinetRoot = transform.parent;

            if (cabinetRoot == null)
            {
                Debug.LogWarning($"{name}: Auto Detect Side needs a cabinetRoot or a parent. Falling back to isLeft.", this);
            }
            else
            {
                // Where is this hinge relative to the cabinet's center, along its width axis?
                Vector3 localPos = cabinetRoot.InverseTransformPoint(transform.position);
                float side = Vector3.Dot(localPos, cabinetWidthAxis.normalized);

                // Negative side = left half of the cabinet, positive = right half
                isLeft = side < 0f;
                if (flipAutoResult) isLeft = !isLeft;
            }
        }
    }

    void Update()
    {
        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation,
            _targetRotation,
            openSpeed * Time.deltaTime);
    }

    public string InteractionText
    {
        get
        {
            if (!isExitDoor)
            {
                return doorStatus ? closeDoorText : openDoorText;
            }

            KeyManager keyManager = KeyManager.Instance;
            if (keyManager == null || !keyManager.HasAllKeys)
            {
                int collected = keyManager != null ? keyManager.CollectedKeyCount : 0;
                int required = keyManager != null ? keyManager.RequiredKeyCountForDisplay : 3;
                return $"{lockedExitText} ({collected}/{required})";
            }

            return exitDoorText;
        }
    }
    public bool IsOpen => doorStatus;

    public void Interact()
    {
        InteractWithDoor();
    }

    public void InteractWithDoor()
    {
        if (isExitDoor)
        {
            KeyManager keyManager = KeyManager.Instance;
            if (keyManager == null || !keyManager.HasAllKeys)
            {
                return;
            }

            GameManager gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager != null)
            {
                gameManager.ShowVictory();
            }
            else
            {
                Debug.LogError("Exit door requires a GameManager in the scene.", this);
            }

            return;
        }

        doorStatus = !doorStatus;

        float angle = doorStatus ? openAngle : closeAngle;
        if (!isLeft) angle = -angle; // right-hinged doors swing the opposite way

        _targetRotation = _closedRotation * Quaternion.AngleAxis(angle, _localHingeAxis);
        KillerDollAI[] dolls = FindObjectsByType<KillerDollAI>(FindObjectsSortMode.None);
        foreach (KillerDollAI doll in dolls)
        {
            doll.HearNoise(transform.position);
        }
    }
}
