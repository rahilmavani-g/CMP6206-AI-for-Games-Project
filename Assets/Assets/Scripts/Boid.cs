using System.Collections.Generic;
using UnityEngine;

public class Boid : MonoBehaviour
{
    //staic
    public static List<Boid> all = new List<Boid>();

    [Header("Movement")]
    public float speed = 3f;
    public float turnSpeed = 3f;

    [Header("Senses")]
    public float neighbourRadius = 3f;
    //separation
    public float separationRadius = 1f;
    public LayerMask wallMask;

    [Header("Weights")]
    public float separationWeight = 1.5f;
    public float alignmentWeight = 1f;
    public float cohesionWeight = 1f;
    public float wallWeight = 3f;

    [Header("Survivor")]
    public float fleeRadius = 4f;
    public float fleeWeight = 4f;
    public float scatterSpeed = 6f;
    //noise of scatter
    public float noiseRadius = 12f;

    Transform survivor;
    AlienChase alien;

    [HideInInspector] public Vector3 velocity;

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    void Start()
    {
        //start off in a random direction
        velocity = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)).normalized * speed;

        survivor = GameObject.FindWithTag("Player").transform;
        alien = FindFirstObjectByType<AlienChase>();
    }

    void Update()
    {
        Vector3 separation = Vector3.zero;
        Vector3 alignment = Vector3.zero;
        Vector3 cohesion = Vector3.zero;
        int count = 0;

        //look at every other boid
        foreach (Boid other in all)
        {
            if (other == this) continue;

            float d = Vector3.Distance(transform.position, other.transform.position);
            //if too far then not a neighbour
            if (d > neighbourRadius) continue;

            count++;
            //add up their directions
            alignment += other.velocity;
            //add up their positions
            cohesion += other.transform.position;

            if (d < separationRadius && d > 0f)
            {
                //vec pointing away
                Vector3 away = transform.position - other.transform.position;
                separation += away.normalized / d;
            }
        }

        //turn the totals into steering
        Vector3 steer = Vector3.zero;
        if (count > 0)
        {
            //avg
            alignment /= count;
            Vector3 centre = cohesion / count;
            //vec towards center
            Vector3 toCentre = centre - transform.position;

            steer += separation * separationWeight;
            steer += alignment.normalized * alignmentWeight;
            steer += toCentre.normalized * cohesionWeight;
        }

        //wallmask
        Vector3 eye = transform.position + Vector3.up * 0.5f;
        if (Physics.Raycast(eye, velocity.normalized, out RaycastHit hit, 2f, wallMask))
        {
            steer += hit.normal * wallWeight;
        }

        //if survivor too close then scatter
        float currentSpeed = speed;
        if (!alien.survivor.isHidden && Vector3.Distance(transform.position, survivor.position) < fleeRadius)
        {
            //me - survivor
            Vector3 away = transform.position - survivor.position;
            away.y = 0;
            steer += away.normalized * fleeWeight;
            currentSpeed = scatterSpeed;
            alien.HearNoise(transform.position, noiseRadius);
        }

        //blending
        Vector3 desired = (velocity.normalized + steer).normalized * currentSpeed;
        velocity = Vector3.Lerp(velocity, desired, turnSpeed * Time.deltaTime);
        velocity.y = 0;
        velocity = velocity.normalized * currentSpeed;

        Vector3 move = velocity * Time.deltaTime;
        if (Physics.SphereCast(eye, 0.2f, velocity.normalized, out RaycastHit wallHit, move.magnitude + 0.3f, wallMask))
        {
            //bounch of a wall instead of passing through it
            velocity = Vector3.Reflect(velocity, wallHit.normal);
            velocity.y = 0;
        }
        else
        {
            transform.position += move;
        }
        if (velocity.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(velocity);
    }
}
