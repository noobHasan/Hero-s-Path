using UnityEngine;
using UnityEngine.AI;

// Day 24 : patrol -> see the player -> chase -> lose the player -> patrol
public class GuardAI : MonoBehaviour
{
    public enum State { Patrol, Chase }
    public State state;
    public Animator animator;
    public float viewDistance = 12f;
    public float viewAngle = 110f;
    public float patrolSpeed = 2.5f;
    public float chaseSpeed = 4.6f;
    public GameObject alertIcon;

    private NavMeshAgent agent;
    private Vector3 home;
    private float lastSeen;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        home = transform.position;
        agent.speed = patrolSpeed;
    }

    void Update()
    {
        Transform player = PlayerController.instance.transform;

        if (CanSee(player))
        {
            lastSeen = Time.time;
            if (state == State.Patrol) SetState(State.Chase);
        }

        if (state == State.Chase)
        {
            agent.SetDestination(player.position);
            if (Vector3.Distance(transform.position, player.position) < 1.3f)
                PlayerHealth.instance.TakeDamage(player.position - transform.position, 10f);
            if (Time.time - lastSeen > 3f) SetState(State.Patrol);
        }
        else if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            Vector2 random = Random.insideUnitCircle * 14f;
            agent.SetDestination(home + new Vector3(random.x, 0, random.y));
        }

        animator.SetBool("isRunning", agent.velocity.magnitude > 0.2f);
        animator.speed = state == State.Chase ? 1.1f : 0.65f;
    }

    void SetState(State newState)
    {
        state = newState;
        agent.speed = state == State.Chase ? chaseSpeed : patrolSpeed;
        alertIcon.SetActive(state == State.Chase);
        if (state == State.Chase && AudioManager.instance) AudioManager.instance.Play("alert");
    }

    bool CanSee(Transform player)
    {
        Vector3 toPlayer = player.position - transform.position;
        if (toPlayer.magnitude > viewDistance) return false;
        if (toPlayer.magnitude > 2.5f && Vector3.Angle(transform.forward, toPlayer) > viewAngle * 0.5f) return false;
        // Is there a wall between us?
        return !NavMesh.Raycast(transform.position, player.position, out _, NavMesh.AllAreas);
    }
}
