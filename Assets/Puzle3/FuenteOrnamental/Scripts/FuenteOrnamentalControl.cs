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
        [SerializeField] private Vector3 posicionBolaLocal = new Vector3(0.24f, 0.64f, -0.10f);
        [SerializeField, Range(15f, 150f)] private float anguloParaAbrir = 65f;
        [SerializeField, Min(0.1f)] private float duracionVaciado = 2.5f;
        [SerializeField] private AudioClip sonidoVaciado;
        [SerializeField, Range(0f, 1f)] private float volumenVaciado = 1f;

        private float anguloInicial;
        private Vector3 posicionInicialAgua;
        private Vector3 escalaInicialAgua;
        private float progreso;
        private bool vaciando;
        private GameObject bolaEnUso;
        private AudioSource audioVaciado;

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
            if (sonidoVaciado != null)
            {
                audioVaciado = gameObject.AddComponent<AudioSource>();
                audioVaciado.playOnAwake = false;
                audioVaciado.spatialBlend = 1f;
                audioVaciado.minDistance = 4f;
                audioVaciado.maxDistance = 18f;
                audioVaciado.clip = sonidoVaciado;
                audioVaciado.volume = volumenVaciado;
            }
        }

        private void Update()
        {
            if (Vaciada) return;

            if (!vaciando)
            {
                float giro = Mathf.Abs(Mathf.DeltaAngle(anguloInicial, grifo.localEulerAngles.z));
                if (giro >= anguloParaAbrir) IniciarVaciado();
                return;
            }

            progreso = Mathf.Clamp01(progreso + Time.deltaTime / duracionVaciado);
            if (audioVaciado != null)
                audioVaciado.volume = volumenVaciado * Mathf.Clamp01((1f - progreso) / 0.25f);
            // El cilindro de agua se encoge hacia su fondo, sin atravesar el recipiente.
            agua.localScale = new Vector3(escalaInicialAgua.x,
                escalaInicialAgua.y * (1f - progreso), escalaInicialAgua.z);
            agua.localPosition = posicionInicialAgua - Vector3.up * escalaInicialAgua.y * progreso;

            if (progreso < 1f) return;
            if (audioVaciado != null) audioVaciado.Stop();
            agua.gameObject.SetActive(false);
            if (bolaDelMinigolf) PosicionarBolaDelMinigolf();
            bolaEnUso.SetActive(true);
            Vaciada = true;
            Debug.Log("FUENTE_VACIADA: la bola de golf está disponible.", this);
        }

        [ContextMenu("Abrir grifo para prueba")]
        public void AbrirGrifoParaPrueba()
        {
            if (enabled && !Vaciada) IniciarVaciado();
        }

        private void IniciarVaciado()
        {
            if (vaciando) return;
            vaciando = true;
            if (audioVaciado != null) audioVaciado.Play();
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
            Vector3 centroFondo = transform.TransformPoint(posicionBolaLocal);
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
