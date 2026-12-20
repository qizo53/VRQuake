using UnityEngine;
using UnityEngine.InputSystem; // 確保有引入 InputSystem 處理手把按鍵

public class HazardDetector : MonoBehaviour
{
    // 你的手把按鍵設定
    public InputActionReference triggerAction; 

    // 儲存 XR Origin 的 Transform
    private Transform xrOriginTransform;
    // 設定你想鎖定的安全座標（就是我們調好的課桌椅黃金視角位置）
    private Vector3 lockedPosition = new Vector3(-12.7f, 1.2f, -11.6f);
    private Quaternion lockedRotation = Quaternion.Euler(11.8f, 71.9f, 0.1f);

    void Start()
    {
        // 尋找場景中的 XR Origin
        var origin = GameObject.Find("XR Origin (XR Rig)");
        if (origin != null)
        {
            xrOriginTransform = origin.transform;
            // 遊戲一開始立刻強制定位
            xrOriginTransform.position = lockedPosition;
            xrOriginTransform.rotation = lockedRotation;
        }
    }

    void LateUpdate()
    {
        // 每一幀（Frame）的最後，都強制把玩家拉回這個位置
        // 這樣就算物理引擎想把你推開或拉下去，也會瞬間被程式碼拉回來！
        if (xrOriginTransform != null)
        {
            xrOriginTransform.position = lockedPosition;
        }
    }

    private void OnEnable()
    {
        if (triggerAction != null && triggerAction.action != null)
        {
            triggerAction.action.Enable();
            triggerAction.action.performed += OnTriggerPressed;
        }
    }

    private void OnDisable()
    {
        if (triggerAction != null && triggerAction.action != null)
        {
            triggerAction.action.performed -= OnTriggerPressed;
            triggerAction.action.Disable();
        }
    }

    private void OnTriggerPressed(InputAction.CallbackContext context)
    {
        // 這裡放你原本按 Trigger 要觸發的雷射光偵測程式碼
        Debug.Log("按下了 Trigger！");
    }
    
    void Update()
{
    // 如果在電腦上按下右鍵或左鍵點擊
    if (Input.GetMouseButtonDown(0)) 
    {
        // 從相機發射一條滑鼠位置的射線
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            // 如果點擊到掛有 HazardItem 的物件
            HazardItem hazard = hit.collider.GetComponent<HazardItem>();
            if (hazard != null)
            {
                Debug.Log("點擊到危險因子: " + hazard.name);
                // 在這裡更新你的 WristCanvas 文字！
                // 例如: yourText.text = hazard.GetWarningMessage();
            }
        }
    }
}
}