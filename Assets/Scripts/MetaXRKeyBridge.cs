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

    private bool wasGrabbed;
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
            keyRigidbody.isKinematic = false;
            keyRigidbody.useGravity = true;
        }
    }


    // =========================================================
    // LOCK INTO SOCKET
    // =========================================================

    public void LockIntoSocket()
    {
        inserted = true;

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
