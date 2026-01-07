using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("連結設定")]
    [SerializeField] PlayerStretch playerStretch; // 記得把狗狗拖進這裡

    [Header("UI 設定")]
    [SerializeField] GameObject startScreenUI;
    [SerializeField] GameObject gameUI;
    [SerializeField] Text scoreText;
    [SerializeField] Text timerText; 
    [SerializeField] GameObject perfectUI;
    [SerializeField] GameObject gameOverUI;
    [SerializeField] Text finalScoreText;
    [SerializeField] GameObject hintButton;

    [Header("遊戲設定")]
    [SerializeField] float restartDoublePressInterval = 1.0f;
    [SerializeField] float gameDuration = 30f; 

    public bool IsGamePlaying { get; private set; } = false;
    public bool IsGameOver { get; private set; } = false;

    private int score = 0;
    private int startClickCount = 0;
    private int gameOverPressCount = 0;
    private float firstGameOverPressTime = 0f;
    
    private float remainingTime;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        IsGamePlaying = false;
        IsGameOver = false;
        score = 0;
        
        remainingTime = gameDuration;

        if (startScreenUI != null) startScreenUI.SetActive(true);
        if (gameUI != null) gameUI.SetActive(false);
        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (perfectUI != null) perfectUI.SetActive(false);
        if (hintButton != null) hintButton.SetActive(true);

        UpdateScoreDisplay();
        UpdateTimerDisplay(); 
    }

    // --- 這裡修正了：只有一個 Update ---
    void Update()
    {
        // 1. 遊戲進行中的計時邏輯
        if (IsGamePlaying && !IsGameOver)
        {
            remainingTime -= Time.deltaTime;
            UpdateTimerDisplay();

            if (remainingTime <= 0)
            {
                remainingTime = 0;
                Debug.Log("時間到！");
                TriggerGameOver(true); // 時間到算勝利
            }
        }

        // 2. 鍵盤輸入 (空白鍵) -> 統一呼叫 HandleGlobalInput
        // 注意：這裡只處理鍵盤，Arduino 是由 ArduinoSerialReader 直接呼叫 HandleGlobalInput
        if (Input.GetKeyDown(KeyCode.Space))
        {
            HandleGlobalInput();
        }
    }

    // --- 通用輸入入口 (鍵盤與Arduino都走這) ---
    public void HandleGlobalInput()
    {
        // A. 還沒開始 -> 處理開始
        if (!IsGamePlaying && !IsGameOver)
        {
            HandleStartInput();
            return;
        }

        // B. 遊戲結束 -> 處理重來
        if (IsGameOver)
        {
            HandleRestartInput();
            return;
        }

        // C. 遊戲中 -> 叫狗狗伸長
        if (IsGamePlaying)
        {
            if (playerStretch != null)
            {
                playerStretch.TriggerStretchFromManager();
            }
        }
    }

    void HandleStartInput()
    {
        startClickCount++;
        if (startClickCount >= 2) StartGame();
    }

    void StartGame()
    {
        IsGamePlaying = true;
        if (startScreenUI != null) startScreenUI.SetActive(false);
        if (hintButton != null) hintButton.SetActive(false);
        if (gameUI != null) gameUI.SetActive(true);
        
        remainingTime = gameDuration;
    }

    void HandleRestartInput()
    {
        float now = Time.time;
        if (gameOverPressCount == 0)
        {
            gameOverPressCount = 1;
            firstGameOverPressTime = now;
        }
        else if (gameOverPressCount == 1)
        {
            if (now - firstGameOverPressTime <= restartDoublePressInterval) RestartScene();
            else { gameOverPressCount = 1; firstGameOverPressTime = now; }
        }
    }

    public void AddScore(int amount)
    {
        score += amount;
        UpdateScoreDisplay();
    }

    public void ShowPerfect() { StartCoroutine(PerfectRoutine()); }

    public void TriggerGameOver(bool isWin = false)
    {
        IsGamePlaying = false;
        IsGameOver = true;

        if (gameOverUI != null)
        {
            gameOverUI.SetActive(true);
            if (finalScoreText != null) 
            {
                if (isWin) // 時間到
                {
                    finalScoreText.text = "TIME UP!\nScore: " + score.ToString();
                    finalScoreText.color = Color.yellow;
                }
                else // 掉下去
                {
                    finalScoreText.text = "GAME OVER\nScore: " + score.ToString();
                    finalScoreText.color = Color.white;
                }
            }
        }
    }

    void UpdateScoreDisplay() { if (scoreText != null) scoreText.text = score.ToString(); }

    void UpdateTimerDisplay()
    {
        if (timerText != null)
        {
            timerText.text = remainingTime.ToString("F1"); 
            if (remainingTime <= 5f) timerText.color = Color.red;
            else timerText.color = Color.white;
        }
    }

    void RestartScene() { SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
    
    System.Collections.IEnumerator PerfectRoutine() {
        if (perfectUI != null) { perfectUI.SetActive(true); yield return new WaitForSeconds(0.6f); perfectUI.SetActive(false); }
    }
}