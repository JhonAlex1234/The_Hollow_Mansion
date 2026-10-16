using TMPro;
using UnityEngine;

/// <summary>Revela un mensaje mientras el haz de la linterna especial alcanza el espejo.</summary>
public class EspejoRevelador : MonoBehaviour
{
    [SerializeField] private LinternaEspecial linternaEspecial;
    [SerializeField] private Collider superficie;
    [SerializeField] private TMP_Text mensaje;
    [SerializeField] private TMP_Text mensajeReverso;
    [SerializeField, Min(0.1f)] private float distanciaMaxima = 1.5f;
    [SerializeField] private bool conservarRevelado;
    [Header("Diagnóstico durante Play")]
    [SerializeField] private string estadoActual;

    private bool descubierto;

    private void Awake()
    {
        if (superficie == null) superficie = GetComponent<Collider>();
        if (linternaEspecial == null || superficie == null || mensaje == null)
        {
            Debug.LogError("EspejoRevelador: asigna Linterna Especial, Superficie y Mensaje.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        MostrarMensajes(false);
    }

    private void OnDisable()
    {
        // Al desactivar este componente, el texto vuelve a mostrarse.
        // Facilita comprobar la posición del texto por separado del detector.
        MostrarMensajes(true);
    }

    private void Update()
    {
        bool iluminado = HazAlcanzaEspejo();
        if (iluminado) descubierto = true;
        MostrarMensajes(iluminado || (conservarRevelado && descubierto));
    }

    private bool HazAlcanzaEspejo()
    {
        if (!linternaEspecial.FocoListo)
        {
            estadoActual = "Foco apagado, inactivo o no es Spot";
            return false;
        }

        if (linternaEspecial.PuntosDeAgarre == 0)
        {
            estadoActual = "El Grabbable asignado no registra el agarre";
            return false;
        }

        Light foco = linternaEspecial.Foco;
        Vector3 origen = foco.transform.position;
        float alcance = Mathf.Min(distanciaMaxima, foco.range);

        // El eje central del haz debe tocar este espejo antes que otro objeto.
        // Así puede iluminarse cualquier punto de la superficie, no solo su centro.
        if (!Physics.Raycast(origen, foco.transform.forward, out RaycastHit impacto, alcance))
        {
            estadoActual = "El eje del foco no toca ningún collider";
            return false;
        }

        if (impacto.collider != superficie)
        {
            estadoActual = "El foco toca primero: " + impacto.collider.name;
            return false;
        }

        estadoActual = "Espejo iluminado; texto visible";
        return true;
    }

    public void OcultarDeNuevo()
    {
        descubierto = false;
        MostrarMensajes(false);
    }

    private void MostrarMensajes(bool visible)
    {
        if (mensaje != null) mensaje.enabled = visible;
        if (mensajeReverso != null) mensajeReverso.enabled = visible;
    }
}
