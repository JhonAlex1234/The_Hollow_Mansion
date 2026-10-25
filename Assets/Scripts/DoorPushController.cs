using UnityEngine;

public class DoorPushController : MonoBehaviour
{
    [Header("Door")]
    public Transform doorPivot;

    [Header("Settings")]
    public float openAngle = 90f;
    public float openSpeed = 70f;
    public float closeSpeed = 35f;

    [Header("State")]
    public bool isUnlocked = false;

    private int playerContacts = 0;
    private float currentAngle = 0f;

    void Update()
    {
        float targetAngle = isUnlocked && playerContacts > 0
            ? openAngle
            : 0f;

        float speed = playerContacts > 0 && isUnlocked
            ? openSpeed
            : closeSpeed;

        currentAngle = Mathf.MoveTowards(
            currentAngle,
            targetAngle,
            speed * Time.deltaTime
        );

        doorPivot.localRotation =
            Quaternion.Euler(0f, currentAngle, 0f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsPlayer(other))
        {
            playerContacts++;

        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsPlayer(other))
        {
            playerContacts = Mathf.Max(0, playerContacts - 1);

        }
    }

    private bool IsPlayer(Collider other)
    {
        return other.CompareTag("Player");
    }

    public void UnlockDoor()
    {
        isUnlocked = true;

    }
}
