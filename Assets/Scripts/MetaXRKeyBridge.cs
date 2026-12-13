using UnityEngine;
using Oculus.Interaction;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class MetaXRKeyBridge : MonoBehaviour
{
    [Header("Meta")]
    [SerializeField] private Grabbable metaGrabbable;

    [Header("XR")]
    [SerializeField] private XRGrabInteractable xrGrab;

    [Header("Physics")]
    [SerializeField] private Rigidbody keyRigidbody;

    [Header("Agarre de la llave insertada")]
    [SerializeField] private BoxCollider insertedGrabCollider;
    [SerializeField] private Vector3 insertedGrabCenter;
    [SerializeField] private Vector3 insertedGrabSize = new Vector3(0.075f, 0.065f, 0.09f);

    private bool wasGrabbed;
    private bool hasBeenGrabbed;
    private RigidbodyConstraints originalConstraints;
    private bool inserted;
    private bool locked;

    [Header("Optional Meta grab interactables")]
    [SerializeField] private Behaviour[] grabInteractablesToDisable;

    public bool IsGrabbed =>
        metaGrabbable != null &&
        metaGrabbable.SelectingPointsCount > 0;

    public bool IsInserted => inserted;


    private void Awake()
    {
        if (metaGrabbable == null)
            metaGrabbable = GetComponent<Grabbable>();

        if (xrGrab == null)
            xrGrab = GetComponent<XRGrabInteractable>();

        if (keyRigidbody == null)
            keyRigidbody = GetComponent<Rigidbody>();

        // Mantiene la llave en su sitio sin convertirla en kinematic: los sistemas
        // de agarre pueden escribir velocidades en este Rigidbody.
        if (keyRigidbody != null)
        {
            originalConstraints = keyRigidbody.constraints;
            keyRigidbody.isKinematic = false;
            keyRigidbody.useGravity = false;
            keyRigidbody.constraints = RigidbodyConstraints.FreezeAll;
        }
    }


    private void Start()
    {
        wasGrabbed = IsGrabbed;
        UpdateFreeState();
    }


    private void Update()
    {
        if (locked) return;

        bool isGrabbed = IsGrabbed;
        // Coordinamos los agarres de Meta XR y XR Toolkit para que no compitan por la llave.
        bool isXRGrabbed = xrGrab != null && xrGrab.isSelected;

        if (!hasBeenGrabbed)
        {
            if (!isGrabbed && !isXRGrabbed)
                return;

            hasBeenGrabbed = true;
            if (keyRigidbody != null)
            {
                keyRigidbody.constraints = originalConstraints;
                keyRigidbody.isKinematic = false;
                keyRigidbody.useGravity = false;
            }
        }

        if (hasBeenGrabbed && !inserted && !isGrabbed && !isXRGrabbed && keyRigidbody != null)
        {
            keyRigidbody.isKinematic = false;
            keyRigidbody.useGravity = true;
        }

        if (isGrabbed == wasGrabbed)
            return;

        wasGrabbed = isGrabbed;


        // =====================================================
        // LLAVE INSERTADA
        // =====================================================

        if (inserted)
        {
            // Una vez insertada, KeyTurnController
            // controla completamente su posición y rotación.
            if (keyRigidbody != null)
            {
                keyRigidbody.isKinematic = true;
                keyRigidbody.useGravity = false;
            }


            return;
        }


        // =====================================================
        // LLAVE LIBRE
        // =====================================================

        if (isGrabbed)
        {
            if (keyRigidbody != null)
            {
                keyRigidbody.isKinematic = false;
                keyRigidbody.useGravity = false;
            }

            // Mientras Meta la está agarrando,
            // evitamos que XR intente agarrarla también.
            if (xrGrab != null)
                xrGrab.enabled = false;
        }
        else
        {
            // Al soltarla recuperamos física normal.
            if (keyRigidbody != null)
            {
                keyRigidbody.isKinematic = false;
                keyRigidbody.useGravity = true;
            }

            if (xrGrab != null)
                xrGrab.enabled = true;
        }
    }


    private void UpdateFreeState()
    {
        if (inserted)
            return;

        if (xrGrab != null)
            xrGrab.enabled = !IsGrabbed;

        if (!IsGrabbed && keyRigidbody != null)
        {
            keyRigidbody.constraints = hasBeenGrabbed ? originalConstraints : RigidbodyConstraints.FreezeAll;
            keyRigidbody.isKinematic = false;
            keyRigidbody.useGravity = hasBeenGrabbed;
        }
    }


    // =========================================================
    // LOCK INTO SOCKET
    // =========================================================

    public void LockIntoSocket()
    {
        inserted = true;

        // La mano alcanza la anilla que queda fuera del pomo, sin chocar con el metal.
        if (insertedGrabCollider != null)
        {
            insertedGrabCollider.center = insertedGrabCenter;
            insertedGrabCollider.size = insertedGrabSize;
            // Ajustamos la zona que permite sujetar la parte visible de la llave insertada.
            insertedGrabCollider.isTrigger = true;
        }

        if (keyRigidbody != null)
        {
            keyRigidbody.isKinematic = true;
            keyRigidbody.useGravity = false;
        }

    }

    // Bloqueo inmediato cuando la cerradura llega al angulo final.
    public void BloquearLlave()
    {
        if (locked) return;
        // Tras abrir la cerradura, bloqueamos nuevas interacciones con la llave.
        locked = true;
        inserted = true;
        wasGrabbed = false;

        // Primero deshabilitamos los puntos de interaccion (mano, mando y rayo).
        if (grabInteractablesToDisable != null)
        {
            foreach (Behaviour interactable in grabInteractablesToDisable)
            {
                if (interactable != null)
                    interactable.enabled = false;
            }
        }

        // Despues desactivamos los componentes base de agarre.
        if (metaGrabbable != null) metaGrabbable.enabled = false;
        if (xrGrab != null) xrGrab.enabled = false;

        if (keyRigidbody != null)
        {
            keyRigidbody.useGravity = false;
            keyRigidbody.isKinematic = true;
        }

    }
}
