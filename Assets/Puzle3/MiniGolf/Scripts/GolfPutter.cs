using Oculus.Interaction;
using UnityEngine;
using UnityEngine.XR;

namespace MiniGolf
{
    [RequireComponent(typeof(Grabbable))]
    public class GolfPutter : MonoBehaviour
    {
        public Transform head;
        public GolfBall ball;
        // Older putter prefabs remain usable without an assembly component.
        public bool requiresAssembly;
        public PutterAssembly assembly;
        public ControllerPutterGrab directGrab;
        public bool ReadyToPlay => !requiresAssembly || (assembly && assembly.IsAssembled);
        private bool IsHeld => (grabbable && grabbable.GrabPoints.Count > 0) ||
                               (directGrab && directGrab.IsHeld);
        Grabbable grabbable;
        Vector3 previousHead;
        Vector3 startPosition;
        Quaternion startRotation;
        bool wasHeld;
        bool resetPressed;

        void Awake()
        {
            grabbable = GetComponent<Grabbable>();
            startPosition = transform.position;
            startRotation = transform.rotation;
            if (head) previousHead = head.position;
        }

        void Update()
        {
            if (!ball || !grabbable) return;
            bool pressed = InputDevices.GetDeviceAtXRNode(XRNode.RightHand)
                .TryGetFeatureValue(CommonUsages.primaryButton, out bool value) && value;
            if (pressed && !resetPressed)
            {
                if (ReadyToPlay)
                {
                    ball.ResetBall();
                    if (!IsHeld) transform.SetPositionAndRotation(startPosition, startRotation);
                }
            }
            resetPressed = pressed;
        }

        void FixedUpdate()
        {
            if (!ball || !head || !grabbable || !ReadyToPlay)
            {
                wasHeld = false;
                if (head) previousHead = head.position;
                return;
            }
            bool held = IsHeld;
            Vector3 current = head.position;
            // Calculamos cuánto se ha desplazado la cabeza del palo entre pasos de física.
            Vector3 travel = current - previousHead;
            // Sweep the head to avoid missing a small ball between physics frames.
            // Ignore acquisition/teleport motion so grabbing cannot count as a stroke.
            if (held && wasHeld && travel.sqrMagnitude > 0.000001f && travel.magnitude < 0.25f)
            {
                float t = Mathf.Clamp01(Vector3.Dot(ball.transform.position - previousHead, travel) / travel.sqrMagnitude);
                Vector3 closest = previousHead + t * travel;
                Vector3 towardBall = ball.transform.position - previousHead;
                if ((closest - ball.transform.position).sqrMagnitude < 0.065f * 0.065f &&
                    Vector3.Dot(travel, towardBall) > 0f)
                    // Convertimos ese desplazamiento en velocidad para aplicar el golpe a la bola.
                    ball.Hit(travel / Time.fixedDeltaTime);
            }
            previousHead = current;
            wasHeld = held;
        }
    }
}
