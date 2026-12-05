using System.Collections.Generic;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public Transform orientation;
    public float playerSpeed;
    public float walkingSpeed = 5.5f;
    public float sprintSpeed = 9.5f;
    public float sprintDuration = 5f;
    public float sprintCooldown = 2f;
    public bool readyToSprint;
    public float sprintTimer;
    public bool isSprinting { get; private set; }
    [SerializeField] private StaminaBar staminaBar;
    [SerializeField] private float groundAcceleration = 30f;
    [SerializeField] private float groundDeceleration = 45f;
    [SerializeField] private float sprintFovIncrease = 8f;
    [SerializeField] private float fovTransitionSpeed = 10f;
    private bool sprintInputMustBeReleased;
    float horizontalInput;
    float verticalInput;
    public float jumpForce = 7f;
    public float jumpCoolDown = 0.25f;
    public float airMultiplier = 0.4f;
    public bool readyToJump;
    Vector3 movementDirection;
    Rigidbody rb;

    [Header("Ground Check")]
    public float playerHeight = 3f;
    [SerializeField] private float groundCheckPadding = 0.2f;
    public LayerMask whatIsGround = ~0;
    public bool isPlayerGrounded;

    [Header("Controls")]
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode sprintKey = KeyCode.LeftShift;

    private Camera playerCamera;
    private Collider playerCollider;
    private float normalFieldOfView;
    private readonly List<Vector3> wallContactNormals = new List<Vector3>();

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponentInChildren<Collider>();
        rb.freezeRotation = true;
        rb.linearDamping = 0f;
        readyToJump = true;
        readyToSprint = true;
        sprintTimer = sprintDuration;
        sprintInputMustBeReleased = false;
        playerSpeed = walkingSpeed;
        playerCamera = Camera.main;
        if (playerCamera != null)
        {
            normalFieldOfView = playerCamera.fieldOfView;
        }

        if (staminaBar == null)
        {
            Debug.LogError("Assign a StaminaBar to PlayerMovement in the Inspector.", this);
        }
        else
        {
            staminaBar.setMaxStamina(sprintDuration);
            staminaBar.setStamina(sprintTimer);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) {
            Application.Quit();
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; // Stop play mode in editor
            #endif
        }
        float groundCheckDistance = playerCollider != null
            ? Mathf.Max(0f, transform.position.y - playerCollider.bounds.min.y) + groundCheckPadding
            : playerHeight * 0.5f + groundCheckPadding;
        isPlayerGrounded = Physics.Raycast(
            transform.position,
            Vector3.down,
            groundCheckDistance,
            whatIsGround,
            QueryTriggerInteraction.Ignore);
        PlayerInput();
        UpdateSprintCamera();
    }

    void FixedUpdate()
    {
        MovePlayer();
        wallContactNormals.Clear();
    }

    void PlayerInput()
    {
        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");

        if (Input.GetKeyDown(jumpKey) && readyToJump && isPlayerGrounded)
        {
            readyToJump = false;
            Jump();
            Invoke(nameof(ResetJump), jumpCoolDown);
        }

        UpdateSprint();
    }

    private void UpdateSprint()
    {
        bool isMoving = horizontalInput != 0f || verticalInput != 0f;
        bool sprintKeyHeld = Input.GetKey(sprintKey);
        if (!sprintKeyHeld)
        {
            sprintInputMustBeReleased = false;
        }

        bool wantsToSprint = sprintKeyHeld && isPlayerGrounded && isMoving && !sprintInputMustBeReleased;
        isSprinting = wantsToSprint && sprintTimer > 0f;

        if (isSprinting)
        {
            sprintTimer = Mathf.Max(0f, sprintTimer - Time.deltaTime);

            if (sprintTimer <= 0f)
            {
                isSprinting = false;
                sprintInputMustBeReleased = true;
            }
        }
        else
        {
            float rechargeDuration = Mathf.Max(sprintCooldown, 0.01f);
            float rechargeRate = sprintDuration / rechargeDuration;
            sprintTimer = Mathf.Min(sprintDuration, sprintTimer + rechargeRate * Time.deltaTime);
        }

        readyToSprint = sprintTimer > 0f && !sprintInputMustBeReleased;
        playerSpeed = isSprinting ? sprintSpeed : walkingSpeed;
        if (staminaBar != null)
        {
            staminaBar.setStamina(sprintTimer);
        }
    }

    void MovePlayer()
    {
        movementDirection = orientation.forward * verticalInput + orientation.right * horizontalInput;
        bool hasMovementInput = movementDirection.sqrMagnitude > 0f;
        Vector3 flatVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (!isPlayerGrounded && !hasMovementInput)
        {
            return;
        }

        Vector3 targetVelocity = hasMovementInput
            ? movementDirection.normalized * playerSpeed
            : Vector3.zero;
        flatVelocity = SlideAlongWalls(flatVelocity);
        targetVelocity = SlideAlongWalls(targetVelocity);
        float acceleration = isPlayerGrounded
            ? (hasMovementInput ? groundAcceleration : groundDeceleration)
            : groundAcceleration * airMultiplier;
        Vector3 updatedVelocity = Vector3.MoveTowards(
            flatVelocity,
            targetVelocity,
            acceleration * Time.fixedDeltaTime);

        rb.linearVelocity = new Vector3(
            updatedVelocity.x,
            rb.linearVelocity.y,
            updatedVelocity.z);
    }

    private Vector3 SlideAlongWalls(Vector3 velocity)
    {
        for (int i = 0; i < wallContactNormals.Count; i++)
        {
            Vector3 normal = wallContactNormals[i];
            if (Vector3.Dot(velocity, normal) < 0f)
            {
                velocity = Vector3.ProjectOnPlane(velocity, normal);
            }
        }

        return velocity;
    }

    private void OnCollisionStay(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            if (Mathf.Abs(contact.normal.y) >= 0.5f)
            {
                continue;
            }

            Vector3 normal = contact.normal;
            if (Vector3.Dot(normal, transform.position - contact.point) < 0f)
            {
                normal = -normal;
            }

            wallContactNormals.Add(normal);
        }
    }

    private void UpdateSprintCamera()
    {
        if (playerCamera == null)
        {
            return;
        }

        float targetFieldOfView = normalFieldOfView + (isSprinting ? sprintFovIncrease : 0f);
        playerCamera.fieldOfView = Mathf.MoveTowards(
            playerCamera.fieldOfView,
            targetFieldOfView,
            fovTransitionSpeed * Time.deltaTime);
    }

    private void Jump()
    {
        // Reset y velocity
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.VelocityChange);
    }

    private void ResetJump()
    {
        readyToJump = true;
    }

}
