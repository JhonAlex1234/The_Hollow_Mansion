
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
            return;
        }

        // Habilitamos el portal una sola vez cuando se resuelve el puzle.
        portal.SetActive(true);
        activated = true;
    }
}
