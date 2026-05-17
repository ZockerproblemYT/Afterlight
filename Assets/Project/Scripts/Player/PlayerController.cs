using UnityEngine;
using UnityEngine.InputSystem;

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
    [Tooltip("Zeit in Sekunden zwischen zwei Harvest-Vorgängen beim Halten von E")]
    public float pickupInterval = 2.3f;

    private Rigidbody rb;
    private Animator animator;
    private CapsuleCollider capsule;

    private Vector2 moveInput;
    private Vector2 lookInput;
    private bool isGrounded = true;
    private bool isCrouching = false;
    private bool isSprinting = false;
    private bool isPickingUpHeld = false;

    private float pickupTimer = 0f;
    private float originalHeight;
    private float pitchRotation = 0f;

    private UIInteractionManager uiManager; // 🔹 Neue Referenz

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        animator = GetComponentInChildren<Animator>();
        uiManager = UIInteractionManager.Instance;

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (cameraTransform == null)
        {
            Debug.LogError("❌ PlayerController benötigt eine Kamera-Referenz oder eine MainCamera im Scene-Tag.");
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
        if (IsUIBlocked()) return;
        moveInput = context.ReadValue<Vector2>();
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        if (IsUIBlocked()) return;
        lookInput = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (IsUIBlocked()) return;

        if (context.performed && isGrounded)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isGrounded = false;
            animator?.SetBool("isJumping", true);
        }
    }

    public void OnCrouch(InputAction.CallbackContext context)
    {
        if (IsUIBlocked()) return;

        if (context.performed)
        {
            isCrouching = !isCrouching;
            capsule.height = isCrouching ? originalHeight * 0.5f : originalHeight;
            animator?.SetBool("isCrouching", isCrouching);
        }
    }

    public void OnSprint(InputAction.CallbackContext context)
    {
        if (IsUIBlocked()) return;

        if (context.performed)
            isSprinting = true;
        if (context.canceled)
            isSprinting = false;
    }

    public void OnGather(InputAction.CallbackContext context)
    {
        if (IsUIBlocked()) return;

        if (context.performed)
            animator?.SetBool("isGathering", true);
        else if (context.canceled)
            animator?.SetBool("isGathering", false);
    }

    // --- HAND PICKUP ---
    public void OnPickUp(InputAction.CallbackContext context)
    {
        if (IsUIBlocked()) return;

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
        if (IsUIBlocked()) return;

        if (context.performed)
        {
            var interactor = GetComponent<PlayerInteractor>();
            if (interactor != null)
            {
                Debug.Log("🟢 Interact gedrückt – leite an PlayerInteractor weiter");
                interactor.PerformInteract();
            }
        }
    }

    public void OnAlternate(InputAction.CallbackContext context)
    {
        if (IsUIBlocked()) return;

        if (context.performed)
        {
            var interactor = GetComponent<PlayerInteractor>();
            if (interactor != null)
            {
                Debug.Log("🟡 Alternate gedrückt – leite an PlayerInteractor weiter");
                interactor.PerformAlternate();
            }
        }
    }

    private void Update()
    {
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
    }

    // --- Harvest Logik ---
    private void TryPickupNearbyResource()
    {
        float pickupRange = 2.0f;
        Collider[] hits = Physics.OverlapSphere(transform.position, pickupRange);

        foreach (Collider hit in hits)
        {
            ResourceNode node = hit.GetComponent<ResourceNode>();
            if (node != null && (node.requiredTool == ResourceToolType.Hand || node.requiredTool == ResourceToolType.Any))
            {
                var inventory = FindAnyObjectByType<Inventory>();
                node.InteractByPlayer(inventory);
                return; // Nur einen Node gleichzeitig ernten
            }
        }

        Debug.Log("🌿 Kein Busch in Reichweite zum Aufsammeln gefunden.");
    }

    // --- MOVEMENT ---
    private void FixedUpdate()
    {
        if (IsUIBlocked()) return;

        float currentSpeed = isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : walkSpeed);
        Vector3 move = (transform.forward * moveInput.y + transform.right * moveInput.x).normalized;
        rb.MovePosition(rb.position + move * currentSpeed * Time.fixedDeltaTime);

        bool isMoving = move.magnitude > 0.1f;
        animator?.SetBool("isWalking", isMoving && !isSprinting && !isCrouching);
        animator?.SetBool("isRunning", isMoving && isSprinting && !isCrouching);
    }

    // --- CAMERA ROTATION ---
    private void LateUpdate()
    {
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
        if (collision.contacts.Length > 0 && collision.contacts[0].normal.y > 0.7f)
        {
            isGrounded = true;
            animator?.SetBool("isJumping", false);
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
}
