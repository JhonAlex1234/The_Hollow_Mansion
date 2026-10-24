using Oculus.Interaction;
using UnityEngine;

namespace IRV.Libro
{
    /// <summary>Separa la hoja del libro al agarrarla y deja que caiga al soltarla.</summary>
    [RequireComponent(typeof(Grabbable), typeof(Rigidbody))]
    public sealed class PapelExtraible : MonoBehaviour
    {
        private Grabbable agarrable;
        private Rigidbody cuerpo;

        public bool Extraido { get; private set; }

        private void Awake()
        {
            agarrable = GetComponent<Grabbable>();
            cuerpo = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            agarrable.WhenPointerEventRaised += AlInteraccionar;
        }

        private void OnDisable()
        {
            agarrable.WhenPointerEventRaised -= AlInteraccionar;
        }

        private void AlInteraccionar(PointerEvent evento)
        {
            if (evento.Type == PointerEventType.Select && !Extraido)
            {
                Extraer();
            }
            else if (Extraido && (evento.Type == PointerEventType.Unselect ||
                                   evento.Type == PointerEventType.Cancel))
            {
                cuerpo.isKinematic = false;
                cuerpo.useGravity = true;
            }
        }

        [ContextMenu("Extraer hoja para prueba")]
        public void ExtraerParaPrueba()
        {
            if (Application.isPlaying && !Extraido) Extraer();
        }

        private void Extraer()
        {
            transform.SetParent(null, true);
            Extraido = true;
        }
    }
}
