using UnityEngine;

public class ScaleGizmos : MonoBehaviour
{
    [Header("Real references (meters)")]
    public float doorHeight = 2.0f;
    public float doorWidth = 0.8f;
    public float tableHeight = 0.75f;
    public float averageHumanHeight = 1.7f;

    private void OnDrawGizmos()
    {
        Vector3 origin = transform.position;

        Gizmos.color = Color.cyan;
        DrawBoxOutline(origin, doorWidth, doorHeight, 0.05f);

        Vector3 tableOrigin = origin + Vector3.right * 1.5f;
        Gizmos.color = Color.yellow;
        DrawBoxOutline(tableOrigin, 1.2f, tableHeight, 0.6f);

        Vector3 humanOrigin = origin + Vector3.right * 3f;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(humanOrigin, humanOrigin + Vector3.up * averageHumanHeight);
        Gizmos.DrawWireSphere(humanOrigin + Vector3.up * averageHumanHeight, 0.1f);
    }

    private void DrawBoxOutline(Vector3 bottomCenter, float width, float height, float depth)
    {
        Vector3 size = new Vector3(width, height, depth);
        Vector3 center = bottomCenter + Vector3.up * (height / 2f);
        Gizmos.DrawWireCube(center, size);
    }
}