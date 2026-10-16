using System.Collections;
using UnityEngine;

/// <summary>Abre una puerta que gira alrededor de su propio pivote.</summary>
public class PuertaCajaFuerte : MonoBehaviour
{
    [SerializeField] private Transform puerta;
    [SerializeField] private float anguloApertura = 100f;
    [SerializeField, Min(0.01f)] private float duracion = 1f;

    private Quaternion rotacionCerrada;
    private Coroutine apertura;

    private void Awake()
    {
        if (puerta == null) puerta = transform;
        rotacionCerrada = puerta.localRotation;
    }

    public void Abrir()
    {
        if (apertura != null) return;
        apertura = StartCoroutine(AnimarApertura());
    }

    private IEnumerator AnimarApertura()
    {
        Quaternion inicio = puerta.localRotation;
        Quaternion destino = rotacionCerrada * Quaternion.Euler(0f, anguloApertura, 0f);
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            puerta.localRotation = Quaternion.Slerp(inicio, destino, Mathf.Clamp01(tiempo / duracion));
            yield return null;
        }

        puerta.localRotation = destino;
    }
}
