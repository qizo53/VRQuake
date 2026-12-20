using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;

public class ShelterTable : MonoBehaviour
{
    // 🎯 躲藏後往桌子中心 Y 軸下沉的深度(可以直接在 Inspector 拖數字調整,不用額外建立物件)。
    [SerializeField] private float shelterDepthOffset = 2.6f;

    // 🚶 站起來時,額外往「遠離桌子」的方向多退開的距離(公尺)。
    // 如果站起來的位置太靠近桌子,CharacterController 重新啟用時容易卡進桌子的碰撞體裡動不了,
    // 這個數值可以讓玩家站起來的時候順便退遠一點,避免卡住。
    // 數值不用抓太大,太大會讓站起來的位置離桌子很遠,不像「站在自己的座位旁邊」。
    [SerializeField] private float standUpExtraDistance = 0.3f;

    private Text wristText;
    private Transform playerContainer;
    private Transform childCam; // 快取子相機,避免每幀 Find

    private static bool isAnyPlayerSheltered = false;

    // 🚪 給逃生出口用的旗標:玩家是否已經完整走過一次「躲避→站起來」的流程。
    // 逃生出口可以用這個來判斷「這是合法的逃生成功」,而不是地震還沒發生就直接跑去出口。
    public static bool hasCompletedShelterDrill = false;

    // 地震搖晃參數
    private float shakeIntensity = 0.08f;
    private float delayClickTimer = 0f; // 防止點擊最後一個物品時直接觸發躲藏

    // 🔒 躲藏鎖定用
    private Vector3 shelterLockedPosition; // 躲好之後鎖定的世界座標
    private bool hasSettledInShelter = false; // 躲藏動畫「真正跑完」才會是 true,避免動畫途中被鎖住

    void Start()
    {
        wristText = FindAnyObjectByType<Text>();

        // 自動尋找玩家外殼
        GameObject foundContainer = GameObject.Find("CameraContainer");
        if (foundContainer != null) playerContainer = foundContainer.transform;
        else
        {
            GameObject foundCam = GameObject.Find("Test_Camera");
            if (foundCam != null) playerContainer = foundCam.transform;
        }

        if (playerContainer != null)
        {
            childCam = playerContainer.Find("Test_Camera");
            if (childCam == null && playerContainer.childCount > 0) childCam = playerContainer.GetChild(0);
        }
    }

    void Update()
    {
        // 🌋 地震正在發生時的處理
        if (HazardItem.isEarthquakeHappening)
        {
            delayClickTimer += Time.deltaTime;

            if (hasSettledInShelter)
            {
                // ✅ 躲藏動畫已經跑完:鎖住玩家的世界座標,不再讓 playerContainer 位移,
                // 避免地震搖晃邏輯把玩家推出桌子外。
                if (playerContainer != null)
                {
                    playerContainer.position = shelterLockedPosition;
                }

                // 但畫面震動感繼續維持,直到地震真正結束(HazardItem.isEarthquakeHappening = false)才停,
                // 這裡只動 childCam 的 local 位置,不會影響 playerContainer 的世界座標,
                // 所以不會把玩家推出桌子。
                if (childCam != null)
                {
                    Vector3 camShake = Random.insideUnitSphere * shakeIntensity;
                    childCam.localPosition = camShake;
                }
            }
            else if (!isAnyPlayerSheltered)
            {
                // 尚未點擊躲藏:維持原本搖晃整個 playerContainer 的效果,可自由移動
                if (playerContainer != null)
                {
                    Vector3 randomShake = Random.insideUnitSphere * shakeIntensity;
                    playerContainer.position += randomShake * Time.deltaTime * 10f;
                }

                // 🎯 點擊課桌椅觸發避難（設置 0.5 秒防誤觸保護期）
                if (delayClickTimer > 0.5f && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    TryShelterByClick();
                }
            }
            // 注意:isAnyPlayerSheltered == true 但 hasSettledInShelter == false 的這段期間,
            // 表示躲藏動畫正在進行中(0.4 秒 Lerp),這裡刻意「什麼都不做」,
            // 讓 MovePlayerToShelter() 的 Lerp 自己控制移動,不會被這裡搶著鎖位置。
        }
        else
        {
            // 地震結束,這裡不再對 childCam 做任何處理,
            // 避免跟玩家自己的移動 / VR 頭部追蹤系統互相搶奪 localPosition
        }
    }

    private void TryShelterByClick()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();

        // ⚠️ 不要用 Camera.main —— 場景裡如果 XR Origin 底下也有一台相機被標記成 MainCamera,
        // Camera.main 有可能抓到錯的相機,導致射線方向跟畫面顯示對不上,點 A 桌卻打中 B 桌。
        // 改成明確使用 childCam(也就是 Test_Camera)上的 Camera 元件來發射線,確保跟畫面顯示一致。
        Camera rayCamera = null;
        if (childCam != null) rayCamera = childCam.GetComponent<Camera>();
        if (rayCamera == null) rayCamera = Camera.main; // 備案:真的找不到才退回 Camera.main

        if (rayCamera == null) return;

        Ray ray = rayCamera.ScreenPointToRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 100f))
        {
            ShelterTable targetTable = hit.collider.GetComponent<ShelterTable>();
            if (targetTable == null) targetTable = hit.collider.GetComponentInParent<ShelterTable>();

            if (targetTable != null && playerContainer != null)
            {
                isAnyPlayerSheltered = true;

                Collider col = targetTable.GetComponent<Collider>();
                Vector3 tableCenter = (col != null) ? col.bounds.center : targetTable.transform.position;

                // 🎯 用可調整的 shelterDepthOffset 取代原本寫死的 9f
                Vector3 shelterTargetPos = new Vector3(tableCenter.x, tableCenter.y - targetTable.shelterDepthOffset, tableCenter.z);

                StartCoroutine(MovePlayerToShelter(playerContainer, shelterTargetPos, tableCenter, targetTable.standUpExtraDistance));
            }
        }
    }

    private IEnumerator MovePlayerToShelter(Transform playerTransform, Vector3 targetPos, Vector3 tableCenter, float exitStandUpDistance)
    {
        if (wristText != null)
        {
            wristText.text = "<b><color=green>【成功掩護】</color></b>\n你已成功躲進桌子底下！請雙手緊抓桌腳，實施【趴下、掩護、穩住】！";
        }

        // 強制歸零子相機局部座標，防止相機偏移導致無法深入桌底
        // 🔧 歸零之前先記住躲藏前原本的視角方向,站起來的時候要還原回去,
        // 不然躲藏前後視角方向會不一樣,讓玩家覺得「視線被亂改」。
        Quaternion originalLocalRotation = Quaternion.identity;
        if (childCam != null)
        {
            originalLocalRotation = childCam.localRotation;
            childCam.localPosition = Vector3.zero;
            childCam.localRotation = Quaternion.identity;
        }

        Vector3 startPos = playerTransform.position;
        float elapsed = 0f;
        float duration = 0.4f;

        // ⚠️ CharacterController 和 Rigidbody 實際上是掛在子物件(Test_Camera)身上,
        // 不是掛在 CameraContainer(playerTransform)本身,所以要往子物件裡面找。
        CharacterController cc = playerTransform.GetComponentInChildren<CharacterController>();
        if (cc != null) cc.enabled = false;

        // 🧲 如果身上還有 Rigidbody,物理引擎會在每個 FixedUpdate 偵測跟桌子 Collider 的重疊,
        // 並自動把玩家「頂」到不重疊的表面(桌子頂面),導致躲不進桌底、卡在桌上。
        // 躲藏期間先設成 Kinematic,讓物理引擎不要介入,地震結束後再還原。
        Rigidbody rb = playerTransform.GetComponentInChildren<Rigidbody>();
        bool rbWasKinematic = false;
        if (rb != null)
        {
            rbWasKinematic = rb.isKinematic;
            rb.isKinematic = true;
        }

        // ⚠️ SimpleCameraController 裡有一段「強制鎖死高度」的邏輯,
        // 每一幀都會把 Y 軸拉回出生時的高度(startY),這正是躲不進桌底的真正原因。
        // 躲藏期間必須精準停用這支腳本,地震結束後再恢復。
        SimpleCameraController camController = playerTransform.GetComponentInChildren<SimpleCameraController>();
        bool camControllerWasEnabled = false;
        if (camController != null)
        {
            camControllerWasEnabled = camController.enabled;
            camController.enabled = false;
        }

        // 平滑移入桌底
        while (elapsed < duration)
        {
            playerTransform.position = Vector3.Lerp(startPos, targetPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        playerTransform.position = targetPos;

        Debug.Log($"[躲藏除錯] 目標位置: {targetPos}, 移動後實際位置: {playerTransform.position}");

        // 🔒 動畫真正跑完之後,才開始鎖定躲藏座標,
        // 之後每一幀 Update() 才會把玩家釘在這個位置,避免地震搖晃邏輯把玩家推出桌子外。
        // (在這之前,isAnyPlayerSheltered 雖然已經是 true,但 hasSettledInShelter 還是 false,
        //  所以 Update() 不會去搶著鎖位置,Lerp 移動才能順利跑完)
        shelterLockedPosition = targetPos;
        hasSettledInShelter = true;

        // ⏱️ 躲進桌下後，地震繼續搖晃 4 秒鐘（模擬主震過程）
        yield return new WaitForSeconds(4.0f);

        // 🛑 主震平息：關閉地震狀態，停止畫面搖晃
        HazardItem.isEarthquakeHappening = false;

        // 地震結束的這一瞬間,把相機的搖晃位移歸零一次就好(不是每幀持續做),
        // 避免跟玩家之後的移動 / 頭部追蹤系統打架。
        if (childCam != null)
        {
            childCam.localPosition = Vector3.zero;
        }

        // 📝 地震停了,但先不要自動站起來,提示玩家自己按 WASD 移動才會站起來
        if (wristText != null)
        {
            wristText.text = "【地震已平息】\n請撥動搖桿，自行移動走出桌子底下！";
        }

        // ⏸️ 在這裡持續等待,直到玩家按下移動鍵為止。
        // 這段期間 CharacterController / SimpleCameraController 都還是停用狀態,
        // 玩家的位置維持在桌子底下不會被任何東西改動。
        while (!IsMovementKeyPressed())
        {
            yield return null;
        }

        // 🚶 偵測到移動鍵了,開始播放站起來、走出桌子的平滑動畫,
        // 移動回躲藏「前」的完整座標(X、Y、Z 都要),不能只靠 SimpleCameraController 修正 Y 軸,
        // 不然 X/Z 還留在桌子的位置,站起來時人會直接卡在桌子中間、穿模。
        //
        // 🚧 另外,原本的 startPos 是「點桌子那一刻」的座標,通常會很靠近桌子邊緣,
        // 重新啟用 CharacterController 之後,角色的碰撞體可能整個貼在桌子旁邊甚至輕微重疊,
        // 導致移動被判定卡住、完全動不了。所以站起來的最終位置,要沿著「桌子中心→startPos」
        // 這個方向,再往外多退開一段距離,確保跟桌子有足夠的淨空間。
        Vector3 awayFromTable = startPos - tableCenter;
        awayFromTable.y = 0f; // 只在水平方向退開,不影響高度
        if (awayFromTable.sqrMagnitude < 0.01f)
        {
            // 萬一 startPos 剛好跟桌子中心幾乎重疊(理論上不太會發生),就用角色面向的反方向當備案
            awayFromTable = -playerTransform.forward;
        }
        awayFromTable.Normalize();

        Vector3 finalStandPos = startPos + awayFromTable * exitStandUpDistance;
        finalStandPos.y = startPos.y; // 高度維持跟 startPos 一樣,只調整水平位置

        Debug.Log($"[起身除錯] 躲藏前高度(startPos.y): {startPos.y}, 站起來目標高度(finalStandPos.y): {finalStandPos.y}");

        Vector3 exitStart = playerTransform.position;
        float exitElapsed = 0f;
        float exitDuration = 0.4f;

        while (exitElapsed < exitDuration)
        {
            playerTransform.position = Vector3.Lerp(exitStart, finalStandPos, exitElapsed / exitDuration);
            exitElapsed += Time.deltaTime;
            yield return null;
        }

        playerTransform.position = finalStandPos;

        // 🔧 走出桌子後,把視角方向還原回躲藏前記住的方向,
        // 不然躲藏時被強制歸零的視角,站起來後會停留在那個被重置過的方向,跟躲之前看的方向不一樣。
        if (childCam != null)
        {
            childCam.localRotation = originalLocalRotation;
        }

        // 走出桌子的動畫跑完後,才真正解除「躲藏中」狀態,
        // 讓 Update() 恢復成一般模式(不再鎖位置)。
        hasSettledInShelter = false;
        isAnyPlayerSheltered = false;

        // 恢復 CharacterController,並把它同步到目前鎖定的位置,避免恢復瞬間跳動
        if (cc != null)
        {
            cc.enabled = true;

            // 🔧 站起來的位置有可能跟桌子的 Collider 有一點點重疊,導致 CharacterController 卡住不能動。
            // 呼叫一次 Move(Vector3.zero) 會強迫 Unity 內部做一次碰撞解算,自動把角色推出重疊的範圍,
            // 不會真的移動角色的位置,只是用來「解卡」。
            cc.Move(Vector3.zero);
        }

        // 還原 Rigidbody 原本的物理狀態
        if (rb != null)
        {
            rb.isKinematic = rbWasKinematic;
        }

        // 重新啟用躲藏期間停用的 SimpleCameraController。
        // 🔧 啟用前先呼叫 SyncHeightLock(),把「鎖定高度」的基準點更新成「這次站起來的正確高度」。
        // 如果不呼叫,SimpleCameraController 可能還記著很久以前的舊高度
        // (例如之前用傳送門去過別的樓層),導致站起來時被拉到完全不對的高度,
        // 水平位置正確但垂直位置差一大截,看起來就像整個人瞬間位移了一大段距離。
        if (camController != null)
        {
            Debug.Log($"[起身除錯] SyncHeightLock 前,Test_Camera 實際高度: {camController.transform.position.y}");
            camController.SyncHeightLock();
            camController.enabled = camControllerWasEnabled;
            Debug.Log($"[起身除錯] SyncHeightLock 後,Test_Camera 實際高度: {camController.transform.position.y}");
        }

        // ✅ 完整走完一次「躲避→站起來」流程,標記為已完成,逃生出口才會承認這是合法的逃生
        hasCompletedShelterDrill = true;

        if (wristText != null)
        {
            wristText.text = "【演練成功】\n地震已平息！你展現了正確且迅速的防災應變動作！做得非常棒！";
        }
    }

    private void OnDestroy()
    {
        isAnyPlayerSheltered = false;
        hasSettledInShelter = false;
    }

    /// <summary>
    /// 偵測玩家有沒有按下 WASD 任一個移動鍵,或是撥動了觸控搖桿,用來判斷「玩家想要站起來走出桌子了」。
    /// 手機沒有實體鍵盤,如果只偵測 WASD,手機上永遠沒辦法站起來、會卡死在桌子底下,
    /// 所以這裡也要一併偵測 SimpleCameraController 上掛的觸控搖桿有沒有輸入。
    /// </summary>
    private bool IsMovementKeyPressed()
    {
        if (Keyboard.current != null)
        {
            bool keyboardMoved = Keyboard.current.wKey.isPressed
                || Keyboard.current.aKey.isPressed
                || Keyboard.current.sKey.isPressed
                || Keyboard.current.dKey.isPressed;

            if (keyboardMoved) return true;
        }

        if (playerContainer != null)
        {
            SimpleCameraController camController = playerContainer.GetComponentInChildren<SimpleCameraController>();
            if (camController != null && camController.moveJoystick != null)
            {
                if (camController.moveJoystick.Input.sqrMagnitude > 0.01f) return true;
            }
        }

        return false;
    }
}