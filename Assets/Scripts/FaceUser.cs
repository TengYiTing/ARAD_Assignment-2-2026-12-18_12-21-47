using UnityEngine;

public class FaceUser : MonoBehaviour
{
    void Start()
    {
        GetComponent<Canvas>().worldCamera = Camera.main;
    }
    
    void LaterUpdate()
    {
        if (Camera.main == null) return;
        Vector3 d = transform.position - Camera.main.transform.position;
        d.y = 0;
        if (d.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(d);
    }
}
