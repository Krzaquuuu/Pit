using UnityEngine;
using UnityEngine.InputSystem;

namespace Pit.Player
{
    /// <summary>
    /// Prosty system wspinaczki po obiektach z tagiem "Climbable"
    /// wraz ze zużywaniem i regeneracją staminy.
    /// </summary>
    public class PlayerClimb : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionReference climbAction;

        [Header("Climb Detection")]
        [SerializeField] private string climbableTag = "Climbable";
        [SerializeField] private float climbCheckDistance = 0.8f;
        [SerializeField] private Vector3 rayOriginOffset = new Vector3(0f, 0.2f, 0f);
        [SerializeField] private LayerMask climbLayers = ~0;

        [Header("Climb Movement")]
        [SerializeField] private float climbSpeed = 3.5f;
        [SerializeField] private float wallStickSpeed = 1f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaDrainRate = 25f;
        [SerializeField] private float staminaRegenRate = 20f;
        [SerializeField] private float minStaminaToStartClimb = 10f;

        private float _currentStamina;
        private bool _isClimbing;

        public float CurrentStamina => _currentStamina;
        public float MaxStamina => maxStamina;
        public float NormalizedStamina => maxStamina > 0f ? _currentStamina / maxStamina : 0f;
        public bool IsClimbing => _isClimbing;

        private void Awake()
        {
            _currentStamina = maxStamina;

            if (climbAction == null)
            {
                Debug.LogWarning(
                    $"{nameof(PlayerClimb)} na obiekcie '{name}' nie ma przypisanej akcji Input System (Interact / E). " +
                    "Wspinaczka nadal zadziała pod spacją.",
                    this);
            }
        }

        private void OnEnable()
        {
            climbAction?.action?.Enable();
        }

        private void OnDisable()
        {
            climbAction?.action?.Disable();
            _isClimbing = false;
        }

        /// <summary>
        /// Aktualizuje stan wspinaczki i staminy. Zwraca true, jeśli gracz aktywnie się wspina
        /// i przekazuje wektor prędkości wspinaczki (bez Time.deltaTime).
        /// </summary>
        public bool UpdateClimb(bool isJumpHeld, float deltaTime, out Vector3 climbVelocity)
        {
            bool wantsToClimb = isJumpHeld || IsClimbActionHeld();
            bool hitClimbableWall = TryDetectClimbableWall(out RaycastHit hit);

            bool hasEnoughStamina = _isClimbing
                ? _currentStamina > 0f
                : _currentStamina >= minStaminaToStartClimb;

            if (wantsToClimb && hitClimbableWall && hasEnoughStamina)
            {
                _isClimbing = true;
                _currentStamina = Mathf.Max(0f, _currentStamina - staminaDrainRate * deltaTime);

                // Lekkie dociśnięcie do ściany + ruch pionowy w górę
                Vector3 stickVelocity = -hit.normal * wallStickSpeed;
                climbVelocity = Vector3.up * climbSpeed + stickVelocity;
                return true;
            }

            _isClimbing = false;
            _currentStamina = Mathf.Min(maxStamina, _currentStamina + staminaRegenRate * deltaTime);
            climbVelocity = Vector3.zero;
            return false;
        }

        private bool IsClimbActionHeld()
        {
            return climbAction != null
                && climbAction.action != null
                && climbAction.action.IsPressed();
        }

        private bool TryDetectClimbableWall(out RaycastHit hit)
        {
            Vector3 origin = transform.position + rayOriginOffset;
            if (Physics.Raycast(origin, transform.forward, out hit, climbCheckDistance, climbLayers, QueryTriggerInteraction.Ignore))
            {
                return hit.collider.CompareTag(climbableTag);
            }

            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = _isClimbing ? Color.green : Color.yellow;
            Vector3 origin = transform.position + rayOriginOffset;
            Gizmos.DrawLine(origin, origin + transform.forward * climbCheckDistance);
        }
    }
}
