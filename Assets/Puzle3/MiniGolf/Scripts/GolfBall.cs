using UnityEngine;

namespace MiniGolf
{
    [RequireComponent(typeof(Rigidbody))]
    public class GolfBall : MonoBehaviour
    {
        public Transform tee;
        public TextMesh scoreboard;
        public ControllerPutterGrab directGrab;
        public bool resetIfFallen = true;
        public int Strokes { get; private set; }
        public bool Holed { get; private set; }
        public Vector3 TeePosition => tee ? tee.position : initialTeePosition;
        Rigidbody body;
        Vector3 initialTeePosition;
        float lastHit = -1f;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            initialTeePosition = transform.position;
            UpdateScore();
        }

        void FixedUpdate()
        {
            if (resetIfFallen && transform.position.y < TeePosition.y - 1f) ResetBall();
            if (Holed) return;
            if (directGrab && directGrab.IsHeld) return;
            // Rolling resistance only on the green; allow gravity inside the cup.
            float heightFromTee = transform.position.y - TeePosition.y;
            if (heightFromTee > -0.008f && heightFromTee < 0.014f)
            {
                Vector3 horizontal = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
                Vector3 slowed = Vector3.MoveTowards(horizontal, Vector3.zero, 0.28f * Time.fixedDeltaTime);
                body.linearVelocity += slowed - horizontal;
                if (slowed.sqrMagnitude < 0.0001f) body.angularVelocity = Vector3.zero;
            }
        }

        public void Hit(Vector3 velocity)
        {
            if (Holed || (directGrab && directGrab.IsHeld) ||
                Time.time - lastHit < 0.2f || velocity.magnitude < 0.08f) return;
            lastHit = Time.time;
            body.linearVelocity = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(velocity, Vector3.up) * 1.3f, 4f);
            body.WakeUp();
            Strokes++;
            UpdateScore();
        }

        public void CompleteHole()
        {
            if (Holed || (directGrab && directGrab.IsHeld)) return;
            Holed = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            UpdateScore();
        }

        [ContextMenu("Reiniciar bola")]
        public void ResetBall()
        {
            if (!body) body = GetComponent<Rigidbody>();
            if (directGrab) directGrab.ForceRelease();
            body.isKinematic = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = TeePosition;
            Strokes = 0;
            Holed = false;
            lastHit = -1f;
            UpdateScore();
        }

        void UpdateScore()
        {
            if (scoreboard) scoreboard.text = "HOYO 1  /  PAR 2\nGolpes: " + Strokes +
                (Holed ? "\n¡Dentro! Pulsa A para repetir" : "\nGrip: agarrar putter  |  A: reiniciar");
        }
    }
}
