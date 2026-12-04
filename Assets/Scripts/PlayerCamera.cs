using UnityEngine;

public class PlayerCamera : MonoBehaviour
{
    public float moveSpeed = 5000f;
    public float boostMultiplier = 4f;
    public float lookSensitivity = 2f;
    public bool followSpin = true;
    public KeyCode toggleFollowKey = KeyCode.T;

    float yaw, pitch;
    Transform orbitTarget;
    float orbitDistance, desiredDistance, minDist, maxDist;
    float lastSpinY;

    public bool IsOrbiting => orbitTarget != null;

    void Start()
    {
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x;
    }

    public void Orbit(Transform target, float distance, float min, float max)
    {
        // Keep the current viewing direction so switching targets doesn't snap
        Vector3 toTarget = target.position - transform.position;
        orbitDistance = Mathf.Max(toTarget.magnitude, 0.01f);
        if (toTarget.sqrMagnitude > 0.0001f)
        {
            Vector3 e = Quaternion.LookRotation(toTarget).eulerAngles;
            yaw = e.y;
            pitch = Mathf.Clamp(e.x > 180f ? e.x - 360f : e.x, -85f, 85f);
        }
        orbitTarget = target;
        lastSpinY = target.eulerAngles.y;
        desiredDistance = distance;
        minDist = min;
        maxDist = max;
    }

    public void ReleaseOrbit() { orbitTarget = null; }

    void Update()
    {
        if (orbitTarget != null) return;   // orbit handled in LateUpdate
        UpdateFree();
    }

    // LateUpdate: runs after planets have moved and spun this frame
    void LateUpdate()
    {
        if (orbitTarget == null) return;

        if (Input.GetKeyDown(toggleFollowKey)) followSpin = !followSpin;

        // Turn with the body's spin so the surface stays still in view
        float spinY = orbitTarget.eulerAngles.y;
        if (followSpin) yaw += Mathf.DeltaAngle(lastSpinY, spinY);
        lastSpinY = spinY;

        // Manual orbit on top of that
        if (Input.GetMouseButton(1))
        {
            Cursor.lockState = CursorLockMode.Locked;
            yaw += Input.GetAxis("Mouse X") * lookSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * lookSensitivity;
            pitch = Mathf.Clamp(pitch, -85f, 85f);
        }
        else Cursor.lockState = CursorLockMode.None;

        desiredDistance = Mathf.Clamp(desiredDistance * (1f - Input.mouseScrollDelta.y * 0.1f), minDist, maxDist);
        orbitDistance = Mathf.Lerp(orbitDistance, desiredDistance, 1f - Mathf.Exp(-5f * Time.deltaTime));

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

        moveSpeed = Mathf.Clamp(moveSpeed, 1f, 20000f);

        Vector3 dir = new Vector3(
            Input.GetAxisRaw("Horizontal"),
            (Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0),
            Input.GetAxisRaw("Vertical"));

        float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? boostMultiplier : 1f);
        
        transform.Translate(dir.normalized * speed * Time.deltaTime, Space.Self);
    }
}