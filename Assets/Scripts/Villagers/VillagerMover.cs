// VillagerMover.cs
// ------------------------------------------------------------
// Walks a villager to a point in a straight line, turning to face where
// it's going, with a little bounce. Nothing else.
//
// Other scripts just call  mover.MoveTo(somewhere)  and check  mover.HasArrived.
// Later this can be swapped for NavMesh pathfinding so villagers walk
// around buildings, without changing the scripts that use it.
// ------------------------------------------------------------
using UnityEngine;

public class VillagerMover : MonoBehaviour
{
    public float speed = 2.5f;
    public float turnSpeed = 10f;

    public bool HasArrived { get; private set; } = true;
    public Vector3 Destination { get; private set; }

    Transform body;
    float bobTime;
    float bodyBaseY;

    void Start()
    {
        body = transform.Find("Body");
        if (body != null) bodyBaseY = body.localPosition.y;
    }

    public void MoveTo(Vector3 destination)
    {
        Destination = new Vector3(destination.x, 0f, destination.z);
        HasArrived = (Destination - transform.position).sqrMagnitude < 0.01f;
    }

    public void Stop()
    {
        Destination = transform.position;
        HasArrived = true;
    }

    void Update()
    {
        if (HasArrived) { ResetBob(); return; }

        Vector3 toTarget = Destination - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude < 0.05f)
        {
            HasArrived = true;
            ResetBob();
            return;
        }

        // Roads make people 50% faster; having horses around helps a bit too.
        float mult = GridMap.Instance != null && GridMap.Instance.IsRoad(transform.position) ? 1.5f : 1f;
        if (ResourceBank.Instance != null && ResourceBank.Instance.Get(ResourceType.Horses) >= 3f) mult *= 1.1f;
        transform.position = Vector3.MoveTowards(transform.position, Destination, speed * mult * Time.deltaTime);
        Quaternion face = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));

        if (body != null)
        {
            bobTime += Time.deltaTime * speed * 4f;
            Vector3 p = body.localPosition;
            p.y = bodyBaseY + Mathf.Abs(Mathf.Sin(bobTime)) * 0.12f;
            body.localPosition = p;
        }
    }

    void ResetBob()
    {
        if (body == null || bobTime == 0f) return;
        bobTime = 0f;
        Vector3 p = body.localPosition;
        p.y = bodyBaseY;
        body.localPosition = p;
    }
}
