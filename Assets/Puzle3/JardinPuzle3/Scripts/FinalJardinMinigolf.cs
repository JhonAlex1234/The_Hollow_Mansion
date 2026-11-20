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

        private void Update()
        {
            if (FinalActivado || !bola.Holed) return;
            FinalActivado = true;
            if (bola.scoreboard && bola.scoreboard.TryGetComponent<GolfScoreboard>(out var marcador))
                marcador.CompleteExperience(bola.Strokes);
            alCompletar?.Invoke();
            Debug.Log("JARDIN_EXPERIENCIA_COMPLETADA: la bola del jardín entró en el hoyo.", this);
        }
    }
}
