using Oculus.Interaction;
using UnityEngine;

namespace MiniGolf
{
    /// <summary>Snaps the loose club head to the end of the shaft when brought close.</summary>
    public sealed class PutterAssembly : MonoBehaviour
    {
        public Transform socket;
        public PutterHeadPiece looseHead;
        public GolfPutter putter;
        [Min(0.03f)] public float snapDistance = 0.12f;
        public AudioClip sonidoEncaje;

        public bool IsAssembled { get; private set; }

        private void Update()
        {
            if (!IsAssembled) TrySnap();
        }

        public bool TrySnap()
        {
            if (IsAssembled || !socket || !looseHead || !putter) return false;
            // Solo ensamblamos la cabeza cuando el jugador la ha soltado cerca del acople.
            if (looseHead.IsHeld) return false;
            if (Vector3.Distance(socket.position, looseHead.transform.position) > snapDistance) return false;

            // Fijamos la cabeza a la varilla y dejamos el palo listo para jugar.
            looseHead.AttachTo(socket);
            putter.head = looseHead.transform;
            putter.assembly = this;
            IsAssembled = true;
            // Reproducimos de inmediato el sonido mágico al unir cabeza y varilla.
            if (sonidoEncaje != null)
                AudioSource.PlayClipAtPoint(sonidoEncaje, socket.position, 0.75f);
            return true;
        }
    }
}
