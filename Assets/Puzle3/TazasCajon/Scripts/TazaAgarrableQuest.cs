using UnityEngine;
using UnityEngine.XR;

namespace IRV.TazasCajon
{
    /// <summary>Permite coger una taza con el botón Grip de cualquiera de los dos mandos Quest.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public sealed class TazaAgarrableQuest : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float distanciaDeAgarre = 0.18f;

        private static TazaAgarrableQuest ocupanteIzquierda;
        private static TazaAgarrableQuest ocupanteDerecha;
        private OVRCameraRig rig;
        private Rigidbody cuerpo;
        private Collider superficie;
        private Transform mano;
        private OVRInput.Controller mando;
        private Vector3 posicionRelativa;
        private Quaternion rotacionRelativa;

        public bool EstaAgarrada => mano != null;

        private void Awake()
        {
            cuerpo = GetComponent<Rigidbody>();
            superficie = GetComponent<Collider>();
        }

        private void Start()
        {
            rig = FindAnyObjectByType<OVRCameraRig>();
        }

        private void Update()
        {
            if (!rig) return;
            if (EstaAgarrada)
            {
                if (GripPulsado(mando)) SeguirMano();
                else Soltar();
                return;
            }

            if (GripPulsado(OVRInput.Controller.LTouch))
                IntentarAgarrar(rig.leftControllerAnchor, OVRInput.Controller.LTouch);
            if (!EstaAgarrada && GripPulsado(OVRInput.Controller.RTouch))
                IntentarAgarrar(rig.rightControllerAnchor, OVRInput.Controller.RTouch);
        }

        private static bool GripPulsado(OVRInput.Controller controlador)
        {
            if (OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, controlador) > 0.65f)
                return true;
            XRNode nodo = controlador == OVRInput.Controller.LTouch ? XRNode.LeftHand : XRNode.RightHand;
            InputDevice dispositivo = InputDevices.GetDeviceAtXRNode(nodo);
            return (dispositivo.TryGetFeatureValue(CommonUsages.grip, out float valor) && valor > 0.65f) ||
                   (dispositivo.TryGetFeatureValue(CommonUsages.gripButton, out bool boton) && boton);
        }

        private void IntentarAgarrar(Transform ancla, OVRInput.Controller controlador)
        {
            if (!ancla || !superficie || !superficie.enabled) return;
            if (controlador == OVRInput.Controller.LTouch && ocupanteIzquierda) return;
            if (controlador == OVRInput.Controller.RTouch && ocupanteDerecha) return;
            // Solo permitimos coger la taza si el mando está cerca de su superficie.
            if (Vector3.Distance(superficie.ClosestPoint(ancla.position), ancla.position) > distanciaDeAgarre)
                return;

            mano = ancla;
            mando = controlador;
            if (controlador == OVRInput.Controller.LTouch) ocupanteIzquierda = this;
            else ocupanteDerecha = this;
            // Mientras sostenemos la taza, la mano controla su posición y se suspende la gravedad.
            cuerpo.isKinematic = true;
            cuerpo.useGravity = false;
            cuerpo.linearVelocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
            posicionRelativa = ancla.InverseTransformPoint(transform.position);
            rotacionRelativa = Quaternion.Inverse(ancla.rotation) * transform.rotation;
        }

        private void SeguirMano()
        {
            transform.SetPositionAndRotation(mano.TransformPoint(posicionRelativa), mano.rotation * rotacionRelativa);
        }

        public void Soltar()
        {
            if (!EstaAgarrada) return;
            if (mando == OVRInput.Controller.LTouch && ocupanteIzquierda == this) ocupanteIzquierda = null;
            if (mando == OVRInput.Controller.RTouch && ocupanteDerecha == this) ocupanteDerecha = null;
            mano = null;
            mando = OVRInput.Controller.None;
            cuerpo.isKinematic = false;
            cuerpo.useGravity = true;
            cuerpo.linearVelocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
        }

        private void OnDisable() => Soltar();
    }
}
