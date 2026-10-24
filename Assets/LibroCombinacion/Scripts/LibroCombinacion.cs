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
        [SerializeField] private string combinacion = "1 - 2 - 3 - 4";
        [SerializeField] private bool contienePista = true;
        [SerializeField, Range(10f, 150f)] private float anguloParaMostrar = 65f;

        private float anguloCerrado;
        private PapelExtraible papelExtraible;

        public bool Abierto { get; private set; }

        private void Awake()
        {
            if (portada == null || hojaConPista == null || textoCombinacion == null)
            {
                Debug.LogError("LIBRO: faltan referencias de la portada o de la pista.", this);
                enabled = false;
                return;
            }

            anguloCerrado = portada.localEulerAngles.y;
            papelExtraible = hojaConPista.GetComponent<PapelExtraible>();
            textoCombinacion.text = combinacion;
            if (!contienePista)
            {
                foreach (TextMeshPro texto in hojaConPista.GetComponentsInChildren<TextMeshPro>(true))
                    texto.enabled = false;
            }
            hojaConPista.SetActive(false);
        }

        private void Update()
        {
            float giro = Mathf.Abs(Mathf.DeltaAngle(anguloCerrado, portada.localEulerAngles.y));
            bool abiertaAhora = giro >= anguloParaMostrar;
            if (abiertaAhora == Abierto) return;

            Abierto = abiertaAhora;
            if (Abierto || papelExtraible == null || !papelExtraible.Extraido)
                hojaConPista.SetActive(Abierto);
            if (Abierto && contienePista) Debug.Log("LIBRO_ABIERTO: pista de la caja fuerte visible.", this);
        }

        [ContextMenu("Abrir portada para prueba")]
        public void AbrirParaPrueba()
        {
            if (Application.isPlaying && enabled) portada.localRotation = Quaternion.Euler(0f, 110f, 0f);
        }

        [ContextMenu("Cerrar portada para prueba")]
        public void CerrarParaPrueba()
        {
            if (Application.isPlaying && enabled) portada.localRotation = Quaternion.Euler(0f, anguloCerrado, 0f);
        }
    }
}
