using Oculus.Interaction;
using TMPro;
using UnityEngine;

/// <summary>Convierte el giro de una rueda en una cifra de 0 a 9.</summary>
public class DialCajaFuerte : MonoBehaviour
{
    [SerializeField] private Transform rueda;
    [SerializeField] private TMP_Text cifraVisible;
    [SerializeField] private Grabbable agarrable;
    [SerializeField, Range(0, 9)] private int cifraInicial;
    [SerializeField] private bool sentidoInverso;

    public int CifraActual { get; private set; }
    public bool EstaAgarrado => agarrable != null && agarrable.GrabPoints.Count > 0;

    private float anguloInicial;
    private AudioSource sonidoDial;
    private bool sonidoListo;

    private void Reset()
    {
        rueda = transform;
        agarrable = GetComponent<Grabbable>();
        cifraVisible = GetComponentInChildren<TMP_Text>();
    }

    private void Awake()
    {
        if (rueda == null) rueda = transform;
        if (agarrable == null) agarrable = rueda.GetComponent<Grabbable>();
        if (rueda == null || cifraVisible == null || agarrable == null)
        {
            Debug.LogError("DialCajaFuerte necesita Rueda, Cifra Visible y Grabbable.", this);
            enabled = false;
            return;
        }

        anguloInicial = rueda.localEulerAngles.z;
        sonidoDial = GetComponentInParent<AudioSource>();
        ActualizarCifra();
        sonidoListo = true;
    }

    private void Update()
    {
        ActualizarCifra();
    }

    private void ActualizarCifra()
    {
        float giro = Mathf.DeltaAngle(anguloInicial, rueda.localEulerAngles.z);
        int pasos = Mathf.RoundToInt(giro / 36f) * (sentidoInverso ? -1 : 1);
        int cifraAnterior = CifraActual;
        CifraActual = ((cifraInicial + pasos) % 10 + 10) % 10;
        if (sonidoListo && CifraActual != cifraAnterior && sonidoDial != null && sonidoDial.clip != null)
        {
            sonidoDial.PlayOneShot(sonidoDial.clip);
        }
        cifraVisible.text = CifraActual.ToString();
    }
}
