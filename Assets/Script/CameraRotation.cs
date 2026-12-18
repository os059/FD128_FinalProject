using UnityEngine;

public class CameraRotation : MonoBehaviour
{
    public float sensitivityX = 2f;
    public float sensitivityY = 2f;

    float rotX = 0f;
    float rotY = 0f;

    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * sensitivityX;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivityY;

        rotY += mouseX;
        rotX += mouseY;

        rotX = Mathf.Clamp(rotX, -80f, 80f); //no flip
        transform.rotation = Quaternion.Euler(rotX, rotY, 0f);
    }
}