using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using IRV.CampanaArmario;
using UnityEngine;

namespace MiniGolf
{
    /// <summary>Turns the original putter into two grabbable pieces in this puzzle variant.</summary>
    public sealed class PutterAssemblyBootstrap : MonoBehaviour
    {
        [Min(0.03f)] public float snapDistance = 0.20f;
        public Vector3 looseHeadOffset = new Vector3(0.55f, 0.025f, 0f);
        public Transform headSpawn;
        public Transform shaftSpawn;
        [SerializeField] private AudioClip sonidoEncaje;

        private CampanaAbreArmario armarioVarilla;
        private ControllerPutterGrab agarreVarilla;
        private Grabbable grabbableVarilla;
        private RayInteractable[] rayosVarilla;
        private bool varillaAccesible;

        private void Update()
        {
            if (!agarreVarilla || !shaftSpawn) return;
            bool abierta = armarioVarilla && armarioVarilla.Resuelto && armarioVarilla.AnguloActual >= 60f;
            if (abierta != varillaAccesible) EstablecerAccesoVarilla(abierta);
        }

        private void EstablecerAccesoVarilla(bool accesible)
        {
            varillaAccesible = accesible;
            agarreVarilla.enabled = accesible;
            if (grabbableVarilla) grabbableVarilla.enabled = accesible;
            if (rayosVarilla != null)
                foreach (RayInteractable rayo in rayosVarilla)
                    if (rayo) rayo.enabled = accesible;
        }

        private void Start()
        {
            var originalPutter = GetComponentInChildren<GolfPutter>(true);
            if (!originalPutter || !originalPutter.head)
            {
                Debug.LogError("MINIGOLF: no se encontró el putter original para separar sus piezas.", this);
                return;
            }

            var originalHead = originalPutter.head;
            var headPosition = originalHead.position;
            var socketOffset = originalHead.localPosition;

            // Both playable pieces use a fresh copy of the grab setup that works
            // for the loose head. The original nested prefab is removed below.
            var shaft = Instantiate(originalPutter.gameObject, transform);
            shaft.name = "Varilla_y_grip";
            shaft.transform.SetPositionAndRotation(
                shaftSpawn ? shaftSpawn.position : originalPutter.transform.position,
                shaftSpawn ? shaftSpawn.rotation : originalPutter.transform.rotation);
            // El Rigidbody clonado puede conservar la pose física del palo original.
            // Actualizamos también su pose de física para evitar que vuelva a ese lugar.
            var shaftSpawnBody = shaft.GetComponent<Rigidbody>();
            if (shaftSpawnBody)
            {
                shaftSpawnBody.position = shaft.transform.position;
                shaftSpawnBody.rotation = shaft.transform.rotation;
                shaftSpawnBody.linearVelocity = Vector3.zero;
                shaftSpawnBody.angularVelocity = Vector3.zero;
            }
            var putter = shaft.GetComponent<GolfPutter>();
            var shaftHead = putter.head;
            if (!shaftHead)
            {
                Debug.LogError("MINIGOLF: la copia de la varilla perdió la referencia a su cabeza.", this);
                Destroy(shaft);
                return;
            }

            var loose = Instantiate(originalPutter.gameObject, transform);
            loose.name = "Cabeza_suelta";
            loose.transform.SetPositionAndRotation(
                headSpawn ? headSpawn.position : headPosition + transform.TransformVector(looseHeadOffset),
                headSpawn ? headSpawn.rotation : originalPutter.transform.rotation);
            var clonedClub = loose.GetComponent<GolfPutter>();
            if (clonedClub) Destroy(clonedClub);
            foreach (var name in new[] { "Grip", "Varilla" })
            {
                var child = loose.transform.Find(name);
                if (child) Destroy(child.gameObject);
            }
            var looseVisual = loose.transform.Find("Cabeza");
            if (looseVisual) looseVisual.localPosition = Vector3.zero;
            var looseCollider = loose.GetComponent<BoxCollider>();
            if (looseCollider)
            {
                looseCollider.size = new Vector3(0.13f, 0.075f, 0.065f);
                looseCollider.center = Vector3.zero;
                looseCollider.isTrigger = false; // The loose head must collide with the floor.
            }
            var colliderSurface = loose.GetComponent<ColliderSurface>();

            if (colliderSurface != null && looseCollider != null)
            {
                colliderSurface.InjectAllColliderSurface(looseCollider);
            }
            var looseBody = loose.GetComponent<Rigidbody>();
            if (looseBody)
            {
                looseBody.isKinematic = false;
                looseBody.useGravity = true;
                looseBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
            var headGrabbable = loose.GetComponent<Oculus.Interaction.Grabbable>();
            if (headGrabbable) headGrabbable.MaxGrabPoints = 1;
            var headDirectGrab = loose.AddComponent<ControllerPutterGrab>();
            headDirectGrab.grabDistance = 0.18f;

            var piece = loose.AddComponent<PutterHeadPiece>();

            var socket = new GameObject("AcopleCabeza").transform;
            socket.SetParent(shaft.transform, false);
            socket.localPosition = socketOffset;
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Marca_del_acople";
            marker.transform.SetParent(socket, false);
            marker.transform.localScale = Vector3.one * 0.028f;
            Destroy(marker.GetComponent<Collider>());
            var originalRenderer = originalHead.GetComponent<Renderer>();
            if (originalRenderer) marker.GetComponent<Renderer>().sharedMaterial = originalRenderer.sharedMaterial;
            Destroy(shaftHead.gameObject);

            var assembly = shaft.AddComponent<PutterAssembly>();
            assembly.socket = socket;
            assembly.looseHead = piece;
            assembly.putter = putter;
            assembly.snapDistance = snapDistance;
            assembly.sonidoEncaje = sonidoEncaje;
            putter.head = null;
            putter.requiresAssembly = true;
            putter.assembly = assembly;
            // The original grab collider covered only the short grip; cover the shaft too.
            var shaftCollider = shaft.GetComponent<BoxCollider>();
            if (shaftCollider)
            {
                shaftCollider.center = new Vector3(0f, -0.4f, 0f);
                shaftCollider.size = new Vector3(0.075f, 0.9f, 0.075f);
                shaftCollider.isTrigger = false;
            }

            var shaftSurface = shaft.GetComponent<ColliderSurface>();

            if (shaftSurface != null && shaftCollider != null)
            {
                shaftSurface.InjectAllColliderSurface(shaftCollider);
            }

            var shaftBody = shaft.GetComponent<Rigidbody>();
            if (shaftBody)
            {
                shaftBody.mass = 0.45f;
                shaftBody.isKinematic = false;
                shaftBody.useGravity = true;
                shaftBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                shaftBody.interpolation = RigidbodyInterpolation.Interpolate;
            }
            var shaftGrabbable = shaft.GetComponent<Grabbable>();
            if (shaftGrabbable) shaftGrabbable.MaxGrabPoints = 1;
            // The original shaft interactable did not respond reliably in Quest Link.
            // Controller input moves only this shaft; the loose head keeps Meta grabbing.
            foreach (var interactable in shaft.GetComponents<Oculus.Interaction.GrabInteractable>())
                interactable.enabled = false;
            foreach (var interactable in shaft.GetComponents<RayInteractable>()){
                interactable.enabled = true;
            }
            var directGrab = shaft.AddComponent<ControllerPutterGrab>();
            putter.directGrab = directGrab;
            armarioVarilla = shaftSpawn ? shaftSpawn.GetComponentInParent<CampanaAbreArmario>() : null;
            if (shaftSpawn && !armarioVarilla)
                Debug.LogError("MINIGOLF: no se encontró el controlador de la puerta del armario de la varilla.", this);
            agarreVarilla = directGrab;
            grabbableVarilla = shaftGrabbable;
            rayosVarilla = shaft.GetComponents<RayInteractable>();
            EstablecerAccesoVarilla(!shaftSpawn ||
                (armarioVarilla && armarioVarilla.Resuelto && armarioVarilla.AnguloActual >= 60f));
            if (putter.ball)
            {
                putter.ball.directGrab = null;
                putter.ball.resetIfFallen = false;
            }
            originalPutter.gameObject.SetActive(false);
            Destroy(originalPutter.gameObject);
            Debug.Log("MINIGOLF_TWO_PARTS_READY: varilla y cabeza separadas y agarrables.", this);
        }
    }
}
