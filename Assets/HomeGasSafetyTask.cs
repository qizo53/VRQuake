using UnityEngine;

/// <summary>
/// 家中「震後處置」任務：聞到瓦斯味時，不開燈、不點火，先關閉瓦斯開關。
/// 在 EarthquakeGameManager 進入 Evacuation（撤離）階段後自動出現瓦斯提示。
/// 瓦斯開關與電燈開關都是 SimpleInteractable，事件由 HomeSetup 選單自動綁定。
/// </summary>
public class HomeGasSafetyTask : MonoBehaviour
{
    [Header("關聯物件（可留空，會自動尋找）")]
    public EarthquakeGameManager gameManager;

    [Header("得分")]
    public int score = 0;
    public int correctScore = 10;
    public int wrongPenalty = 5;

    private bool started = false;
    private bool completed = false;

    void Start()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<EarthquakeGameManager>();
    }

    void Update()
    {
        if (started || gameManager == null)
            return;

        if (gameManager.currentStage == EarthquakeGameManager.GameStage.Evacuation)
        {
            started = true;

            SimpleInteractable.ShowMessage(
                "【聞到瓦斯味！】\n" +
                "請做出正確的處置：\n" +
                "1. 關閉瓦斯開關\n" +
                "2. 不開燈、不點火\n" +
                "3. 打開窗戶通風後再離開"
            );
        }
    }

    // 點到瓦斯開關
    public void CloseGasValve()
    {
        if (!started)
        {
            SimpleInteractable.ShowMessage(
                "【任務提示】\n" +
                "地震還沒結束，請先完成掩護，等搖晃停止後再處理瓦斯。"
            );
            return;
        }

        if (completed)
            return;

        completed = true;
        score += correctScore;

        SimpleInteractable.ShowMessage(
            "【正確！】\n" +
            "已關閉瓦斯開關。\n" +
            "接下來請打開窗戶通風，再前往戶外空曠處集合。\n" +
            "得分：" + score
        );
    }

    // 點到電燈開關（錯誤示範）
    public void ToggleLightSwitch()
    {
        if (!started || completed)
        {
            SimpleInteractable.ShowMessage(
                "【提示】\n" +
                "目前不需要開燈。若聞到瓦斯味，請先關閉瓦斯再離開。"
            );
            return;
        }

        score = Mathf.Max(0, score - wrongPenalty);

        SimpleInteractable.ShowMessage(
            "【危險！】\n" +
            "聞到瓦斯味時不能開燈，電器開關產生的火花可能引燃瓦斯。\n" +
            "請先關閉瓦斯開關。\n" +
            "得分：" + score
        );
    }
}
