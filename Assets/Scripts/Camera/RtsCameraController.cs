using UnityEngine;
using UnityEngine.InputSystem;

namespace MilitarySandbox.CameraControl
{
    /// <summary>
    /// RTS camera supporting pan, zoom, and yaw rotation using unscaled time
    /// so the player can freely inspect the battlefield while paused.
    /// </summary>
    public class RtsCameraController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float panSpeed = 30f;
        [SerializeField] private float middleMousePanSpeed = 0.08f;
        [SerializeField] private Vector2 boundsMin = new Vector2(-48f, -48f);
        [SerializeField] private Vector2 boundsMax = new Vector2(48f, 48f);

        [Header("Zoom")]
        [SerializeField] private float zoomSpeed = 3f;
        [SerializeField] private float minHeight = 14f;
        [SerializeField] private float maxHeight = 45f;

        [Header("Rotation")]
        [SerializeField] private float rotationSpeed = 90f;
        [SerializeField] private float rightMouseRotateSpeed = 0.25f;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            HandlePan(keyboard, mouse, dt);
            HandleZoom(mouse);
            HandleRotation(keyboard, mouse, dt);
        }

        private void HandlePan(Keyboard keyboard, Mouse mouse, float dt)
        {
            Vector3 move = Vector3.zero;

            if (keyboard != null)
            {
                float h = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                        - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                float v = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                        - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);

                Vector3 forwardFlat = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                Vector3 rightFlat = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
                move += (forwardFlat * v + rightFlat * h) * (panSpeed * dt);
            }

            if (mouse != null && mouse.middleButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                Vector3 forwardFlat = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                Vector3 rightFlat = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
                move -= (rightFlat * delta.x + forwardFlat * delta.y) * middleMousePanSpeed;
            }

            Vector3 pos = transform.position + move;
            pos.x = Mathf.Clamp(pos.x, boundsMin.x, boundsMax.x);
            pos.z = Mathf.Clamp(pos.z, boundsMin.y, boundsMax.y);
            transform.position = pos;
        }

        private void HandleZoom(Mouse mouse)
        {
            if (mouse == null) return;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Approximately(scroll, 0f)) return;

            // Normalize scroll wheel step (typically +/- 120 on Windows).
            float step = Mathf.Sign(scroll) * zoomSpeed;
            Vector3 pos = transform.position + transform.forward * step;
            pos.y = Mathf.Clamp(pos.y, minHeight, maxHeight);
            pos.x = Mathf.Clamp(pos.x, boundsMin.x, boundsMax.x);
            pos.z = Mathf.Clamp(pos.z, boundsMin.y, boundsMax.y);
            transform.position = pos;
        }

        private void HandleRotation(Keyboard keyboard, Mouse mouse, float dt)
        {
            float yawDelta = 0f;

            if (keyboard != null)
            {
                if (keyboard.qKey.isPressed) yawDelta -= rotationSpeed * dt;
                if (keyboard.eKey.isPressed) yawDelta += rotationSpeed * dt;
            }

            if (mouse != null && mouse.rightButton.isPressed)
            {
                yawDelta += mouse.delta.ReadValue().x * rightMouseRotateSpeed;
            }

            if (!Mathf.Approximately(yawDelta, 0f))
            {
                transform.Rotate(Vector3.up, yawDelta, Space.World);
            }
        }
    }
}
