using UnityEngine;
using UnityEngine.XR;

namespace MiniGolf
{
    /// <summary>Direct Quest-controller grab for a loose physics object.</summary>
    [RequireComponent(typeof(Collider), typeof(Rigidbody))]
    public sealed class ControllerPutterGrab : MonoBehaviour
    {
        [Min(0.05f)] public float grabDistance = 0.28f;
        public bool IsHeld => heldAnchor != null;

        private static ControllerPutterGrab leftOwner;
        private static ControllerPutterGrab rightOwner;
        private OVRCameraRig rig;
        private Collider grabCollider;
        private Rigidbody body;
        private Transform heldAnchor;
        private OVRInput.Controller heldController;
        private Vector3 localPosition;
        private Quaternion localRotation;
        private GolfBall golfBall;

        private void Start()
        {
            rig = FindAnyObjectByType<OVRCameraRig>();
            grabCollider = GetComponent<Collider>();
            body = GetComponent<Rigidbody>();
            golfBall = GetComponent<GolfBall>();
            if (!rig) Debug.LogError("MINIGOLF: falta OVRCameraRig para agarrar la pieza.", this);
        }

        private void Update()
        {
            if (!rig) return;
            bool left = GripPressed(OVRInput.Controller.LTouch);
            bool right = GripPressed(OVRInput.Controller.RTouch);

            if (IsHeld)
            {
                if (!GripPressed(heldController))
                    ForceRelease();
            }
            else
            {
                if (left) TryGrab(rig.leftControllerAnchor, OVRInput.Controller.LTouch);
                if (!IsHeld && right)
                    TryGrab(rig.rightControllerAnchor, OVRInput.Controller.RTouch);
            }
        }

        private static bool GripPressed(OVRInput.Controller controller)
        {
            if (OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, controller) > 0.65f)
                return true;

            var hand = controller == OVRInput.Controller.LTouch ? XRNode.LeftHand : XRNode.RightHand;
            var device = InputDevices.GetDeviceAtXRNode(hand);
            return (device.TryGetFeatureValue(CommonUsages.grip, out float axis) && axis > 0.65f) ||
                   (device.TryGetFeatureValue(CommonUsages.gripButton, out bool button) && button);
        }

        private void TryGrab(Transform anchor, OVRInput.Controller controller)
        {
            if (!anchor || !grabCollider) return;
            if (golfBall != null && golfBall.Holed)
                return;
            if (controller == OVRInput.Controller.LTouch && leftOwner) return;
            if (controller == OVRInput.Controller.RTouch && rightOwner) return;
            Vector3 closest = grabCollider.ClosestPoint(anchor.position);
            if (Vector3.Distance(closest, anchor.position) > grabDistance) return;

            if (golfBall) golfBall.CancelShot();
            heldAnchor = anchor;
            heldController = controller;
            if (controller == OVRInput.Controller.LTouch) leftOwner = this;
            else rightOwner = this;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.useGravity = false;
            body.isKinematic = true;
            localPosition = anchor.InverseTransformPoint(transform.position);
            localRotation = Quaternion.Inverse(anchor.rotation) * transform.rotation;
            Debug.Log("MINIGOLF_OBJECT_GRABBED: " + name + " / " + controller, this);
        }

        private void LateUpdate()
        {
            if (IsHeld) FollowHand();
        }

        private void FollowHand()
        {
            transform.SetPositionAndRotation(
                heldAnchor.TransformPoint(localPosition),
                heldAnchor.rotation * localRotation);
        }

        private void OnDisable()
        {
            ForceRelease();
        }

        public void ForceRelease()
        {
            if (!IsHeld) return;
            if (leftOwner == this) leftOwner = null;
            if (rightOwner == this) rightOwner = null;
            heldAnchor = null;
            if (!body) return;
            body.isKinematic = false;
            body.useGravity = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }
}
