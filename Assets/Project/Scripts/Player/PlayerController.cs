using UnityEngine;
using UnityEngine.InputSystem;
using Afterlight.Player;

[RequireComponent(typeof(PlayerInput))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float crouchSpeed = 2.5f;
    public float jumpForce = 5f;
    public float lookSensitivity = 2f;

    [Header("References")]
    public Transform cameraTransform;

    [Header("Pickup Settings")]
    [Tooltip("Time in seconds between hand pickup attempts while holding the pickup key.")]
    public float pickupInterval = 2.3f;

    [Header("Tool Harvest Settings")]
    [Tooltip("Range for tool harvesting in front of the camera.")]
    public float toolHarvestRange = 1.8f;
    [Tooltip("Radius for the tool harvest query so hits do not need to be pixel-perfect.")]
    public float toolHarvestRadius = 0.12f;
    [Tooltip("Time in seconds between tool harvest attempts while holding the tool key.")]
    public float toolHarvestInterval = 1f;

    private Rigidbody rb;
    private Animator animator;
    private CapsuleCollider capsule;

    private Vector2 moveInput;
    private Vector2 lookInput;
    private bool isGrounded = true;
    private bool isCrouching = false;
    private bool isSprinting = false;
    private bool isPickingUpHeld = false;
    private bool isGatheringHeld = false;

    private float pickupTimer = 0f;
    private float toolHarvestTimer = 0f;
    private float originalHeight;
    private float pitchRotation = 0f;

    private UIInteractionManager uiManager; // 🔹 Neue Referenz
    private Inventory inventory;
    private PlayerEquipment equipment;
    private PlayerInteractor interactor;
    private PlayerContext playerContext;
    private readonly RaycastHit[] toolHitBuffer = new RaycastHit[16];
    private readonly Collider[] nearbyResourceBuffer = new Collider[32];

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        animator = GetComponentInChildren<Animator>();
        uiManager = UIInteractionManager.Instance;
        playerContext = GetComponent<PlayerContext>();
        if (playerContext == null)
        {
            Debug.LogError("PlayerController requires an explicit PlayerContext.", this);
            enabled = false;
            return;
        }

        inventory = playerContext.Inventory;
        equipment = playerContext.Equipment;
        interactor = playerContext.Interactor;
        cameraTransform ??= playerContext.ViewTransform;

        if (cameraTransform == null)
        {
            Debug.LogError("❌ PlayerController benötigt die Kamera-Referenz seines PlayerContext.");
            enabled = false;
            return;
        }

        if (rb == null || capsule == null)
        {
            Debug.LogError("❌ PlayerController benötigt Rigidbody und CapsuleCollider auf demselben GameObject.");
            enabled = false;
            return;
        }

        originalHeight = capsule.height;
    }

    // --- INPUT EVENTS ---
    public void OnMove(InputAction.CallbackContext context)
    {
        if (!CanReadInput() || IsUIBlocked()) return;
        moveInput = context.ReadValue<Vector2>();
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        if (!CanReadInput() || IsUIBlocked()) return;
        lookInput = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (!CanReadInput() || IsUIBlocked()) return;

        if (context.performed && isGrounded)
        {
            Vector3 currentVelocity = rb.linearVelocity;
            currentVelocity.y = 0f;
            rb.linearVelocity = currentVelocity;

            rb.AddForce(Vector3.up * jumpForce, ForceMode.VelocityChange);
            isGrounded = false;
            animator?.SetBool("isJumping", true);
        }
    }

    public void OnCrouch(InputAction.CallbackContext context)
    {
        if (!CanReadInput() || IsUIBlocked()) return;

        if (context.performed)
        {
            isCrouching = !isCrouching;
            capsule.height = isCrouching ? originalHeight * 0.5f : originalHeight;
            animator?.SetBool("isCrouching", isCrouching);
        }
    }

    public void OnSprint(InputAction.CallbackContext context)
    {
        if (!CanReadInput() || IsUIBlocked()) return;

        if (context.performed)
            isSprinting = true;
        if (context.canceled)
            isSprinting = false;
    }

    public void OnGather(InputAction.CallbackContext context)
    {
        if (!CanReadInput() || IsUIBlocked()) return;

        if (context.performed)
        {
            isGatheringHeld = true;
            toolHarvestTimer = 0f;
            animator?.SetBool("isGathering", true);
            TryHarvestNearbyResource();
        }
        else if (context.canceled)
        {
            isGatheringHeld = false;
            animator?.SetBool("isGathering", false);
        }
    }

    // --- HAND PICKUP ---
    public void OnPickUp(InputAction.CallbackContext context)
    {
        if (!CanReadInput() || IsUIBlocked()) return;

        if (context.performed)
        {
            isPickingUpHeld = true;
            pickupTimer = 0f; // Timer zurücksetzen
            animator?.SetBool("isPickingUp", true);
            TryPickupNearbyResource(); // erster Harvest sofort
        }
        else if (context.canceled)
        {
            isPickingUpHeld = false;
            animator?.SetBool("isPickingUp", false);
        }
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        if (!CanReadInput() || IsUIBlocked()) return;

        if (context.performed)
        {
            if (interactor != null)
            {
                Debug.Log("🟢 Interact gedrückt – leite an PlayerInteractor weiter");
                interactor.PerformInteract();
            }
        }
    }

    public void OnAlternate(InputAction.CallbackContext context)
    {
        if (!CanReadInput() || IsUIBlocked()) return;

        if (context.performed)
        {
            if (interactor != null)
            {
                Debug.Log("🟡 Alternate gedrückt – leite an PlayerInteractor weiter");
                interactor.PerformAlternate();
            }
        }
    }

    private void Update()
    {
        if (!CanReadInput()) return;
        // --- Eingaben komplett blockieren, wenn UI offen ---
        if (IsUIBlocked())
        {
            moveInput = Vector2.zero;
            lookInput = Vector2.zero;
            isSprinting = false;
            return;
        }

        // --- Wiederholtes Harvesten beim Halten von E ---
        if (isPickingUpHeld)
        {
            pickupTimer += Time.deltaTime;

            if (pickupTimer >= pickupInterval)
            {
                pickupTimer = 0f;
                TryPickupNearbyResource();
            }
        }

        if (isGatheringHeld)
        {
            toolHarvestTimer += Time.deltaTime;

            if (toolHarvestTimer >= toolHarvestInterval)
            {
                toolHarvestTimer = 0f;
                TryHarvestNearbyResource();
            }
        }
    }

    // --- Harvest Logik ---
    private void TryHarvestNearbyResource()
    {
        if (equipment == null || equipment.GetEquippedItem() == null)
            return;

        Vector3 origin = cameraTransform != null ? cameraTransform.position : transform.position + Vector3.up;
        Vector3 direction = cameraTransform != null ? cameraTransform.forward : transform.forward;

        int hitCount = Physics.SphereCastNonAlloc(origin, toolHarvestRadius, direction, toolHitBuffer, toolHarvestRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        ResourceNode closestNode = null;
        float closestDistance = float.MaxValue;
        Vector3 closestHitPoint = Vector3.zero;

        for (int i = 0; i < hitCount; i++)
        {
            ResourceNode node = toolHitBuffer[i].collider.GetComponentInParent<ResourceNode>();
            if (node != null &&
                node.IsInHarvestRange(transform.position, 1.15f, toolHitBuffer[i].point) &&
                toolHitBuffer[i].distance < closestDistance)
            {
                closestNode = node;
                closestDistance = toolHitBuffer[i].distance;
                closestHitPoint = toolHitBuffer[i].point;
            }
        }

        if (closestNode != null)
        {
            closestNode.TryHarvest(equipment, inventory, transform.position, 1.15f, closestHitPoint, direction);
            return;
        }
    }

    private void TryPickupNearbyResource()
    {
        float pickupRange = 1.6f;
        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, pickupRange, nearbyResourceBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        for (int i = 0; i < hitCount; i++)
        {
            ResourceNode node = nearbyResourceBuffer[i].GetComponentInParent<ResourceNode>();
            if (node != null && (node.requiredTool == ResourceToolType.Hand || node.requiredTool == ResourceToolType.Any))
            {
                node.InteractByPlayer(inventory);
                return; // Nur einen Node gleichzeitig ernten
            }
        }
    }

    // --- MOVEMENT ---
    private void FixedUpdate()
    {
        if (!CanReadInput()) return;
        if (IsUIBlocked())
        {
            StopHorizontalMovement();
            return;
        }

        float currentSpeed = isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : walkSpeed);
        Vector3 move = (transform.forward * moveInput.y + transform.right * moveInput.x).normalized;
        Vector3 velocity = rb.linearVelocity;
        velocity.x = move.x * currentSpeed;
        velocity.z = move.z * currentSpeed;
        rb.linearVelocity = velocity;

        bool isMoving = move.magnitude > 0.1f;
        animator?.SetBool("isWalking", isMoving && !isSprinting && !isCrouching);
        animator?.SetBool("isRunning", isMoving && isSprinting && !isCrouching);
    }

    private void StopHorizontalMovement()
    {
        Vector3 velocity = rb.linearVelocity;
        velocity.x = 0f;
        velocity.z = 0f;
        rb.linearVelocity = velocity;
    }

    // --- CAMERA ROTATION ---
    private void LateUpdate()
    {
        if (!CanReadInput()) return;
        if (IsUIBlocked()) return;

        float yaw = lookInput.x * lookSensitivity;
        transform.Rotate(Vector3.up * yaw);

        pitchRotation -= lookInput.y * lookSensitivity;
        pitchRotation = Mathf.Clamp(pitchRotation, -85f, 85f);
        cameraTransform.localEulerAngles = new Vector3(pitchRotation, 0f, 0f);
    }

    // --- GROUND CHECK ---
    private void OnCollisionEnter(Collision collision)
    {
        UpdateGroundedFromCollision(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        UpdateGroundedFromCollision(collision);
    }

    private void OnCollisionExit(Collision collision)
    {
        if (isGrounded && rb.linearVelocity.y < -0.1f)
        {
            isGrounded = false;
            animator?.SetBool("isJumping", true);
        }
    }

    private void UpdateGroundedFromCollision(Collision collision)
    {
        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y > 0.7f && rb.linearVelocity.y <= 0.1f)
            {
                isGrounded = true;
                animator?.SetBool("isJumping", false);
                return;
            }
        }
    }

    // 🔹 Prüft global, ob aktuell UI geöffnet ist
    private bool IsUIBlocked()
    {
        if (uiManager == null)
            uiManager = UIInteractionManager.Instance;

        bool panelOpen = uiManager != null && uiManager.IsAnyPanelOpen();
        bool cursorUIOpen = UICursorHandler.OpenUIPanelCount > 0 ||
                            (UICursorHandler.Instance != null && UICursorHandler.Instance.IsCursorActive);

        return panelOpen || cursorUIOpen;
    }

    private bool CanReadInput() => playerContext != null && playerContext.IsConfigured && playerContext.IsLocalOwner;
}
