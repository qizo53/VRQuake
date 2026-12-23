using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerClickInteractor : MonoBehaviour
{
    [Header("射線設定")]
    public Camera playerCamera;
    public float interactDistance = 4f;
    public LayerMask interactLayer = ~0;

    void Update()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryInteract();
        }
    }

    void TryInteract()
    {
        if (playerCamera == null)
            return;

        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        RaycastHit hit;

        if (Physics.Raycast(
            ray,
            out hit,
            interactDistance,
            interactLayer,
            QueryTriggerInteraction.Collide))
        {
            HazardItem item =
                hit.collider.GetComponentInParent<HazardItem>();

            if (item != null)
            {
                item.OnInteract();
            }
            else
            {
                SimpleInteractable simple =
                    hit.collider.GetComponentInParent<SimpleInteractable>();

                if (simple != null)
                    simple.OnInteract();
            }
        }
    }
}