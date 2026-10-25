using MiniGolf;
using UnityEngine;
using UnityEngine.Events;

namespace IRV.JardinPuzle3
{
    /// <summary>Activa el final cuando la bola compartida entra en el hoyo.</summary>
    public sealed class FinalJardinMinigolf : MonoBehaviour
    {
        [SerializeField] private GolfBall bola;
        [SerializeField] private GameObject cartelFinal;
        [SerializeField] private UnityEvent alCompletar;

        public bool FinalActivado { get; private set; }

        private void Awake()
        {
            if (!bola || !cartelFinal)
            {
                Debug.LogError("JARDIN: faltan la GolfBall o el cartel final.", this);
                enabled = false;
                return;
            }
            cartelFinal.SetActive(false);
        }

        private void Update()
        {
            if (FinalActivado || !bola.Holed) return;
            FinalActivado = true;
            cartelFinal.SetActive(true);
            alCompletar?.Invoke();
            Debug.Log("JARDIN_EXPERIENCIA_COMPLETADA: la bola del jardín entró en el hoyo.", this);
        }
    }
}
