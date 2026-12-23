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
            fallbackAction = new InputAction("VRRaycasterSelect", InputActionType.Button);
            fallbackAction.AddBinding("<XRController>{RightHand}/triggerPressed");
            fallbackAction.AddBinding("<XRController>{LeftHand}/triggerPressed");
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
                Debug.LogWarning($"⚠️ 打中了 {hit.collider.name}，但該物件與其父物件身上【沒有】HazardItem 腳本！");
            }
        }
        else if (isPressed)
        {
            Debug.Log("射線沒有打中任何物件（距離不夠或沒對準）。");
        }
    }
}
