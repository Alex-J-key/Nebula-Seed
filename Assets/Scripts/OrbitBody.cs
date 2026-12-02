using UnityEngine;

public class OrbitBody : MonoBehaviour
{
    float radius, startAngle, orbitSpeed, spinSpeed;

    public void Init(float radius, float startAngleDeg, float orbitDegPerSec, float spinDegPerSec)
    {
        this.radius = radius;
        startAngle = startAngleDeg;
        orbitSpeed = orbitDegPerSec;
        spinSpeed = spinDegPerSec;
        Apply();
    }

    void Update()
    {
        Apply();
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
    }

    void Apply()
    {
        if (radius <= 0f) return;
        // Based on global time, so a system that despawns and respawns stays in step
        float a = (startAngle + orbitSpeed * Time.time) * Mathf.Deg2Rad;
        transform.localPosition = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
    }
}