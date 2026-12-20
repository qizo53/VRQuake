using UnityEngine;
using UnityEngine.InputSystem; // 必須引用 InputSystem

public class VRMenuController : MonoBehaviour
{
    [Header("UI Canvas 設定")]
    [Tooltip("請拖入要開啟/關閉的 UI Canvas 或選單 Panel")]
    public GameObject menuCanvas;

    [Header("Input Action 按鍵設定")]
    [Tooltip("選擇觸發選單的按鍵動作（例如 XRI Right Hand / Menu 或 Primary Button）")]
    public InputActionProperty menuToggleAction;

    private void OnEnable()
    {
        // 啟用按鍵事件監聽
        menuToggleAction.action.Enable();
        menuToggleAction.action.performed += OnToggleMenu;
    }

    private void OnDisable()
    {
        // 取消按鍵事件監聽
        menuToggleAction.action.performed -= OnToggleMenu;
        menuToggleAction.action.Disable();
    }

    // 按下指定按鍵時觸發
    private void OnToggleMenu(InputAction.CallbackContext context)
    {
        if (menuCanvas != null)
        {
            // 切換 UI Canvas 的顯示狀態 (Active / Inactive)
            bool isActive = menuCanvas.activeSelf;
            menuCanvas.SetActive(!isActive);
        }
    }
}