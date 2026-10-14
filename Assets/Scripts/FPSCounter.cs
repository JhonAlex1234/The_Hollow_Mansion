using UnityEngine;
using TMPro;

public class VRFPSCounter : MonoBehaviour
{
    [SerializeField] private TMP_Text fpsText;
    [SerializeField] private float updateInterval = 0.5f;

    private float timer;
    private int frames;

    private void Update()
    {
        frames++;
        timer += Time.unscaledDeltaTime;

        if (timer >= updateInterval)
        {
            float fps = frames / timer;

            if (fpsText != null)
                fpsText.text = $"FPS: {fps:F0}";

            frames = 0;
            timer = 0f;
        }
    }
}