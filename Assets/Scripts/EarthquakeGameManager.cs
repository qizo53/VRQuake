
using UnityEngine;
using TMPro;
using System.Collections;

public class EarthquakeGameManager : MonoBehaviour
{
    public enum GameStage
    {
        FindHazards,
        CollectBag,
        Earthquake,
        Shelter,
        Evacuation,
        Completed
    }

    [Header("目前遊戲階段")]
    public GameStage currentStage = GameStage.FindHazards;

    [Header("任務數量")]
    public int totalHazards = 4;
    public int totalBagItems = 5;

    private int foundHazards = 0;
    private int collectedBagItems = 0;

    [Header("UI")]
    public TMP_Text missionText;

    [Header("地震設定")]
    public Transform cameraContainer;
    public Transform environmentContainer;
    public float earthquakeDuration = 15f;
    public float cameraMagnitude = 0.25f;
    public float environmentMagnitude = 0.35f;

    [Header("玩家設定")]
    public Transform playerRoot;
    public Transform shelterPoint;
    public Transform safeZonePoint;

    private bool earthquakeFinished = false;
    private bool isShaking = false;
    private bool hasSheltered = false;

    void Start()
    {
        HazardItem.isEarthquakeHappening = false;

        ShowMessage(
            "【家庭防災任務開始】\n" +
            "請觀察家中的環境，找出 4 處地震危險物品！"
        );
    }

    void ShowMessage(string message)
    {
        if (missionText != null)
            missionText.text = message;

        Debug.Log(message);
    }

    // 第一階段：尋找危險物品
    public void FoundHazard(HazardItem item)
    {
        if (currentStage != GameStage.FindHazards)
            return;

        item.MarkFound();
        foundHazards++;

        if (foundHazards >= totalHazards)
        {
            currentStage = GameStage.CollectBag;

            ShowMessage(
                "【危險物品搜尋完成】\n" +
                "成功找出 4 處危險！\n" +
                "接下來請找出 5 個緊急避難包物品！"
            );
        }
        else
        {
            ShowMessage(
                item.GetInformation() +
                "\n\n已找到危險物品：" +
                foundHazards + "/" + totalHazards
            );
        }
    }

    // 第二階段：收集避難包
    public void CollectBagItem(HazardItem item)
    {
        if (currentStage != GameStage.CollectBag)
        {
            ShowMessage(
                "【任務提示】\n" +
                "請先完成 4 個居家危險物品的搜尋！"
            );
            return;
        }

        item.MarkFound();
        collectedBagItems++;

        if (collectedBagItems >= totalBagItems)
        {
            currentStage = GameStage.Earthquake;

            ShowMessage(
                "【緊急警報】\n" +
                "避難包物品收集完成！\n" +
                "地震即將開始，請做好避難準備！"
            );

            StartCoroutine(StartEarthquakeAfterDelay());
        }
        else
        {
            ShowMessage(
                item.GetInformation() +
                "\n\n避難包收集進度：" +
                collectedBagItems + "/" + totalBagItems
            );
        }
    }

    IEnumerator StartEarthquakeAfterDelay()
    {
        yield return new WaitForSeconds(2f);

        StartEarthquake();
    }

    // 第三階段：地震開始
    void StartEarthquake()
    {
        currentStage = GameStage.Shelter;

        HazardItem.isEarthquakeHappening = true;

        ShowMessage(
            "【地震發生！】\n" +
            "請保持冷靜，立即尋找堅固桌子！\n" +
            "執行：趴下、掩護、穩住！"
        );

        if (!isShaking)
            StartCoroutine(EarthquakeShake());
    }

    IEnumerator EarthquakeShake()
    {
        isShaking = true;

        Vector3 cameraOriginal =
            cameraContainer != null ?
            cameraContainer.localPosition : Vector3.zero;

        Vector3 environmentOriginal =
            environmentContainer != null ?
            environmentContainer.localPosition : Vector3.zero;

        float elapsed = 0f;

        while (elapsed < earthquakeDuration)
        {
            if (cameraContainer != null)
            {
                cameraContainer.localPosition =
                    cameraOriginal +
                    Random.insideUnitSphere * cameraMagnitude;
            }

            if (environmentContainer != null)
            {
                environmentContainer.localPosition =
                    environmentOriginal +
                    Random.insideUnitSphere * environmentMagnitude;
            }

            elapsed += Time.deltaTime;

            yield return null;
        }

        if (cameraContainer != null)
            cameraContainer.localPosition = cameraOriginal;

        if (environmentContainer != null)
            environmentContainer.localPosition = environmentOriginal;

        isShaking = false;
        earthquakeFinished = true;

        HazardItem.isEarthquakeHappening = false;

        // 只有完成桌下避難，才能進入撤離階段
        if (hasSheltered)
        {
            OpenEvacuationStage();
        }
        else
        {
            ShowMessage(
                "【主震結束】\n" +
                "請先找到堅固桌子完成掩護！\n" +
                "完成避難後，再前往戶外空曠處。"
            );
        }
    }

    // 第四階段：進入桌下避難
    public void EnterShelter(HazardItem item)
    {
        if (currentStage != GameStage.Shelter)
            return;

        if (shelterPoint == null || playerRoot == null)
        {
            ShowMessage(
                "請先設定 ShelterPoint 和 Player Root！"
            );
            return;
        }

        item.MarkFound();

        // 記錄玩家已完成桌下避難
        hasSheltered = true;

        // 將玩家移動到桌下預先設定的避難位置
        CharacterController controller =
            playerRoot.GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        playerRoot.position = shelterPoint.position;
        playerRoot.rotation = shelterPoint.rotation;

        if (controller != null)
            controller.enabled = true;

        ShowMessage(
            "【成功進入掩護位置】\n" +
            "請趴下、掩護、穩住！\n" +
            "保護頭部與頸部，等待搖晃停止。"
        );

        // 如果主震已經結束，完成掩護後直接開放撤離
        if (earthquakeFinished)
        {
            OpenEvacuationStage();
        }
    }

    // 開放撤離階段
    void OpenEvacuationStage()
    {
        currentStage = GameStage.Evacuation;

        ShowMessage(
            "【主震結束】\n" +
            "請保持警覺，注意餘震及掉落物。\n" +
            "現在請沿安全路線移動至戶外空曠處！"
        );
    }

    // 第五階段：到達戶外安全區
    public void ReachSafeZone(HazardItem item)
    {
        if (currentStage != GameStage.Evacuation)
            return;

        item.MarkFound();

        currentStage = GameStage.Completed;

        ShowMessage(
            "【防災任務完成！】\n" +
            "你已成功完成居家危險辨識、避難包準備、" +
            "地震掩護及戶外撤離！\n" +
            "恭喜完成家庭地震防災訓練！"
        );
    }
}
