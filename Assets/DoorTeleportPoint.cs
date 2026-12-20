using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// 傳送玩家通過壞掉的門口碰撞,傳送完成同時就算「逃生成功」。
// 這個屬性會強迫這個物件一定要有 Collider,少掛的話 Unity 會自動幫你補上
[RequireComponent(typeof(Collider))]
public class DoorTeleportPoint : MonoBehaviour
{
    [Header("傳送設定")]
    [Tooltip("玩家觸發後,要被傳送到的位置(建議放在門外空地上)")]
    [SerializeField] private Transform teleportDestination;

    [Header("轉場效果設定")]
    [Tooltip("全螢幕黑色圖片的 CanvasGroup,用來做淡出淡入。沒指定的話會直接瞬間傳送,沒有轉場效果。")]
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [Tooltip("淡出/淡入各自要花多少秒")]
    [SerializeField] private float fadeDuration = 0.5f;
    [Tooltip("畫面全黑之後,要停留多久才開始淡入(可以讓玩家有「已經移動到新地方」的錯覺)")]
    [SerializeField] private float holdBlackDuration = 0.2f;

    private Text wristText;
    private bool hasTeleported = false;

    void Start()
    {
        wristText = FindAnyObjectByType<Text>();

        // 保險起見,程式自動確保這個 Collider 一定是 Trigger 模式
        // (就算你在 Inspector 忘記勾 Is Trigger,執行時也會自動幫你勾上)
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        // 一開始畫面不該是黑的,確保透明度歸零
        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
        }
    }

    // 當有東西「走進」這個 Trigger 範圍時,Unity 會自動呼叫這個方法
    private void OnTriggerEnter(Collider other)
    {
        if (hasTeleported) return;

        // 🛡️ 防呆:必須先完整走過一次「躲避 → 站起來」的流程,才算合法逃生成功。
        // 避免玩家一開始還沒地震,就直接跑來這裡誤觸發成功。
        if (!ShelterTable.hasCompletedShelterDrill)
        {
            if (wristText != null)
            {
                wristText.text = "【⚠️ 提醒】請先完成地震避難演練，再前往逃生出口！";
            }
            Debug.Log("[逃生出口] 玩家還沒完成躲避演練,不算合法逃生。");
            return;
        }

        // 確認碰到的真的是玩家(玩家身上有 CharacterController,場景裡其他東西應該不會有)
        CharacterController cc = other.GetComponent<CharacterController>();
        if (cc == null) return;

        hasTeleported = true;

        StartCoroutine(TeleportWithFade(other.transform, cc));
    }

    private IEnumerator TeleportWithFade(Transform playerTransform, CharacterController cc)
    {
        // 沒有指定淡黑用的 CanvasGroup 時,直接瞬間傳送,不做轉場
        if (fadeCanvasGroup == null)
        {
            DoTeleport(playerTransform, cc);
            ShowSuccessMessage();
            yield break;
        }

        // 1️⃣ 淡出:畫面漸漸變黑
        yield return StartCoroutine(FadeCanvas(0f, 1f));

        // 2️⃣ 畫面全黑時,趁玩家看不到畫面的時候偷偷把人傳送過去
        DoTeleport(playerTransform, cc);

        // 3️⃣ 黑畫面停留一下,製造「已經移動過去」的感覺
        yield return new WaitForSeconds(holdBlackDuration);

        // 4️⃣ 淡入:畫面漸漸恢復,玩家發現自己已經在門外了
        yield return StartCoroutine(FadeCanvas(1f, 0f));

        // 5️⃣ 畫面完全恢復、玩家親眼看到自己在外面之後,才顯示「逃生成功」
        ShowSuccessMessage();
    }

    private void DoTeleport(Transform playerTransform, CharacterController cc)
    {
        if (teleportDestination == null) return;

        // 傳送前先暫時關閉 CharacterController,才能直接改 Transform.position,
        // 不然 CharacterController 會用碰撞去擋這個瞬間移動。
        bool ccWasEnabled = cc.enabled;
        cc.enabled = false;
        playerTransform.position = teleportDestination.position;
        cc.enabled = ccWasEnabled;

        // 傳送前累積的垂直速度(如果之後又改回重力模式)要歸零,避免傳送完瞬間飛出去或往下墜
        SimpleCameraController camController = playerTransform.GetComponent<SimpleCameraController>();
        if (camController != null)
        {
            camController.ResetVerticalVelocity();

            // 🔧 關鍵:同步「鎖定高度」的基準點成傳送後的新高度,
            // 不然 SimpleCameraController 下一幀會把你拉回傳送前(出生時)的舊高度,造成飛天的錯覺。
            camController.SyncHeightLock();
        }
    }

    private void ShowSuccessMessage()
    {
        if (wristText != null)
        {
            wristText.text = "<b><color=green>【🎉 逃生成功】</color></b>\n恭喜你安全抵達避難出口，全部演練順利完成！";
        }

        Debug.Log("✅ [逃生出口] 玩家成功抵達逃生出口，演練全部完成！");

        // 📝 逃到外面之後,接著跳出「震後逃生路線注意事項」的是非題測驗
        EvacuationQuiz quiz = FindAnyObjectByType<EvacuationQuiz>();
        if (quiz != null)
        {
            quiz.StartQuiz();
        }
        else
        {
            Debug.LogWarning("[逃生出口] 場景裡找不到 EvacuationQuiz,略過測驗。");
        }

        // 之後如果要接關卡結算畫面、播放音效、統計分數等等,都可以加在這裡
    }

    /// <summary>
    /// 把 fadeCanvasGroup 的透明度從 from 平滑變化到 to,花費 fadeDuration 秒。
    /// </summary>
    private IEnumerator FadeCanvas(float from, float to)
    {
        float elapsed = 0f;
        fadeCanvasGroup.blocksRaycasts = true; // 淡黑期間擋掉滑鼠點擊,避免玩家在轉場中亂點

        while (elapsed < fadeDuration)
        {
            fadeCanvasGroup.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        fadeCanvasGroup.alpha = to;

        // 淡入完成(畫面變回透明)之後,才把攔截點擊的功能關掉,恢復正常操作
        if (Mathf.Approximately(to, 0f))
        {
            fadeCanvasGroup.blocksRaycasts = false;
        }
    }
}