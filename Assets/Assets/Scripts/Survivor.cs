using System.Collections.Generic;
using UnityEngine;

public class Survivor : MonoBehaviour
{
    //Toggle
    public bool aiControlled = true;

    [Header("References")]
    public Transform keycard;
    public Pathfinding pathfinding;
    public LayerMask wallMask;

    [Header("Movement")]
    public float walkSpeed = 3f;
    public float stopDistance = 1f;
    public float bodyRadius = 0.5f;

    CharacterController cc;
    PlayerMove playerMove;
    BTNode root;

    //Vision
    [Header("Senses")]
    public Transform alien;
    public float viewDistance = 12f;
    public float viewAngle = 120f;


    public float runSpeed = 6f;
    public float fleeDistance = 8f;

    public float fleeMemory = 3f;
    float lastSawAlienTime = -100f;

    //Hiding
    [Header("Hiding")]
    public Transform[] hidingSpots;
    public bool isHidden;

    //Danger
    public float dangerRadius = 4f;
    Transform currentSpot;

    //Hide timer
    float hideTime;

    //Safe distance from alien
    public float safeDistance = 12f;

    //Tracker
    public float trackerRange = 6f;

    //Start
    void Start()
    {
        cc = GetComponent<CharacterController>();
        playerMove = GetComponent<PlayerMove>();

        //build the tree
        root = new Selector(
    new Sequence(
        new Condition(() => isHidden),
        new ActionNode(StayHidden)
    ),
    new Sequence(
        new Condition(AlienIsThreat),
        new ActionNode(TakeCover)
    ),
    new ActionNode(GoToKeycard)
);

    }

    //Update
    void Update()
    {
        //Human player
        if (!aiControlled) return;
        //run the behaviour tree once
        root.Tick();
    }

    //Actions
    NodeState GoToKeycard()
    {
        currentSpot = null;

        bool arrived = MoveTo(keycard.position, walkSpeed);

        if (arrived) return NodeState.Success;
        return NodeState.Running;
    }

    //Movement
    bool MoveTo(Vector3 target, float moveSpeed)
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0;
        if (toTarget.magnitude <= stopDistance)
        {
            playerMove.noiseRadius = 0f;
            return true;
        }

        List<Node> path = pathfinding.FindPath(transform.position, target);

        if (path == null) return false;      // no route at all
        if (path.Count == 0) return true;    // already on the closest reachable square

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
        cc.Move(direction * moveSpeed * Time.deltaTime);
        Quaternion targetRot = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 8f * Time.deltaTime);
        playerMove.noiseRadius = playerMove.walkNoise;
        return false;
    }

    bool CanSeeAlien()
    {
        Vector3 toPlayer = alien.position - transform.position;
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
        if (Physics.Linecast(transform.position, alien.position, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform != alien)
            {
                return false;
            }
        }

        return true;
    }

    NodeState Flee()
    {
        //player - alien
        Vector3 away = (transform.position - alien.position).normalized;
        away.y = 0;

        //even further
        Vector3 fleeTarget = transform.position + away * fleeDistance;

        //if not walkable then try somewhere else
        float tryDistance = fleeDistance;
        while (!pathfinding.grid.NodeFromWorldPoint(fleeTarget).walkable && tryDistance > 1f)
        {
            tryDistance -= 1f;
            fleeTarget = transform.position + away * tryDistance;
        }

        MoveTo(fleeTarget, runSpeed);
        //loudness
        playerMove.noiseRadius = playerMove.runNoise;

        return NodeState.Running;
    }

    bool AlienIsThreat()
    {
        //if canseealien or within tracker range
        if (CanSeeAlien() || TrackerPing())
        {
            lastSawAlienTime = Time.time;
        }

        //memory
        return Time.time - lastSawAlienTime < fleeMemory;
    }

    bool PathPassesNear(List<Node> path, Vector3 dangerPos, float radius)
    {
        float myDistance = Vector3.Distance(transform.position, dangerPos);

        foreach (Node n in path)
        {
            float nodeDistance = Vector3.Distance(n.worldPosition, dangerPos);
            //dangerous only if it's near the alien AND takes player closer than it already is
            if (nodeDistance < radius && nodeDistance < myDistance) return true;
        }
        return false;
    }

    Transform PickHidingSpot()
    {
        Transform best = null;
        float bestScore = -1f;

        foreach (Transform spot in hidingSpots)
        {
            List<Node> path = pathfinding.FindPath(transform.position, spot.position);
            //can't reach it
            if (path == null) continue;
            //runs past the alien
            if (PathPassesNear(path, alien.position, dangerRadius)) continue;

            //further from the alien = better
            float score = Vector3.Distance(spot.position, alien.position);

            //bestScore
            if (score > bestScore)
            {
                bestScore = score;
                best = spot;
            }
        }
        //null if no spot was safe
        return best;
    }

    NodeState TakeCover()
    {
        //pick a spot once
        if (currentSpot == null)
        {
            currentSpot = PickHidingSpot();

            if (currentSpot == null) Debug.Log("No safe hiding spot, fleeing instead");
            else Debug.Log("Hiding at: " + currentSpot.name);
        }

        //fallback to flee
        if (currentSpot == null)
        {
            return Flee();
        }

        bool arrived = MoveTo(currentSpot.position, runSpeed);
        playerMove.noiseRadius = playerMove.runNoise;

        if (arrived)
        {
            isHidden = true;
            playerMove.noiseRadius = 0f;
            //hidden timer
            hideTime = Random.Range(3f, 7f);
            //success
            return NodeState.Success;
        }
        return NodeState.Running;
    }

    NodeState StayHidden()
    {
        //hiding is silent
        playerMove.noiseRadius = 0f;

        float alienDistance = Vector3.Distance(transform.position, alien.position);

        //only start the countdown once the alien is far enough away
        if (alienDistance > safeDistance)
        {
            hideTime -= Time.deltaTime;
        }

        if (hideTime <= 0f)
        {
            // come out
            isHidden = false;
            // pick a fresh spot next time
            currentSpot = null;
            return NodeState.Success;
        }
        // keep hidin
        return NodeState.Running;
    }

    bool TrackerPing()
    {
        // me and the alien
        float distance = Vector3.Distance(transform.position, alien.position);   
        return distance <= trackerRange;
    }

    //Debug
    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, trackerRange);
    }
}
