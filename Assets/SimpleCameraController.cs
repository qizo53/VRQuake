using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[RequireComponent(typeof(CharacterController))]
public class SimpleCameraController : MonoBehaviour
{
    [Header("移動與視角設定")]
    public float moveSpeed = 5f;        
    public float mouseSensitivity = 0.1f; 

    [Header("UI 串接設定")]
    public TextMeshProUGUI wristText; 

    [Header("觸控操作設定(手機用,留空的話只會用鍵盤滑鼠)")]
    [Tooltip("螢幕上的虛擬搖桿,拖進去之後手機才能用觸控移動")]
    public VirtualJoystick moveJoystick;
    [Tooltip("螢幕上偵測滑動轉視角的區域,拖進去之後手機才能用觸控轉視角")]
    public TouchLookArea lookArea;
    [Tooltip("觸控轉視角的靈敏度,跟滑鼠靈敏度分開設定,因為手機螢幕的像素單位跟滑鼠不一樣")]
    public float touchLookSensitivity = 0.2f;

    [Header("重力設定(目前停用,場景沒有地板碰撞體,先維持鎖高度模式)")]
    [Tooltip("重力加速度,負值代表往下(目前沒有使用)")]
    public float gravity = -9.81f;

    private float rotationX = 0f;
    private float rotationY = 0f;
    private CharacterController characterController;
    private Camera cam;
    private float startY; // 記錄你出生時的絕對高度

    /// <summary>
    /// 把「鎖定高度」的基準點更新成目前的實際高度。
    /// 用途:像躲桌子這種會暫時把玩家移到別的高度、再把這支腳本重新啟用的情境,
    /// 如果不呼叫這個方法,腳本重新啟用後,下一幀就會把你「唰」一聲拉回舊的 startY,
    /// 造成很突兀的瞬間跳動。外部腳本應該在重新啟用這支腳本「之前」呼叫這個方法。
    /// </summary>
    public void SyncHeightLock()
    {
        startY = transform.position.y;
    }

    /// <summary>
    /// 直接指定「鎖定高度」要用的數值。
    /// 用途:樓梯這種場景沒有碰撞體、無法用物理判斷高度的情境,
    /// 外部腳本(例如 StairwayHeightZone)可以持續呼叫這個方法,
    /// 動態告訴這支腳本「現在應該鎖在哪個高度」,做出爬樓梯的效果。
    /// </summary>
    public void SetLockedHeight(float y)
    {
        startY = y;
    }

    /// <summary>
    /// 保留這個方法只是為了跟其他腳本(DoorTeleportPoint 等)相容,
    /// 目前沒有套用重力,所以呼叫這個方法不會有實質效果。
    /// </summary>
    public void ResetVerticalVelocity()
    {
        // 目前鎖高度模式沒有垂直速度可以重置,故意留空
    }

    void Start()
    {
        if (!Application.isPlaying) return;

        characterController = GetComponent<CharacterController>();
        cam = GetComponent<Camera>();

        // 記錄初始高度，用來強制鎖定 Y 軸
        startY = transform.position.y;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        rotationX = transform.localEulerAngles.y;
        rotationY = -transform.localEulerAngles.x;

        if (wristText != null)
        {
            wristText.text = "電腦:WASD 移動、按住滑鼠右鍵轉視角、左鍵點擊物品\n手機:左下搖桿移動、右側滑動轉視角、點擊物品";
        }
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        // 1. 視角旋轉:滑鼠右鍵拖曳(電腦) 或 觸控滑動區域(手機)
        float lookX = 0f;
        float lookY = 0f;

        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            lookX = Mouse.current.delta.x.ReadValue() * mouseSensitivity;
            lookY = Mouse.current.delta.y.ReadValue() * mouseSensitivity;
        }

        if (lookArea != null)
        {
            Vector2 touchDelta = lookArea.ConsumeDelta();
            if (touchDelta.sqrMagnitude > 0.0001f)
            {
                lookX += touchDelta.x * touchLookSensitivity;
                lookY += touchDelta.y * touchLookSensitivity;
            }
        }

        if (lookX != 0f || lookY != 0f)
        {
            rotationX += lookX;
            rotationY += lookY;
            rotationY = Mathf.Clamp(rotationY, -85f, 85f);

            transform.localRotation = Quaternion.Euler(-rotationY, rotationX, 0f);
        }

        // 2. 移動:鍵盤 WASD(電腦) 或 虛擬搖桿(手機)
        if (characterController != null)
        {
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;

            // 確保移動方向完全水平
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            Vector3 moveDirection = Vector3.zero;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed) moveDirection += forward;
                if (Keyboard.current.sKey.isPressed) moveDirection -= forward;
                if (Keyboard.current.aKey.isPressed) moveDirection -= right;
                if (Keyboard.current.dKey.isPressed) moveDirection += right;
            }

            if (moveJoystick != null && moveJoystick.Input.sqrMagnitude > 0.01f)
            {
                Vector2 joy = moveJoystick.Input;
                // 搖桿的 Y 軸(上下)對應「前後」,X 軸(左右)對應「左右平移」
                moveDirection += forward * joy.y;
                moveDirection += right * joy.x;
            }

            if (moveDirection.sqrMagnitude > 0.001f)
            {
                // 執行碰撞移動(搖桿的輸入本身已經是 -1~1 的類比值,直接用 magnitude 當作速度比例,不要再 normalize 抹平)
                float inputMagnitude = Mathf.Clamp01(moveDirection.magnitude);
                characterController.Move(moveDirection.normalized * moveSpeed * inputMagnitude * Time.deltaTime);
            }

            // 【終極防護：強制鎖死高度】
            // 場景目前沒有地板碰撞體,套用重力會一直往下掉,所以先維持這個鎖高度的做法。
            // 暫時關閉 Controller 以允許直接修改座標，重設 Y 軸後重新開啟
            characterController.enabled = false;
            Vector3 currentPos = transform.position;
            currentPos.y = startY; 
            transform.position = currentPos;
            characterController.enabled = true;
        }

        // 3. 點擊測試:滑鼠左鍵(電腦) 或 螢幕點擊(手機)
        // 如果這次點擊是點在 UI 上(搖桿、視角滑動區、按鈕等),就不要觸發世界場景的點擊測試,
        // 不然在手機上點搖桿也會不小心誤觸發點擊物品的邏輯。
        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) return;

            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            ExecuteClickTest();
        }
    }

    private void ExecuteClickTest()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null) return;
        if (Pointer.current == null) return;

        Vector2 mousePosition = Pointer.current.position.ReadValue();
        Ray ray = cam.ScreenPointToRay(mousePosition); 
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 50f))
        {
            GameObject hitObject = hit.collider.gameObject;
            if (hitObject == null) return;

            Debug.Log("【射線成功撞擊】打中的物件名字叫: " + hitObject.name);

            HazardItem hazard = hitObject.GetComponentInParent<HazardItem>() ?? hitObject.GetComponent<HazardItem>();
            
            if (hazard != null)
            {
                Debug.Log("成功找到 HazardItem 腳本！");
                if (wristText != null)
                {
                    wristText.text = "【警告】" + hitObject.name + "\n未貼防爆膜的玻璃窗，地震時極易碎裂造成割傷！";
                }
            }
            else
            {
                Debug.Log("射中了物件「" + hitObject.name + "」，但它身上沒有掛載 HazardItem 腳本。");
            }
        }
    }
}