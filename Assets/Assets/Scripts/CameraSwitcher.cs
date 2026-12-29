using UnityEngine;

public class CameraSwitcher : MonoBehaviour
{
    //0 = top, 1 = survivor, 2 = alien
    public Camera[] cameras;

    //static
    static int current = 0;

    void Start() { Show(current); }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            //next cam
            Show((current + 1) % cameras.Length);
        }
    }

    void Show(int index)
    {
        current = index;
        for (int i = 0; i < cameras.Length; i++)
        {
            cameras[i].enabled = (i == current);
        }
    }
}
