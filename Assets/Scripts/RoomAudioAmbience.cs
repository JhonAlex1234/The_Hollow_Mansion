using UnityEngine;

/// <summary>Ambiente espacial audible solo dentro de una habitacion.</summary>
[RequireComponent(typeof(AudioSource))]
[DisallowMultipleComponent]
public sealed class RoomAudioAmbience : MonoBehaviour
{
    [SerializeField] private Transform listener;
    [SerializeField] private Bounds roomBounds;
    [SerializeField, Range(0f, 1f)] private float volume = 0.45f;
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.25f;
    [SerializeField, Min(0.01f)] private float edgeFadeDistance = 0.25f;

    private AudioSource source;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.volume = 0f;
    }

    private void LateUpdate()
    {
        // Comprobamos si el oyente está dentro de la habitación.
        bool inside = listener != null && roomBounds.Contains(listener.position);
        float targetVolume = 0f;
        if (inside)
        {
            Vector3 position = listener.position;
            Vector3 min = roomBounds.min;
            Vector3 max = roomBounds.max;
            Vector3 edgeDistances = Vector3.Min(position - min, max - position);
            float edgeDistance = Mathf.Min(edgeDistances.x,
                Mathf.Min(edgeDistances.y, edgeDistances.z));
            targetVolume = volume * Mathf.Clamp01(edgeDistance / edgeFadeDistance);
            if (targetVolume > 0f && !source.isPlaying) source.Play();
        }

        // Fundimos el volumen para que el ambiente no cambie bruscamente al cruzar el límite.
        source.volume = Mathf.MoveTowards(source.volume, targetVolume,
            volume * Time.unscaledDeltaTime / fadeSeconds);
        if (!inside && source.volume <= 0f && source.isPlaying) source.Stop();
    }

    private void OnDisable()
    {
        if (source == null) return;
        source.volume = 0f;
        source.Stop();
    }
}
