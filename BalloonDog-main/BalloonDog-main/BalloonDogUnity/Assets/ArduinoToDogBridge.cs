using UnityEngine;

public class ArduinoToDogBridge : MonoBehaviour
{
    [Header("Refs")]
    public MonoBehaviour dogController; 
    // dogController 需要有：SetHold(bool) 或 SetPressCount(int) 其中一個（你朋友原本用什麼）

    [Header("Upward Grow Settings")]
    public Transform dogBody;     // 要變長的那個物件（方塊/狗身）
    public float baseHeight = 1f; // 原本高度（scale.y）
    public float growPerPress = 0.2f; // 每一下增加多少高度（你可調）
    public float maxHeight = 6f;

    private float targetHeight;
    private Vector3 baseScale;
    private float baseBottomY; // 底部固定用
    private bool holding = false;

    void Start()
    {
        if (dogBody == null) dogBody = this.transform;

        baseScale = dogBody.localScale;
        targetHeight = baseScale.y;

        // 記住底部位置（用目前物件的底部當基準）
        baseBottomY = dogBody.position.y - (dogBody.localScale.y * 0.5f);
    }

    void Update()
    {
        // 平滑往 targetHeight 靠近（不會僵硬）
        float newY = Mathf.Lerp(dogBody.localScale.y, targetHeight, Time.deltaTime * 12f);
        dogBody.localScale = new Vector3(baseScale.x, newY, baseScale.z);

        // ✅ 底部固定：每次 scale 改變，把 position 往上補償
        float currentBottomY = dogBody.position.y - (dogBody.localScale.y * 0.5f);
        float diff = baseBottomY - currentBottomY;
        dogBody.position = new Vector3(dogBody.position.x, dogBody.position.y + diff, dogBody.position.z);
    }

    // Arduino: BTN=DOWN / BTN=UP 會呼叫
    public void OnButtonHold(bool down)
    {
        holding = down;

        if (!holding)
        {
            // 放開 → 你朋友原本的倒下+縮回流程應該在狗狗腳本裡
            // 這裡只負責告訴它「放開了」
            dogController.SendMessage("OnRelease", SendMessageOptions.DontRequireReceiver);
        }
        else
        {
            dogController.SendMessage("OnHold", SendMessageOptions.DontRequireReceiver);
        }
    }

    // Arduino: P=數字 會呼叫（你可以用 P 控制長度）
    public void OnPressCount(int p)
    {
        // 只要按住時才長（避免亂跳）
        if (!holding) return;

        float h = baseHeight + p * growPerPress;
        targetHeight = Mathf.Clamp(h, baseHeight, maxHeight);

        // 若你朋友狗狗腳本要知道長度，也可以送值過去
        dogController.SendMessage("OnLengthChanged", targetHeight, SendMessageOptions.DontRequireReceiver);
    }

    // 給狗狗腳本呼叫：縮回原本長度
    public void ResetLength()
    {
        targetHeight = baseHeight;
    }
}