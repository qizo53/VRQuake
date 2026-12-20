using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EmergencyBag : MonoBehaviour
{
    [Header("任務設定")]
    [SerializeField] private int requiredItemCount = 5; // 需要收集的物資數量
    [SerializeField] private List<string> validItemTags = new List<string> { "SurvivalItem" }; // 允許放入的 Tag

    [Header("事件回饋")]
    public UnityEvent<int, int> onItemCollected; // 參數：(目前數量, 目標數量) - 可連動 UI
    public UnityEvent onBagCompleted; // 收集完成時觸發

    private HashSet<GameObject> collectedItems = new HashSet<GameObject>();

    private void OnTriggerEnter(Collider other)
    {
        // 檢查進入的物品 Tag 是否正確，且尚未被收集過
        if (IsValidItem(other.gameObject) && !collectedItems.Contains(other.gameObject))
        {
            collectedItems.Add(other.gameObject);
            
            // 播放放入成功的音效，或將物品隱藏（模擬收進包包）
            other.gameObject.SetActive(false); 

            onItemCollected?.Invoke(collectedItems.Count, requiredItemCount);

            // 檢查是否集滿
            if (collectedItems.Count >= requiredItemCount)
            {
                CompleteTask();
            }
        }
    }

    private bool IsValidItem(GameObject obj)
    {
        foreach (string tag in validItemTags)
        {
            if (obj.CompareTag(tag)) return true;
        }
        return false;
    }

    private void CompleteTask()
    {
        Debug.Log("避難包準備完成！");
        onBagCompleted?.Invoke();
    }
}