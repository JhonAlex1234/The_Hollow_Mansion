
using Oculus.Interaction;
using UnityEngine;

namespace MiniGolf
{
    [RequireComponent(typeof(Grabbable), typeof(Rigidbody))]
    public sealed class PutterHeadPiece : MonoBehaviour
    {
        private Grabbable grabbable;
        private Rigidbody body;
        private ControllerPutterGrab directGrab;

        public bool IsHeld
        {
            get
            {
                if (!grabbable)
                    grabbable = GetComponent<Grabbable>();

                if (!directGrab)
                    directGrab = GetComponent<ControllerPutterGrab>();

                bool metaHeld = grabbable &&
                    grabbable.GrabPoints.Count > 0;

                bool gripHeld = directGrab &&
                    directGrab.IsHeld;

                return metaHeld || gripHeld;
            }
        }

        private void Awake()
        {
            grabbable = GetComponent<Grabbable>();
            body = GetComponent<Rigidbody>();
            directGrab = GetComponent<ControllerPutterGrab>();
        }

        public void AttachTo(Transform socket)
        {
            if (!grabbable)
                grabbable = GetComponent<Grabbable>();

            if (!body)
                body = GetComponent<Rigidbody>();

            if (!directGrab)
                directGrab = GetComponent<ControllerPutterGrab>();

            // Desactivar los interactores
            foreach (var interactable in
                GetComponents<GrabInteractable>())
                interactable.enabled = false;

            foreach (var interactable in
                GetComponents<RayInteractable>())
                interactable.enabled = false;

            foreach (var interactable in
                GetComponents<DistanceGrabInteractable>())
                interactable.enabled = false;

            // Liberar el agarre directo
            if (directGrab)
            {
                directGrab.ForceRelease();
                directGrab.enabled = false;
            }

            grabbable.enabled = false;

            // Detener las fisicas
            // Al ensamblar la cabeza, desactivamos su física para que no choque con el palo.
            body.isKinematic = true;
            body.detectCollisions = false;

            foreach (var collider in GetComponents<Collider>())
                collider.enabled = false;

            // Acoplar al palo
            transform.SetParent(socket, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

        }
    }
}
