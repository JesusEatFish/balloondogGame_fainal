using UnityEngine;
using System.Collections;

public class PlayerStretch : MonoBehaviour
{
    [Header("音效設定")]
    [SerializeField] AudioSource bgmAudio;      
    [SerializeField] AudioSource gameOverAudio; 

    [Header("相機震動與律動設定")]
    [SerializeField] float idleShakeSpeed = 1.0f;
    [SerializeField] float idleShakeAmount = 0.1f;
    [SerializeField] float clickShakeIntensity = 0.05f; 
    [SerializeField] float clickShakeDuration = 0.1f;   
    [SerializeField] float explodeShakeIntensity = 0.4f; 
    [SerializeField] float explodeShakeDuration = 0.6f;  

    [Header("點擊伸縮設定")]
    [SerializeField] float lengthPerClick = 0.6f; 
    [SerializeField] float rotateSpeed = 300f;    
    [SerializeField] float timeToAutoFall = 0.8f;   
    [SerializeField] float shrinkSpeed = 15f;    
    
    [Header("限制設定")]
    [SerializeField] int maxClicks = 15; 
    private int currentClickCount = 0;

    [Header("Dog Frames (0~124)")]
    [SerializeField] Sprite[] normalFrames;
    [Header("Explosion Frames (125~132)")]
    [SerializeField] Sprite[] explodeFrames;
    [SerializeField] float frameStepDuration = 0.01f;

    private int currentFrame = 0;
    private Coroutine frameRoutine;   

    [Header("判定區域設定")]
    [SerializeField] float detectionHeight = 15f;    
    [SerializeField] float detectionWidthOffset = 0.5f; 
    [SerializeField] float detectionYOffset = 0f;
    [SerializeField] float landingTolerance = 0.3f; // 寬容度

    [Header("攝影機設定")]
    [SerializeField] Transform mainCamera; 
    [SerializeField] float camFollowSpeed = 5f;

    [Header("邏輯用長度")]
    [SerializeField] float baseStickLength = 1.2f; 
    private float stickLengthLogic = 1.0f;

    // --- 內部狀態變數 ---
    private SpriteRenderer sr;
    private Transform dogSprite; 
    private bool isStretching = false;
    private bool isRotating = false;
    private bool isMoving = false; 
    private float targetRotation = -90f;
    private Vector3 initialCamPos;
    private float fallTimer = 0f; 
    
    private Vector3 noiseOffset = Vector3.zero;

    void Start() {
        dogSprite = transform.GetChild(0); 
        sr = dogSprite.GetComponent<SpriteRenderer>();
        if (mainCamera != null) initialCamPos = mainCamera.position;

        if (bgmAudio != null) bgmAudio.Play();
        if (gameOverAudio != null) gameOverAudio.Stop();

        UpdateDogColor();

        isStretching = false;
        isRotating = false;
        isMoving = false;
        fallTimer = 0f;
        transform.localEulerAngles = Vector3.zero;
        stickLengthLogic = baseStickLength;
    }

    void Update() {
        // 如果遊戲還沒開始或已經結束，就不執行任何狗狗的邏輯
        if (GameManager.Instance.IsGameOver || !GameManager.Instance.IsGamePlaying) {
            return;
        }

        // --- 持續性的風吹律動 ---
        UpdateCameraIdleShake();

        if (isMoving) return;

        // 注意：這裡不再偵測 Input.GetKeyDown(KeyCode.Space)
        // 輸入已經統一交給 GameManager 處理，再由 Manager 呼叫下面的 TriggerStretchFromManager

        if (isStretching && !isRotating) {
            fallTimer -= Time.deltaTime;
            UpdateCameraPosition();

            if (fallTimer <= 0) {
                isStretching = false;
                isRotating = true;
            }
        }

        if (isRotating) {
            float angle = Mathf.MoveTowardsAngle(transform.localEulerAngles.z, targetRotation, rotateSpeed * Time.deltaTime);
            transform.localEulerAngles = new Vector3(0, 0, angle);
            
            if (Mathf.Abs(angle - targetRotation) < 0.1f) {
                isRotating = false;
                CheckLanding();
            }
        }
    }

    // --- 公開方法：給 GameManager 呼叫用 ---
    public void TriggerStretchFromManager()
    {
        TriggerStretchOnce();
    }
    
    // --- 核心動作邏輯 ---
    void TriggerStretchOnce()
    {
        if (isRotating || isMoving || GameManager.Instance.IsGameOver) return;

        currentClickCount++;
        stickLengthLogic = baseStickLength + currentClickCount * lengthPerClick;

        if (currentClickCount == maxClicks + 1)
        {
            StartCoroutine(ExplosionThenGameOver());
            return;
        }

        if (currentClickCount > maxClicks + 1) return;

        if (!isStretching)
        {
            PrepareAtEdge();
            isStretching = true;
        }

        AddLength();
        fallTimer = timeToAutoFall;
        StartCoroutine(ShakeCamera(clickShakeDuration, clickShakeIntensity));
        UpdateFrameByClicks(currentClickCount);
    }

    void CheckLanding() {
        float stickLength = stickLengthLogic;
        float stickEndX = transform.position.x + stickLength;

        GameObject[] platforms = GameObject.FindGameObjectsWithTag("Platform");

        Collider2D targetPlatform = null;
        Collider2D currentPlatform = null;

        // 1. 抓出腳下的平台
        Vector2 checkPos = transform.position; 
        checkPos.x -= 0.2f; 
        RaycastHit2D groundHit = Physics2D.Raycast(checkPos, Vector2.down, 2f);
        if (groundHit.collider != null && groundHit.collider.CompareTag("Platform")) {
            currentPlatform = groundHit.collider;
        }

        foreach (var go in platforms) {
            Collider2D col = go.GetComponent<Collider2D>();
            if (col == null) continue;
            if (col == currentPlatform) continue;
            if (col.bounds.max.x < transform.position.x) continue;

            // 2. 寬容度判定
            float left = col.bounds.min.x - landingTolerance; 
            float right = col.bounds.max.x + landingTolerance;

            if (stickEndX >= left && stickEndX <= right) {
                targetPlatform = col;
                break;
            }
        }

        if (targetPlatform != null) {
            float platformCenterX = targetPlatform.bounds.center.x;
            
            // Perfect 判定
            if (Mathf.Abs(stickEndX - platformCenterX) < (0.35f + landingTolerance * 0.5f)) {
                GameManager.Instance.AddScore(2); // 回報給 Manager 加分
                GameManager.Instance.ShowPerfect(); // 回報給 Manager 顯示特效
            } else {
                GameManager.Instance.AddScore(1); // 回報給 Manager 加分
            }

            Vector3 targetPos = new Vector3(targetPlatform.bounds.max.x - 0.05f, transform.position.y, transform.position.z);
            StartCoroutine(ShrinkMoveRoutine(targetPos));
        } else {
            Explode();
        }
    }

    void PrepareAtEdge() {
        RaycastHit2D hit = Physics2D.Raycast(transform.position + Vector3.up * 0.5f, Vector2.down, 2f);
        if (hit.collider != null && hit.collider.CompareTag("Platform")) {
            float edgeX = hit.collider.bounds.max.x;
            transform.position = new Vector3(edgeX - 0.05f, transform.position.y, transform.position.z);
        }
    }

    IEnumerator ShrinkMoveRoutine(Vector3 targetPos) {
        isMoving = true;
        // 視覺縮回 (播回第0張)
        UpdateFrameByClicks(0); 

        while (Vector3.Distance(transform.position, targetPos) > 0.05f) {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, shrinkSpeed * Time.deltaTime);
            
            // 保持 Scale 為 1，避免跟動畫衝突
            dogSprite.localScale = Vector3.one;
            
            if (mainCamera != null) {
                Vector3 camTarget = new Vector3(transform.position.x, initialCamPos.y, initialCamPos.z);
                mainCamera.position = Vector3.Lerp(mainCamera.position, camTarget, Time.deltaTime * camFollowSpeed);
            }
            yield return null;
        }
        transform.position = targetPos;
        FindObjectOfType<PlatformGenerator>()?.SpawnNewPlatform();
        ResetDog();
        isMoving = false;
    }

    void Explode() {
        // 回報給 Manager 遊戲失敗
        GameManager.Instance.TriggerGameOver(false);

        if (bgmAudio != null) bgmAudio.Stop();      
        if (gameOverAudio != null) gameOverAudio.Play(); 
        StartCoroutine(ShakeCamera(explodeShakeDuration, explodeShakeIntensity));
        if (sr != null) sr.color = Color.black;
    }

    void ResetDog() {
        dogSprite.localScale = Vector3.one;
        transform.localEulerAngles = Vector3.zero;
        UpdateDogColor();
        fallTimer = 0;
        currentClickCount = 0; 
        stickLengthLogic = baseStickLength;
    }

    void UpdateDogColor() {
        if (currentClickCount <= 5) sr.color = new Color(0.4f, 1f, 0.8f);
        else if (currentClickCount <= 10) sr.color = new Color(1f, 0.8f, 0f);
        else sr.color = Color.red;
    }

    // --- 動畫播放邏輯 (保持不變) ---
    void UpdateFrameByClicks(int clicks)
    {
        if (sr == null || normalFrames == null) return;
        int target = 0;

        if (clicks <= 0) target = 0;
        else if (clicks <= 5)  target = MapToRange(clicks, 1, 5, 0, 60);
        else if (clicks <= 10) target = MapToRange(clicks, 6, 10, 61, 103);
        else if (clicks <= 15) target = MapToRange(clicks, 11, 15, 104, 124);
        else target = 124;

        target = Mathf.Clamp(target, 0, normalFrames.Length - 1);

        if (frameRoutine != null) StopCoroutine(frameRoutine);
        frameRoutine = StartCoroutine(PlayFramesToTarget(target));
    }

    int MapToRange(int value, int inMin, int inMax, int outMin, int outMax)
    {
        float t = (inMax == inMin) ? 1f : (float)(value - inMin) / (float)(inMax - inMin); 
        int frame = Mathf.RoundToInt(Mathf.Lerp(outMin, outMax, t));
        return frame;
    }

    IEnumerator PlayFramesToTarget(int targetFrame)
    {
        if (targetFrame >= currentFrame)
        {
            for (int f = currentFrame; f <= targetFrame; f++)
            {
                currentFrame = f;
                sr.sprite = normalFrames[currentFrame];
                yield return new WaitForSeconds(frameStepDuration);
            }
        }
        else
        {
            for (int f = currentFrame; f >= targetFrame; f--)
            {
                currentFrame = f;
                sr.sprite = normalFrames[currentFrame];
                yield return new WaitForSeconds(frameStepDuration);
            }
        }
    }

    IEnumerator ExplosionThenGameOver()
    {
        isStretching = false;
        isRotating = false;
        if (frameRoutine != null) StopCoroutine(frameRoutine);
        yield return StartCoroutine(PlayExplosionFrames());
        Explode();
    }

    IEnumerator PlayExplosionFrames()
    {
        if (explodeFrames == null) yield break;
        for (int i = 0; i < explodeFrames.Length; i++)
        {
            sr.sprite = explodeFrames[i];
            yield return new WaitForSeconds(frameStepDuration);
        }
    }
    
    // --- Arduino 舊版接口 (可保留作為備用) ---
    public void OnPressCount(int p) {
        // 現在我們統一走 Manager 的 HandleGlobalInput
        // 所以如果 Arduino 呼叫這個，我們轉發給 Manager 即可
        GameManager.Instance.HandleGlobalInput();
    }

    // --- 相機特效與輔助線 ---
    void UpdateCameraIdleShake() {
        if (mainCamera == null) return;
        float seed = Time.time * idleShakeSpeed;
        float x = (Mathf.PerlinNoise(seed, 0f) - 0.5f) * 2f * idleShakeAmount;
        float y = (Mathf.PerlinNoise(0f, seed) - 0.5f) * 2f * idleShakeAmount;
        noiseOffset = new Vector3(x, y, 0);
        mainCamera.position += noiseOffset * Time.deltaTime * 60f; 
    }

    void UpdateCameraPosition() {
        if (mainCamera != null && dogSprite.localScale.y > 5f) {
            float targetCamY = initialCamPos.y + (dogSprite.localScale.y - 5f) * 0.5f;
            Vector3 targetPos = new Vector3(mainCamera.position.x, targetCamY, mainCamera.position.z);
            mainCamera.position = Vector3.Lerp(mainCamera.position, targetPos, camFollowSpeed * Time.deltaTime);
        }
    }

    IEnumerator ShakeCamera(float duration, float intensity) {
        if (mainCamera == null) yield break;
        float elapsed = 0.0f;
        while (elapsed < duration) {
            float x = Random.Range(-1f, 1f) * intensity;
            float y = Random.Range(-1f, 1f) * intensity;
            mainCamera.position += new Vector3(x, y, 0);
            elapsed += Time.deltaTime;
            yield return null;
        }
    }
    
    void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        float stickLength = stickLengthLogic;
        Vector2 checkCenter = (Vector2)transform.position + new Vector2(stickLength / 2f, detectionYOffset);
        Vector2 checkSize = new Vector2(stickLength + detectionWidthOffset, detectionHeight);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(checkCenter, checkSize);
    }

    void AddLength() {
        // 確保不改 Scale，只改 Frame 和顏色
        UpdateFrameByClicks(currentClickCount);
        UpdateDogColor();
    }
}