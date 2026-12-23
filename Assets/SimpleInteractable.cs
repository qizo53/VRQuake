using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 通用互動物件：被 VRRaycaster（Quest 手把）或 PlayerClickInteractor（滑鼠）點到時，
/// 顯示提示文字並執行 UnityEvent。不需要修改 HazardItem 的流程即可新增互動物品。
/// </summary>
public class SimpleInteractable : MonoBehaviour
{
    [Header("互動時顯示的提示文字（留空則不顯示）")]
    [TextArea(2, 6)]
    public string message = "";

    [Header("只允許互動一次")]
    public bool onlyOnce = false;

    [Header("互動時要執行的事件")]
    public UnityEvent onInteract;

    private bool used = false;

    public void OnInteract()
    {
        if (onlyOnce && used)
            return;

        used = true;

        if (!string.IsNullOrEmpty(message))
            ShowMessage(message);

        if (onInteract != null)
            onInteract.Invoke();
    }

    // 把文字顯示在任務面板（EarthquakeGameManager.missionText），同時輸出到 Console
    public static void ShowMessage(string text)
    {
        EarthquakeGameManager gm = FindAnyObjectByType<EarthquakeGameManager>();

        if (gm != null && gm.missionText != null)
            gm.missionText.text = text;

        Debug.Log(text);
    }
}
