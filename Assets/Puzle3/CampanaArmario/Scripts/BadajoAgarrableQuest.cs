using UnityEngine;
using UnityEngine.XR;

namespace IRV.CampanaArmario
{
    /// <summary>Permite coger y soltar el badajo con Grip en Quest 2.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public sealed class BadajoAgarrableQuest : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float distanciaDeAgarre = 0.20f;

        private OVRCameraRig rig;
        private Rigidbody cuerpo;
        private Collider superficie;
        private Transform mano;
        private OVRInput.Controller mando;
        private Vector3 posicionRelativa;
        private Quaternion rotacionRelativa;

        public bool EstaAgarrado => mano != null;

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
            if (EstaAgarrado)
            {
                if (GripPulsado(mando)) SeguirMano();
                else Soltar();
                return;
            }
            if (GripPulsado(OVRInput.Controller.LTouch))
                IntentarAgarrar(rig.leftControllerAnchor, OVRInput.Controller.LTouch);
            if (!EstaAgarrado && GripPulsado(OVRInput.Controller.RTouch))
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
            // Solo agarramos el badajo cuando el mando está suficientemente cerca.
            if (Vector3.Distance(superficie.ClosestPoint(ancla.position), ancla.position) > distanciaDeAgarre)
                return;
            mano = ancla;
            mando = controlador;
            // Al agarrarlo, la mano pasa a controlar el badajo en lugar de la física.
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
            if (!EstaAgarrado) return;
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
