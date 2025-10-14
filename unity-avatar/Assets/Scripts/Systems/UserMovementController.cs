using UnityEngine;
using UnityEngine.InputSystem;

namespace AiAvatar.Systems
{
    /// <summary>
    /// Controls user (camera) movement via keyboard input.
    /// Designed for VR-ready architecture with future controller support.
    /// </summary>
    public class UserMovementController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 3.0f;
        [SerializeField] private float rotationSpeed = 90.0f; // degrees per second

        [Header("Input Keys")]
        [SerializeField] private Key forwardKey = Key.W;
        [SerializeField] private Key backwardKey = Key.S;
        [SerializeField] private Key turnLeftKey = Key.A;
        [SerializeField] private Key turnRightKey = Key.D;
        [SerializeField] private Key strafeLeftKey = Key.Q;
        [SerializeField] private Key strafeRightKey = Key.E;

        private void Update()
        {
            HandleMovement();
            HandleRotation();
        }

        private void HandleMovement()
        {
            Vector3 movement = Vector3.zero;

            // Forward/Backward movement
            if (Keyboard.current[forwardKey].isPressed)
            {
                movement += transform.forward;
            }
            if (Keyboard.current[backwardKey].isPressed)
            {
                movement -= transform.forward;
            }

            // Strafe left/right movement
            if (Keyboard.current[strafeLeftKey].isPressed)
            {
                movement -= transform.right;
            }
            if (Keyboard.current[strafeRightKey].isPressed)
            {
                movement += transform.right;
            }

            // Apply movement (normalized to prevent diagonal speed boost)
            if (movement.magnitude > 0)
            {
                movement.Normalize();
                transform.position += movement * moveSpeed * Time.deltaTime;
            }
        }

        private void HandleRotation()
        {
            float rotation = 0f;

            // Turn left/right
            if (Keyboard.current[turnLeftKey].isPressed)
            {
                rotation -= rotationSpeed;
            }
            if (Keyboard.current[turnRightKey].isPressed)
            {
                rotation += rotationSpeed;
            }

            // Apply rotation around Y axis
            if (rotation != 0)
            {
                transform.Rotate(0, rotation * Time.deltaTime, 0);
            }
        }
    }
}
