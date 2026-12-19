using UnityEngine;
using UnityEngine.InputSystem;

namespace Pit.Player
{
    /// <summary>
    /// Obsługa kamery FPP: obrót myszką w poziomie (ciało gracza) i w pionie (kamera)
    /// z limitem kąta oraz blokadą kursora w trybie Play.
    /// </summary>
    public class FirstPersonLook : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private InputActionReference lookAction;

        [Header("Look Settings")]
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;
        [SerializeField] private bool lockCursorOnStart = true;

        private float _pitch;

        private void Awake()
        {
            if (cameraPivot == null)
            {
                Camera childCamera = GetComponentInChildren<Camera>();
                if (childCamera != null)
                {
                    cameraPivot = childCamera.transform;
                }
            }

            if (cameraPivot == null)
            {
                Debug.LogWarning(
                    $"{nameof(FirstPersonLook)} na obiekcie '{name}' nie ma przypisanego Camera Pivot (Main Camera).",
                    this);
            }

            if (lookAction == null)
            {
                Debug.LogWarning(
                    $"{nameof(FirstPersonLook)} na obiekcie '{name}' nie ma przypisanej akcji Input System (Look).",
                    this);
            }
        }

        private void Start()
        {
            if (lockCursorOnStart)
            {
                SetCursorLocked(true);
            }
        }

        private void OnEnable()
        {
            lookAction?.action?.Enable();
        }

        private void OnDisable()
        {
            lookAction?.action?.Disable();
            SetCursorLocked(false);
        }

        private void Update()
        {
            HandleCursorToggle();

            if (Cursor.lockState != CursorLockMode.Locked || lookAction == null || lookAction.action == null)
            {
                return;
            }

            Vector2 lookDelta = lookAction.action.ReadValue<Vector2>() * mouseSensitivity;

            // Obrót poziomy (yaw) na całym obiekcie gracza
            transform.Rotate(Vector3.up * lookDelta.x);

            // Obrót pionowy (pitch) wyłącznie na kamerze z limitem kąta
            if (cameraPivot != null)
            {
                _pitch = Mathf.Clamp(_pitch - lookDelta.y, minPitch, maxPitch);
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void HandleCursorToggle()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
            }
            else if (Cursor.lockState != CursorLockMode.Locked
                     && Mouse.current != null
                     && Mouse.current.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
            }
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
