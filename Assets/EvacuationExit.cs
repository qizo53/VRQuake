using UnityEngine;
using UnityEngine.UI;

// 放在真正空曠、安全的集合區域。玩家走進來,才真正算「逃生成功」。
// 這個屬性會強迫這個物件一定要有 Collider,少掛的話 Unity 會自動幫你補上
[RequireComponent(typeof(Collider))]
public class EvacuationExit : MonoBehaviour
{
    private Text wristText;
    private bool hasEvacuated = false;

    void Start()
    {
        wristText = FindAnyObjectByType<Text>();

        // 保險起見,程式自動確保這個 Collider 一定是 Trigger 模式
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    // 當有東西「走進」這個 Trigger 範圍時,Unity 會自動呼叫這個方法
    private void OnTriggerEnter(Collider other)
    {
        if (hasEvacuated) return;

        // 防呆:必須先完整走過一次「躲避 → 站起來」的流程,才算合法逃生成功。
        // 避免玩家一開始還沒地震,就直接跑來這裡誤觸發成功。
        if (!ShelterTable.hasCompletedShelterDrill)
        {
            if (wristText != null)
            {
                wristText.text = "【提醒】請先完成地震避難演練，再前往逃生出口！";
            }
            Debug.Log("[逃生出口] 玩家還沒完成躲避演練,不算合法逃生。");
            return;
        }

        // 確認碰到的真的是玩家(玩家身上有 CharacterController,場景裡其他東西應該不會有)
        CharacterController cc = other.GetComponent<CharacterController>();
        if (cc == null) return;

        hasEvacuated = true;

        if (wristText != null)
        {
            wristText.text = "<b><color=green>【逃生成功】</color></b>\n恭喜你安全抵達空曠的避難集合區，全部演練順利完成！";
        }

        Debug.Log("[逃生出口] 玩家成功抵達安全集合區，演練全部完成！");

        // 之後如果要接關卡結算畫面、播放音效、統計分數等等,都可以加在這裡
    }
}