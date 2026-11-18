using TMPro;
using UnityEngine;

/// <summary>
/// Revela una inscripcion al iluminar el espejo con la linterna especial.
/// Conserva el comportamiento original con TMP si no se asigna un Renderer
/// de inscripcion. Si se asigna, revela la textura de ese Renderer gradualmente.
/// Compatible con Unity 6 + URP.
/// </summary>
public class EspejoRevelador : MonoBehaviour
{
    [Header("Configuracion original (conservar referencias)")]
    [SerializeField] private LinternaEspecial linternaEspecial;
    [SerializeField] private Collider superficie;
    [SerializeField] private TMP_Text mensaje;
    [SerializeField] private TMP_Text mensajeReverso;
    [SerializeField, Min(0.1f)] private float distanciaMaxima = 1.5f;
    [SerializeField] private bool conservarRevelado;
    [SerializeField] private AudioClip sonidoRevelacion;

    [Header("Nuevo: revelado visual opcional")]
    [Tooltip("Mesh Renderer del Quad con el material de inscripcion. Si queda vacio, funciona como antes.")]
    [SerializeField] private Renderer inscripcionRenderer;
    [SerializeField, Min(0.01f)] private float radioRevelado = 0.19f;
    [SerializeField, Range(0.005f, 0.3f)] private float suavidadBorde = 0.065f;
    [SerializeField, Min(0.01f)] private float duracionFundido = 0.18f;
    [SerializeField, Min(0f)] private float suavizadoMovimiento = 0.035f;

    private AudioSource fuenteAudio;
    private bool mensajeVisibleAnterior;
    private bool descubierto;
    private float intensidadActual;
    private Vector3 ultimoPunto;
    private bool tieneUltimoPunto;
    private MaterialPropertyBlock bloque;

    private static readonly int RevealCenter = Shader.PropertyToID("_RevealCenter");
    private static readonly int RevealRadius = Shader.PropertyToID("_RevealRadius");
    private static readonly int RevealSoftness = Shader.PropertyToID("_RevealSoftness");
    private static readonly int RevealIntensity = Shader.PropertyToID("_RevealIntensity");
    private static readonly int RevealFull = Shader.PropertyToID("_RevealFull");

    private void Awake()
    {
        fuenteAudio = GetComponent<AudioSource>();
        if (superficie == null) superficie = GetComponent<Collider>();
        bloque = new MaterialPropertyBlock();

        // El mensaje es obligatorio solo si NO usamos una inscripcion con shader.
        if (linternaEspecial == null || superficie == null ||
            (mensaje == null && inscripcionRenderer == null))
        {
            Debug.LogError("EspejoRevelador: asigna Linterna Especial, Superficie y un Mensaje o Inscripcion Renderer.", this);
            enabled = false;
        }

        if (inscripcionRenderer != null &&
            (inscripcionRenderer.sharedMaterial == null ||
             !inscripcionRenderer.sharedMaterial.HasProperty(RevealIntensity)))
        {
            Debug.LogWarning("EspejoRevelador: el material de la inscripcion no usa el shader Espejo/InscripcionRevelable.", this);
        }
    }

    private void OnEnable()
    {
        intensidadActual = 0f;
        tieneUltimoPunto = false;
        mensajeVisibleAnterior = false;
        MostrarMensajes(false);
        ActualizarInscripcion(false);
    }

    private void OnDisable()
    {
        // Restaurar el comportamiento original solo cuando no se usa el nuevo shader.
        MostrarMensajes(inscripcionRenderer == null);
        intensidadActual = 0f;
        ActualizarInscripcion(false);
    }

    private void Update()
    {
        Vector3 puntoImpacto;
        bool iluminado = HazAlcanzaEspejo(out puntoImpacto);

        if (iluminado)
        {
            descubierto = true;
            if (!tieneUltimoPunto || suavizadoMovimiento <= 0f)
            {
                ultimoPunto = puntoImpacto;
            }
            else
            {
                float velocidad = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.001f, suavizadoMovimiento));
                ultimoPunto = Vector3.Lerp(ultimoPunto, puntoImpacto, velocidad);
            }
            tieneUltimoPunto = true;
        }

        bool visible = iluminado || (conservarRevelado && descubierto);

        // Misma condicion y mismo clip que en el puzle original.
        if (visible && !mensajeVisibleAnterior &&
            fuenteAudio != null && sonidoRevelacion != null &&
            !fuenteAudio.isPlaying)
        {
            fuenteAudio.PlayOneShot(sonidoRevelacion);
        }

        mensajeVisibleAnterior = visible;

        if (inscripcionRenderer == null)
        {
            // Compatibilidad: sin nuevo renderer, el puzle hace exactamente lo de antes.
            MostrarMensajes(visible);
        }
        else
        {
            // Mantener asignados los TMP del companero, pero sin dibujarlos.
            MostrarMensajes(false);
            intensidadActual = Mathf.MoveTowards(
                intensidadActual, visible ? 1f : 0f,
                Time.deltaTime / Mathf.Max(0.01f, duracionFundido));
            ActualizarInscripcion(conservarRevelado && descubierto);
        }
    }

    private bool HazAlcanzaEspejo(out Vector3 puntoImpacto)
    {
        puntoImpacto = Vector3.zero;
        if (!linternaEspecial.FocoListo || linternaEspecial.PuntosDeAgarre == 0)
            return false;

        Light foco = linternaEspecial.Foco;
        if (foco == null) return false;

        Vector3 origen = foco.transform.position;
        float alcance = Mathf.Min(distanciaMaxima, foco.range);

        // Solo cuenta el primer collider alcanzado por el eje central de la linterna.
        if (!Physics.Raycast(origen, foco.transform.forward, out RaycastHit impacto, alcance))
            return false;

        if (impacto.collider != superficie) return false;

        puntoImpacto = impacto.point;
        return true;
    }

    public void OcultarDeNuevo()
    {
        descubierto = false;
        mensajeVisibleAnterior = false;
        intensidadActual = 0f;
        tieneUltimoPunto = false;
        MostrarMensajes(false);
        ActualizarInscripcion(false);
    }

    private void MostrarMensajes(bool visible)
    {
        if (mensaje != null) mensaje.enabled = visible;
        if (mensajeReverso != null) mensajeReverso.enabled = visible;
    }

    private void ActualizarInscripcion(bool revelarTodo)
    {
        if (inscripcionRenderer == null) return;
        inscripcionRenderer.GetPropertyBlock(bloque);
        bloque.SetVector(RevealCenter, new Vector4(ultimoPunto.x, ultimoPunto.y, ultimoPunto.z, 0f));
        bloque.SetFloat(RevealRadius, radioRevelado);
        bloque.SetFloat(RevealSoftness, Mathf.Min(suavidadBorde, radioRevelado * 0.95f));
        bloque.SetFloat(RevealIntensity, intensidadActual);
        bloque.SetFloat(RevealFull, revelarTodo ? 1f : 0f);
        inscripcionRenderer.SetPropertyBlock(bloque);
    }
}
