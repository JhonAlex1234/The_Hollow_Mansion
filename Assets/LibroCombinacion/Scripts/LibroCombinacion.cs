using TMPro;
using UnityEngine;

namespace IRV.Libro
{
    /// <summary>Muestra la pista solo cuando se abre la portada del libro.</summary>
    public sealed class LibroCombinacion : MonoBehaviour
    {
        [SerializeField] private Transform portada;
        [SerializeField] private GameObject hojaConPista;
        [SerializeField] private TextMeshPro textoCombinacion;
        [SerializeField] private PuzleCajaFuerte cajaFuerte;
        [SerializeField] private bool contienePista = true;
        [SerializeField, Range(10f, 150f)] private float anguloParaMostrar = 65f;

        private float anguloCerrado;
        private PapelExtraible papelExtraible;

        public bool Abierto { get; private set; }

        private void Awake()
        {
            if (portada == null || hojaConPista == null || textoCombinacion == null)
            {
                enabled = false;
                return;
            }

            anguloCerrado = portada.localEulerAngles.y;
            papelExtraible = hojaConPista.GetComponent<PapelExtraible>();
            if (!contienePista)
            {
                foreach (TextMeshPro texto in hojaConPista.GetComponentsInChildren<TextMeshPro>(true))
                    texto.enabled = false;
            }
            hojaConPista.SetActive(false);
        }

        private void Start()
        {
            if (contienePista && cajaFuerte != null)
                // Mostramos en el libro la combinación generada por la caja fuerte.
                textoCombinacion.text = cajaFuerte.CombinacionTexto;
        }

        private void Update()
        {
            float giro = Mathf.Abs(Mathf.DeltaAngle(anguloCerrado, portada.localEulerAngles.y));
            // Revelamos la pista cuando la portada supera el ángulo de apertura.
            bool abiertaAhora = giro >= anguloParaMostrar;
            if (abiertaAhora == Abierto) return;

            Abierto = abiertaAhora;
            if (Abierto || papelExtraible == null || !papelExtraible.Extraido)
                hojaConPista.SetActive(Abierto);
        }

    }
}
