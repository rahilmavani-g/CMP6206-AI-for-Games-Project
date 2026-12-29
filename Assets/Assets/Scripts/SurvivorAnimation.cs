using UnityEngine;

public class SurvivorAnimation : MonoBehaviour
{
    public Animator animator;
    Vector3 lastPos;

    void Start() { lastPos = transform.position; }

    void LateUpdate()
    {
        //how far did the player move since last frame
        Vector3 moved = transform.position - lastPos;
        moved.y = 0;

        //speed = dis / time
        float speed = moved.magnitude / Time.deltaTime;

        animator.SetFloat("Speed", speed, 0.1f, Time.deltaTime);
        lastPos = transform.position;
    }
}
