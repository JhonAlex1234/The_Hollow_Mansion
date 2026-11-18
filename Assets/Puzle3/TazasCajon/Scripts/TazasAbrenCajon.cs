using UnityEngine;

namespace IRV.TazasCajon
{
    /// <summary>Encaja la taza que falta en su marca y abre el cajón inferior.</summary>
    public sealed class TazasAbrenCajon : MonoBehaviour
    {
        [SerializeField] private Transform tazaFaltante;
        [SerializeField] private TazaAgarrableQuest agarre;
        [SerializeField] private Transform lugarCorrecto;
        [SerializeField] private Transform cajon;
        [SerializeField, Min(0.02f)] private float radioDeEncaje = 0.10f;
        [SerializeField, Range(0f, 90f)] private float inclinacionMaxima = 35f;
        [SerializeField, Min(0.05f)] private float recorridoCajon = 0.34f;
        [SerializeField, Min(0.05f)] private float velocidadCajon = 0.38f;
        [SerializeField] private AudioClip sonidoCajon;

        private Rigidbody cuerpoTaza;
        private Vector3 cajonCerrado;
        private bool resuelto;
        private float inicioApertura;
        private float duracionApertura;

        public bool Resuelto => resuelto;
        public float Apertura => !cajon ? 0f : cajonCerrado.z - cajon.localPosition.z;

        private void Awake()
        {
            if (!tazaFaltante || !agarre || !lugarCorrecto || !cajon)
            {
                Debug.LogError("TAZAS: faltan referencias de la taza, el lugar correcto o el cajón.", this);
                enabled = false;
                return;
            }
            cuerpoTaza = tazaFaltante.GetComponent<Rigidbody>();
            if (!cuerpoTaza)
            {
                Debug.LogError("TAZAS: la taza móvil necesita Rigidbody.", tazaFaltante);
                enabled = false;
                return;
            }
            cajonCerrado = cajon.localPosition;
        }

        private void Update()
        {
            if (!resuelto)
            {
                if (!agarre.EstaAgarrada && EstaEnSuSitio()) Resolver();
                return;
            }
            Vector3 abierto = cajonCerrado + Vector3.back * recorridoCajon;
            float progreso = Mathf.Clamp01((Time.unscaledTime - inicioApertura) / duracionApertura);
            cajon.localPosition = Vector3.Lerp(cajonCerrado, abierto, progreso);
        }

        private bool EstaEnSuSitio()
        {
            Vector3 diferencia = lugarCorrecto.position - tazaFaltante.position;
            Vector2 horizontal = new Vector2(diferencia.x, diferencia.z);
            return horizontal.magnitude <= radioDeEncaje &&
                   Mathf.Abs(diferencia.y) <= 0.07f &&
                   Vector3.Angle(tazaFaltante.up, lugarCorrecto.up) <= inclinacionMaxima;
        }

        private void Resolver()
        {
            resuelto = true;
            inicioApertura = Time.unscaledTime;
            duracionApertura = Mathf.Max(0.05f, sonidoCajon != null
                ? sonidoCajon.length
                : recorridoCajon / velocidadCajon);
            cuerpoTaza.linearVelocity = Vector3.zero;
            cuerpoTaza.angularVelocity = Vector3.zero;
            cuerpoTaza.isKinematic = true;
            cuerpoTaza.useGravity = false;
            tazaFaltante.SetPositionAndRotation(lugarCorrecto.position, lugarCorrecto.rotation);
            agarre.enabled = false;
            if (sonidoCajon != null)
                AudioSource.PlayClipAtPoint(sonidoCajon, cajon.position, 0.8f);
            Debug.Log("TAZAS_CAJON_RESUELTO: taza colocada; el cajón se abre.", this);
        }

        [ContextMenu("Colocar taza correcta (prueba en Play)")]
        private void ResolverParaPrueba()
        {
            if (Application.isPlaying && !resuelto) Resolver();
        }
    }
}
