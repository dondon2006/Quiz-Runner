using UnityEngine;

// Attach to the Player. Needs a Rigidbody (Is Kinematic ON) and the tag "Player".
public class PlayerController : MonoBehaviour
{
    public float forwardSpeed = 8f;
    public float laneDistance = 3f;
    public float laneChangeSpeed = 20f;
    public Transform ground;             // the road, it follows the player
    public bool isRunning = true;

    [Header("Jump")]
    public float jumpHeight = 1.8f;      // how high the player jumps
    public float gravity = -25f;         // more negative = falls faster
    public Animator animator;            // optional: the character's Animator

    // Used by the SLOW power-up (1 = normal speed, 0.6 = 60% speed)
    [HideInInspector] public float speedMultiplier = 1f;

    // How far above the ground the player is right now (used by power-ups)
    public float JumpOffset { get { return transform.position.y - groundY; } }

    int lane = 1;                        // 0 left, 1 middle, 2 right
    Vector2 swipeStart;
    float groundY;
    float verticalVelocity;
    bool grounded = true;
    bool jumpQueued;

    void Start()
    {
        groundY = transform.position.y;
    }

    void Update()
    {
        if (isRunning)
        {
            ReadInput();
            Run();
        }

        ApplyJump();   // runs even after Game Over, so the player lands instead of hanging in the air
    }

    void ReadInput()
    {
        // Keyboard: move
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) lane--;
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) lane++;

        // Keyboard: jump
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            jumpQueued = true;

        // Touch swipe
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began) swipeStart = t.position;
            if (t.phase == TouchPhase.Ended)
            {
                Vector2 d = t.position - swipeStart;
                if (Mathf.Abs(d.x) > Mathf.Abs(d.y))
                {
                    if (d.x > 50f) lane++;
                    else if (d.x < -50f) lane--;
                }
                else if (d.y > 50f)
                {
                    jumpQueued = true;
                }
            }
        }

        lane = Mathf.Clamp(lane, 0, 2);
    }

    void Run()
    {
        Vector3 pos = transform.position;
        pos.z += forwardSpeed * speedMultiplier * Time.deltaTime;

        float targetX = (lane - 1) * laneDistance;
        pos.x = Mathf.MoveTowards(pos.x, targetX, laneChangeSpeed * Time.deltaTime);
        transform.position = pos;

        if (ground != null)
            ground.position = new Vector3(0f, ground.position.y, pos.z);
    }

    void ApplyJump()
    {
        // Start a jump
        if (jumpQueued && grounded && isRunning)
        {
            verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
            grounded = false;
            if (animator != null) animator.SetTrigger("Jump");
        }
        jumpQueued = false;

        if (grounded) return;

        // In the air: gravity pulls the player down
        verticalVelocity += gravity * Time.deltaTime;
        Vector3 pos = transform.position;
        pos.y += verticalVelocity * Time.deltaTime;

        if (pos.y <= groundY)
        {
            pos.y = groundY;
            verticalVelocity = 0f;
            grounded = true;
        }

        transform.position = pos;
    }
}