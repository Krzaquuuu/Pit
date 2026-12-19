using UnityEngine;
using UnityEngine.InputSystem;

namespace Pit.Player
{
    /// <summary>
    /// Prosty kontroler poruszania się postacią 3D (WASD + skok spacją)
    /// oparty o CharacterController i nowy Input System.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class SimplePlayerController : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference jumpAction;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float jumpHeight = 1.5f;
        [SerializeField] private float gravity = -19.62f;
        [SerializeField] private float groundedStickForce = -2f;

        [Header("Climbing (Optional)")]
        [SerializeField] private PlayerClimb playerClimb;
        [SerializeField] private float climbStrafeSpeedMultiplier = 0.5f;

        private CharacterController _controller;
        private float _verticalVelocity;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            if (playerClimb == null)
            {
                playerClimb = GetComponent<PlayerClimb>();
            }

            if (moveAction == null || jumpAction == null)
            {
                Debug.LogWarning(
                    $"{nameof(SimplePlayerController)} na obiekcie '{name}' nie ma przypisanych wszystkich akcji Input System (Move / Jump).",
                    this);
            }
        }

        private void OnEnable()
        {
            moveAction?.action?.Enable();
            jumpAction?.action?.Enable();
        }

        private void OnDisable()
        {
            moveAction?.action?.Disable();
            jumpAction?.action?.Disable();
        }

        private void Update()
        {
            Vector2 moveInput = ReadMoveInput();

            if (playerClimb != null && playerClimb.UpdateClimb(IsJumpHeld(), Time.deltaTime, out Vector3 climbVelocity))
            {
                _verticalVelocity = 0f;
                Vector3 strafeVelocity = transform.right * (moveInput.x * moveSpeed * climbStrafeSpeedMultiplier);
                _controller.Move((climbVelocity + strafeVelocity) * Time.deltaTime);
                return;
            }

            Vector3 horizontalMove = (transform.right * moveInput.x + transform.forward * moveInput.y) * moveSpeed;

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickForce;
            }

            if (_controller.isGrounded && WasJumpPressed())
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = horizontalMove;
            velocity.y = _verticalVelocity;

            _controller.Move(velocity * Time.deltaTime);
        }

        private Vector2 ReadMoveInput()
        {
            if (moveAction == null || moveAction.action == null)
            {
                return Vector2.zero;
            }

            Vector2 input = moveAction.action.ReadValue<Vector2>();
            return input.sqrMagnitude > 1f ? input.normalized : input;
        }

        private bool WasJumpPressed()
        {
            return jumpAction != null
                && jumpAction.action != null
                && jumpAction.action.WasPressedThisFrame();
        }

        private bool IsJumpHeld()
        {
            return jumpAction != null
                && jumpAction.action != null
                && jumpAction.action.IsPressed();
        }
    }
}
