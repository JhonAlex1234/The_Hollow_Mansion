using UnityEngine;

public class VRDoorController : MonoBehaviour
{
    [Header("Door")]
    public Transform doorPivot;

    [Header("Settings")]
    public float maxOpenAngle = 90f;
    public float closeSpeed = 35f;
    public float sensitivity = 1f;

    [Header("Lock")]
    public bool isUnlocked = false;

    [Header("Sonidos")]
    public AudioClip sonidoInsertarLlave;
    public AudioClip sonidoGirarLlave;
    public AudioClip sonidoAbrirPuerta;

    private Transform grabbingHand;
    private bool isGrabbed;

    private float currentAngle;
    private float startHandAngle;
    private float startDoorAngle;

    private Quaternion closedRotation;

    private AudioSource fuenteAudio;

    private bool sonidoAperturaReproducido;

    private void Awake()
    {
        if (doorPivot == null)
            doorPivot = transform;

        closedRotation = doorPivot.localRotation;

        fuenteAudio = GetComponent<AudioSource>();
    }

    private void Update()
    {
        if (isGrabbed && grabbingHand != null && isUnlocked)
        {
            // Traducimos la posición de la mano en el ángulo de apertura de la puerta.
            float handAngle = GetHandAngle(grabbingHand.position);

            float difference =
                Mathf.DeltaAngle(startHandAngle, handAngle);

            currentAngle = Mathf.Clamp(
                startDoorAngle - difference * sensitivity,
                -maxOpenAngle,
                maxOpenAngle
            );
        }
        else
        {
            currentAngle = Mathf.MoveTowards(
                currentAngle,
                0f,
                closeSpeed * Time.deltaTime
            );
        }

        // Reproducimos el sonido de apertura cuando la puerta empieza a girar.
        if (Mathf.Abs(currentAngle) > 3f && !sonidoAperturaReproducido)
        {
            if (fuenteAudio != null && sonidoAbrirPuerta != null)
                fuenteAudio.PlayOneShot(sonidoAbrirPuerta);

            sonidoAperturaReproducido = true;
        }
        else if (Mathf.Abs(currentAngle) < 1f)
        {
            sonidoAperturaReproducido = false;
        }
        doorPivot.localRotation =
            closedRotation * Quaternion.Euler(0f, currentAngle, 0f);
    }

    private float GetHandAngle(Vector3 handPosition)
    {
        Vector3 direction =
            handPosition - doorPivot.position;

        direction.y = 0f;

        return Mathf.Atan2(
            direction.z,
            direction.x
        ) * Mathf.Rad2Deg;
    }

    public void BeginGrab(Transform hand)
    {
        if (!isUnlocked || hand == null)
            return;

        grabbingHand = hand;
        isGrabbed = true;

        startHandAngle = GetHandAngle(hand.position);
        startDoorAngle = currentAngle;
    }

    public void EndGrab()
    {
        isGrabbed = false;
        grabbingHand = null;
    }


    public void ReproducirInsertarLlave()
    {
        if (fuenteAudio != null && sonidoInsertarLlave != null)
            fuenteAudio.PlayOneShot(sonidoInsertarLlave);
    }

    public void ReproducirGirarLlave()
    {
        if (fuenteAudio != null && sonidoGirarLlave != null)
            fuenteAudio.PlayOneShot(sonidoGirarLlave);
    }
    public void UnlockDoor()
    {
        isUnlocked = true;

    }
}
