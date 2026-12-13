using UnityEngine;

public class PortalTeleport : MonoBehaviour
{
    [Header("Jugador VR")]
    [SerializeField] private Transform playerRig;
    [SerializeField] private Transform playerHead;

    [Header("Destino")]
    [SerializeField] private Transform destination;

    [Header("Sonido")]
    [SerializeField] private AudioSource musicaInterior;
    [SerializeField] private AudioSource pajarosJardin;
    [SerializeField] private AudioSource aguaJardin;
    [SerializeField] private AudioClip sonidoTeletransporte;

    private bool teleported = false;

    private void OnTriggerEnter(Collider other)
    {
        if (teleported) return;

        // Detectar un collider del jugador o de su rig.
        if (playerRig == null || playerHead == null ||
            destination == null)
            return;

        // Solo activamos el portal si entra un collider perteneciente al jugador.
        if (other.transform != playerRig &&
            !other.transform.IsChildOf(playerRig))
            return;

        TeleportPlayer();
    }

    private void TeleportPlayer()
    {
        teleported = true;

        AudioSource fuenteAudio = GetComponent<AudioSource>();
        if (fuenteAudio != null && sonidoTeletransporte != null)
            fuenteAudio.PlayOneShot(sonidoTeletransporte);

        // Sustituimos el ambiente interior por los sonidos del jardín.
        if (musicaInterior != null) musicaInterior.Stop();
        if (pajarosJardin != null) pajarosJardin.Play();
        if (aguaJardin != null) aguaJardin.Play();

        // Orientar al jugador hacia la direcci�n del destino.
        Vector3 headForward = playerHead.forward;
        headForward.y = 0f;

        if (headForward.sqrMagnitude > 0.001f)
        {
            Quaternion rotationDelta =
                Quaternion.FromToRotation(
                    headForward.normalized,
                    Vector3.ProjectOnPlane(
                        destination.forward,
                        Vector3.up
                    ).normalized
                );

            playerRig.rotation =
                rotationDelta * playerRig.rotation;
        }

        // Compensar el desplazamiento de la cabeza
        // respecto al origen del rig.
        // Compensamos la posición de la cabeza para aparecer exactamente en el destino.
        Vector3 headOffset =
            playerHead.position - playerRig.position;

        headOffset.y = 0f;

        playerRig.position =
            destination.position - headOffset;

    }
}
