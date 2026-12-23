using UnityEngine;
using UnityEngine.InputSystem;

public class VRRaycaster : MonoBehaviour
{
    [Header("射線最大距離")]
    public float rayDistance = 15f;

    [Header("點擊按鍵（可不填）")]
    [Tooltip("可拖入 XRI Right Hand Interaction / Select。若留空，程式會自動使用左右手把的 Trigger。")]
    public InputActionProperty selectAction;

    // 沒有指定 selectAction 時，自動建立的備用按鍵（Quest 左右手 Trigger）
    private InputAction fallbackAction;

    void OnEnable()
    {
        if (selectAction.action != null && selectAction.action.bindings.Count > 0)
        {
            selectAction.action.Enable();
        }
        else
        {
            // 只綁定這支手把自己的 Trigger，避免左右手各有一支 VRRaycaster 時同一次按鍵觸發兩次
            fallbackAction = new InputAction("VRRaycasterSelect", InputActionType.Button);
            fallbackAction.AddBinding(IsLeftHand()
                ? "<XRController>{LeftHand}/triggerPressed"
                : "<XRController>{RightHand}/triggerPressed");
            fallbackAction.Enable();
        }
    }

    void OnDisable()
    {
        if (fallbackAction != null)
        {
            fallbackAction.Disable();
            fallbackAction.Dispose();
            fallbackAction = null;
        }
        else if (selectAction.action != null)
        {
            selectAction.action.Disable();
        }
    }

    // 自己或任一父物件名稱含 "left" 就視為左手，其餘（含找不到時）預設右手
    private bool IsLeftHand()
    {
        for (Transform t = transform; t != null; t = t.parent)
        {
            if (t.name.ToLowerInvariant().Contains("left"))
                return true;
        }

        return false;
    }

    // 手把 Trigger（或 Select 動作）這一幀是否剛被按下
    private bool WasSelectPressed()
    {
        InputAction action = fallbackAction != null ? fallbackAction : selectAction.action;
        return action != null && action.WasPressedThisFrame();
    }

    void Update()
    {
        // 1. 從手把位置朝正前方發射射線
        Ray ray = new Ray(transform.position, transform.forward);
        RaycastHit hit;

        // 2. 在 Scene 視窗畫出一條紅線（射線擊中時會變成綠色）
        bool isHit = Physics.Raycast(ray, out hit, rayDistance, ~0, QueryTriggerInteraction.Collide);
        Debug.DrawRay(transform.position, transform.forward * rayDistance, isHit ? Color.green : Color.red);

        // 3. 按鍵：Quest 手把 Trigger，或在電腦上測試用的空白鍵／滑鼠左鍵
        bool isPressed = WasSelectPressed()
                         || (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                         || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        if (isPressed && isHit)
        {
            Debug.Log($"🎯 射線打中了：{hit.collider.name}");

            // 雙向搜尋：找自己或父物件上的 HazardItem
            HazardItem item = hit.collider.GetComponentInParent<HazardItem>();
            if (item != null)
            {
                Debug.Log($"✅ 成功觸發 HazardItem 腳本：{item.gameObject.name}");
                item.OnInteract();
            }
            else
            {
                // 通用互動物件（例如枕頭、瓦斯開關）
                SimpleInteractable simple = hit.collider.GetComponentInParent<SimpleInteractable>();
                if (simple != null)
                {
                    Debug.Log($"✅ 觸發 SimpleInteractable：{simple.gameObject.name}");
                    simple.OnInteract();
                }
                else
                {
                    Debug.LogWarning($"⚠️ 打中了 {hit.collider.name}，但該物件與其父物件身上【沒有】HazardItem 或 SimpleInteractable 腳本！");
                }
            }
        }
        else if (isPressed)
        {
            Debug.Log("射線沒有打中任何物件（距離不夠或沒對準）。");
        }
    }
}
