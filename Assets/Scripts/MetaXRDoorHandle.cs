
using UnityEngine;
using Oculus.Interaction;

public class MetaXRDoorHandle : MonoBehaviour
{
    [Header("References")]
    public VRDoorController door;
    public Grabbable grabbable;

    [Header("Hand Tracking")]
    public Transform leftHand;
    public Transform rightHand;

    private bool wasGrabbed;

    private void Awake()
    {
        if (grabbable == null)
            grabbable = GetComponent<Grabbable>();
    }

    private void Update()
    {
        if (door == null || grabbable == null)
            return;

        bool grabbed = grabbable.SelectingPointsCount > 0;

        if (grabbed && !wasGrabbed)
        {
            Transform hand = FindClosestHand();

            if (hand != null)
            {
                door.BeginGrab(hand);
                Debug.Log("🚪 Pomo agarrado");
            }
        }
        else if (!grabbed && wasGrabbed)
        {
            door.EndGrab();
            Debug.Log("🚪 Pomo soltado");
        }

        wasGrabbed = grabbed;
    }

    private Transform FindClosestHand()
    {
        if (leftHand == null)
            return rightHand;

        if (rightHand == null)
            return leftHand;

        float leftDistance = Vector3.Distance(
            leftHand.position,
            transform.position
        );

        float rightDistance = Vector3.Distance(
            rightHand.position,
            transform.position
        );

        return leftDistance <= rightDistance
            ? leftHand
            : rightHand;
    }
}
