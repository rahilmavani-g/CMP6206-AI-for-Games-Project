using System.Collections.Generic;
using UnityEngine;

public class Survivor : MonoBehaviour
{
    //Toggle
    public bool aiControlled = true;

    [Header("References")]
    //public Transform keycard;
    public Pathfinding pathfinding;
    public LayerMask wallMask;

    [Header("Keys")]
    public KeySpawner keySpawner;
    //Memory of keys
    List<Transform> knownKeys = new List<Transform>();
    int keysCollected = 0;

    [Header("Explore")]
    public Transform[] explorePoints;
    List<Transform> visited = new List<Transform>();
    Transform currentExplore;
    float lookTimer;
    public float turnSpeed = 120f;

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
    public float hideRange = 2f;
    public float alienViewDistance = 13f;

    //Danger
    public float dangerRadius = 4f;
    Transform currentSpot;

    //Hide timer
    float hideTime;

    //State Label
    [HideInInspector] public string currentAction = "";

    //Safe distance from alien
    public float safeDistance = 12f;

    //Tracker
    public float trackerRange = 6f;

    [Header("Exit")]
    public Transform exit;

    [Header("Swarm")]
    public float swarmAvoidRadius = 5f;

    //Body renderer (model imported)
    public GameObject model;
    Renderer[] bodyRenderers;

    //Start
    void Start()
    {
        cc = GetComponent<CharacterController>();
        playerMove = GetComponent<PlayerMove>();
        bodyRenderers = model.GetComponentsInChildren<Renderer>();

        //build the tree
        root = new Selector(
    new Sequence(new Condition(() => isHidden), new ActionNode(StayHidden)),
    new Sequence(new Condition(NeedsCover), new ActionNode(TakeCover)),
    new Sequence(new Condition(HasAllKeys), new ActionNode(GoToExit)),
    new Sequence(new Condition(KnowsAKey), new ActionNode(GoToKnownKey)),
    new ActionNode(Explore)
);

    }

    //Update
    void Update()
    {
        //Human model player
        foreach (Renderer r in bodyRenderers) r.enabled = !isHidden;

        if (!aiControlled)
        {
            HumanHide();
            return;
        }
        SpotKeys();
        //run the behaviour tree once
        root.Tick();
    }

    //Actions
    void SpotKeys()
    {
        foreach (Transform key in keySpawner.keys)
        {
            //already collected
            if (key == null) continue;
            //already remembered
            if (knownKeys.Contains(key)) continue;
            if (CanSee(key)) knownKeys.Add(key);
        }
    }

    bool KnowsAKey()
    {
        return knownKeys.Count > 0;
    }

    NodeState GoToKnownKey()
    {
        currentAction = "Get Key";

        currentSpot = null;

        //find the nearest key player knows about
        Transform nearest = null;
        float nearestDist = Mathf.Infinity;
        foreach (Transform key in knownKeys)
        {
            float d = Vector3.Distance(transform.position, key.position);
            if (d < nearestDist)
            {
                nearestDist = d;
                nearest = key;
            }
        }

        //swarm between player and the key
        if (SwarmInTheWay(nearest.position))
        {
            currentAction = "Wait For Swarm";
            playerMove.noiseRadius = 0f;
            return NodeState.Running;
        }

        bool arrived = MoveTo(nearest.position, walkSpeed);
        if (arrived)
        {
            CollectKey(nearest);
            return NodeState.Success;
        }
        return NodeState.Running;
    }

    void CollectKey(Transform key)
    {
        keysCollected++;
        knownKeys.Remove(key);
        Destroy(key.gameObject);
        Debug.Log("Keys: " + keysCollected + "/" + keySpawner.keyCount);
    }

    //human controlled collider mode
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Key")) CollectKey(other.transform);
    }

    NodeState Explore()
    {
        currentAction = "Explore";

        currentSpot = null;

        //choose the next room
        if (currentExplore == null)
        {
            if (visited.Count == explorePoints.Length) visited.Clear();

            currentExplore = RandomUnvisited();
            //random scan time
            lookTimer = Random.Range(2f, 4f);
        }

        //if this, then choose another room
        if (SwarmInTheWay(currentExplore.position))
        {
            visited.Add(currentExplore);
            currentExplore = null;
            return NodeState.Running;
        }

        bool arrived = MoveTo(currentExplore.position, walkSpeed);
        if (!arrived) return NodeState.Running;

        //scan the room
        transform.Rotate(0, turnSpeed * Time.deltaTime, 0);
        lookTimer -= Time.deltaTime;

        if (lookTimer <= 0f)
        {
            visited.Add(currentExplore);
            currentExplore = null;
            return NodeState.Success;
        }
        return NodeState.Running;
    }

    Transform RandomUnvisited()
    {
        //gather every room player hasnt been to yet
        List<Transform> options = new List<Transform>();
        foreach (Transform p in explorePoints)
        {
            if (!visited.Contains(p)) options.Add(p);
        }

        //pick one at random
        int r = Random.Range(0, options.Count);
        return options[r];
    }

    Transform NearestUnvisited()
    {
        Transform best = null;
        float bestDist = Mathf.Infinity;

        foreach (Transform p in explorePoints)
        {
            if (visited.Contains(p)) continue;
            float d = Vector3.Distance(transform.position, p.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = p;
            }
        }
        return best;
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

        //no route at all
        if (path == null) return false;
        //already on the closest reachable square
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
        cc.Move(direction * moveSpeed * Time.deltaTime);
        Quaternion targetRot = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 8f * Time.deltaTime);
        playerMove.noiseRadius = playerMove.walkNoise;
        return false;
    }

    bool CanSee(Transform target)
    {
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0;

        if (toTarget.magnitude > viewDistance) return false;
        if (Vector3.Angle(transform.forward, toTarget) > viewAngle / 2f) return false;

        //vision blocked if wall is in front
        if (Physics.Linecast(transform.position, target.position, wallMask)) return false;

        return true;
    }

    bool CanSeeAlien() { return CanSee(alien); }

    NodeState Flee()
    {
        currentAction = "Flee";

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
        float bestScore = Mathf.NegativeInfinity;

        foreach (Transform spot in hidingSpots)
        {
            List<Node> path = pathfinding.FindPath(transform.position, spot.position);
            //can't reach it
            if (path == null) continue;
            //runs past the alien
            if (PathPassesNear(path, alien.position, dangerRadius)) continue;

            if (AlienCouldSee(spot.position)) continue;

            //further from the alien = better
            float score = Vector3.Distance(spot.position, alien.position) - path.Count;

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
        currentAction = "Take Cover";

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
            if (AlienCouldSee(transform.position))
            {
                currentSpot = null;
                return NodeState.Running;
            }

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
        currentAction = "Hidden";

        //hiding is silent
        playerMove.noiseRadius = 0f;

        float alienDistance = Vector3.Distance(transform.position, alien.position);

        bool clearView = !Physics.Linecast(transform.position, alien.position, wallMask);

        if (alienDistance < safeDistance || clearView)
        {
            hideTime = Random.Range(3f, 7f);
        }
        else
        {
            hideTime -= Time.deltaTime;
        }

        if (hideTime <= 0f)
        {
            //come out
            isHidden = false;
            //pick a fresh spot next time
            currentSpot = null;
            return NodeState.Success;
        }
        // keep hidin
        return NodeState.Running;
    }

    //Hiding
    void HumanHide()
    {
        if (!Input.GetKeyDown(KeyCode.E)) return;

        //already hidden? come out
        if (isHidden)
        {
            isHidden = false;
            return;
        }

        //close enough to a locker? get in
        foreach (Transform spot in hidingSpots)
        {
            Vector3 toSpot = spot.position - transform.position;
            toSpot.y = 0;
            if (toSpot.magnitude < hideRange)
            {
                isHidden = true;
                playerMove.noiseRadius = 0f;
                return;
            }
        }
    }

    //sensing boids
    bool SeeSwarm(out Vector3 centre)
    {
        centre = Vector3.zero;
        int seen = 0;

        foreach (Boid b in Boid.all)
        {
            if (CanSee(b.transform))
            {
                centre += b.transform.position;
                seen++;
            }
        }
        //can't see any, so there's nothing to avoid
        if (seen == 0) return false;
        //avg
        centre /= seen;
        return true;
    }

    bool AlienCouldSee(Vector3 pos)
    {
        pos.y = alien.position.y;
        if (Vector3.Distance(pos, alien.position) > alienViewDistance) return false;
        //no wall between = it could
        return !Physics.Linecast(pos, alien.position, wallMask);
    }

    //is swarm in way
    bool SwarmInTheWay(Vector3 target)
    {
        if (!SeeSwarm(out Vector3 swarmCentre)) return false;

        List<Node> path = pathfinding.FindPath(transform.position, target);
        if (path == null) return false;

        return PathPassesNear(path, swarmCentre, swarmAvoidRadius);
    }

    bool TrackerPing()
    {
        // me and the alien
        float distance = Vector3.Distance(transform.position, alien.position);   
        return distance <= trackerRange;
    }

    bool HasAllKeys()
    {
        return keysCollected >= keySpawner.keys.Count;
    }

    //Exit
    NodeState GoToExit()
    {
        currentAction = "Go To Exit";

        currentSpot = null;
        bool arrived = MoveTo(exit.position, walkSpeed);
        if (arrived)
        {
            RoundManager.instance.EndRound("Escaped");
            return NodeState.Success;
        }
        return NodeState.Running;
    }

    bool NeedsCover()
    {
        //alr going to the locker
        return AlienIsThreat() || currentSpot != null;
    }

    //Debug
    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, trackerRange);
    }
}
