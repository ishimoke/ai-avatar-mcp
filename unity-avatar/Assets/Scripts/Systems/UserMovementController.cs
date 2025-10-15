using UnityEngine;
using UnityEngine.InputSystem;

namespace AiAvatar.Systems
{
    /// <summary>
    /// Controls user (camera) movement via keyboard input.
    /// Includes head bobbing effect for realistic walking feel.
    /// Designed for VR-ready architecture with future controller support.
    /// </summary>
    public class UserMovementController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 3.0f;
        [SerializeField] private float rotationSpeed = 90.0f; // degrees per second

        [Header("Head Bobbing")]
        [SerializeField] private bool enableHeadBob = true;
        [SerializeField] private float bobSpeed = 12.0f; // Frequency of bobbing
        [SerializeField] private float bobAmount = 0.04f; // Amplitude of bobbing (in meters)
        [SerializeField] private float bobReturnSpeed = 5.0f; // Speed to return to base height when stopped

        [Header("Input Keys")]
        [SerializeField] private Key forwardKey = Key.W;
        [SerializeField] private Key backwardKey = Key.S;
        [SerializeField] private Key turnLeftKey = Key.A;
        [SerializeField] private Key turnRightKey = Key.D;
        [SerializeField] private Key strafeLeftKey = Key.Q;
        [SerializeField] private Key strafeRightKey = Key.E;

        private float baseYPosition;
        private float bobTimer = 0f;
        private bool isMoving = false;

        private void Start()
        {
            // Store the initial Y position as base height
            baseYPosition = transform.position.y;
        }

        private void Update()
        {
            HandleMovement();
            HandleRotation();

            if (enableHeadBob)
            {
                HandleHeadBob();
            }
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

            // Check if moving
            isMoving = movement.magnitude > 0;

            // Apply movement (normalized to prevent diagonal speed boost)
            if (isMoving)
            {
                movement.Normalize();
                // Store current Y position before movement
                float currentY = transform.position.y;
                transform.position += movement * moveSpeed * Time.deltaTime;
                // Preserve Y position (will be handled by head bob)
                Vector3 pos = transform.position;
                pos.y = currentY;
                transform.position = pos;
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

        private void HandleHeadBob()
        {
            Vector3 pos = transform.position;

            if (isMoving)
            {
                // Increment bob timer
                bobTimer += Time.deltaTime * bobSpeed;

                // Calculate bobbing offset using sine wave
                float bobOffset = Mathf.Sin(bobTimer) * bobAmount;

                // Apply bobbing to Y position
                pos.y = baseYPosition + bobOffset;
            }
            else
            {
                // Smoothly return to base height when stopped
                bobTimer = 0f;
                pos.y = Mathf.Lerp(pos.y, baseYPosition, Time.deltaTime * bobReturnSpeed);
            }

            transform.position = pos;
        }
    }
}
