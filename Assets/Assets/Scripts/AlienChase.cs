using UnityEngine;
using System.Collections.Generic;

public class AlienChase : MonoBehaviour
{
    //Enum + switch
    enum AlienState { Patrol, Chase, Search, Investigate }
    AlienState state = AlienState.Patrol;

    //variables
    public Transform player;
    public float patrolSpeed = 2f;
    public float chaseSpeed = 5f;

    public float stopDistance = 1.5f;

    public float viewDistance = 10.0f;
    public float viewAngle = 90.0f;
    bool canSee;

    //State label
    public string StateName { get { return state.ToString(); } }

    //search timer
    float searchTimer;
    public float searchTime = 4f;

    Vector3 lastKnownPosition;

    //patrol points pos
    public Transform[] patrolPoints;
    int patrolIndex = 0;

    //ref to pathfinding
    public Pathfinding pathfinding;

    public LayerMask wallMask;

    public float bodyRadius = 0.5f;

    //Animator
    public Animator animator;

    //ref to player
    public PlayerMove playerNoise;
    bool canHear;
    Vector3 lastHeardPosition;

    //ref to survivor
    public Survivor survivor;

    //Hearing vars
    AlienState previousState;
    public float investigateSpeed = 3f;
    public float investigateTime = 3f;
    float investigateTimer;

    public float catchDistance = 2f;

    [Header("Lockers")]
    public float witnessTime = 0.25f;
    float lastSeenTime = -100f;
    bool wasHidden;
    bool sawThemHide;

    private void Start()
    {
        lastKnownPosition = transform.position;
    }

    //Calculating distance to points/player and chase, patrol, search every frame condition/case
    void Update()
    {
        canSee = CanSeePlayer();

        if (canSee)
        {
            lastKnownPosition = player.position;
            lastSeenTime = Time.time;
        }

        if (survivor.isHidden && !wasHidden)
        {
            sawThemHide = Time.time - lastSeenTime < witnessTime;
            if (sawThemHide)
            {
                lastKnownPosition = player.position;
                state = AlienState.Chase;
            }
        }
        if (!survivor.isHidden) sawThemHide = false;
        wasHidden = survivor.isHidden;

        bool heardPlayer = CanHearPlayer();
        if (heardPlayer) lastHeardPosition = player.position;

        canHear = heardPlayer || heardNoise;
        heardNoise = false;

        //caught
        Vector3 toSurvivor = player.position - transform.position;
        toSurvivor.y = 0;
        bool safeInLocker = survivor.isHidden && !sawThemHide;

        if (!safeInLocker && toSurvivor.magnitude < catchDistance)
        {
            RoundManager.instance.EndRound("Caught");
        }

        //if (canHear) Debug.Log("Alien heard something!");

        switch (state)
        {
            //Patrol between points
            case AlienState.Patrol:

                animator.SetFloat("Speed", 0.5f);
                animator.SetBool("Searching", false);

                bool patrolArrived = MoveTo(patrolPoints[patrolIndex].position, patrolSpeed);

                if (patrolArrived)
                {
                    //pick a random spot
                    int next = patrolIndex;
                    while (next == patrolIndex && patrolPoints.Length > 1)
                    {
                        next = Random.Range(0, patrolPoints.Length);
                    }
                    patrolIndex = next;
                }

                if (canSee)
                {
                    state = AlienState.Chase;
                }

                if (canHear && !canSee)
                {
                    previousState = state;
                    investigateTimer = investigateTime;
                    state = AlienState.Investigate;
                }

                break;

            //Chase the player
            case AlienState.Chase:

                animator.SetBool("Searching", false);

                if (!canSee && canHear)
                {
                    lastKnownPosition = lastHeardPosition;
                }

                bool arrived = MoveTo(lastKnownPosition, chaseSpeed);

                if (arrived && !canSee)
                {
                    state = AlienState.Search;
                    searchTimer = searchTime;
                }

                if (arrived)
                {
                    animator.SetFloat("Speed", 0f);
                }
                else
                {
                    animator.SetFloat("Speed", 1f);
                }

                break;

            //Search by rotating
            case AlienState.Search:

                animator.SetFloat("Speed", 0.0f);
                animator.SetBool("Searching", true);

                searchTimer -= Time.deltaTime;
                transform.Rotate(0, 90f * Time.deltaTime, 0);
                if (canSee)
                {
                    state = AlienState.Chase;
                }
                else
                {
                    if (searchTimer <= 0)
                    {
                        state = AlienState.Patrol;
                    }
                }

                if (canHear && !canSee)
                {
                    //noise == chase
                    lastKnownPosition = lastHeardPosition;
                    state = AlienState.Chase;
                }

                break;


            case AlienState.Investigate:

                animator.SetBool("Searching", false);
                animator.SetFloat("Speed", 1f);

                bool reachedNoise = MoveTo(lastHeardPosition, investigateSpeed);

                if (reachedNoise)
                {
                    // look around while the timer runs down
                    animator.SetFloat("Speed", 0f);
                    animator.SetBool("Searching", true);
                    transform.Rotate(0, 90f * Time.deltaTime, 0);
                    investigateTimer -= Time.deltaTime;

                    if (investigateTimer <= 0)
                    {
                        state = previousState;
                    }
                }

                if (canSee)
                {
                    state = AlienState.Chase;
                }
                break;

                //Logs
                //Debug.Log(state);
        }
    }

    //Walk to target along the A* path (with raycast smoothing)
    bool MoveTo(Vector3 target, float moveSpeed)
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0;
        if (toTarget.magnitude <= stopDistance)
        {
            return true;
        }

        List<Node> path = pathfinding.FindPath(transform.position, target);

        // no route at all
        if (path == null) return false;
        // already on the closest reachable square
        if (path.Count == 0) return true;

        Vector3 nextStep = path[0].worldPosition;

        //Smoothing & AgentBody
        for (int i = path.Count - 1; i >= 0; i--)
        {
            Vector3 candidate = path[i].worldPosition;
            candidate.y = transform.position.y;

            Vector3 toCandidate = candidate - transform.position;
            float dist = toCandidate.magnitude;

            if (!Physics.SphereCast(transform.position, bodyRadius, toCandidate.normalized, out RaycastHit hit, dist, wallMask))
            {
                nextStep = candidate;
                break;
            }
        }

        Vector3 toStep = nextStep - transform.position;
        toStep.y = 0;

        Vector3 direction = toStep.normalized;
        transform.position += direction * moveSpeed * Time.deltaTime;
        Quaternion targetRot = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 8f * Time.deltaTime);
        return false;

    }

    //Adding distance, angle and raycast as if conditions
    bool CanSeePlayer()
    {
        if (survivor.isHidden) return false;

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0;
        float distance = toPlayer.magnitude;

        float angletoPlayer = Vector3.Angle(transform.forward, toPlayer);
        //Debug.Log("Angle : " + angletoPlayer);


        if (distance > viewDistance)
        {
            return false;
        }
        if (angletoPlayer > viewAngle / 2f)
        {
            return false;
        }
        if (Physics.Linecast(transform.position, player.position, wallMask))
        {
            return false;
        }

        return true;
    }

    bool CanHearPlayer()
    {
        if (survivor.isHidden) return false;

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0;
        float distance = toPlayer.magnitude;

        if (distance <= playerNoise.noiseRadius)
        {
            return true;
        }
        return false;
    }

    //Swarm
    bool heardNoise;

    public void HearNoise(Vector3 pos, float loudness)
    {
        float d = Vector3.Distance(transform.position, pos);
        if (d <= loudness)
        {
            heardNoise = true;
            lastHeardPosition = pos;
        }
    }

    //Drawing gizmos
    void OnDrawGizmos()
    {
        if (canSee)
        {
            Gizmos.color = Color.red;
        }
        else
        {
            Gizmos.color = Color.yellow;
        }

        Vector3 start = transform.position;
        Vector3 end = transform.position + transform.forward * viewDistance;
        Gizmos.DrawLine(start, end);

        Vector3 leftDir = Quaternion.AngleAxis(-viewAngle / 2f, Vector3.up) * transform.forward;
        Vector3 leftEnd = transform.position + leftDir * viewDistance;
        Gizmos.DrawLine(start, leftEnd);

        Vector3 rightDir = Quaternion.AngleAxis(viewAngle / 2f, Vector3.up) * transform.forward;
        Vector3 rightEnd = transform.position + rightDir * viewDistance;
        Gizmos.DrawLine(start, rightEnd);
    }
}
