using UnityEngine;
using Avatar.Network.JsonRpc;
using System.Collections;

namespace AiAvatar.Avatar
{
    public class MovementController : MonoBehaviour
    {
        [Header("Movement Settings")]
        public float walkSpeed = 1.5f;
        public float runSpeed = 3.0f;
        public float rotationSpeed = 180f;
        public float arrivalThreshold = 0.1f;
        
        [Header("Animation Settings")]
        public string walkAnimationName = "Walk";
        public string runAnimationName = "Run";
        public string idleAnimationName = "Idle";
        
        [Header("References")]
        [SerializeField] private VrmLoader vrmLoader;
        [SerializeField] private AnimationController animationController;
        
        private Transform avatarTransform;
        private Animator avatarAnimator;
        private bool isMoving = false;
        private Vector3 targetPosition;
        private MovementType currentMovementType;
        
        public enum MovementType
        {
            Walk,
            Run,
            Teleport
        }
        
        public System.Action OnMovementComplete;
        
        private void Start()
        {
            if (vrmLoader != null)
            {
                vrmLoader.OnAvatarLoaded += OnAvatarLoaded;
            }
        }
        
        private void OnDestroy()
        {
            if (vrmLoader != null)
            {
                vrmLoader.OnAvatarLoaded -= OnAvatarLoaded;
            }
        }
        
        private void OnAvatarLoaded(GameObject avatarGameObject)
        {
            avatarTransform = avatarGameObject.transform;
            avatarAnimator = avatarGameObject.GetComponent<Animator>();
            
            if (animationController == null)
            {
                animationController = GetComponent<AnimationController>();
            }
        }
        
        private void Update()
        {
            if (isMoving && avatarTransform != null)
            {
                UpdateMovement();
            }
        }
        
        public void MoveTo(Vector3 position, MovementType movementType = MovementType.Walk)
        {
            if (avatarTransform == null)
            {
                Debug.LogWarning("Avatar not loaded, cannot move");
                return;
            }
            
            targetPosition = position;
            currentMovementType = movementType;
            
            if (movementType == MovementType.Teleport)
            {
                TeleportTo(position);
            }
            else
            {
                StartAnimatedMovement();
            }
        }
        
        private void TeleportTo(Vector3 position)
        {
            avatarTransform.position = position;
            Debug.Log($"Avatar teleported to {position}");
            OnMovementComplete?.Invoke();
        }
        
        private void StartAnimatedMovement()
        {
            if (isMoving)
            {
                StopMovement();
            }
            
            // Face the target direction
            Vector3 direction = (targetPosition - avatarTransform.position).normalized;
            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                avatarTransform.rotation = targetRotation;
            }
            
            // Start appropriate animation
            string animationName = currentMovementType == MovementType.Run ? runAnimationName : walkAnimationName;
            if (animationController != null && animationController.HasClip(animationName))
            {
                var animPayload = new AnimPayload
                {
                    clip = animationName,
                    layer = 0,
                    crossfade_ms = 200
                };
                animationController.Play(animPayload);
            }
            
            isMoving = true;
            Debug.Log($"Started {currentMovementType} movement to {targetPosition}");
        }
        
        private void UpdateMovement()
        {
            Vector3 currentPosition = avatarTransform.position;
            Vector3 direction = (targetPosition - currentPosition).normalized;
            float distance = Vector3.Distance(currentPosition, targetPosition);
            
            // Check if arrived
            if (distance <= arrivalThreshold)
            {
                CompleteMovement();
                return;
            }
            
            // Move towards target
            float speed = currentMovementType == MovementType.Run ? runSpeed : walkSpeed;
            Vector3 newPosition = currentPosition + direction * speed * Time.deltaTime;
            avatarTransform.position = newPosition;
            
            // Continuously face movement direction
            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                avatarTransform.rotation = Quaternion.RotateTowards(
                    avatarTransform.rotation, 
                    targetRotation, 
                    rotationSpeed * Time.deltaTime
                );
            }
        }
        
        private void CompleteMovement()
        {
            isMoving = false;
            avatarTransform.position = targetPosition;
            
            // Return to idle animation
            if (animationController != null && animationController.HasClip(idleAnimationName))
            {
                var animPayload = new AnimPayload
                {
                    clip = idleAnimationName,
                    layer = 0,
                    crossfade_ms = 300
                };
                animationController.Play(animPayload);
            }
            
            Debug.Log($"Movement completed. Arrived at {targetPosition}");
            OnMovementComplete?.Invoke();
        }
        
        public void StopMovement()
        {
            if (isMoving)
            {
                isMoving = false;
                
                // Return to idle
                if (animationController != null && animationController.HasClip(idleAnimationName))
                {
                    var animPayload = new AnimPayload
                    {
                        clip = idleAnimationName,
                        layer = 0,
                        crossfade_ms = 200
                    };
                    animationController.Play(animPayload);
                }
                
                Debug.Log("Movement stopped");
            }
        }
        
        public bool IsMoving()
        {
            return isMoving;
        }
        
        public Vector3 GetCurrentPosition()
        {
            return avatarTransform != null ? avatarTransform.position : Vector3.zero;
        }
        
        public Vector3 GetTargetPosition()
        {
            return targetPosition;
        }
        
        public float GetDistanceToTarget()
        {
            if (avatarTransform == null) return 0f;
            return Vector3.Distance(avatarTransform.position, targetPosition);
        }
    }
}