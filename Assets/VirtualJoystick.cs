using UnityEngine;
using UnityEngine.EventSystems;

// 手機用的虛擬搖桿(通常放在螢幕左半邊)。
// 用 Unity UI 內建的事件介面(IPointerDown/Drag/Up)接觸控,滑鼠在編輯器測試時也一樣能用。
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("搖桿元件")]
    [Tooltip("搖桿的底盤(背景圓圈),決定搖桿可以移動的範圍")]
    [SerializeField] private RectTransform background;
    [Tooltip("搖桿的把手(會跟著手指移動的那個圓點)")]
    [SerializeField] private RectTransform handle;

    [Header("搖桿設定")]
    [Tooltip("把手可以離開中心多遠(像素),超過這個距離視為輸入拉滿(1.0)")]
    [SerializeField] private float maxHandleDistance = 100f;

    // 目前的輸入方向,X = 左右(-1~1),Y = 前後(-1~1)。外部腳本(SimpleCameraController)讀取這個值。
    public Vector2 Input { get; private set; } = Vector2.zero;

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (background == null || handle == null) return;

        // 把螢幕座標轉換成相對於搖桿底盤中心的本地座標
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            background, eventData.position, eventData.pressEventCamera, out localPoint);

        Vector2 clamped = Vector2.ClampMagnitude(localPoint, maxHandleDistance);
        handle.anchoredPosition = clamped;

        Input = clamped / maxHandleDistance; // 正規化成 -1 ~ 1
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // 放開手指,搖桿歸位、輸入歸零
        Input = Vector2.zero;
        if (handle != null) handle.anchoredPosition = Vector2.zero;
    }
}