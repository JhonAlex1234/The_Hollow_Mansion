using System.Collections;
using IRV.TazasCajon;
using MiniGolf;
using Oculus.Interaction;
using UnityEngine;

namespace IRV.JardinPuzle3
{
    /// <summary>Mantiene la cabeza real del palo dentro del cajón hasta que se abre.</summary>
    public sealed class CabezaEnCajon : MonoBehaviour
    {
        [SerializeField] private TazasAbrenCajon tazas;
        [SerializeField] private Transform cajon;
        [SerializeField] private PutterAssemblyBootstrap ensamblaje;

        private PutterHeadPiece cabeza;
        private PutterAssembly union;
        public bool CabezaLiberada { get; private set; }

        private IEnumerator Start()
        {
            if (!tazas || !cajon || !ensamblaje)
            {
                Debug.LogError("JARDIN: faltan referencias del cajón y el palo.", this);
                enabled = false;
                yield break;
            }
            // PutterAssemblyBootstrap crea la cabeza durante Start. Esperamos
            // al final de ese fotograma sin crear una segunda pieza.
            yield return null;
            union = ensamblaje.GetComponentInChildren<PutterAssembly>(true);
            cabeza = union ? union.looseHead : null;
            if (!cabeza)
            {
                Debug.LogError("JARDIN: el minigolf no creó la cabeza suelta.", this);
                enabled = false;
                yield break;
            }
            Rigidbody cuerpo = cabeza.GetComponent<Rigidbody>();
            cuerpo.linearVelocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
            cuerpo.isKinematic = true;
            cuerpo.useGravity = false;
            cabeza.transform.SetParent(cajon, true);
            cabeza.transform.position = ensamblaje.headSpawn.position;
            cabeza.GetComponent<Grabbable>().enabled = false;
            foreach (GrabInteractable interactable in cabeza.GetComponents<GrabInteractable>())
                interactable.enabled = false;
            foreach (RayInteractable interactable in cabeza.GetComponents<RayInteractable>())
                interactable.enabled = false;
            union.enabled = false;
        }

        private void Update()
        {
            if (CabezaLiberada || !cabeza || !tazas.Resuelto || tazas.Apertura < 0.30f) return;
            CabezaLiberada = true;
            cabeza.transform.SetParent(ensamblaje.transform, true);
            Rigidbody cuerpo = cabeza.GetComponent<Rigidbody>();
            cuerpo.isKinematic = false;
            cuerpo.useGravity = true;
            cabeza.GetComponent<Grabbable>().enabled = true;
            foreach (GrabInteractable interactable in cabeza.GetComponents<GrabInteractable>())
                interactable.enabled = true;
            foreach (RayInteractable interactable in cabeza.GetComponents<RayInteractable>())
                interactable.enabled = true;
            union.enabled = true;
            Debug.Log("JARDIN_CABEZA_LIBERADA: la cabeza real del palo puede recogerse del cajón.", this);
        }
    }
}
