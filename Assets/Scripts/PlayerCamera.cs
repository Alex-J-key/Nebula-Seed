using UnityEngine;

public class PlayerCamera : MonoBehaviour
{
    public float moveSpeed = 20f;
    public float boostMultiplier = 4f;
    public float lookSensitivity = 2f;
    public KeyCode releaseOrbitKey = KeyCode.X;
    public float minOrbitDistance = 60f;
    public float maxOrbitDistance = 700f;

    float yaw, pitch;
    Transform orbitTarget;
    float orbitDistance = 300f;

    public bool IsOrbiting => orbitTarget != null;

    void Start()
    {
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x;
    }

    public void Orbit(Transform target, float distance)
    {
        orbitTarget = target;
        orbitDistance = distance;
        yaw = 0f;
        pitch = 15f;
    }

    public void ReleaseOrbit() { orbitTarget = null; }

    void Update()
    {
        if (orbitTarget != null)
        {
            UpdateOrbit();
            return;
        }
        UpdateFree();
    }

    void UpdateOrbit()
    {
        if (Input.GetKeyDown(releaseOrbitKey)) { ReleaseOrbit(); return; }

        if (Input.GetMouseButton(1))
        {
            Cursor.lockState = CursorLockMode.Locked;
            yaw += Input.GetAxis("Mouse X") * lookSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * lookSensitivity;
            pitch = Mathf.Clamp(pitch, -85f, 85f);
        }
        else Cursor.lockState = CursorLockMode.None;

        orbitDistance *= 1f - Input.mouseScrollDelta.y * 0.1f;
        orbitDistance = Mathf.Clamp(orbitDistance, minOrbitDistance, maxOrbitDistance);

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        transform.rotation = rot;
        transform.position = orbitTarget.position - rot * Vector3.forward * orbitDistance;
    }

    void UpdateFree()
    {
        if (Input.GetMouseButton(1))
        {
            Cursor.lockState = CursorLockMode.Locked;
            yaw += Input.GetAxis("Mouse X") * lookSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * lookSensitivity;
            pitch = Mathf.Clamp(pitch, -89f, 89f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
        else Cursor.lockState = CursorLockMode.None;

        moveSpeed = Mathf.Max(1f, moveSpeed * (1f + Input.mouseScrollDelta.y * 0.15f));

        Vector3 dir = new Vector3(
            Input.GetAxisRaw("Horizontal"),
            (Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0),
            Input.GetAxisRaw("Vertical"));

        float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? boostMultiplier : 1f);
        transform.Translate(dir.normalized * speed * Time.deltaTime, Space.Self);
    }
}