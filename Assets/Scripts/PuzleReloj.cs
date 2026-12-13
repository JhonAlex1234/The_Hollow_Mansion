using UnityEngine;
using UnityEngine.Events;

public class PuzleReloj : MonoBehaviour
{
    [Header("Sonido de manecillas")]
    [SerializeField] private AudioClip sonidoManecilla;

    [Header("Manecillas (los ejes, no las formas)")]
    [SerializeField] private Transform ejeHoras;
    [SerializeField] private Transform ejeMinutos;

    [Header("Hora correcta")]
    [SerializeField, Range(1, 12)] private int horaObjetivo = 5;
    [SerializeField, Range(0, 59)] private int minutoObjetivo = 0;
    [Tooltip("Activar si la aguja de horas debe quedar entre números según los minutos. No vincula el movimiento de las agujas.")]
    [SerializeField] private bool horasEntreNumeros = false;

    [Header("Margen de colocación")]
    [SerializeField, Range(0.1f, 14f)] private float toleranciaGrados = 4f;
    [SerializeField, Min(0.1f)] private float segundosEnPosicion = 1f;

    [Header("Calibración de manecillas")]
    [SerializeField] private float offsetHoras = 0f;
    [SerializeField] private float offsetMinutos = 0f;

    [Header("Acción al resolver")]
    [SerializeField] private UnityEvent alResolver = new UnityEvent();

    public bool Resuelto { get; private set; }
    private float tiempoCorrecto;
    private float ultimoAnguloHoras;
    private float ultimoAnguloMinutos;
    private float gradosAcumulados;
    private float siguienteClic;

    private void Start()
    {
        if (ejeHoras == null || ejeMinutos == null || ejeHoras == ejeMinutos)
        {
            enabled = false;
            return;
        }

        ultimoAnguloHoras = AnguloManecilla(ejeHoras);
        ultimoAnguloMinutos = AnguloManecilla(ejeMinutos);
    }

    private void Update()
    {
        ActualizarSonidoManecillas();

        if (Resuelto)
            return;

        // Convertimos la hora objetivo a grados: 30 por hora y 6 por minuto.
        float horas = (horaObjetivo % 12) * 30f;
        if (horasEntreNumeros)
            horas += minutoObjetivo * 0.5f;

        // Comprobamos que ambas manecillas señalen la hora correcta dentro de la tolerancia.
        bool correcta = Coincide(ejeHoras, horas, offsetHoras)
            && Coincide(ejeMinutos, minutoObjetivo * 6f, offsetMinutos);

        // Exigimos que la posición correcta se mantenga para evitar activaciones accidentales.
        tiempoCorrecto = correcta ? tiempoCorrecto + Time.deltaTime : 0f;
        if (tiempoCorrecto < segundosEnPosicion)
            return;

        Resuelto = true;

        alResolver.Invoke();
    }

    private bool Coincide(Transform eje, float objetivo, float offset)
    {
        float anguloCorregido = AnguloManecilla(eje) + offset;

        float diferencia = Mathf.Abs(
            Mathf.DeltaAngle(anguloCorregido, objetivo)
        );

        return diferencia <= toleranciaGrados;
    }

    private float AnguloManecilla(Transform eje)
    {
        Vector3 direccion = transform.InverseTransformDirection(eje.up);
        return Mathf.Atan2(direccion.x, direccion.y) * Mathf.Rad2Deg;
    }

    private void ActualizarSonidoManecillas()
    {
        float horas = AnguloManecilla(ejeHoras);
        float minutos = AnguloManecilla(ejeMinutos);
        float cambioHoras = Mathf.Abs(Mathf.DeltaAngle(ultimoAnguloHoras, horas));
        float cambioMinutos = Mathf.Abs(Mathf.DeltaAngle(ultimoAnguloMinutos, minutos));
        ultimoAnguloHoras = horas;
        ultimoAnguloMinutos = minutos;

        // Observa el giro existente; no modifica la posición de las manecillas.
        if (cambioHoras < 0.25f) cambioHoras = 0f;
        if (cambioMinutos < 0.25f) cambioMinutos = 0f;
        gradosAcumulados += cambioHoras + cambioMinutos;
        if (gradosAcumulados < 6f || Time.time < siguienteClic) return;

        gradosAcumulados = 0f;
        siguienteClic = Time.time + 0.08f;
        if (sonidoManecilla != null)
            AudioSource.PlayClipAtPoint(sonidoManecilla, transform.position, 0.65f);
    }

    public void ReiniciarPuzle()
    {
        Resuelto = false;
        tiempoCorrecto = 0f;
    }

    private void OnDisable()
    {
        tiempoCorrecto = 0f;
    }
}
