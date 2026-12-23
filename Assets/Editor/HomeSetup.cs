using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 家中場景（1_Home）設定工具。請先在 Unity 打開 1_Home，再從上方選單 VRQuake/家中 由 0 開始依序執行。
/// 所有動作都支援 Ctrl+Z 復原，執行後請存檔（Ctrl+S）。
/// </summary>
public static class HomeSetup
{
    private const string MenuRoot = "VRQuake/家中/";

    // 這些名稱的物品屬於「緊急避難包」，其餘維持「危險物品」
    private static readonly string[] BagItemNames =
    {
        "求救哨子", "飲用水", "乾糧", "急救包", "手電筒"
    };

    // ------------------------------------------------------------------
    // 0. 建立遊戲管理器並接好（先做這一步）
    // ------------------------------------------------------------------
    [MenuItem(MenuRoot + "0 建立遊戲管理器（先做）", false, 1)]
    public static void CreateGameManager()
    {
        EarthquakeGameManager gm = Object.FindAnyObjectByType<EarthquakeGameManager>();
        bool created = false;

        if (gm == null)
        {
            GameObject go = new GameObject("EarthquakeGameManager");
            Undo.RegisterCreatedObjectUndo(go, "Create EarthquakeGameManager");
            gm = go.AddComponent<EarthquakeGameManager>();
            created = true;
        }
        else
        {
            Undo.RecordObject(gm, "Fill EarthquakeGameManager");
        }

        List<string> log = new List<string>();

        GameObject player = GameObject.Find("PC_Player");
        GameObject exitPoint = GameObject.Find("ExitInteractPoint");
        GameObject shelterInteract = GameObject.Find("ShelterInteractPoint");
        GameObject hazardGroup = GameObject.Find("HazardItems");
        Camera cam = Camera.main;

        if (gm.playerRoot == null && player != null)
        {
            gm.playerRoot = player.transform;
            log.Add("Player Root = PC_Player");
        }

        if (gm.safeZonePoint == null && exitPoint != null)
        {
            gm.safeZonePoint = exitPoint.transform;
            log.Add("Safe Zone Point = ExitInteractPoint");
        }

        if (gm.shelterPoint == null)
        {
            GameObject sp = GameObject.Find("ShelterPoint");

            if (sp == null && shelterInteract != null)
            {
                sp = new GameObject("ShelterPoint");
                Undo.RegisterCreatedObjectUndo(sp, "Create ShelterPoint");
                sp.transform.position = shelterInteract.transform.position;
                log.Add("已建立 ShelterPoint（請把它移到桌子底下玩家躲藏的位置）");
            }

            if (sp != null)
                gm.shelterPoint = sp.transform;
        }

        if (gm.cameraContainer == null && cam != null)
        {
            gm.cameraContainer = cam.transform;
            log.Add("Camera Container = Main Camera");
        }

        if (gm.environmentContainer == null && hazardGroup != null)
        {
            gm.environmentContainer = hazardGroup.transform;
            log.Add("Environment Container = HazardItems");
        }

        if (gm.missionText == null)
        {
            gm.missionText = FindOrCreateMissionText(cam, log);
        }

        EditorUtility.SetDirty(gm);
        MarkDirty();
        Selection.activeGameObject = gm.gameObject;

        string msg = (created ? "已建立 EarthquakeGameManager。\n\n" : "場景裡已經有 EarthquakeGameManager，只補上空白欄位。\n\n") +
                     (log.Count > 0 ? string.Join("\n", log) : "沒有需要補的欄位。") +
                     "\n\n接下來請依序執行選單 1、2、3，再存檔（Ctrl+S）。";

        if (gm.shelterPoint == null) msg += "\n\n注意：找不到 ShelterInteractPoint，Shelter Point 還是空的，請手動指定。";
        if (gm.playerRoot == null) msg += "\n\n注意：找不到 PC_Player，Player Root 還是空的，請手動指定。";

        EditorUtility.DisplayDialog("建立遊戲管理器", msg, "確定");
    }

    // 找場景裡現有的任務文字；找不到就在 Main Camera 前方建立一個跟著頭走的文字面板（電腦與 VR 都看得到）
    private static TMP_Text FindOrCreateMissionText(Camera cam, List<string> log)
    {
        TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (TMP_Text t in texts)
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("mission") || n.Contains("任務"))
            {
                log.Add("Mission Text = 現有的 " + t.name);
                return t;
            }
        }

        if (cam == null)
        {
            log.Add("找不到 Main Camera，沒有建立任務文字，請手動指定 Mission Text。");
            return null;
        }

        GameObject canvasGo = new GameObject("MissionCanvas", typeof(RectTransform), typeof(Canvas));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create MissionCanvas");
        canvasGo.transform.SetParent(cam.transform, false);

        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        RectTransform crt = canvasGo.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(1000f, 500f);
        crt.localScale = Vector3.one * 0.0012f;
        crt.localPosition = new Vector3(0f, -0.1f, 1.6f);
        crt.localRotation = Quaternion.identity;

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasGo.transform, false);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;

        GameObject textGo = new GameObject("MissionText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(panel.transform, false);
        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 36;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.text = "任務載入中…";

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/msjh SDF.asset");
        if (font != null)
            tmp.font = font;

        RectTransform trt = textGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(30f, 20f);
        trt.offsetMax = new Vector2(-30f, -20f);

        log.Add("已在 Main Camera 前方建立 MissionCanvas（任務文字面板，使用微軟正黑體字型）");
        return tmp;
    }

    // ------------------------------------------------------------------
    // 1. 修正避難包物品類型
    // ------------------------------------------------------------------
    [MenuItem(MenuRoot + "1 修正避難包物品類型", false, 2)]
    public static void FixBagItemTypes()
    {
        HazardItem[] items = Object.FindObjectsByType<HazardItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        int changed = 0;
        int bagCount = 0;

        foreach (HazardItem item in items)
        {
            bool isBag = System.Array.IndexOf(BagItemNames, item.hazardName) >= 0;

            if (isBag)
            {
                bagCount++;

                if (item.itemType != HazardItem.ItemType.ShelterBag)
                {
                    Undo.RecordObject(item, "Set ShelterBag");
                    item.itemType = HazardItem.ItemType.ShelterBag;
                    EditorUtility.SetDirty(item);
                    changed++;
                }
            }
        }

        EarthquakeGameManager gm = Object.FindAnyObjectByType<EarthquakeGameManager>();
        if (gm != null && bagCount > 0 && gm.totalBagItems != bagCount)
        {
            Undo.RecordObject(gm, "Set totalBagItems");
            gm.totalBagItems = bagCount;
            EditorUtility.SetDirty(gm);
        }

        MarkDirty();

        string msg = "共找到 " + items.Length + " 個 HazardItem。\n" +
                     "避難包物品：" + bagCount + " 個（本次修改 " + changed + " 個）。";

        if (gm == null)
            msg += "\n\n注意：場景裡找不到 EarthquakeGameManager，任務數量沒有更新。";

        EditorUtility.DisplayDialog("修正避難包物品類型", msg, "確定");
    }

    // ------------------------------------------------------------------
    // 2. 新增家中物品（衣櫃、枕頭、瓦斯開關、電燈開關）
    // ------------------------------------------------------------------
    [MenuItem(MenuRoot + "2 新增家中物品", false, 3)]
    public static void AddHomeItems()
    {
        if (GameObject.Find("NewHomeItems") != null)
        {
            EditorUtility.DisplayDialog("新增家中物品",
                "場景裡已經有 NewHomeItems，避免重複建立。\n如果要重做，請先刪除該物件。", "確定");
            return;
        }

        GameObject player = GameObject.Find("PC_Player");
        Vector3 origin = player != null ? player.transform.position : Vector3.zero;
        Vector3 forward = player != null ? player.transform.forward : Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        GameObject root = new GameObject("NewHomeItems");
        Undo.RegisterCreatedObjectUndo(root, "Add Home Items");

        // 瓦斯任務管理物件
        GameObject taskObj = new GameObject("HomeGasSafetyTask");
        taskObj.transform.SetParent(root.transform);
        HomeGasSafetyTask task = taskObj.AddComponent<HomeGasSafetyTask>();

        Vector3 basePos = origin + forward * 3f;

        // 未固定的衣櫃（危險因子辨識：衣櫃可能倒下，不靠近）
        GameObject wardrobe = MakeItem(root, "未固定的衣櫃", PrimitiveType.Cube,
            basePos - right * 1.5f, new Vector3(1.0f, 2.0f, 0.6f), new Color(0.55f, 0.35f, 0.2f));
        HazardItem wardrobeHazard = wardrobe.AddComponent<HazardItem>();
        wardrobeHazard.itemType = HazardItem.ItemType.Hazard;
        wardrobeHazard.hazardName = "未固定的衣櫃";
        wardrobeHazard.hazardDescription = "衣櫃沒有固定在牆上，地震時可能倒下砸傷人，也可能擋住出口。";
        wardrobeHazard.improvement = "請家人用 L 型固定片或防傾倒裝置把衣櫃固定在牆上；地震時遠離衣櫃與窗戶。";

        // 枕頭（震中應變：手邊有枕頭，保護頭部）
        GameObject pillow = MakeItem(root, "枕頭", PrimitiveType.Cube,
            basePos - right * 0.3f, new Vector3(0.6f, 0.15f, 0.4f), new Color(0.9f, 0.9f, 0.95f));
        SimpleInteractable pillowInt = pillow.AddComponent<SimpleInteractable>();
        pillowInt.message =
            "【枕頭】\n" +
            "地震時手邊有枕頭或抱枕，可以拿來保護頭部和頸部，再趴下、掩護、穩住。";

        // 瓦斯開關（震後處置：聞到瓦斯味，先關瓦斯）
        GameObject valve = MakeItem(root, "瓦斯開關", PrimitiveType.Cylinder,
            basePos + right * 0.9f, new Vector3(0.25f, 0.1f, 0.25f), new Color(0.9f, 0.2f, 0.1f));
        SimpleInteractable valveInt = valve.AddComponent<SimpleInteractable>();
        UnityEventTools.AddVoidPersistentListener(valveInt.onInteract, task.CloseGasValve);

        // 電燈開關（錯誤選項：聞到瓦斯味不開燈）
        GameObject lightSwitch = MakeItem(root, "電燈開關", PrimitiveType.Cube,
            basePos + right * 1.6f, new Vector3(0.12f, 0.18f, 0.04f), new Color(0.95f, 0.95f, 0.8f));
        SimpleInteractable switchInt = lightSwitch.AddComponent<SimpleInteractable>();
        UnityEventTools.AddVoidPersistentListener(switchInt.onInteract, task.ToggleLightSwitch);

        MarkDirty();
        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog("新增家中物品",
            "已在玩家前方約 3 公尺處建立 4 個暫時物件（衣櫃、枕頭、瓦斯開關、電燈開關），放在 NewHomeItems 底下。\n\n" +
            "它們只是方塊與圓柱的占位物件，請依你家中場景的實際擺設，把它們搬到合適的位置（衣櫃放牆邊、瓦斯開關放廚房、電燈開關放牆上），" +
            "也可以換成你自己的 3D 模型。\n\n" +
            "請存檔（Ctrl+S）。", "確定");
    }

    // ------------------------------------------------------------------
    // 3. 在手把上加入 VRRaycaster
    // ------------------------------------------------------------------
    [MenuItem(MenuRoot + "3 在 XR 手把加入 VRRaycaster", false, 4)]
    public static void AddRaycasterToControllers()
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<string> added = new List<string>();
        List<string> skipped = new List<string>();

        foreach (Transform t in all)
        {
            string n = t.name.ToLowerInvariant().Replace(" ", "");

            bool isController =
                n == "leftcontroller" || n == "rightcontroller" ||
                n == "lefthandcontroller" || n == "righthandcontroller";

            if (!isController)
                continue;

            if (t.GetComponent<VRRaycaster>() != null)
            {
                skipped.Add(t.name);
                continue;
            }

            Undo.AddComponent<VRRaycaster>(t.gameObject);
            added.Add(t.name);
        }

        if (added.Count > 0)
            MarkDirty();

        string msg;

        if (added.Count == 0 && skipped.Count == 0)
        {
            msg = "這個場景找不到 XR 手把（名稱像 Left Controller / Right Controller）。\n\n" +
                  "1_Home 目前是電腦版玩家（PC_Player），還沒有 XR Origin。\n" +
                  "請先把 XR Origin 放進場景（可以從 2_School 場景複製整個 XR Origin 物件，貼到 1_Home），" +
                  "再回來執行這個選單。\n\n" +
                  "同時 EarthquakeGameManager 的 Player Root 也要改成 XR Origin，" +
                  "否則躲進桌下時玩家不會被移動。";
        }
        else
        {
            msg = "已加入 VRRaycaster：" + (added.Count > 0 ? string.Join("、", added) : "（無）") + "\n" +
                  "原本就有，已略過：" + (skipped.Count > 0 ? string.Join("、", skipped) : "（無）") + "\n\n" +
                  "左手把用左手 Trigger，右手把用右手 Trigger。";
        }

        EditorUtility.DisplayDialog("在 XR 手把加入 VRRaycaster", msg, "確定");
    }

    // ------------------------------------------------------------------
    // 4. 修正電腦版滑鼠點擊（PlayerClickInteractor、準心、碰撞體）
    // ------------------------------------------------------------------
    [MenuItem(MenuRoot + "4 修正電腦版滑鼠點擊", false, 5)]
    public static void FixMouseClick()
    {
        List<string> log = new List<string>();

        GameObject player = GameObject.Find("PC_Player");
        Camera cam = Camera.main;

        // (a) 玩家身上加入 PlayerClickInteractor 並指定攝影機
        if (player == null)
        {
            log.Add("找不到 PC_Player，沒有加入滑鼠點擊腳本。");
        }
        else
        {
            PlayerClickInteractor clicker = player.GetComponent<PlayerClickInteractor>();

            if (clicker == null)
            {
                clicker = Undo.AddComponent<PlayerClickInteractor>(player);
                log.Add("已在 PC_Player 加入 PlayerClickInteractor");
            }
            else
            {
                Undo.RecordObject(clicker, "Fill PlayerClickInteractor");
            }

            if (clicker.playerCamera == null && cam != null)
            {
                clicker.playerCamera = cam;
                log.Add("Player Camera = Main Camera");
            }

            EditorUtility.SetDirty(clicker);
        }

        // (b) 在畫面中央加一個準心（游標鎖住時才知道對準哪裡）
        if (cam != null && cam.transform.Find("CrosshairCanvas") == null)
        {
            GameObject canvasGo = new GameObject("CrosshairCanvas", typeof(RectTransform), typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create Crosshair");
            canvasGo.transform.SetParent(cam.transform, false);

            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            RectTransform crt = canvasGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(100f, 100f);
            crt.localScale = Vector3.one * 0.0005f;
            crt.localPosition = new Vector3(0f, 0f, 1f);
            crt.localRotation = Quaternion.identity;

            GameObject textGo = new GameObject("Dot", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(canvasGo.transform, false);
            TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.text = "+";
            tmp.fontSize = 80;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 1f, 1f, 0.85f);
            tmp.raycastTarget = false;

            RectTransform trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            log.Add("已在畫面中央加入準心（CrosshairCanvas）");
        }

        // (c) 確保每個可互動物件都有碰撞體，沒有的話補上
        int fixedColliders = 0;
        List<GameObject> targets = new List<GameObject>();

        foreach (HazardItem h in Object.FindObjectsByType<HazardItem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            targets.Add(h.gameObject);

        foreach (SimpleInteractable s in Object.FindObjectsByType<SimpleInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            targets.Add(s.gameObject);

        foreach (GameObject go in targets)
        {
            if (go.GetComponentInChildren<Collider>(true) != null)
                continue;

            if (AddFittedBoxCollider(go))
            {
                fixedColliders++;
                log.Add("補上碰撞體：" + go.name);
            }
            else
            {
                log.Add("無法補碰撞體（找不到模型）：" + go.name);
            }
        }

        MarkDirty();

        string msg = (log.Count > 0 ? string.Join("\n", log) : "沒有需要修正的項目。") +
                     "\n\n共檢查 " + targets.Count + " 個可互動物件，補上 " + fixedColliders + " 個碰撞體。\n\n" +
                     "遊玩方式：按 Play 後游標會鎖住，用準心對準物品，按滑鼠左鍵。" +
                     "按 Esc 可放開游標（改用滑鼠指標點擊），按 Enter 再鎖回。\n" +
                     "距離要在 5 公尺以內。請存檔（Ctrl+S）。";

        EditorUtility.DisplayDialog("修正電腦版滑鼠點擊", msg, "確定");
    }

    // 依底下所有 Renderer 的範圍，在物件上建立一個剛好包住模型的 BoxCollider
    private static bool AddFittedBoxCollider(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
            return false;

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);

        BoxCollider box = Undo.AddComponent<BoxCollider>(go);

        Vector3 s = go.transform.lossyScale;
        float sx = Mathf.Approximately(s.x, 0f) ? 1f : Mathf.Abs(s.x);
        float sy = Mathf.Approximately(s.y, 0f) ? 1f : Mathf.Abs(s.y);
        float sz = Mathf.Approximately(s.z, 0f) ? 1f : Mathf.Abs(s.z);

        box.center = go.transform.InverseTransformPoint(b.center);
        box.size = new Vector3(b.size.x / sx, b.size.y / sy, b.size.z / sz);
        return true;
    }

    // ------------------------------------------------------------------
    // 5. 加入中央圓點（滑鼠 / 手把 Trigger / 空白鍵皆可點擊）
    // ------------------------------------------------------------------
    [MenuItem(MenuRoot + "5 加入中央圓點（可點擊）", false, 6)]
    public static void AddCenterDot()
    {
        Camera cam = Camera.main;

        if (cam == null)
        {
            EditorUtility.DisplayDialog("加入中央圓點",
                "找不到 Main Camera（需要 Tag 設為 MainCamera 的攝影機）。", "確定");
            return;
        }

        GazeInteractor gaze = cam.GetComponent<GazeInteractor>();
        string msg;

        if (gaze == null)
        {
            gaze = Undo.AddComponent<GazeInteractor>(cam.gameObject);
            gaze.gazeCamera = cam;
            msg = "已在 " + cam.name + " 加入 GazeInteractor。";
        }
        else
        {
            msg = cam.name + " 已經有 GazeInteractor。";
        }

        // 舊的簡易準心已經不需要了（中央圓點會取代它）
        Transform oldCrosshair = cam.transform.Find("CrosshairCanvas");
        if (oldCrosshair != null)
        {
            Undo.DestroyObjectImmediate(oldCrosshair.gameObject);
            msg += "\n已移除選單 4 建立的舊準心（CrosshairCanvas）。";
        }

        EditorUtility.SetDirty(gaze);
        MarkDirty();

        msg += "\n\n遊玩方式：畫面中央會有一個圓點，對準物品時圓點會變大變黃，" +
               "這時按滑鼠左鍵、空白鍵或 Quest 手把 Trigger 就能點擊。\n\n" +
               "想改成「盯著物品不動就自動觸發」，到 Main Camera 的 GazeInteractor 勾選 Use Dwell。\n\n" +
               "物品要有碰撞體才點得到，沒有的話請執行選單 4。請存檔（Ctrl+S）。";

        EditorUtility.DisplayDialog("加入中央圓點", msg, "確定");
    }

    // ------------------------------------------------------------------
    // 工具函式
    // ------------------------------------------------------------------
    private static GameObject MakeItem(GameObject parent, string itemName, PrimitiveType shape,
                                       Vector3 position, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        Undo.RegisterCreatedObjectUndo(go, "Create " + itemName);

        go.name = itemName;
        go.transform.SetParent(parent.transform);
        go.transform.localScale = scale;
        float halfHeight = shape == PrimitiveType.Cylinder ? scale.y : scale.y * 0.5f;
        go.transform.position = SnapToFloor(position, halfHeight);

        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            if (shader != null)
            {
                Material m = new Material(shader);
                m.color = color;
                r.sharedMaterial = m;
            }
        }

        return go;
    }

    // 從上方往下射線找地板，讓物品站在地面上；找不到就維持原高度
    private static Vector3 SnapToFloor(Vector3 pos, float halfHeight)
    {
        Physics.SyncTransforms();

        RaycastHit hit;
        if (Physics.Raycast(pos + Vector3.up * 1.2f, Vector3.down, out hit, 10f))
            return new Vector3(pos.x, hit.point.y + halfHeight, pos.z);

        return pos;
    }

    private static void MarkDirty()
    {
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }
}
