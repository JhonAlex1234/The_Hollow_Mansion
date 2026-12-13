using Oculus.Interaction;
using UnityEngine;

/// <summary>
/// Desplaza un cajón al agarrarlo en VR, restringiendo el movimiento
/// a un eje LOCAL de su objeto padre. Cada cajón puede elegir su eje.
/// </summary>
public class CajonDeslizanteTransformer : MonoBehaviour, ITransformer
{
    private enum EjeApertura
    {
        MenosZ,
        MasZ,
        MenosX,
        MasX
    }

    [Header("Movimiento del cajón")]
    [SerializeField, Min(0.05f)] private float recorridoMaximo = 0.32f;
    [Tooltip("Dirección de apertura respecto a los ejes LOCALES del padre del cajón. -Z mantiene el comportamiento original.")]
    [SerializeField] private EjeApertura ejeApertura = EjeApertura.MenosZ;

    private AudioSource sonidoCajon;
    private bool sonidoIniciado;

    private IGrabbable agarrable;
    private Transform objetivo;
    private Vector3 posicionCerrada;
    private Quaternion rotacionCerrada;
    private Vector3 manoAlEmpezar;
    private float aperturaAlEmpezar;

    private Vector3 DireccionAperturaLocal
    {
        get
        {
            switch (ejeApertura)
            {
                case EjeApertura.MasZ: return Vector3.forward;
                case EjeApertura.MenosX: return Vector3.left;
                case EjeApertura.MasX: return Vector3.right;
                default: return Vector3.back;
            }
        }
    }

    public float AperturaNormalizada
    {
        get
        {
            if (objetivo == null || recorridoMaximo <= 0f) return 0f;
            float apertura = Vector3.Dot(objetivo.localPosition - posicionCerrada, DireccionAperturaLocal);
            return Mathf.Clamp01(apertura / recorridoMaximo);
        }
    }

    public void Initialize(IGrabbable grabbable)
    {
        agarrable = grabbable;
        objetivo = grabbable.Transform;
        posicionCerrada = objetivo.localPosition;
        rotacionCerrada = objetivo.localRotation;
        sonidoCajon = GetComponent<AudioSource>();
    }

    public void BeginTransform()
    {
        if (agarrable == null || objetivo == null || agarrable.GrabPoints.Count == 0) return;
        manoAlEmpezar = PosicionManoLocal();
        aperturaAlEmpezar = Vector3.Dot(objetivo.localPosition - posicionCerrada, DireccionAperturaLocal);
        sonidoIniciado = false;
    }

    public void UpdateTransform()
    {
        if (agarrable == null || objetivo == null || agarrable.GrabPoints.Count == 0) return;

        // La mano y el cajón se calculan en el MISMO espacio: coordenadas locales del padre.
        // Proyectamos el movimiento de la mano sobre el único eje permitido del cajón.
        float desplazamientoMano = Vector3.Dot(PosicionManoLocal() - manoAlEmpezar, DireccionAperturaLocal);
        float apertura = Mathf.Clamp(aperturaAlEmpezar + desplazamientoMano, 0f, recorridoMaximo);

        objetivo.localPosition = posicionCerrada + DireccionAperturaLocal * apertura;
        objetivo.localRotation = rotacionCerrada;

        // Iniciamos el sonido cuando el cajón empieza a moverse de verdad.
        if (!sonidoIniciado && sonidoCajon != null && Mathf.Abs(apertura - aperturaAlEmpezar) >= 0.01f)
        {
            sonidoCajon.Play();
            sonidoIniciado = true;
        }

        if (sonidoCajon != null && (apertura >= recorridoMaximo - 0.005f || apertura <= 0.005f))
        {
            sonidoCajon.Stop();
        }
    }

    public void EndTransform() { }

    private Vector3 PosicionManoLocal()
    {
        Vector3 posicion = agarrable.GrabPoints[0].position;
        return objetivo.parent != null ? objetivo.parent.InverseTransformPoint(posicion) : posicion;
    }
}