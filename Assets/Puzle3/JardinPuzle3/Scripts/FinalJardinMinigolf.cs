using MiniGolf;
using UnityEngine;
using UnityEngine.Events;

namespace IRV.JardinPuzle3
{
    /// <summary>Activa el final cuando la bola compartida entra en el hoyo.</summary>
    public sealed class FinalJardinMinigolf : MonoBehaviour
    {
        [SerializeField] private GolfBall bola;
        [SerializeField] private UnityEvent alCompletar;
        [SerializeField] private AudioClip musicaFinal;
        [SerializeField, Range(0f, 1f)] private float volumenMusicaFinal = 0.7f;

        public bool FinalActivado { get; private set; }

        private void Awake()
        {
            if (!bola)
            {
                Debug.LogError("JARDIN: falta la GolfBall del minigolf.", this);
                enabled = false;
                return;
            }
        }

        private void ReproducirMusicaFinal()
        {
            if (!musicaFinal) return;

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = musicaFinal;
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = volumenMusicaFinal;
            source.PlayDelayed(bola.CupDropSoundDuration + 0.15f);
        }

        private void Update()
        {
            if (FinalActivado || !bola.Holed) return;
            FinalActivado = true;
            if (bola.scoreboard && bola.scoreboard.TryGetComponent<GolfScoreboard>(out var marcador))
                marcador.CompleteExperience(bola.Strokes);
            ReproducirMusicaFinal();
            alCompletar?.Invoke();
            Debug.Log("JARDIN_EXPERIENCIA_COMPLETADA: la bola del jardín entró en el hoyo.", this);
        }
    }
}
