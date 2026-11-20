using UnityEngine;
using UnityEngine.Serialization;

namespace IRV.TazasCajon
{
    /// <summary>
    /// Al colocar correctamente la taza que falta, la fija en su sitio y
    /// abre simultaneamente las dos puertas inferiores del armario.
    /// Se conserva el nombre de la clase para no perder el componente
    /// ya configurado en el prefab MesaTazas_Cajon.
    /// </summary>
    public sealed class TazasAbrenCajon : MonoBehaviour
    {
        [Header("Puzle de las tazas")]
        [SerializeField] private Transform tazaFaltante;
        [SerializeField] private TazaAgarrableQuest agarre;
        [SerializeField] private Transform lugarCorrecto;
        [SerializeField, Min(0.02f)] private float radioDeEncaje = 0.10f;
        [SerializeField, Range(0f, 90f)] private float inclinacionMaxima = 35f;

        [Header("Puertas inferiores del armario")]
        [SerializeField] private Transform puertaIzquierda;
        [SerializeField] private Transform puertaDerecha;
        [SerializeField, Range(-160f, 160f)] private float anguloPuertaIzquierda = 105f;
        [SerializeField, Range(-160f, 160f)] private float anguloPuertaDerecha = -105f;
        [SerializeField, Min(10f)] private float velocidadApertura = 95f;

        [Header("Sonido de las puertas")]
        [FormerlySerializedAs("sonidoCajon")]
        [SerializeField] private AudioClip sonidoPuertas;

        private Rigidbody cuerpoTaza;
        private Quaternion rotacionCerradaIzquierda;
        private Quaternion rotacionCerradaDerecha;
        private bool resuelto;

        public bool Resuelto => resuelto;
        // Se mantiene esta propiedad por compatibilidad con otros scripts.
        // Ahora devuelve el angulo de apertura (en grados), no el desplazamiento del cajon.
        public float Apertura => !puertaIzquierda ? 0f : Quaternion.Angle(rotacionCerradaIzquierda, puertaIzquierda.localRotation);

        private void Awake()
        {
            if (!tazaFaltante || !agarre || !lugarCorrecto || !puertaIzquierda || !puertaDerecha)
            {
                Debug.LogError("TAZAS: faltan referencias de taza, agarre, lugar correcto o AMBAS puertas inferiores.", this);
                enabled = false;
                return;
            }
            if (puertaIzquierda == puertaDerecha)
            {
                Debug.LogError("TAZAS: ambas referencias de puerta apuntan al mismo objeto.", this);
                enabled = false;
                return;
            }

            cuerpoTaza = tazaFaltante.GetComponent<Rigidbody>();
            if (!cuerpoTaza)
            {
                Debug.LogError("TAZAS: la taza movil necesita Rigidbody.", tazaFaltante);
                enabled = false;
                return;
            }

            rotacionCerradaIzquierda = puertaIzquierda.localRotation;
            rotacionCerradaDerecha = puertaDerecha.localRotation;
        }

        private void Update()
        {
            if (!resuelto)
            {
                if (!agarre.EstaAgarrada && EstaEnSuSitio()) Resolver();
                return;
            }

            float paso = velocidadApertura * Time.unscaledDeltaTime;
            Quaternion izquierdaAbierta = rotacionCerradaIzquierda * Quaternion.Euler(0f, anguloPuertaIzquierda, 0f);
            Quaternion derechaAbierta = rotacionCerradaDerecha * Quaternion.Euler(0f, anguloPuertaDerecha, 0f);

            puertaIzquierda.localRotation = Quaternion.RotateTowards(puertaIzquierda.localRotation, izquierdaAbierta, paso);
            puertaDerecha.localRotation = Quaternion.RotateTowards(puertaDerecha.localRotation, derechaAbierta, paso);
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
            cuerpoTaza.linearVelocity = Vector3.zero;
            cuerpoTaza.angularVelocity = Vector3.zero;
            cuerpoTaza.isKinematic = true;
            cuerpoTaza.useGravity = false;
            tazaFaltante.SetPositionAndRotation(lugarCorrecto.position, lugarCorrecto.rotation);
            agarre.enabled = false;

            if (sonidoPuertas != null)
            {
                Vector3 centroArmario = (puertaIzquierda.position + puertaDerecha.position) * 0.5f;
                AudioSource.PlayClipAtPoint(sonidoPuertas, centroArmario, 0.8f);
            }
            Debug.Log("TAZAS_ARMARIO_RESUELTO: taza colocada; se abren las dos puertas inferiores.", this);
        }

        [ContextMenu("Colocar taza correcta (prueba en Play)")]
        private void ResolverParaPrueba()
        {
            if (Application.isPlaying && !resuelto) Resolver();
        }
    }
}
