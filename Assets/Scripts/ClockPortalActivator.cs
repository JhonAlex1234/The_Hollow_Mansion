
using UnityEngine;

public class ClockPortalActivator : MonoBehaviour
{
    [Header("Portal")]
    [SerializeField] private GameObject portal;

    private bool activated = false;

    public void ActivatePortal()
    {
        if (activated) return;

        if (portal == null)
        {
            Debug.LogWarning("No se ha asignado el portal.", this);
            return;
        }

        portal.SetActive(true);
        activated = true;
    }
}
