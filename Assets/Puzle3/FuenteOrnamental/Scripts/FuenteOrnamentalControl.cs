using UnityEngine;
using MiniGolf;

namespace IRV.Fuente
{
    /// <summary>Abre la fuente al girar el grifo, vacía el agua y libera la bola.</summary>
    public sealed class FuenteOrnamentalControl : MonoBehaviour
    {
        [SerializeField] private Transform grifo;
        [SerializeField] private Transform agua;
        [SerializeField] private GameObject bolaOculta;
        [SerializeField] private GolfBall bolaDelMinigolf;
        [SerializeField, Range(15f, 150f)] private float anguloParaAbrir = 65f;
        [SerializeField, Min(0.1f)] private float duracionVaciado = 2.5f;

        private float anguloInicial;
        private Vector3 posicionInicialAgua;
        private Vector3 escalaInicialAgua;
        private float progreso;
        private bool vaciando;
        private GameObject bolaEnUso;

        public bool Vaciada { get; private set; }
        public GameObject BolaEnUso => bolaEnUso;

        private void Awake()
        {
            if (grifo == null || agua == null || bolaOculta == null)
            {
                Debug.LogError("FUENTE: faltan referencias del grifo, agua o bola.", this);
                enabled = false;
                return;
            }

            anguloInicial = grifo.localEulerAngles.z;
            posicionInicialAgua = agua.localPosition;
            escalaInicialAgua = agua.localScale;
            agua.gameObject.SetActive(true);
            bolaOculta.SetActive(false);
            bolaEnUso = bolaDelMinigolf ? bolaDelMinigolf.gameObject : bolaOculta;
            if (bolaDelMinigolf) PosicionarBolaDelMinigolf();
            bolaEnUso.SetActive(false);
        }

        private void Update()
        {
            if (Vaciada) return;

            if (!vaciando)
            {
                float giro = Mathf.Abs(Mathf.DeltaAngle(anguloInicial, grifo.localEulerAngles.z));
                if (giro >= anguloParaAbrir) vaciando = true;
                return;
            }

            progreso = Mathf.Clamp01(progreso + Time.deltaTime / duracionVaciado);
            // El cilindro de agua se encoge hacia su fondo, sin atravesar el recipiente.
            agua.localScale = new Vector3(escalaInicialAgua.x,
                escalaInicialAgua.y * (1f - progreso), escalaInicialAgua.z);
            agua.localPosition = posicionInicialAgua - Vector3.up * escalaInicialAgua.y * progreso;

            if (progreso < 1f) return;
            agua.gameObject.SetActive(false);
            if (bolaDelMinigolf) PosicionarBolaDelMinigolf();
            bolaEnUso.SetActive(true);
            Vaciada = true;
            Debug.Log("FUENTE_VACIADA: la bola de golf está disponible.", this);
        }

        [ContextMenu("Abrir grifo para prueba")]
        public void AbrirGrifoParaPrueba()
        {
            if (enabled && !Vaciada) vaciando = true;
        }

        private void PosicionarBolaDelMinigolf()
        {
            var esfera = bolaDelMinigolf.GetComponent<SphereCollider>();
            if (!esfera)
            {
                Debug.LogError("FUENTE: la bola del minigolf necesita su SphereCollider.", bolaDelMinigolf);
                enabled = false;
                return;
            }
            float radio = esfera.radius * Mathf.Max(
                Mathf.Abs(bolaDelMinigolf.transform.lossyScale.x),
                Mathf.Abs(bolaDelMinigolf.transform.lossyScale.y),
                Mathf.Abs(bolaDelMinigolf.transform.lossyScale.z));
            Vector3 centroFondo = transform.TransformPoint(new Vector3(0.24f, 0.64f, -0.10f));
            Vector3 destino = centroFondo + transform.up * (radio + 0.002f);
            Rigidbody cuerpo = bolaDelMinigolf.GetComponent<Rigidbody>();
            if (cuerpo)
            {
                cuerpo.linearVelocity = Vector3.zero;
                cuerpo.angularVelocity = Vector3.zero;
                cuerpo.position = destino;
            }
            bolaDelMinigolf.transform.position = destino;
        }
    }
}
