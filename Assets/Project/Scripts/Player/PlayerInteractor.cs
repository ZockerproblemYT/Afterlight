using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Afterlight.Player;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private LayerMask interactMask = ~0;
    [SerializeField] private Transform cameraTransform;

    private IInteractable currentTarget;
    private readonly List<InteractionOption> currentOptions = new();
    private PlayerContext playerContext;
    private GameObject lastHitObject;

    private void Start()
    {
        playerContext = GetComponent<PlayerContext>();
        if (cameraTransform == null && playerContext != null)
            cameraTransform = playerContext.ViewTransform;

        if (playerContext == null || cameraTransform == null)
        {
            Debug.LogError("PlayerInteractor requires its PlayerContext and an explicit view transform.", this);
            enabled = false;
            return;
        }

        Debug.Log("🎮 PlayerInteractor initialisiert (Input kommt über PlayerController).");
    }

    private void Update()
    {
        if (!playerContext.IsConfigured || !playerContext.IsLocalOwner)
            return;
        if (UIInteractionManager.Instance?.IsOpen == true)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
            {
                UIInteractionManager.Instance.CloseAll();
            }

            ClearTargetUI();
            return;
        }

        DetectTarget();
        UpdateUI();

        if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out var hit, interactDistance, interactMask))
            Debug.DrawLine(cameraTransform.position, hit.point, Color.green, 0.05f);
        else
            Debug.DrawLine(cameraTransform.position, cameraTransform.position + cameraTransform.forward * interactDistance, Color.red, 0.05f);

        if (currentOptions.Count > 0)
        {
            foreach (var opt in currentOptions)
            {
                if (Input.GetKeyDown(opt.key))
                {
                    TryActivate(opt.actionId);
                    break;
                }
            }
        }
    }

    private void DetectTarget()
    {
        currentTarget = null;
        currentOptions.Clear();

        if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out var hit, interactDistance, interactMask))
        {
            var hitObj = hit.collider.gameObject;

            if (hitObj != lastHitObject)
            {
                lastHitObject = hitObj;
                Debug.Log($"🎯 Neues Ziel erkannt: {hit.collider.name} (Layer: {LayerMask.LayerToName(hitObj.layer)})");
            }

            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null)
            {
                currentTarget = interactable;

                var options = interactable.GetAvailableInteractions(this);
                if (options != null)
                    currentOptions.AddRange(options);
            }
        }
        else
        {
            if (lastHitObject != null)
            {
                Debug.Log("🔸 Kein Ziel mehr im Fokus.");
                lastHitObject = null;
            }
        }
    }

    private void UpdateUI()
    {
        if (InteractionUI.Instance == null)
            return;

        if (currentOptions.Count > 0)
            InteractionUI.Instance.Show(currentOptions);
        else
            InteractionUI.Instance.Hide();
    }

    private void ClearTargetUI()
    {
        if (currentTarget != null || currentOptions.Count > 0)
        {
            currentTarget = null;
            currentOptions.Clear();
            InteractionUI.Instance?.Hide();
        }
    }

    public void PerformInteract()
    {
        if (UIInteractionManager.Instance?.IsOpen == true)
            return;

        TryActivateOptionForKey(KeyCode.E, "Open");
    }

    public void PerformAlternate()
    {
        if (UIInteractionManager.Instance?.IsOpen == true)
            return;

        TryActivateOptionForKey(KeyCode.F, "Alternate");
    }

    private void TryActivateOptionForKey(KeyCode key, string fallbackActionId)
    {
        if (currentTarget == null)
            DetectTarget();

        foreach (var option in currentOptions)
        {
            if (option.key == key)
            {
                TryActivate(option.actionId);
                return;
            }
        }

        TryActivate(fallbackActionId);
    }

    private void TryActivate(string actionId)
    {
        if (currentTarget == null)
            return;

        try
        {
            currentTarget.OnInteract(this, actionId);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"💥 Fehler bei OnInteract(): {ex.Message}\n{ex.StackTrace}");
        }
    }
}
