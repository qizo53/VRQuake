using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Unity.XR.CoreUtils;
using System.Collections;
using System.Collections.Generic;

// VR 版的躲避地震腳本。玩家用手把指向桌子、按板機觸發躲藏,
// 會把整個 XR Origin(玩家的身體)傳送到桌子底下,玩家自己實際蹲下來模擬躲藏動作。
// 掛這支腳本的物件,身上要有 Collider(桌子的碰撞範圍)。
[RequireComponent(typeof(Collider))]
public class ShelterTableVR : MonoBehaviour
{
    [Header("躲藏深度設定")]
    [Tooltip("躲藏後往桌子中心 Y 軸下沉的深度,直接在 Inspector 拖數字調整")]
    [SerializeField] private float shelterDepthOffset = 2.6f;

    [Header("地震搖晃參數")]
    [SerializeField] private float shakeIntensity = 0.02f;

    private static bool isAnyPlayerSheltered = false;
    private bool hasSettledInShelter = false;

    public static bool hasCompletedShelterDrill = false;

    private Text wristText;
    private XROrigin xrOrigin;
    private Transform originTransform;   // XR Origin 本身的 Transform,躲藏時整個移動這個
    private Transform cameraOffset;      // XR Origin 底下的 Camera Offset,拿來做震動視覺效果用
    private CharacterController cc;      // XR Origin 上的 CharacterController

    private Vector3 shelterLockedPosition;

    void Start()
    {
        wristText = FindAnyObjectByType<Text>();

        xrOrigin = FindAnyObjectByType<XROrigin>();
        if (xrOrigin != null)
        {
            originTransform = xrOrigin.transform;
            if (xrOrigin.CameraFloorOffsetObject != null)
            {
                cameraOffset = xrOrigin.CameraFloorOffsetObject.transform;
            }
            cc = xrOrigin.GetComponent<CharacterController>();
        }
        else
        {
            Debug.LogWarning("[ShelterTableVR] 場景裡找不到 XR Origin,躲避地震功能無法運作。");
        }

        // 幫桌子自動加上 XR 互動元件,不用在 Inspector 手動加
        XRSimpleInteractable interactable = GetComponent<XRSimpleInteractable>();
        if (interactable == null)
        {
            interactable = gameObject.AddComponent<XRSimpleInteractable>();
        }
        interactable.selectEntered.AddListener(OnTableSelected);
    }

    void Update()
    {
        if (HazardItem.isEarthquakeHappening && hasSettledInShelter && originTransform != null)
        {
            // 躲好之後,鎖住 XR Origin 的世界座標,不讓地震搖晃邏輯把玩家推出桌子外
            originTransform.position = shelterLockedPosition;

            // 只搖晃 Camera Offset 的 local 位置做視覺震動效果,
            // 不會影響真正的頭部追蹤(Main Camera 自己的 local 位置由頭盔硬體控制,不去動它)
            if (cameraOffset != null)
            {
                Vector3 camShake = Random.insideUnitSphere * shakeIntensity;
                camShake.y = Mathf.Abs(camShake.y); // 避免往下沉穿模,只往上下微幅晃動
                cameraOffset.localPosition = camShake;
            }
        }
    }

    /// <summary>
    /// 手把選取(板機鍵)這張桌子時觸發。用同一個按鈕分辨「要躲藏」還是「要站起來」:
    /// 地震發生中、還沒躲的時候 → 觸發躲藏;已經躲好的時候再按一次 → 觸發站起來。
    /// </summary>
    private void OnTableSelected(SelectEnterEventArgs args)
    {
        if (!HazardItem.isEarthquakeHappening) return;
        if (originTransform == null) return;

        if (hasSettledInShelter)
        {
            // 已經躲好了,這次按板機代表要站起來
            StartCoroutine(StandUpFromShelter());
        }
        else if (!isAnyPlayerSheltered)
        {
            // 還沒躲,這次按板機觸發躲藏
            isAnyPlayerSheltered = true;

            Collider col = GetComponent<Collider>();
            Vector3 tableCenter = (col != null) ? col.bounds.center : transform.position;
            Vector3 shelterTargetPos = new Vector3(tableCenter.x, tableCenter.y - shelterDepthOffset, tableCenter.z);

            StartCoroutine(MoveToShelter(shelterTargetPos, tableCenter));
        }
    }

    private IEnumerator MoveToShelter(Vector3 targetPos, Vector3 tableCenter)
    {
        if (wristText != null)
        {
            wristText.text = "<b><color=green>【成功掩護】</color></b>\n你已經傳送到桌子底下！請實際蹲下，實施【趴下、掩護、穩住】！";
        }

        Vector3 startPos = originTransform.position;
        float elapsed = 0f;
        float duration = 0.4f;

        if (cc != null) cc.enabled = false;

        // 躲藏期間停用移動/轉向的 locomotion,避免搖桿輸入跟躲藏動畫互相干擾
        SetLocomotionEnabled(false);

        while (elapsed < duration)
        {
            originTransform.position = Vector3.Lerp(startPos, targetPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        originTransform.position = targetPos;
        shelterLockedPosition = targetPos;
        hasSettledInShelter = true;

        if (wristText != null)
        {
            wristText.text = "【地震持續中】\n請保持蹲姿，準備好之後再按一次板機站起來！";
        }
    }

    private IEnumerator StandUpFromShelter()
    {
        hasSettledInShelter = false; // 先關掉鎖定,讓 Update() 不再鎖位置

        if (cameraOffset != null) cameraOffset.localPosition = Vector3.zero;

        // 站起來的位置,沿著「桌子中心 → 目前位置」的方向往外退開一點,避免卡進桌子
        Vector3 currentTargetPos = shelterLockedPosition;
        Collider col = GetComponent<Collider>();
        Vector3 tableCenter = (col != null) ? col.bounds.center : transform.position;
        Vector3 awayFromTable = currentTargetPos - tableCenter;
        awayFromTable.y = 0f;

        Vector3 standPos = currentTargetPos;
        standPos.y = currentTargetPos.y + shelterDepthOffset; // 回到原本的地面高度
        if (awayFromTable.sqrMagnitude > 0.0001f)
        {
            standPos += awayFromTable.normalized * 0.3f;
        }

        Vector3 exitStart = originTransform.position;
        float elapsed = 0f;
        float duration = 0.4f;

        while (elapsed < duration)
        {
            originTransform.position = Vector3.Lerp(exitStart, standPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        originTransform.position = standPos;

        if (cc != null)
        {
            cc.enabled = true;
            cc.Move(Vector3.zero); // 解除任何殘留的碰撞卡住
        }

        SetLocomotionEnabled(true);

        isAnyPlayerSheltered = false;
        hasCompletedShelterDrill = true;

        if (wristText != null)
        {
            wristText.text = "【演練成功】\n地震已平息！你展現了正確且迅速的防災應變動作！做得非常棒！";
        }

        // 主震在這裡結束(如果你的地震計時邏輯在別的腳本控制,這行可以拿掉,依你的 HazardItem 設計決定)
        HazardItem.isEarthquakeHappening = false;
    }

    /// <summary>
    /// 開關 XR Origin 底下 Locomotion(Move/Turn 等)物件上的所有腳本,
    /// 躲藏期間暫時關閉,避免搖桿輸入跟躲藏動畫互相干擾。
    /// </summary>
    private void SetLocomotionEnabled(bool enabled)
    {
        if (originTransform == null) return;

        Transform locomotion = originTransform.Find("Locomotion");
        if (locomotion == null) return;

        MonoBehaviour[] scripts = locomotion.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour script in scripts)
        {
            if (script != null) script.enabled = enabled;
        }
    }

    private void OnDestroy()
    {
        isAnyPlayerSheltered = false;
        hasSettledInShelter = false;
    }
}