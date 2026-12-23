using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerClickInteractor : MonoBehaviour
{
    [Header("射線設定")]
    public Camera playerCamera;
    public float interactDistance = 5f;
    public LayerMask interactLayer = ~0;

    void Update()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            // 游標鎖住時，如果場景有 GazeInteractor（中央圓點），由它負責點擊，避免同一下點兩次
            if (Cursor.lockState == CursorLockMode.Locked &&
                FindAnyObjectByType<GazeInteractor>() != null)
                return;

            TryInteract();
        }
    }

    void TryInteract()
    {
        if (playerCamera == null)
            return;

        // 游標被鎖住（遊玩中）：從畫面正中央（準心）發射；
        // 按 Esc 放開游標後：改從滑鼠指標位置發射
        Ray ray;

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            ray = playerCamera.ViewportPointToRay(
                new Vector3(0.5f, 0.5f, 0f)
            );
        }
        else
        {
            ray = playerCamera.ScreenPointToRay(
                Mouse.current.position.ReadValue()
            );
        }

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