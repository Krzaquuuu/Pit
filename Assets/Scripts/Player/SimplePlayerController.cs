using UnityEngine;
using UnityEngine.InputSystem;

namespace Pit.Player
{
    /// <summary>
    /// Cięższy, survivalowy kontroler ruchu FPP (w stylu PEAK) zaprojektowany pod schodzenie w dół szybu.
    /// Obsługuje: chodzenie, sprint, head bobbing, Coyote Time, Jump Buffering, zwiększoną grawitację
    /// przy spadaniu, kontrolowane opuszczanie się po ścianach "Climbable", staminę z opóźnieniem
    /// regeneracji oraz amortyzację upadku przez złapanie ściany (Wall Catch).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class SimplePlayerController : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference jumpAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private InputActionReference climbInteractAction; // E (Player/Interact)
        [SerializeField] private InputActionReference climbGrabAction;     // LPM (Player/Attack)
        [SerializeField] private InputActionReference lookAction;          // Mysz (Player/Look)

        [Header("Mouse Look")]
        [SerializeField] private float mouseSensitivity = 0.15f;
        private const float MinPitch = -85f;
        private const float MaxPitch = 85f;

        [Header("Base Movement")]
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float sprintSpeed = 6.8f;

        [Header("Jump & Falling")]
        [SerializeField] private float jumpHeight = 1.4f;
        [SerializeField] private float gravity = -19.62f;
        [SerializeField] private float fallMultiplier = 2.2f;
        [SerializeField] private float groundedStickForce = -2f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBufferTime = 0.1f;

        [Header("Head Bobbing")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private bool enableHeadBob = true;
        [SerializeField] private float walkBobFrequency = 8f;
        [SerializeField] private float walkBobAmplitude = 0.045f;
        [SerializeField] private float sprintBobFrequency = 12f;
        [SerializeField] private float sprintBobAmplitude = 0.075f;
        [SerializeField] private float bobReturnSpeed = 10f;

        [Header("Climbing (Tag: Climbable)")]
        [SerializeField] private string climbableTag = "Climbable";
        [SerializeField] private float climbCheckDistance = 0.85f;
        [SerializeField] private Vector3 wallRayOffset = new Vector3(0f, 0.2f, 0f);
        [SerializeField] private LayerMask climbLayers = ~0;
        [SerializeField] private float climbDownSpeed = 6.5f;   // S - szybkie, płynne schodzenie
        [SerializeField] private float climbUpSpeed = 2.0f;     // W - wolne korekty w górę
        [SerializeField] private float climbStrafeSpeed = 3.2f; // A/D - ruch na boki po ścianie
        [SerializeField] private float wallStickSpeed = 1.2f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 150f;
        [SerializeField] private float staminaRegenRate = 18f;
        [SerializeField] private float regenerationDelay = 1.0f;
        [SerializeField] private float minStaminaToGrab = 5f;
        [SerializeField] private float sprintStaminaDrain = 15f;
        [SerializeField] private float holdWallStaminaDrain = 8f;
        [SerializeField] private float climbDownStaminaDrain = 5f;  // S - najtańsze
        [SerializeField] private float climbUpStaminaDrain = 32f;   // W - drogie korekty w górę

        [Header("Wall Catch (Amortyzacja spadania)")]
        [SerializeField] private float wallCatchMinFallSpeed = 2.0f;
        [SerializeField] private float wallCatchReferenceFallSpeed = 12.0f;
        [SerializeField] private float wallCatchBaseCost = 25f;

        private CharacterController _controller;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;

        private float _currentStamina;
        private float _regenDelayTimer;
        private bool _isClimbing;
        private bool _isSprinting;
        private Vector2 _climbInput;

        private float _cameraBaseLocalY;
        private float _bobTimer;
        private float _cameraPitch;

        public float CurrentStamina => _currentStamina;
        public float MaxStamina => maxStamina;
        public float NormalizedStamina => maxStamina > 0f ? _currentStamina / maxStamina : 0f;
        public bool IsClimbing => _isClimbing;
        public bool IsSprinting => _isSprinting;
        public Vector2 ClimbInput => _climbInput;
        public event System.Action<float> OnWallCatch;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _currentStamina = maxStamina;

            if (cameraPivot == null)
            {
                Camera childCamera = GetComponentInChildren<Camera>();
                if (childCamera != null)
                {
                    cameraPivot = childCamera.transform;
                }
            }

            if (cameraPivot != null)
            {
                _cameraBaseLocalY = cameraPivot.localPosition.y;
            }

            if (moveAction == null || jumpAction == null)
            {
                Debug.LogWarning(
                    $"{nameof(SimplePlayerController)} na obiekcie '{name}' nie ma przypisanych podstawowych akcji (Move / Jump).",
                    this);
            }
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnEnable()
        {
            moveAction?.action?.Enable();
            jumpAction?.action?.Enable();
            sprintAction?.action?.Enable();
            climbInteractAction?.action?.Enable();
            climbGrabAction?.action?.Enable();
            lookAction?.action?.Enable();
        }

        private void OnDisable()
        {
            moveAction?.action?.Disable();
            jumpAction?.action?.Disable();
            sprintAction?.action?.Disable();
            climbInteractAction?.action?.Disable();
            climbGrabAction?.action?.Disable();
            lookAction?.action?.Disable();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _isClimbing = false;
            _isSprinting = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateMouseLook();
            Vector2 moveInput = ReadMoveInput();

            bool wantsToGrabWall = IsGrabInputHeld();
            bool hasWall = TryDetectClimbableWall(out RaycastHit wallHit);

            bool usedStaminaThisFrame = false;

            if (HandleClimbing(wantsToGrabWall, hasWall, wallHit, moveInput, dt, ref usedStaminaThisFrame))
            {
                _coyoteTimer = 0f;
                _jumpBufferTimer = 0f;
            }
            else
            {
                HandleGroundAndAirMovement(moveInput, dt, ref usedStaminaThisFrame);
            }

            UpdateStaminaRegeneration(usedStaminaThisFrame, dt);
            UpdateHeadBob(moveInput, dt);
        }

        private bool HandleClimbing(
            bool wantsToGrab,
            bool hasWall,
            RaycastHit wallHit,
            Vector2 moveInput,
            float dt,
            ref bool usedStamina)
        {
            bool canContinueOrStart = _isClimbing
                ? _currentStamina > 0f
                : _currentStamina >= minStaminaToGrab;

            if (!wantsToGrab || !hasWall || !canContinueOrStart)
            {
                if (_isClimbing)
                {
                    _isClimbing = false;
                    _climbInput = Vector2.zero;
                    _regenDelayTimer = regenerationDelay;
                }

                return false;
            }

            // Moment złapania się ściany — sprawdź Wall Catch (amortyzacja spadania)
            if (!_isClimbing)
            {
                _isClimbing = true;
                _isSprinting = false;

                if (!_controller.isGrounded && _verticalVelocity < -wallCatchMinFallSpeed)
                {
                    float fallSpeed = Mathf.Abs(_verticalVelocity);
                    float fallRatio = fallSpeed / Mathf.Max(0.1f, wallCatchReferenceFallSpeed);
                    float catchCost = fallRatio * wallCatchBaseCost;
                    ConsumeStamina(catchCost, ref usedStamina);
                    OnWallCatch?.Invoke(Mathf.Clamp01(fallRatio));
                }

                _verticalVelocity = 0f;

                if (_currentStamina <= 0f)
                {
                    _isClimbing = false;
                    _climbInput = Vector2.zero;
                    return false;
                }
            }

            _climbInput = moveInput;

            // Ruch na ścianie: S = szybkie schodzenie, W = powolna korekta w górę, A/D = boki
            float verticalClimbSpeed = 0f;
            float staminaDrain = holdWallStaminaDrain;

            if (moveInput.y > 0.1f)
            {
                verticalClimbSpeed = moveInput.y * climbUpSpeed;
                staminaDrain = climbUpStaminaDrain;
            }
            else if (moveInput.y < -0.1f)
            {
                verticalClimbSpeed = moveInput.y * climbDownSpeed; // moveInput.y jest ujemne -> ruch w dół
                staminaDrain = climbDownStaminaDrain;
            }

            ConsumeStamina(staminaDrain * dt, ref usedStamina);

            if (_currentStamina <= 0f)
            {
                _isClimbing = false;
                _climbInput = Vector2.zero;
                return false;
            }

            Vector3 wallRight = Vector3.ProjectOnPlane(transform.right, wallHit.normal).normalized;
            Vector3 climbVelocity =
                wallRight * (moveInput.x * climbStrafeSpeed) +
                Vector3.up * verticalClimbSpeed +
                (-wallHit.normal * wallStickSpeed);

            _controller.Move(climbVelocity * dt);
            return true;
        }

        private void HandleGroundAndAirMovement(Vector2 moveInput, float dt, ref bool usedStamina)
        {
            bool isGrounded = _controller.isGrounded;

            // Coyote Time
            if (isGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (_verticalVelocity < 0f)
                {
                    _verticalVelocity = groundedStickForce;
                }
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
            }

            // Jump Buffering
            if (WasJumpPressed())
            {
                _jumpBufferTimer = jumpBufferTime;
            }
            else
            {
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);
            }

            // Wykonanie skoku
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _coyoteTimer = 0f;
                _jumpBufferTimer = 0f;
            }

            // Sprint (tylko podczas ruchu i z dostępną staminą)
            bool isMoving = moveInput.sqrMagnitude > 0.01f;
            bool wantsSprint = IsSprintHeld() && isMoving;
            if (wantsSprint && _currentStamina > 0f)
            {
                _isSprinting = true;
                ConsumeStamina(sprintStaminaDrain * dt, ref usedStamina);
            }
            else
            {
                _isSprinting = false;
            }

            float currentSpeed = _isSprinting ? sprintSpeed : walkSpeed;
            Vector3 horizontalMove = (transform.right * moveInput.x + transform.forward * moveInput.y) * currentSpeed;

            // Zwiększona grawitacja przy spadaniu
            float activeGravity = _verticalVelocity < 0f ? gravity * fallMultiplier : gravity;
            _verticalVelocity += activeGravity * dt;

            Vector3 velocity = horizontalMove;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * dt);
        }

        private void ConsumeStamina(float amount, ref bool usedStamina)
        {
            if (amount <= 0f)
            {
                return;
            }

            _currentStamina = Mathf.Max(0f, _currentStamina - amount);
            _regenDelayTimer = regenerationDelay;
            usedStamina = true;
        }

        private void UpdateStaminaRegeneration(bool usedStaminaThisFrame, float dt)
        {
            if (usedStaminaThisFrame)
            {
                return;
            }

            if (_regenDelayTimer > 0f)
            {
                _regenDelayTimer = Mathf.Max(0f, _regenDelayTimer - dt);
                return;
            }

            if (_currentStamina < maxStamina)
            {
                _currentStamina = Mathf.Min(maxStamina, _currentStamina + staminaRegenRate * dt);
            }
        }

        private void UpdateMouseLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked || lookAction == null || lookAction.action == null)
            {
                return;
            }

            Vector2 lookDelta = lookAction.action.ReadValue<Vector2>() * mouseSensitivity;

            transform.Rotate(Vector3.up * lookDelta.x);

            if (cameraPivot != null)
            {
                _cameraPitch = Mathf.Clamp(_cameraPitch - lookDelta.y, MinPitch, MaxPitch);
                cameraPivot.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
            }
        }

        private void UpdateHeadBob(Vector2 moveInput, float dt)
        {
            if (!enableHeadBob || cameraPivot == null)
            {
                return;
            }

            Vector3 localPos = cameraPivot.localPosition;
            bool shouldBob = _controller.isGrounded && !_isClimbing && moveInput.sqrMagnitude > 0.01f;

            if (shouldBob)
            {
                float frequency = _isSprinting ? sprintBobFrequency : walkBobFrequency;
                float amplitude = _isSprinting ? sprintBobAmplitude : walkBobAmplitude;

                _bobTimer += dt * frequency;
                localPos.y = _cameraBaseLocalY + Mathf.Sin(_bobTimer) * amplitude;
            }
            else
            {
                _bobTimer = 0f;
                localPos.y = Mathf.Lerp(localPos.y, _cameraBaseLocalY, dt * bobReturnSpeed);
            }

            cameraPivot.localPosition = localPos;
        }

        private bool TryDetectClimbableWall(out RaycastHit hit)
        {
            Vector3 origin = transform.position + wallRayOffset;
            if (Physics.Raycast(origin, transform.forward, out hit, climbCheckDistance, climbLayers, QueryTriggerInteraction.Ignore))
            {
                return hit.collider.CompareTag(climbableTag);
            }

            return false;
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

        private bool IsSprintHeld()
        {
            return sprintAction != null
                && sprintAction.action != null
                && sprintAction.action.IsPressed();
        }

        private bool IsGrabInputHeld()
        {
            bool interactHeld = climbInteractAction != null
                && climbInteractAction.action != null
                && climbInteractAction.action.IsPressed();

            bool grabHeld = climbGrabAction != null
                && climbGrabAction.action != null
                && climbGrabAction.action.IsPressed();

            return interactHeld || grabHeld;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = _isClimbing ? Color.green : Color.yellow;
            Vector3 origin = transform.position + wallRayOffset;
            Gizmos.DrawLine(origin, origin + transform.forward * climbCheckDistance);
        }
    }
}
