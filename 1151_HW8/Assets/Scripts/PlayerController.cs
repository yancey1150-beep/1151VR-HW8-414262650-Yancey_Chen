using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Physics")]
    [SerializeField] private float jumpForce = 14.5f;
    [SerializeField] private float walkForce = 30f;
    [SerializeField] private float maxWalkSpeed = 4.2f;
    [SerializeField] private float horizontalBound = 3.6f;

    [Header("Scenes & Respawn")]
    [SerializeField] private float fallReloadY = -8f;
    [SerializeField] private string gameSceneName = "GameScene";
    [SerializeField] private string clearSceneName = "ClearScene";

    private Rigidbody2D rigid2D;
    private Animator animator;
    private ContactFilter2D groundFilter;

    private int moveDirection;
    private bool jumpRequested;
    private bool isLoadingScene;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private void Awake()
    {
        rigid2D = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        // Detect surfaces whose upward contact normal supports standing (cloud tops).
        groundFilter = new ContactFilter2D();
        groundFilter.useTriggers = false;
        groundFilter.useNormalAngle = true;
        groundFilter.minNormalAngle = 45f;
        groundFilter.maxNormalAngle = 135f;
    }

    private void Update()
    {
        if (isLoadingScene) return;

        // Read Jump input (Space key)
        if (IsJumpPressed())
        {
            jumpRequested = true;
        }

        // Read Horizontal movement input (Left / Right arrow keys)
        moveDirection = ReadHorizontalDirection();

        // Flip sprite horizontally according to movement direction (localScale.x = ±1)
        if (moveDirection != 0)
        {
            transform.localScale = new Vector3(moveDirection, 1f, 1f);
        }

        // Update Walk animation state and scale playback speed with horizontal speed
        float speedX = Mathf.Abs(rigid2D.linearVelocity.x);
        bool isMoving = speedX > 0.1f;
        animator.SetFloat(SpeedHash, speedX);
        animator.speed = isMoving ? Mathf.Clamp(speedX / 2.2f, 0.75f, 1.8f) : 1f;

        // Restart the level if the player falls below the clouds
        if (transform.position.y < fallReloadY)
        {
            isLoadingScene = true;
            SceneManager.LoadScene(gameSceneName);
        }
    }

    private void FixedUpdate()
    {
        if (isLoadingScene) return;

        // Jump using AddForce only while standing on a platform
        if (jumpRequested)
        {
            jumpRequested = false;
            if (IsGrounded())
            {
                Vector2 v = rigid2D.linearVelocity;
                v.y = 0f;
                rigid2D.linearVelocity = v;
                rigid2D.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            }
        }

        // Move left/right with physics AddForce up to maxWalkSpeed
        if (moveDirection != 0)
        {
            float currentVx = rigid2D.linearVelocity.x;
            if (Mathf.Abs(currentVx) < maxWalkSpeed || Mathf.Sign(currentVx) != moveDirection)
            {
                rigid2D.AddForce(Vector2.right * (moveDirection * walkForce), ForceMode2D.Force);
            }
        }

        // Keep horizontal speed capped and stay inside the playable vertical column
        Vector2 vel = rigid2D.linearVelocity;
        vel.x = Mathf.Clamp(vel.x, -maxWalkSpeed, maxWalkSpeed);
        Vector2 pos = rigid2D.position;
        if (pos.x < -horizontalBound && vel.x < 0f)
        {
            pos.x = -horizontalBound;
            vel.x = 0f;
            rigid2D.position = pos;
        }
        else if (pos.x > horizontalBound && vel.x > 0f)
        {
            pos.x = horizontalBound;
            vel.x = 0f;
            rigid2D.position = pos;
        }
        rigid2D.linearVelocity = vel;
    }

    private bool IsGrounded()
    {
        return rigid2D.IsTouching(groundFilter) && rigid2D.linearVelocity.y <= 0.15f;
    }

    private static bool IsJumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    private static int ReadHorizontalDirection()
    {
        int key = 0;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.rightArrowKey.isPressed) key += 1;
            if (Keyboard.current.leftArrowKey.isPressed) key -= 1;
        }
#else
        if (Input.GetKey(KeyCode.RightArrow)) key += 1;
        if (Input.GetKey(KeyCode.LeftArrow)) key -= 1;
#endif
        return key;
    }

    // Touching the goal flag Trigger switches to ClearScene
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isLoadingScene) return;

        if (other.CompareTag("Finish") || other.gameObject.name == "flag")
        {
            isLoadingScene = true;
            SceneManager.LoadScene(clearSceneName);
        }
    }
}
