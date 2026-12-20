using UnityEngine;
using UnityEngine.EventSystems;

// 手機用的視角滑動偵測(通常放在螢幕右半邊,一個透明的全螢幕範圍)。
// 手指在這個範圍內拖曳,SimpleCameraController 就會拿這個位移量來轉動視角。
public class TouchLookArea : MonoBehaviour, IDragHandler
{
    // 這一幀的滑動位移量,SimpleCameraController 讀取後要自己歸零(或呼叫 ConsumeDelta())
    public Vector2 LookDelta { get; private set; } = Vector2.zero;

    public void OnDrag(PointerEventData eventData)
    {
        LookDelta += eventData.delta;
    }

    /// <summary>
    /// 讀取並清空目前累積的滑動位移量。SimpleCameraController 每幀呼叫一次。
    /// </summary>
    public Vector2 ConsumeDelta()
    {
        Vector2 delta = LookDelta;
        LookDelta = Vector2.zero;
        return delta;
    }
}