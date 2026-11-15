using Oculus.Interaction;
using UnityEngine;

/// <summary>Desplaza un cajón solo hacia delante/atrás al agarrarlo en VR.</summary>
public class CajonDeslizanteTransformer : MonoBehaviour, ITransformer
{
    [SerializeField, Min(0.05f)] private float recorridoMaximo = 0.32f;

    private AudioSource sonidoCajon;
    private bool sonidoIniciado;

    private IGrabbable agarrable;
    private Transform objetivo;
    private Vector3 posicionCerrada;
    private Quaternion rotacionCerrada;
    private float manoAlEmpezar;
    private float aperturaAlEmpezar;

    public float AperturaNormalizada
    {
        get
        {
            if (objetivo == null || recorridoMaximo <= 0f) return 0f;
            return Mathf.Clamp01((posicionCerrada.z - objetivo.localPosition.z) / recorridoMaximo);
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
        if (agarrable.GrabPoints.Count == 0) return;
        manoAlEmpezar = PosicionManoLocal().z;
        aperturaAlEmpezar = posicionCerrada.z - objetivo.localPosition.z;
        sonidoIniciado = false;
    }

    public void UpdateTransform()
    {
        if (agarrable.GrabPoints.Count == 0) return;

        // El frente del mueble mira hacia -Z; tirar de la mano en esa dirección abre el cajón.
        float desplazamientoMano = manoAlEmpezar - PosicionManoLocal().z;
        float apertura = Mathf.Clamp(aperturaAlEmpezar + desplazamientoMano, 0f, recorridoMaximo);
        objetivo.localPosition = posicionCerrada + Vector3.back * apertura;
        objetivo.localRotation = rotacionCerrada;
        if (!sonidoIniciado &&
            sonidoCajon != null &&
            Mathf.Abs(apertura - aperturaAlEmpezar) >= 0.01f)
        {
           sonidoCajon.Play();
          sonidoIniciado = true;
        }
        if (sonidoCajon != null &&
            (apertura >= recorridoMaximo - 0.005f || apertura <= 0.005f))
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
