using UnityEngine;

// Day 23 : a parked car becomes traffic. It drives around a loop of points.
public class TrafficCar : MonoBehaviour
{
    public Vector3[] path;
    public int next;
    public float speed = 9f;

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, path[next], speed * Time.deltaTime);
        Vector3 direction = path[next] - transform.position;
        if (direction.magnitude < 0.3f)
        {
            next = (next + 1) % path.Length;
            return;
        }
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 5f * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerHealth.instance.TakeDamage(other.transform.position - transform.position, 16f);
    }
}
