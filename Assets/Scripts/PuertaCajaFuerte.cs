using System.Collections;
using UnityEngine;

/// <summary>Abre una puerta que gira alrededor de su propio pivote.</summary>
public class PuertaCajaFuerte : MonoBehaviour
{
    [SerializeField] private Transform puerta;
    [SerializeField] private float anguloApertura = 100f;
    [SerializeField, Min(0.01f)] private float duracion = 1f;
    [SerializeField] private AudioSource sonidoApertura;
    [SerializeField] private AudioClip clipApertura;

    private Quaternion rotacionCerrada;
    private Coroutine apertura;

    private void Awake()
    {
        if (puerta == null) puerta = transform;
        rotacionCerrada = puerta.localRotation;

        if (sonidoApertura == null)
        {
            PuzleCajaFuerte caja = GetComponentInParent<PuzleCajaFuerte>();
            if (caja != null)
            {
                foreach (AudioSource fuente in caja.GetComponentsInChildren<AudioSource>(true))
                {
                    if (fuente.gameObject.name != "Sonido_Apertura_Caja") continue;
                    sonidoApertura = fuente;
                    break;
                }
            }
        }
    }

    public void Abrir()
    {
        if (apertura != null) return;

        // Elegimos el sonido de apertura configurado y lo reproducimos al empezar el movimiento.
        AudioClip clip = clipApertura != null ? clipApertura : sonidoApertura != null ? sonidoApertura.clip : null;
        if (sonidoApertura != null && clip != null)
        {
            sonidoApertura.spatialBlend = 0f;
            sonidoApertura.volume = 1f;
            sonidoApertura.PlayOneShot(clip);
        }

        // Animamos la puerta durante varios fotogramas sin bloquear el juego.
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
