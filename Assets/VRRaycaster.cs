using UnityEngine;

public class VRRaycaster : MonoBehaviour
{
    [Header("射線最大距離")]
    public float rayDistance = 15f;

    void Update()
    {
        // 1. 從手把位置朝正前方發射射線
        Ray ray = new Ray(transform.position, transform.forward);
        RaycastHit hit;

        // 2. 在 Scene 視窗畫出一條紅線（射線擊中時會變成綠色）
        bool isHit = Physics.Raycast(ray, out hit, rayDistance);
        Debug.DrawRay(transform.position, transform.forward * rayDistance, isHit ? Color.green : Color.red);

        // 3. 測試按鍵：按【鍵盤空白鍵】或【滑鼠左鍵】或【Quest 右手 Trigger (Oculus/XR 預設通道)】
        bool isPressed = Input.GetKeyDown(KeyCode.Space) || 
                         Input.GetMouseButtonDown(0) || 
                         Input.GetButtonDown("Fire1");

        if (isPressed && isHit)
        {
            Debug.Log($"🎯 射線打中了：{hit.collider.name}");

            // 雙向搜尋：找自己或父物件上的 HazardItem
            HazardItem item = hit.collider.GetComponentInParent<HazardItem>();
            if (item != null)
            {
                Debug.Log($"✅ 成功觸發 HazardItem 腳本：{item.gameObject.name}");
                item.OnInteract();
            }
            else
            {
                Debug.LogWarning($"⚠️ 打中了 {hit.collider.name}，但該物件與其父物件身上【沒有】HazardItem 腳本！");
            }
        }
    }
}