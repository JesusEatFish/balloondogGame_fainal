using UnityEngine;
using UnityEngine.SceneManagement;

public class CubeDogController : MonoBehaviour
{
    [Header("Upward Length Control (Scale Y)")]
    public int maxPressForLength = 15;     
    public float minHeight = 1.0f;         // 最短高度（Y）
    public float maxHeight = 6.0f;         // 最長高度（Y）
    public float smoothSpeed = 12f;

    [Header("Explosion Rule")]
    public int explodePress = 16;

    [Header("Restart by Holding")]
    public float restartHoldSeconds = 3f;

    // ---- runtime ----
    int currentP = 0;
    bool isExploded = false;

    bool isButtonHeld = false;
    float holdStartTime = 0f;

    Vector3 originalScale;
    float targetHeight;

    void Start()
    {
        originalScale = transform.localScale;
        targetHeight = originalScale.y;
    }

    void Update()
    {
        // Exploded: hold to restart
        if (isExploded && isButtonHeld)
        {
            if (Time.time - holdStartTime >= restartHoldSeconds)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            return;
        }

        // Smooth scale Y only (upward growth handled by pivot parenting)
        float newY = Mathf.Lerp(transform.localScale.y, targetHeight, Time.deltaTime * smoothSpeed);
        transform.localScale = new Vector3(originalScale.x, newY, originalScale.z);
    }

    public void OnPressCount(int p)
    {
        if (isExploded) return;

        currentP = p;

        // explode at 16
        if (currentP >= explodePress)
        {
            Explode();
            return;
        }

        // map 0..15 -> minHeight..maxHeight
        int clamped = Mathf.Clamp(currentP, 0, maxPressForLength);
        float t = (maxPressForLength == 0) ? 0f : (float)clamped / maxPressForLength; // 0..1
        targetHeight = Mathf.Lerp(minHeight, maxHeight, t);
    }

    public void OnButtonHold(bool down)
    {
        isButtonHeld = down;
        if (isExploded && down)
        {
            holdStartTime = Time.time;
        }
    }

    void Explode()
    {
        isExploded = true;
        Debug.Log("Cube Dog BOOM!");

        transform.localScale = originalScale * 1.3f;

        var mr = GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;
    }
}