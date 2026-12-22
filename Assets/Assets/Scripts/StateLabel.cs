using UnityEngine;
using TMPro;

public class StateLabel : MonoBehaviour
{
    //vars
    public AlienChase alien;
    public Survivor survivor;

    public float height = 5f;
    public float screenOffset = 2f;

    TMP_Text label;

    void Start() { label = GetComponent<TMP_Text>(); }

    //lateupdate
    void LateUpdate()
    {
        Transform cam = Camera.main.transform;
        Transform target;

        if (alien != null)
        {
            target = alien.transform;
            label.text = "ALIEN: " + alien.StateName;
        }
        else
        {
            target = survivor.transform;
            string action = survivor.aiControlled ? survivor.currentAction : "Human";
            label.text = "SURVIVOR: " + action;
        }

        transform.position = target.position + Vector3.up * height + cam.up * screenOffset;
        //facing camera
        transform.rotation = cam.rotation;
    }
}
