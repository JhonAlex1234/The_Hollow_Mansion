
using UnityEngine;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using System.Linq;

public class MetaXRDoorHandle : MonoBehaviour
{
    [Header("References")]
    public VRDoorController door;
    public Grabbable grabbable;

    [Header("Hand Tracking")]
    public Transform leftHand;
    public Transform rightHand;

    private bool wasGrabbed;
    private Behaviour[] grabZones;
    private bool[] initiallyEnabled;
    private bool? canGrabHandle;

    private void Awake()
    {
        if (grabbable == null)
            grabbable = GetComponent<Grabbable>();

        grabZones = GetComponentsInChildren<GrabInteractable>(true).Cast<Behaviour>()
            .Concat(GetComponentsInChildren<HandGrabInteractable>(true)).ToArray();
        initiallyEnabled = grabZones.Select(zone => zone.enabled).ToArray();
        UpdateGrabAccess();
    }

    private void UpdateGrabAccess()
    {
        // Impedimos agarrar el pomo mientras la cerradura sigue bloqueada.
        bool available = door != null && door.isUnlocked;
        if (canGrabHandle == available) return;
        canGrabHandle = available;
        for (int i = 0; i < grabZones.Length; i++)
            grabZones[i].enabled = available && initiallyEnabled[i];
    }

    private void Update()
    {
        UpdateGrabAccess();
        if (door == null || grabbable == null)
            return;

        // Detectamos el comienzo y el final del agarre para mover la puerta.
        bool grabbed = grabbable.SelectingPointsCount > 0;

        if (grabbed && !wasGrabbed)
        {
            Transform hand = FindClosestHand();

            if (hand != null)
            {
                door.BeginGrab(hand);
            }
        }
        else if (!grabbed && wasGrabbed)
        {
            door.EndGrab();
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
