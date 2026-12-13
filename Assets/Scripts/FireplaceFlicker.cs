using UnityEngine;

[RequireComponent(typeof(Light))]
public sealed class FireplaceFlicker : MonoBehaviour
{
    [SerializeField] private float baseIntensity = 0.8f;
    [SerializeField] private float variation = 0.18f;
    [SerializeField] private float speed = 3.2f;

    private Light fireLight;

    private void Awake()
    {
        fireLight = GetComponent<Light>();
    }

    private void Update()
    {
        // Variamos suavemente la intensidad de la luz para imitar el fuego.
        float noise = Mathf.PerlinNoise(Time.time * speed, 0.37f);
        fireLight.intensity = baseIntensity + variation * (noise * 2f - 1f);
    }
}
