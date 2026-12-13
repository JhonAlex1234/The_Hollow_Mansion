
using UnityEngine;

public class DoorHandleAnchor : MonoBehaviour
{
    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;
    }

    private void LateUpdate()
    {
        // Restauramos la pose local del punto de agarre tras los movimientos del fotograma.
        transform.localPosition = initialLocalPosition;
        transform.localRotation = initialLocalRotation;
    }
}
