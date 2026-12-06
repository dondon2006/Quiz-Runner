using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 3f, -6f);
    public Vector3 angles = new Vector3(15f, 0f, 0f);
    public float heightSmoothing = 4f;   // lower = the camera ignores jumps more

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 pos = target.position + offset;
        // Smooth the height so the camera does not bounce with every jump
        pos.y = Mathf.Lerp(transform.position.y, target.position.y + offset.y, Time.deltaTime * heightSmoothing);

        transform.position = pos;
        transform.rotation = Quaternion.Euler(angles);
    }
}