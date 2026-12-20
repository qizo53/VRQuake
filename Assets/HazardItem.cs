
using UnityEngine;

public class HazardItem : MonoBehaviour
{
    // 提供其他舊腳本判斷目前是否正在地震
    public static bool isEarthquakeHappening = false;

    public enum ItemType
    {
        Hazard,
        DisappearOnObstacle,
        ShelterBag,
        Shelter,
        Exit
    }

    [Header("物品類型")]
    public ItemType itemType = ItemType.Hazard;

    [Header("物品資訊")]
    public string hazardName = "危險物品";

    [TextArea(3, 8)]
    public string hazardDescription = "請輸入物品說明。";

    [TextArea(2, 5)]
    public string improvement = "請輸入改善方式。";

    [Header("是否已互動")]
    public bool isFound = false;

    private EarthquakeGameManager gameManager;

    void Start()
    {
        gameManager =
            FindAnyObjectByType<EarthquakeGameManager>();

        if (gameManager == null)
        {
            Debug.LogError("找不到 EarthquakeGameManager！");
        }
    }

    // PC 與 VR 共用的互動入口
    public void OnInteract()
    {
        if (isFound || gameManager == null)
            return;

        switch (itemType)
        {
            case ItemType.Hazard:
            case ItemType.DisappearOnObstacle:
                gameManager.FoundHazard(this);
                break;

            case ItemType.ShelterBag:
                gameManager.CollectBagItem(this);
                break;

            case ItemType.Shelter:
                gameManager.EnterShelter(this);
                break;

            case ItemType.Exit:
                gameManager.ReachSafeZone(this);
                break;
        }
    }

    public string GetInformation()
    {
        return
            "【" + hazardName + "】\n" +
            hazardDescription +
            "\n\n【改善方式】\n" +
            improvement;
    }

    public void MarkFound()
    {
        isFound = true;

        if (itemType == ItemType.DisappearOnObstacle ||
            itemType == ItemType.ShelterBag)
        {
            gameObject.SetActive(false);
        }
    }
}
