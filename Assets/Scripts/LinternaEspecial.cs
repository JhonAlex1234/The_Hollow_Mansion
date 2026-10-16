using Oculus.Interaction;
using UnityEngine;

/// <summary>Marca la única linterna capaz de revelar las inscripciones.</summary>
public class LinternaEspecial : MonoBehaviour
{
    [SerializeField] private Light foco;
    [SerializeField] private Grabbable agarrable;

    public Light Foco => foco;
    public bool FocoListo => foco != null && foco.enabled && foco.gameObject.activeInHierarchy
        && foco.type == LightType.Spot;
    public int PuntosDeAgarre => agarrable != null ? agarrable.GrabPoints.Count : 0;
    public bool ListaParaRevelar => FocoListo && PuntosDeAgarre > 0;

    private void Reset()
    {
        agarrable = GetComponent<Grabbable>();
        foco = GetComponentInChildren<Light>();
    }

    private void Awake()
    {
        if (agarrable == null) agarrable = GetComponent<Grabbable>();
        if (foco == null) foco = GetComponentInChildren<Light>();
        if (foco == null || agarrable == null)
            Debug.LogWarning("LinternaEspecial necesita un foco Spot y un Grabbable asignados.", this);
    }
}
