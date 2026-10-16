using UnityEngine;
using UnityEngine.Events;

public class PuzleReloj : MonoBehaviour
{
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

    [Header("Acción al resolver")]
    [SerializeField] private UnityEvent alResolver = new UnityEvent();

    public bool Resuelto { get; private set; }
    private float tiempoCorrecto;

    private void Start()
    {
        if (ejeHoras == null || ejeMinutos == null || ejeHoras == ejeMinutos)
        {
            Debug.LogError("PuzleReloj: asigna dos ejes distintos para horas y minutos.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (Resuelto)
            return;

        float horas = (horaObjetivo % 12) * 30f;
        if (horasEntreNumeros)
            horas += minutoObjetivo * 0.5f;

        bool correcta = Coincide(ejeHoras, horas)
            && Coincide(ejeMinutos, minutoObjetivo * 6f);

        tiempoCorrecto = correcta ? tiempoCorrecto + Time.deltaTime : 0f;
        if (tiempoCorrecto < segundosEnPosicion)
            return;

        Resuelto = true;
        Debug.Log($"Puzle resuelto: reloj a las {horaObjetivo:00}:{minutoObjetivo:00}.", this);
        alResolver.Invoke();
    }

    private bool Coincide(Transform eje, float objetivo)
    {
        // Medimos la dirección de la aguja en el espacio del reloj:
        // arriba = 12, derecha = 3, abajo = 6, izquierda = 9.
        // Permite mover o girar todo el reloj sin cambiar la solución.
        Vector3 direccion = transform.InverseTransformDirection(eje.up);
        float angulo = Mathf.Atan2(direccion.x, direccion.y) * Mathf.Rad2Deg;
        return Mathf.Abs(Mathf.DeltaAngle(angulo, objetivo)) <= toleranciaGrados;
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
