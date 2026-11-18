using UnityEngine;

namespace IRV.CampanaArmario
{
    /// <summary>Abre la puerta al tocar la campana con el badajo mientras se sostiene.</summary>
    public sealed class CampanaAbreArmario : MonoBehaviour
    {
        [SerializeField] private Transform centroCampana;
        [SerializeField] private Transform puntaBadajo;
        [SerializeField] private BadajoAgarrableQuest agarreBadajo;
        [SerializeField] private Transform puerta;
        [SerializeField, Min(0.05f)] private float distanciaDeToque = 0.18f;
        [SerializeField, Range(30f, 160f)] private float anguloDeApertura = 105f;
        [SerializeField, Min(10f)] private float velocidadDeApertura = 95f;
        [SerializeField] private AudioClip sonidoPuerta;
        [SerializeField, Range(0f, 1f)] private float volumenPuerta = 1f;

        private Quaternion rotacionCerrada;
        private AudioSource sonido;
        private AudioSource audioPuerta;
        private bool resuelto;
        private bool puntaEstabaFuera;

        public bool Resuelto => resuelto;
        public float AnguloActual => !puerta ? 0f : Quaternion.Angle(rotacionCerrada, puerta.localRotation);

        private void Awake()
        {
            if (!centroCampana || !puntaBadajo || !agarreBadajo || !puerta)
            {
                Debug.LogError("CAMPANA: faltan referencias de la campana, el badajo o la puerta.", this);
                enabled = false;
                return;
            }
            rotacionCerrada = puerta.localRotation;
            sonido = centroCampana.GetComponent<AudioSource>();
            if (sonidoPuerta != null)
            {
                audioPuerta = puerta.gameObject.AddComponent<AudioSource>();
                audioPuerta.playOnAwake = false;
                // La campana se acciona lejos de la puerta: evita que la distancia oculte su apertura.
                audioPuerta.spatialBlend = 0f;
                audioPuerta.volume = volumenPuerta;
            }
            puntaEstabaFuera = true;
        }

        private void FixedUpdate()
        {
            if (resuelto) return;
            float distancia = Vector3.Distance(puntaBadajo.position, centroCampana.position);
            bool dentro = distancia <= distanciaDeToque;
            if (dentro && puntaEstabaFuera && agarreBadajo.EstaAgarrado)
                Resolver();
            puntaEstabaFuera = !dentro;
        }

        private void Update()
        {
            if (!resuelto) return;
            Quaternion abierta = rotacionCerrada * Quaternion.Euler(0f, anguloDeApertura, 0f);
            puerta.localRotation = Quaternion.RotateTowards(puerta.localRotation, abierta,
                velocidadDeApertura * Time.deltaTime);
        }

        private void Resolver()
        {
            resuelto = true;
            if (sonido) sonido.PlayOneShot(CrearSonidoCampana());
            if (audioPuerta != null) audioPuerta.PlayOneShot(sonidoPuerta);
            Debug.Log("CAMPANA_ARMARIO_RESUELTO: el badajo ha tocado la campana; se abre el armario.", this);
        }

        [ContextMenu("Tocar campana (prueba en Play)")]
        private void ResolverParaPrueba()
        {
            if (Application.isPlaying && !resuelto) Resolver();
        }

        private static AudioClip CrearSonidoCampana()
        {
            const int frecuenciaMuestreo = 22050;
            const float duracion = 1.3f;
            int muestras = Mathf.RoundToInt(frecuenciaMuestreo * duracion);
            float[] datos = new float[muestras];
            for (int i = 0; i < muestras; i++)
            {
                float t = (float)i / frecuenciaMuestreo;
                float envolvente = Mathf.Exp(-3.8f * t);
                datos[i] = envolvente * (0.36f * Mathf.Sin(2f * Mathf.PI * 660f * t) +
                    0.17f * Mathf.Sin(2f * Mathf.PI * 997f * t) +
                    0.09f * Mathf.Sin(2f * Mathf.PI * 1340f * t));
            }
            AudioClip clip = AudioClip.Create("Toque_de_campana", muestras, 1, frecuenciaMuestreo, false);
            clip.SetData(datos, 0);
            return clip;
        }
    }
}
