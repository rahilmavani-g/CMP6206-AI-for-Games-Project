using UnityEngine;

public class PlayerMove : MonoBehaviour
{
    //public float speed = 5f;
    CharacterController cc;

    public float walkSpeed = 5f;
    public float runSpeed = 8f;
    public float walkNoise = 5f;
    public float runNoise = 15f;

    //loudness
    public float noiseRadius;

    void Start() { cc = GetComponent<CharacterController>(); }

    void Update()
    {
        //Human/Ai toggle
        if (GetComponent<Survivor>().aiControlled) return;

        if (GetComponent<Survivor>().isHidden) return;

        Vector3 input = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));

        float currentSpeed = walkSpeed;

        bool isMoving = input.magnitude > 0.1f;
        bool isRunning = Input.GetKey(KeyCode.LeftShift);

        //loud
        if (isMoving && isRunning)
        {
            currentSpeed = runSpeed;
            noiseRadius = runNoise;
        }
        // quiet
        else if (isMoving)
        {
            currentSpeed = walkSpeed;
            noiseRadius = walkNoise;
        }
        // standing still: silent
        else
        {
            noiseRadius = 0f;
        }

        cc.Move(input * currentSpeed * Time.deltaTime);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, noiseRadius);
    }
}
