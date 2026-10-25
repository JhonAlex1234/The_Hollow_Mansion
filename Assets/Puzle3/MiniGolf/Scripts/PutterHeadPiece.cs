using Oculus.Interaction;
using UnityEngine;

namespace MiniGolf
{
    [RequireComponent(typeof(Grabbable), typeof(Rigidbody))]
    public sealed class PutterHeadPiece : MonoBehaviour
    {
        private Grabbable grabbable;
        private Rigidbody body;

        public bool IsHeld => grabbable && grabbable.GrabPoints.Count > 0;

        private void Awake()
        {
            grabbable = GetComponent<Grabbable>();
            body = GetComponent<Rigidbody>();
        }

        public void AttachTo(Transform socket)
        {
            if (!grabbable) grabbable = GetComponent<Grabbable>();
            if (!body) body = GetComponent<Rigidbody>();
            // The user releases the piece near the socket before the snap runs.
            foreach (var interactable in GetComponents<GrabInteractable>()) interactable.enabled = false;
            foreach (var interactable in GetComponents<RayInteractable>()) interactable.enabled = false;
            grabbable.enabled = false;
            body.isKinematic = true;
            body.detectCollisions = false;
            foreach (var collider in GetComponents<Collider>()) collider.enabled = false;
            transform.SetParent(socket, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
    }
}
