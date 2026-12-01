using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float forwardSpeed = 8f;
    public float laneDistance = 3f;
    public float laneChangeSpeed = 20f;
    public Transform ground;
    public bool isRunning = true;

    int lane = 1; // 0 left, 1 middle, 2 right
    Vector2 swipeStart;

    void Update()
    {
        if (!isRunning) return;

        // Keyboard
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) lane--;
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) lane++;

        // Touch swipe
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began) swipeStart = t.position;
            if (t.phase == TouchPhase.Ended)
            {
                float dx = t.position.x - swipeStart.x;
                if (dx > 50f) lane++;
                else if (dx < -50f) lane--;
            }
        }

        lane = Mathf.Clamp(lane, 0, 2);

        Vector3 pos = transform.position;
        pos.z += forwardSpeed * Time.deltaTime;
        float targetX = (lane - 1) * laneDistance;
        pos.x = Mathf.MoveTowards(pos.x, targetX, laneChangeSpeed * Time.deltaTime);
        transform.position = pos;

        if (ground != null)
            ground.position = new Vector3(0f, ground.position.y, pos.z);
    }
}