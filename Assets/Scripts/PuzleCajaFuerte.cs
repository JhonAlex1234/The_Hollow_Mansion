using UnityEngine;
using UnityEngine.Events;

/// <summary>Comprueba las cifras de los diales y anuncia la apertura una sola vez.</summary>
public class PuzleCajaFuerte : MonoBehaviour
{
    [SerializeField] private DialCajaFuerte[] diales = new DialCajaFuerte[4];
    [SerializeField] private int[] combinacion = { 1, 2, 3, 4 };
    [SerializeField, Min(0.1f)] private float segundosEstables = 0.3f;
    [SerializeField] private UnityEvent alAbrir = new UnityEvent();

    public bool Abierta { get; private set; }
    public UnityEvent AlAbrir => alAbrir;
    private float tiempoCorrecto;

    private void Start()
    {
        if (diales == null || combinacion == null || diales.Length == 0 || diales.Length != combinacion.Length)
        {
            Debug.LogError("PuzleCajaFuerte necesita el mismo número de diales y cifras.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < diales.Length; i++)
        {
            if (diales[i] == null || combinacion[i] < 0 || combinacion[i] > 9)
            {
                Debug.LogError("PuzleCajaFuerte: asigna todos los diales y cifras entre 0 y 9.", this);
                enabled = false;
                return;
            }
        }
    }

    private void Update()
    {
        if (Abierta) return;

        bool correcta = true;
        for (int i = 0; i < diales.Length; i++)
        {
            if (diales[i].EstaAgarrado || diales[i].CifraActual != combinacion[i])
            {
                correcta = false;
                break;
            }
        }

        tiempoCorrecto = correcta ? tiempoCorrecto + Time.deltaTime : 0f;
        if (tiempoCorrecto < segundosEstables) return;

        Abierta = true;
        Debug.Log("Caja fuerte abierta: combinación correcta.", this);
        alAbrir.Invoke();
    }

    public void ReiniciarPuzle()
    {
        Abierta = false;
        tiempoCorrecto = 0f;
    }
}
