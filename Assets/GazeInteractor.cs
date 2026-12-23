using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 中央圓點互動：畫面（視野）正中央有一個圓點，對準物品後，
/// 按滑鼠左鍵、空白鍵或 Quest 手把 Trigger 即可點擊。也可以開啟「停留自動觸發」。
/// 掛在 Main Camera（VR 時掛在 XR Origin 底下的攝影機）上即可，電腦與 Quest 都能用。
/// 可互動的物件：身上或父物件有 HazardItem 或 SimpleInteractable，並且有 Collider。
/// </summary>
public class GazeInteractor : MonoBehaviour
{
    [Header("視線設定")]
    [Tooltip("留空會自動使用 Main Camera")]
    public Camera gazeCamera;
    public float maxDistance = 6f;

    [Header("點擊方式")]
    [Tooltip("對準物品後，按滑鼠左鍵、空白鍵或手把 Trigger 觸發")]
    public bool clickToInteract = true;
    [Tooltip("開啟後，盯著物品不動也會自動觸發（適合沒有手把的情況）")]
    public bool useDwell = false;
    [Tooltip("停留自動觸發所需秒數")]
    public float dwellTime = 1.5f;
    public LayerMask interactLayer = ~0;

    [Header("準心")]
    public bool showReticle = true;
    [Tooltip("沒有對準任何東西時，準心離攝影機的距離（公尺）")]
    public float reticleDistance = 2f;
    [Tooltip("準心的視角大小（弧度），0.05 約為 3 度")]
    public float reticleAngularSize = 0.06f;
    public Color idleColor = new Color(1f, 1f, 1f, 0.6f);
    public Color targetColor = new Color(1f, 0.85f, 0.2f, 1f);

    private GameObject currentTarget;
    private GameObject lockedTarget;   // 已經觸發過的目標，視線離開後才能再次觸發
    private float timer = 0f;

    private Transform reticleRoot;
    private Image ringBackground;
    private Image ringFill;
    private Image centerDot;

    private InputAction triggerAction;

    void OnEnable()
    {
        // Quest 左右手 Trigger
        triggerAction = new InputAction("GazeClick", InputActionType.Button);
        triggerAction.AddBinding("<XRController>{RightHand}/triggerPressed");
        triggerAction.AddBinding("<XRController>{LeftHand}/triggerPressed");
        triggerAction.Enable();
    }

    void OnDisable()
    {
        if (triggerAction != null)
        {
            triggerAction.Disable();
            triggerAction.Dispose();
            triggerAction = null;
        }
    }

    // 這一幀是否按下了「點擊」：滑鼠左鍵、空白鍵或手把 Trigger
    private bool WasClickPressed()
    {
        // 游標鎖住（準心模式）時才用滑鼠；放開游標後由 PlayerClickInteractor 依滑鼠位置點擊
        if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked &&
            Mouse.current.leftButton.wasPressedThisFrame)
            return true;

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            return true;

        return triggerAction != null && triggerAction.WasPressedThisFrame();
    }

    void Start()
    {
        if (gazeCamera == null)
            gazeCamera = Camera.main;

        if (gazeCamera == null)
            gazeCamera = GetComponent<Camera>();

        if (gazeCamera == null)
        {
            Debug.LogWarning("GazeInteractor：找不到攝影機，視線點擊已停用。");
            enabled = false;
            return;
        }

        if (showReticle)
            BuildReticle();
    }

    void Update()
    {
        Transform camT = gazeCamera.transform;
        Ray ray = new Ray(camT.position, camT.forward);

        GameObject target = null;
        float reticleDist = reticleDistance;

        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, maxDistance, interactLayer, QueryTriggerInteraction.Collide))
        {
            // 準心貼在被看的物體前面一點，不要被牆或物品擋住
            reticleDist = Mathf.Min(reticleDistance, Mathf.Max(0.3f, hit.distance - 0.05f));
            target = FindInteractable(hit.collider);
        }

        if (target != currentTarget)
        {
            currentTarget = target;
            timer = 0f;

            if (target != lockedTarget)
                lockedTarget = null;
        }

        // 點擊：對準物品並按下按鍵
        if (clickToInteract && currentTarget != null && WasClickPressed())
        {
            Trigger(currentTarget);
            lockedTarget = currentTarget;
            timer = 0f;
        }

        float progress = 0f;

        if (useDwell && currentTarget != null && currentTarget != lockedTarget)
        {
            timer += Time.deltaTime;
            progress = Mathf.Clamp01(timer / dwellTime);

            if (timer >= dwellTime)
            {
                Trigger(currentTarget);
                lockedTarget = currentTarget;
                timer = 0f;
                progress = 0f;
            }
        }

        UpdateReticle(reticleDist, progress, currentTarget != null);
    }

    // 找出碰到的物件身上（或父物件）有沒有可互動的腳本
    private GameObject FindInteractable(Collider c)
    {
        HazardItem h = c.GetComponentInParent<HazardItem>();
        if (h != null)
            return h.isFound ? null : h.gameObject;

        SimpleInteractable s = c.GetComponentInParent<SimpleInteractable>();
        if (s != null)
            return s.gameObject;

        return null;
    }

    private void Trigger(GameObject go)
    {
        HazardItem h = go.GetComponent<HazardItem>();
        if (h != null)
        {
            Debug.Log("👁 視線觸發 HazardItem：" + go.name);
            h.OnInteract();
            return;
        }

        SimpleInteractable s = go.GetComponent<SimpleInteractable>();
        if (s != null)
        {
            Debug.Log("👁 視線觸發 SimpleInteractable：" + go.name);
            s.OnInteract();
        }
    }

    // ------------------------------------------------------------------
    // 準心（用程式產生，不需要任何圖片檔）
    // ------------------------------------------------------------------
    private void BuildReticle()
    {
        GameObject root = new GameObject("GazeReticle", typeof(RectTransform), typeof(Canvas));
        root.transform.SetParent(gazeCamera.transform, false);

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;

        RectTransform rt = root.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(100f, 100f);
        reticleRoot = root.transform;

        Sprite ring = MakeSprite(0.72f, 0.98f);
        Sprite dot = MakeSprite(0f, 0.3f);

        ringBackground = MakeImage(root.transform, "RingBackground", ring);
        ringFill = MakeImage(root.transform, "RingFill", ring);
        centerDot = MakeImage(root.transform, "CenterDot", dot);

        ringFill.type = Image.Type.Filled;
        ringFill.fillMethod = Image.FillMethod.Radial360;
        ringFill.fillOrigin = (int)Image.Origin360.Top;
        ringFill.fillClockwise = true;
        ringFill.fillAmount = 0f;

        // 沒開停留自動觸發時只顯示中央圓點
        ringBackground.enabled = useDwell;
        ringFill.enabled = useDwell;
    }

    private Image MakeImage(Transform parent, string objName, Sprite sprite)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    // 產生白色圓環（inner~outer 為半徑比例，0~1）；inner 為 0 時是實心圓點
    private static Sprite MakeSprite(float inner, float outer)
    {
        const int size = 128;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                float a = Mathf.Clamp01((outer - r) * 40f) * Mathf.Clamp01((r - inner) * 40f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private void UpdateReticle(float dist, float progress, bool overTarget)
    {
        if (reticleRoot == null)
            return;

        // 距離變遠時等比例放大，讓準心在視野裡看起來一樣大
        reticleRoot.localPosition = new Vector3(0f, 0f, dist);
        reticleRoot.localRotation = Quaternion.identity;
        reticleRoot.localScale = Vector3.one * (reticleAngularSize * dist / 100f);

        Color baseColor = overTarget ? targetColor : idleColor;

        ringBackground.color = new Color(baseColor.r, baseColor.g, baseColor.b, overTarget ? 0.5f : idleColor.a * 0.6f);
        centerDot.color = baseColor;
        // 對準可互動物品時圓點變大，提示「現在可以點」
        centerDot.rectTransform.localScale = Vector3.one * (overTarget ? 1.4f : 1f);
        ringFill.color = targetColor;
        ringFill.fillAmount = progress;
    }
}
