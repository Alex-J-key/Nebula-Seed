using UnityEngine;

public class PlayerCamera : MonoBehaviour
{
    public float moveSpeed = 20f;
    public float boostMultiplier = 4f;
    public float lookSensitivity = 2f;

    float yaw, pitch;

    void Start()
    {
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x;
    }

    void Update()
    {
        // Hold right mouse button to look around
        if (Input.GetMouseButton(1))
        {
            Cursor.lockState = CursorLockMode.Locked;
            yaw += Input.GetAxis("Mouse X") * lookSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * lookSensitivity;
            pitch = Mathf.Clamp(pitch, -89f, 89f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
        }

        // Scroll wheel adjusts speed
        moveSpeed = Mathf.Max(1f, moveSpeed + Input.mouseScrollDelta.y * 2f);

        // WASD + Q/E for down/up
        Vector3 dir = new Vector3(
            Input.GetAxisRaw("Horizontal"),
            (Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0),
            Input.GetAxisRaw("Vertical"));

        float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? boostMultiplier : 1f);
        transform.Translate(dir.normalized * speed * Time.deltaTime, Space.Self);
    }
}
