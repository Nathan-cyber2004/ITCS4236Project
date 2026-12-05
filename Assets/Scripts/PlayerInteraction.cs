using UnityEngine;
using TMPro;

public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private float range = 5f;
    [SerializeField] private float interactionRadius = 0.08f;
    [SerializeField] private LayerMask layerMask;
    [SerializeField] private TMP_Text interactionText;
    private Camera mainCamera;

    void Start()
    {
        mainCamera = Camera.main;
    }

    void Update()
    {
        HandleRayCast();
    }

    private void HandleRayCast()
    {
        RaycastHit hit;
        if (!Physics.SphereCast(
            mainCamera.transform.position,
            Mathf.Max(0f, interactionRadius),
            mainCamera.transform.forward,
            out hit,
            range,
            layerMask,
            QueryTriggerInteraction.Collide))
        {
            interactionText.text = "";
            return;
        }

        KeyManager keyManager = KeyManager.Instance;
        if (keyManager != null && keyManager.IsKey(hit.transform))
        {
            interactionText.text = "[E] to collect key";
            if (Input.GetKeyDown(KeyCode.E))
            {
                keyManager.CollectKey(hit.transform);
                interactionText.text = "";
            }

            return;
        }

        if (!hit.collider.TryGetComponent(out IInteractable interactable))
        {
            interactionText.text = "";
            return;
        }

        interactionText.text = interactable.InteractionText;
        if (Input.GetKeyDown(KeyCode.E))
        {
            interactable.Interact();
        }
    }
}
