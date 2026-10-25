using UnityEngine;

public class PortalTeleport : MonoBehaviour
{
    [Header("Jugador VR")]
    [SerializeField] private Transform playerRig;
    [SerializeField] private Transform playerHead;

    [Header("Destino")]
    [SerializeField] private Transform destination;

    private bool teleported = false;

    private void OnTriggerEnter(Collider other)
    {
        if (teleported) return;

        // Detectar un collider del jugador o de su rig.
        if (playerRig == null || playerHead == null ||
            destination == null)
            return;

        if (other.transform != playerRig &&
            !other.transform.IsChildOf(playerRig))
            return;

        TeleportPlayer();
    }

    private void TeleportPlayer()
    {
        teleported = true;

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
        Vector3 headOffset =
            playerHead.position - playerRig.position;

        headOffset.y = 0f;

        playerRig.position =
            destination.position - headOffset;

    }
}
