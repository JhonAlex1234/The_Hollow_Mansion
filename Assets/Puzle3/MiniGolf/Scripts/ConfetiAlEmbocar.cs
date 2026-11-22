using MiniGolf;
using UnityEngine;

public class ConfetiAlEmbocar : MonoBehaviour
{
    [SerializeField] private GolfBall bola;

    private ParticleSystem confeti;
    private bool estabaEmbocada;

    private void Awake()
    {
        confeti = GetComponent<ParticleSystem>();
    }

    private void Update()
    {
        if (bola == null || confeti == null) return;

        bool embocada = bola.Holed;
        if (embocada && !estabaEmbocada)
            confeti.Play();

        estabaEmbocada = embocada;
    }
}