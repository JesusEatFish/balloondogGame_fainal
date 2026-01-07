using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems; // 引用這行才能偵測按下的事件
using System.Collections;

public class HintButtonAnim : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("搖擺設定")]
    [SerializeField] float shakeInterval = 2.0f; // 每幾秒搖一次
    [SerializeField] float shakeDuration = 0.5f; // 搖一次持續多久
    [SerializeField] float shakeAngle = 10f;     // 搖晃的角度幅度
    [SerializeField] float shakeSpeed = 20f;     // 搖晃的速度

    [Header("點擊下沉設定")]
    [SerializeField] float pressDownDistance = 15f; // 按下時往下移多少像素

    private RectTransform rectTransform;
    private Vector2 originalPosition;
    private float timer = 0f;
    private bool isPressed = false;
    private Coroutine shakeCoroutine;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        // 記錄按鈕原本的位置，這樣放開時才能彈回來
        originalPosition = rectTransform.anchoredPosition;
    }

    void Update()
    {
        // 如果正在被按住，就不進行搖擺計時
        if (isPressed) return;

        timer += Time.deltaTime;

        // 時間到 -> 開始搖擺
        if (timer >= shakeInterval)
        {
            timer = 0f;
            if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
            shakeCoroutine = StartCoroutine(ShakeRoutine());
        }
    }

    // --- 搖擺動畫邏輯 ---
    IEnumerator ShakeRoutine()
    {
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            // 如果中途被按下了，立刻停止搖擺並歸零角度
            if (isPressed)
            {
                rectTransform.localRotation = Quaternion.identity;
                yield break;
            }

            elapsed += Time.deltaTime;
            
            // 使用 Sin 波產生左右搖擺的效果
            // Mathf.Sin 產生 -1 ~ 1 的數值，乘上 shakeAngle 就是角度
            float zAngle = Mathf.Sin(elapsed * shakeSpeed) * shakeAngle;
            
            // 隨著時間衰減 (讓搖擺慢慢停下來，比較自然)
            float decay = 1.0f - (elapsed / shakeDuration);
            zAngle *= decay;

            rectTransform.localRotation = Quaternion.Euler(0, 0, zAngle);

            yield return null;
        }

        // 確保最後回到正中間 (0度)
        rectTransform.localRotation = Quaternion.identity;
    }

    // --- 點擊事件 (按下) ---
    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        // 停止目前的搖擺
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        rectTransform.localRotation = Quaternion.identity;

        // 往下移動
        rectTransform.anchoredPosition = new Vector2(originalPosition.x, originalPosition.y - pressDownDistance);
    }

    // --- 點擊事件 (放開) ---
    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        // 回到原本位置
        rectTransform.anchoredPosition = originalPosition;
        
        // 重置計時器，讓放開後過兩秒才開始搖
        timer = 0f;
    }
}