using UnityEngine;

namespace Pit.Player
{
    /// <summary>
    /// Lekki feedback wizualny podczas wspinaczki i schodzenia po ścianie:
    /// 1) Placeholderowe dłonie przed kamerą z naprzemiennym ruchem "przekładania rąk".
    /// 2) Szarpnięcie kamery przy Wall Catch, przechył Z przy A/D oraz rytmiczny ruch przy schodzeniu S.
    /// </summary>
    public class ClimbFeedback : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SimplePlayerController playerController;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;

        [Header("Hand Positions (Local to Camera)")]
        [SerializeField] private Vector3 leftHandRestPos = new Vector3(-0.35f, -0.58f, 0.32f);
        [SerializeField] private Vector3 rightHandRestPos = new Vector3(0.35f, -0.58f, 0.32f);
        [SerializeField] private Vector3 leftHandClimbPos = new Vector3(-0.28f, -0.06f, 0.46f);
        [SerializeField] private Vector3 rightHandClimbPos = new Vector3(0.28f, -0.06f, 0.46f);

        [Header("Hand Motion")]
        [SerializeField] private float handTransitionSpeed = 10f;
        [SerializeField] private float handCycleSpeed = 8f;
        [SerializeField] private float handVerticalAmplitude = 0.08f;
        [SerializeField] private float handLateralAmplitude = 0.03f;
        [SerializeField] private float handDepthAmplitude = 0.04f;

        [Header("Camera Feedback")]
        [SerializeField] private float wallCatchJerkAngle = 7f;
        [SerializeField] private float wallCatchJerkDrop = 0.1f;
        [SerializeField] private float wallCatchRecoverySpeed = 7f;
        [SerializeField] private float strafeTiltAngle = 3.5f;
        [SerializeField] private float tiltLerpSpeed = 8f;
        [SerializeField] private float descentBobFrequency = 10f;
        [SerializeField] private float descentBobAmplitude = 0.025f;

        private float _handPhase;
        private float _currentCatchPitch;
        private float _currentCatchDrop;
        private float _currentTilt;
        private float _descentBobPhase;
        private float _cameraBaseLocalY;
        private bool _hasCameraBaseY;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponent<SimplePlayerController>();
            }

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
                _hasCameraBaseY = true;
            }
        }

        private void OnEnable()
        {
            if (playerController != null)
            {
                playerController.OnWallCatch += HandleWallCatch;
            }
        }

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.OnWallCatch -= HandleWallCatch;
            }
        }

        private void LateUpdate()
        {
            if (playerController == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            bool isClimbing = playerController.IsClimbing;
            Vector2 climbInput = isClimbing ? playerController.ClimbInput : Vector2.zero;

            UpdateHands(isClimbing, climbInput, dt);
            UpdateCameraFeedback(isClimbing, climbInput, dt);
        }

        private void HandleWallCatch(float intensity)
        {
            float clamped = Mathf.Clamp01(intensity);
            _currentCatchPitch += wallCatchJerkAngle * clamped;
            _currentCatchDrop -= wallCatchJerkDrop * clamped;
        }

        private void UpdateHands(bool isClimbing, Vector2 climbInput, float dt)
        {
            float inputMagnitude = climbInput.magnitude;
            if (isClimbing && inputMagnitude > 0.1f)
            {
                // S (schodzenie) = szybsze przekładanie, W (korekta w górę) = wolniejsze
                float directionSpeedMultiplier = climbInput.y < -0.1f ? 1.25f : (climbInput.y > 0.1f ? 0.65f : 0.85f);
                _handPhase += dt * handCycleSpeed * directionSpeedMultiplier * Mathf.Clamp01(inputMagnitude);
            }
            else if (!isClimbing)
            {
                _handPhase = 0f;
            }

            float leftWave = Mathf.Sin(_handPhase);
            float rightWave = Mathf.Sin(_handPhase + Mathf.PI);

            Vector3 leftTarget = isClimbing
                ? leftHandClimbPos + ComputeHandOffset(leftWave, -1f, inputMagnitude)
                : leftHandRestPos;

            Vector3 rightTarget = isClimbing
                ? rightHandClimbPos + ComputeHandOffset(rightWave, 1f, inputMagnitude)
                : rightHandRestPos;

            if (leftHand != null)
            {
                leftHand.localPosition = Vector3.Lerp(leftHand.localPosition, leftTarget, dt * handTransitionSpeed);
            }

            if (rightHand != null)
            {
                rightHand.localPosition = Vector3.Lerp(rightHand.localPosition, rightTarget, dt * handTransitionSpeed);
            }
        }

        private Vector3 ComputeHandOffset(float wave, float sideSign, float inputMagnitude)
        {
            if (inputMagnitude <= 0.1f)
            {
                return Vector3.zero;
            }

            float y = wave * handVerticalAmplitude;
            float x = wave * handLateralAmplitude * sideSign;
            float z = Mathf.Abs(wave) * handDepthAmplitude;
            return new Vector3(x, y, z) * Mathf.Clamp01(inputMagnitude);
        }

        private void UpdateCameraFeedback(bool isClimbing, Vector2 climbInput, float dt)
        {
            if (cameraPivot == null)
            {
                return;
            }

            // Odzyskiwanie po szarpnięciu Wall Catch
            _currentCatchPitch = Mathf.Lerp(_currentCatchPitch, 0f, dt * wallCatchRecoverySpeed);
            _currentCatchDrop = Mathf.Lerp(_currentCatchDrop, 0f, dt * wallCatchRecoverySpeed);

            // Przechył osi Z przy ruchu A/D na ścianie
            float targetTilt = isClimbing ? -climbInput.x * strafeTiltAngle : 0f;
            _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, dt * tiltLerpSpeed);

            // Rotacja nakładana jako lokalny offset na bazową rotację z SimplePlayerController.UpdateMouseLook()
            if (Mathf.Abs(_currentCatchPitch) > 0.001f || Mathf.Abs(_currentTilt) > 0.001f)
            {
                cameraPivot.localRotation = cameraPivot.localRotation * Quaternion.Euler(_currentCatchPitch, 0f, _currentTilt);
            }

            // Subtelny rytmiczny ruch góra-dół przy schodzeniu S + opadnięcie przy Wall Catch
            float descentBobOffset = 0f;
            if (isClimbing && climbInput.y < -0.1f)
            {
                _descentBobPhase += dt * descentBobFrequency * Mathf.Abs(climbInput.y);
                descentBobOffset = Mathf.Sin(_descentBobPhase) * descentBobAmplitude;
            }
            else
            {
                _descentBobPhase = 0f;
            }

            if (_hasCameraBaseY && (Mathf.Abs(_currentCatchDrop) > 0.0005f || Mathf.Abs(descentBobOffset) > 0.0005f))
            {
                Vector3 pos = cameraPivot.localPosition;
                pos.y = _cameraBaseLocalY + _currentCatchDrop + descentBobOffset;
                cameraPivot.localPosition = pos;
            }
        }
    }
}
