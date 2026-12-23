using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 家中場景（1_Home）設定工具。請先在 Unity 打開 1_Home，再從上方選單 VRQuake/家中 依序執行。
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
    // 1. 修正避難包物品類型
    // ------------------------------------------------------------------
    [MenuItem(MenuRoot + "1 修正避難包物品類型")]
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
    [MenuItem(MenuRoot + "2 新增家中物品")]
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
    [MenuItem(MenuRoot + "3 在 XR 手把加入 VRRaycaster")]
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
