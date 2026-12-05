using UnityEngine;

/// <summary>
/// Ping-pongs between waypoints at constant speed. Runs before PlayerController
/// (execution order) so the player can consume FrameDelta the same frame.
/// </summary>
[DefaultExecutionOrder(-100)]
public class MovingPlatform : MonoBehaviour
{
    public Vector3[] waypoints;
    public float speed = 2f;
    public float pauseAtWaypoint = 0.4f;

    public Vector3 FrameDelta { get; private set; }

    int targetIndex;
    int direction = 1;
    float pauseTimer;

    void Start()
    {
        if (waypoints == null || waypoints.Length == 0)
            waypoints = new[] { transform.position };
        transform.position = waypoints[0];
        targetIndex = waypoints.Length > 1 ? 1 : 0;
    }

    void Update()
    {
        FrameDelta = Vector3.zero;
        if (waypoints.Length < 2) return;

        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
            return;
        }

        Vector3 before = transform.position;
        transform.position = Vector3.MoveTowards(before, waypoints[targetIndex], speed * Time.deltaTime);
        FrameDelta = transform.position - before;

        if (Vector3.Distance(transform.position, waypoints[targetIndex]) < 0.001f)
        {
            pauseTimer = pauseAtWaypoint;
            if (targetIndex + direction >= waypoints.Length || targetIndex + direction < 0)
                direction = -direction;
            targetIndex += direction;
        }
    }
}
