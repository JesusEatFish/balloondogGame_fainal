using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Threading;
using UnityEngine;

public class ArduinoSerialReader : MonoBehaviour
{
    [Header("Serial Settings")]
    // Windows 請設 COM3, COM4... Mac 請設 /dev/tty...
    public string portName = "COM3";
    public int baudRate = 9600;

    [Header("Optional: Print raw lines")]
    public bool logRaw = true;

    // 我們不需要 receiver 了，直接呼叫 GameManager
    // public MonoBehaviour receiver; 

    private SerialPort sp;
    private Thread readThread;
    private volatile bool keepReading = false;

    private readonly Queue<string> lineQueue = new Queue<string>();
    private readonly object queueLock = new object();

    void Start()
    {
        OpenSerial();
    }

    void Update()
    {
        // 在主執行緒中處理收到的訊息
        while (true)
        {
            string line = null;
            lock (queueLock)
            {
                if (lineQueue.Count > 0) line = lineQueue.Dequeue();
            }
            if (line == null) break;

            if (logRaw) Debug.Log("RAW: " + line);

            HandleLine(line);
        }
    }

    void OnDestroy()
    {
        CloseSerial();
    }

    public void OpenSerial()
    {
        try
        {
            sp = new SerialPort(portName, baudRate);
            sp.NewLine = "\n";
            sp.ReadTimeout = 200;

            sp.Open();
            Debug.Log("Serial opened: " + portName);

            keepReading = true;
            readThread = new Thread(ReadLoop);
            readThread.Start();
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to open serial: " + e.Message);
        }
    }

    public void CloseSerial()
    {
        try
        {
            keepReading = false;
            if (readThread != null && readThread.IsAlive) readThread.Join(300);

            if (sp != null && sp.IsOpen) sp.Close();
        }
        catch { }
    }

    private void ReadLoop()
    {
        while (keepReading)
        {
            try
            {
                string line = sp.ReadLine();
                line = line.Trim();

                if (!string.IsNullOrEmpty(line))
                {
                    lock (queueLock) lineQueue.Enqueue(line);
                }
            }
            catch (TimeoutException) { }
            catch (Exception) { }
        }
    }

    // --- 修改這裡：串接 GameManager ---
    private void HandleLine(string line)
    {
        // 你的 Arduino code 傳送: BTN=DOWN
        // 當收到這個訊號時，我們就呼叫遊戲的通用輸入
        if (line == "BTN=DOWN")
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.HandleGlobalInput();
            }
        }
        
        // 如果你也想保留 P= 的功能 (除錯用，或未來擴充用)
        // 可以在這裡寫，但目前遊戲只要知道「按下了」就好
        /*
        if (line.StartsWith("P="))
        {
            // 例如可以在 Console 印出來看看
            Debug.Log("Arduino Press Count: " + line);
        }
        */
    }
}