using UnityEngine;

// 監控地震狀態,地震開始時播放警報聲,結束時停止。
// 只需要在場景裡放一份(建議掛在 EarthquakeContainer 之類的管理物件上),
// 不要掛在每張桌子的 ShelterTable 上,不然多張桌子同時偵測會導致警報聲重複播放疊在一起。
[RequireComponent(typeof(AudioSource))]
public class EarthquakeAlarm : MonoBehaviour
{
    [Header("警報音效設定")]
    [Tooltip("地震發生時要播放的警報聲音檔")]
    [SerializeField] private AudioClip alarmClip;
    [Tooltip("警報聲要不要循環播放(地震通常會搖一段時間,建議勾選)")]
    [SerializeField] private bool loopAlarm = true;
    [Tooltip("音量大小,0~1")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.8f;

    private AudioSource audioSource;
    private bool wasEarthquakeHappening = false;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.clip = alarmClip;
        audioSource.loop = loopAlarm;
        audioSource.volume = volume;
        audioSource.playOnAwake = false;
    }

    void Update()
    {
        bool isHappening = HazardItem.isEarthquakeHappening;

        // 用「這一幀」跟「上一幀」的狀態比對,只在狀態剛切換的那一瞬間動作一次,
        // 不會每一幀都呼叫 Play()(不然會一直重新播放、聲音卡頓)。
        if (isHappening && !wasEarthquakeHappening)
        {
            // 地震剛開始,播放警報聲
            if (audioSource != null && alarmClip != null)
            {
                audioSource.Play();
            }
        }
        else if (!isHappening && wasEarthquakeHappening)
        {
            // 地震剛結束,停止警報聲
            if (audioSource != null)
            {
                audioSource.Stop();
            }
        }

        wasEarthquakeHappening = isHappening;
    }
}