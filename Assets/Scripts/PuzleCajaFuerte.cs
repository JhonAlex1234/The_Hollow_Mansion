using UnityEngine;
using UnityEngine.Events;

/// <summary>Comprueba las cifras de los diales y anuncia la apertura una sola vez.</summary>
public class PuzleCajaFuerte : MonoBehaviour
{
    [SerializeField] private DialCajaFuerte[] diales = new DialCajaFuerte[4];
    [SerializeField, Min(0.1f)] private float segundosEstables = 0.3f;
    [SerializeField] private UnityEvent alAbrir = new UnityEvent();

    public bool Abierta { get; private set; }
    public UnityEvent AlAbrir => alAbrir;
    private float tiempoCorrecto;
    private int[] combinacion;

    public string CombinacionTexto
    {
        get
        {
            InicializarCombinacion();
            return combinacion == null ? string.Empty : string.Join(" - ", combinacion);
        }
    }

    private void Start()
    {
        InicializarCombinacion();
    }

    private void InicializarCombinacion()
    {
        if (combinacion != null) return;
        if (diales == null || diales.Length == 0)
        {
            enabled = false;
            return;
        }

        for (int i = 0; i < diales.Length; i++)
        {
            if (diales[i] == null)
            {
                enabled = false;
                return;
            }
        }

        combinacion = new int[diales.Length];
        bool coincideConInicio;
        // Generamos una combinación distinta de la posición inicial de los diales.
        do
        {
            coincideConInicio = true;
            for (int i = 0; i < combinacion.Length; i++)
            {
                combinacion[i] = Random.Range(0, 10);
                coincideConInicio &= combinacion[i] == diales[i].CifraActual;
            }
        } while (coincideConInicio);
    }

    private void Update()
    {
        if (Abierta || combinacion == null) return;

        // Comprobamos que todos los diales estén sueltos y muestren la cifra esperada.
        bool correcta = true;
        for (int i = 0; i < diales.Length; i++)
        {
            if (diales[i].EstaAgarrado || diales[i].CifraActual != combinacion[i])
            {
                correcta = false;
                break;
            }
        }

        // Exigimos que la combinación se mantenga estable antes de abrir la caja.
        tiempoCorrecto = correcta ? tiempoCorrecto + Time.deltaTime : 0f;
        if (tiempoCorrecto < segundosEstables) return;

        Abierta = true;

        alAbrir.Invoke();
    }

    public void ReiniciarPuzle()
    {
        Abierta = false;
        tiempoCorrecto = 0f;
    }
}
