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
        private Mesh mallaSueloColision;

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

            AsegurarColisionFuenteNueva();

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

        private void OnDestroy()
        {
            if (mallaSueloColision) Destroy(mallaSueloColision);
        }

        private void AsegurarColisionFuenteNueva()
        {
            Transform modelo = transform.Find("fountain_4_light");
            if (!modelo) return;

            Bounds limites = new Bounds();
            bool hayMalla = false;
            foreach (MeshFilter filtro in modelo.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filtro.sharedMesh) continue;
                Bounds local = filtro.sharedMesh.bounds;
                Matrix4x4 matriz = transform.worldToLocalMatrix * filtro.transform.localToWorldMatrix;
                for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++)
                for (int z = 0; z < 2; z++)
                {
                    Vector3 punto = matriz.MultiplyPoint3x4(new Vector3(
                        x == 0 ? local.min.x : local.max.x,
                        y == 0 ? local.min.y : local.max.y,
                        z == 0 ? local.min.z : local.max.z));
                    if (!hayMalla) { limites = new Bounds(punto, Vector3.zero); hayMalla = true; }
                    else limites.Encapsulate(punto);
                }

                MeshCollider colision = filtro.GetComponent<MeshCollider>();
                if (!colision) colision = filtro.gameObject.AddComponent<MeshCollider>();
                colision.sharedMesh = filtro.sharedMesh;
                colision.convex = false;
                colision.isTrigger = false;
            }
            if (!hayMalla || transform.Find("Colision_pila_inferior")) return;

            float radio = Mathf.Max(0.25f, agua.localScale.x * 1.18f);
            float grosor = Mathf.Max(0.06f, radio * 0.08f);
            float alturaBorde = Mathf.Max(0.18f, limites.size.y * 0.27f);
            Vector3 centro = new Vector3(agua.localPosition.x, 0f, agua.localPosition.z);
            Transform colisiones = new GameObject("Colision_pila_inferior").transform;
            colisiones.SetParent(transform, false);

            const int segmentos = 24;
            for (int i = 0; i < segmentos; i++)
            {
                float angulo = 2f * Mathf.PI * i / segmentos;
                Transform tramo = new GameObject("Borde " + i).transform;
                tramo.SetParent(colisiones, false);
                tramo.localPosition = centro + new Vector3(
                    radio * Mathf.Cos(angulo), limites.min.y + alturaBorde * 0.5f,
                    radio * Mathf.Sin(angulo));
                tramo.localRotation = Quaternion.Euler(0f, -angulo * Mathf.Rad2Deg - 90f, 0f);
                BoxCollider pared = tramo.gameObject.AddComponent<BoxCollider>();
                pared.size = new Vector3(2f * radio * Mathf.Tan(Mathf.PI / segmentos) + grosor,
                    alturaBorde, grosor);
            }

            GameObject suelo = new GameObject("Fondo fisico de la pila");
            suelo.transform.SetParent(colisiones, false);
            suelo.transform.localPosition = centro + Vector3.up * posicionBolaLocal.y;
            mallaSueloColision = CrearSueloCircular(radio, segmentos);
            suelo.AddComponent<MeshCollider>().sharedMesh = mallaSueloColision;
        }

        private static Mesh CrearSueloCircular(float radio, int segmentos)
        {
            Vector3[] vertices = new Vector3[2 + segmentos * 2];
            int[] triangulos = new int[segmentos * 12];
            vertices[1] = Vector3.down * 0.06f;
            int indice = 0;
            for (int i = 0; i < segmentos; i++)
            {
                float angulo = 2f * Mathf.PI * i / segmentos;
                Vector3 borde = new Vector3(radio * Mathf.Cos(angulo), 0f, radio * Mathf.Sin(angulo));
                vertices[2 + i * 2] = borde;
                vertices[3 + i * 2] = borde + vertices[1];
                int siguiente = (i + 1) % segmentos;
                int arriba = 2 + i * 2, abajo = arriba + 1;
                int arribaSiguiente = 2 + siguiente * 2, abajoSiguiente = arribaSiguiente + 1;
                triangulos[indice++] = 0; triangulos[indice++] = arribaSiguiente; triangulos[indice++] = arriba;
                triangulos[indice++] = 1; triangulos[indice++] = abajo; triangulos[indice++] = abajoSiguiente;
                triangulos[indice++] = arriba; triangulos[indice++] = arribaSiguiente; triangulos[indice++] = abajo;
                triangulos[indice++] = abajo; triangulos[indice++] = arribaSiguiente; triangulos[indice++] = abajoSiguiente;
            }
            Mesh malla = new Mesh { name = "Fondo fisico de la fuente", vertices = vertices, triangles = triangulos };
            malla.RecalculateBounds();
            return malla;
        }
    }
}
