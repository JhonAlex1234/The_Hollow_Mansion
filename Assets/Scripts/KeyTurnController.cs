using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class KeyTurnController : MonoBehaviour
{
    [Header("Key Positions")]
    public Transform keySnapPoint;
    public Transform keyTurnedPoint;

    [Header("Socket")]
    public XRSocketInteractor socket;

    [Header("Controllers")]
    public Transform leftHand;
    public Transform rightHand;

    [Header("Turn Settings")]
    [Range(0.1f, 3f)]
    public float sensitivity = 1f;

    [Range(0.5f, 1f)]
    public float unlockThreshold = 1f;

    private XRGrabInteractable key;
    private Rigidbody keyRb;
    private MetaXRKeyBridge bridge;

    private bool inserted = false;
    private bool wasGrabbed = false;
    private bool turning = false;
    private bool unlocked = false;

    private Transform activeHand;

    private Quaternion handStartRotation;

    private float turnProgress = 0f;
    private float progressWhenGrabbed = 0f;


    // =========================================================
    // SOCKET EVENTS
    // =========================================================

    private void OnEnable()
    {
        if (socket != null)
            socket.selectEntered.AddListener(OnSocketEntered);
    }

    private void OnDisable()
    {
        if (socket != null)
            socket.selectEntered.RemoveListener(OnSocketEntered);
    }


    // =========================================================
    // KEY INSERTED
    // =========================================================

    private void OnSocketEntered(SelectEnterEventArgs args)
    {
        if (inserted)
            return;

        key = args.interactableObject as XRGrabInteractable;

        if (key == null)
            return;

        keyRb = key.GetComponent<Rigidbody>();
        bridge = key.GetComponent<MetaXRKeyBridge>();

        inserted = true;
        unlocked = false;
        turning = false;

        turnProgress = 0f;
        progressWhenGrabbed = 0f;

        // Colocamos la llave exactamente en KeySnapPoint.
        key.transform.SetPositionAndRotation(
            keySnapPoint.position,
            keySnapPoint.rotation
        );

        // Una vez insertada, la llave queda bloqueada físicamente.
        if (keyRb != null)
        {
            keyRb.isKinematic = true;
            keyRb.useGravity = false;
        }

        // Avisamos al Bridge de que la llave está insertada.
        if (bridge != null)
        {
            bridge.LockIntoSocket();
        }

        // El socket ya hizo su trabajo colocando la llave.
        // A partir de ahora KeyTurnController controla la pose.
        socket.socketActive = false;

        Debug.Log("?? XR Socket desactivado. Control manual activado.");
        Debug.Log("?? Llave insertada");
    }


    // =========================================================
    // GRAB DETECTION
    // =========================================================

    private void Update()
    {
        if (!inserted || key == null || bridge == null)
            return;

        bool grabbed = bridge.IsGrabbed;

        // Acabamos de agarrar la llave.
        if (grabbed && !wasGrabbed)
        {
            BeginTurn();
        }

        // Acabamos de soltar la llave.
        if (!grabbed && wasGrabbed)
        {
            turning = false;
            activeHand = null;

            Debug.Log("? Llave soltada");
        }

        wasGrabbed = grabbed;

        // Mientras está agarrada, leemos el giro del mando.
        if (turning && activeHand != null && !unlocked)
        {
            UpdateTurn();
        }
    }


    // =========================================================
    // START TURN
    // =========================================================

    private void BeginTurn()
    {
        if (leftHand == null || rightHand == null)
        {
            Debug.LogError(
                "? Faltan Left Hand o Right Hand en KeyTurnController"
            );

            return;
        }

        // Determinamos qué mando está agarrando la llave
        // comprobando cuál está más cerca.
        float leftDistance = Vector3.Distance(
            leftHand.position,
            key.transform.position
        );

        float rightDistance = Vector3.Distance(
            rightHand.position,
            key.transform.position
        );

        if (leftDistance < rightDistance)
        {
            activeHand = leftHand;
            Debug.Log("?? Girando con mano izquierda");
        }
        else
        {
            activeHand = rightHand;
            Debug.Log("?? Girando con mano derecha");
        }

        // Guardamos la rotación inicial del mando.
        handStartRotation = activeHand.rotation;

        // Permite continuar desde una rotación parcial
        // si soltamos y volvemos a agarrar.
        progressWhenGrabbed = turnProgress;

        turning = true;
    }


    // =========================================================
    // TURN
    // =========================================================

    private void UpdateTurn()
    {
        float controllerAngle = Quaternion.Angle(
            handStartRotation,
            activeHand.rotation
        );

        Debug.Log(
            $"GIRO MANO: {controllerAngle:F1}°"
        );


        // Calculamos cuánto ha rotado el mando desde
        // el momento en que agarramos la llave.
        Quaternion delta =
            Quaternion.Inverse(handStartRotation) *
            activeHand.rotation;


        delta.ToAngleAxis(
            out float angle,
            out Vector3 axis
        );


        if (angle > 180f)
        {
            angle -= 360f;
        }


        // IMPORTANTE:
        // Recuperamos el sistema que YA comprobamos
        // que hace rotar visualmente la llave.
        angle = Mathf.Abs(angle);


        // 90 grados del mando = recorrido completo.
        float handProgress = angle / 90f;

        handProgress *= sensitivity;


        turnProgress = Mathf.Clamp01(
            progressWhenGrabbed + handProgress
        );


        Debug.Log(
            $"PROGRESO LLAVE: {turnProgress:F2}"
        );


        ApplyKeyPose();


        if (turnProgress >= unlockThreshold)
        {
            Unlock();
        }
    }


    // =========================================================
    // FORCE KEY POSE
    // =========================================================

    private void LateUpdate()
    {
        if (!inserted || key == null)
            return;

        // Impide que Meta/XR cambien la pose visual.
        ApplyKeyPose();
    }


    private void ApplyKeyPose()
    {
        if (key == null)
            return;

        // Interpolamos únicamente entre las dos
        // orientaciones que hemos definido en la cerradura.
        Quaternion targetRotation =
            Quaternion.Slerp(
                keySnapPoint.rotation,
                keyTurnedPoint.rotation,
                turnProgress
            );

        // La posición NO cambia.
        // La llave permanece dentro de la cerradura.
        key.transform.SetPositionAndRotation(
            keySnapPoint.position,
            targetRotation
        );
    }


    // =========================================================
    // UNLOCK
    // =========================================================

    private void Unlock()
    {
        if (unlocked)
            return;

        unlocked = true;
        turning = false;

        turnProgress = 1f;

        ApplyKeyPose();

        Debug.Log("?? CERRADURA DESBLOQUEADA");
    }
}