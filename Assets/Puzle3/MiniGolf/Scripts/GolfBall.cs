using System.Collections;
using Oculus.Interaction;
using UnityEngine;

namespace MiniGolf
{
    [RequireComponent(typeof(Rigidbody))]
    public class GolfBall : MonoBehaviour
    {
        public Transform tee;
        public TextMesh scoreboard;
        public ControllerPutterGrab directGrab;
        [SerializeField] AudioClip cupDropSound;
        public bool resetIfFallen = true;
        public int Strokes { get; private set; }
        public bool Holed { get; private set; }
        public Vector3 TeePosition => tee ? tee.position : initialTeePosition;
        public float CupDropSoundDuration => cupDropSound ? cupDropSound.length : 0f;
        Rigidbody body;
        Grabbable grabbable;
        Vector3 initialTeePosition;
        float lastHit = -1f;
        bool shotEligible;
        Coroutine settling;
        bool IsHeld => (directGrab && directGrab.IsHeld) ||
                       (grabbable && grabbable.GrabPoints.Count > 0);

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (!directGrab) directGrab = GetComponent<ControllerPutterGrab>();
            grabbable = GetComponent<Grabbable>();
            initialTeePosition = transform.position;
            UpdateScore();
        }

        void Update()
        {
            // Picking up the ball cancels the current shot, even if it was hit earlier.
            if (!Holed && (IsHeld || body.isKinematic)) shotEligible = false;
        }

        void FixedUpdate()
        {
            if (resetIfFallen && transform.position.y < TeePosition.y - 1f) ResetBall();
            if (Holed) return;
            if (IsHeld) return;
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
            // Rechazamos golpes duplicados o demasiado suaves antes de mover la bola.
            if (Holed || IsHeld ||
                Time.time - lastHit < 0.2f || velocity.magnitude < 0.08f) return;
            lastHit = Time.time;
            shotEligible = true;
            body.linearVelocity = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(velocity, Vector3.up) * 1.3f, 4f);
            body.WakeUp();
            Strokes++;
            UpdateScore();
        }

        public void CompleteHole(Transform restingPoint = null)
        {
            // Solo aceptamos la embocada si la bola recibió un golpe válido y ya no está agarrada.
            if (Holed || !shotEligible || Strokes == 0 || IsHeld || body.isKinematic) return;
            Holed = true;
            // Reproducimos el sonido de la bola al caer en la cazoleta.
            PlayCupDropSound();
            shotEligible = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            if (restingPoint) settling = StartCoroutine(SettleInCup(restingPoint.position));
            UpdateScore();
        }

        IEnumerator SettleInCup(Vector3 target)
        {
            const float duration = 0.4f;
            Vector3 start = body.position;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.fixedDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                body.MovePosition(Vector3.Lerp(start, target, progress));
                yield return new WaitForFixedUpdate();
            }
            body.position = target;
            settling = null;
        }
        void PlayCupDropSound()
        {
            if (!cupDropSound) return;

            GameObject soundObject = new GameObject("Sonido bola en cazoleta");
            soundObject.transform.position = transform.position;
            AudioSource source = soundObject.AddComponent<AudioSource>();
            source.clip = cupDropSound;
            source.playOnAwake = false;
            source.spatialBlend = 0.35f;
            source.minDistance = 2f;
            source.maxDistance = 14f;
            source.Play();
            Destroy(soundObject, cupDropSound.length + 0.1f);
        }

        [ContextMenu("Reiniciar bola")]
        public void ResetBall()
        {
            if (!body) body = GetComponent<Rigidbody>();
            shotEligible = false;
            if (settling != null) { StopCoroutine(settling); settling = null; }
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

        public void CancelShot()
        {
            shotEligible = false;
        }

        void UpdateScore()
        {
            if (!scoreboard) return;
            GolfScoreboard woodenBoard = scoreboard.GetComponent<GolfScoreboard>();
            if (woodenBoard)
            {
                woodenBoard.Display(Strokes, Holed);
                return;
            }

            scoreboard.text = "HOYO 1  /  PAR 2\nGolpes: " + Strokes +
                (Holed ? "\n¡Dentro! Pulsa A para repetir" : "\nGrip: agarrar putter  |  A: reiniciar");
        }
    }
}
