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
            
            // Start walking animation via Animator parameter
            if (avatarAnimator != null)
            {
                avatarAnimator.SetBool("IsWalking", true);
                var stateInfo = avatarAnimator.GetCurrentAnimatorStateInfo(0);
                Debug.Log($"Set IsWalking = true");
                Debug.Log($"Current state hash: {stateInfo.shortNameHash}");
                Debug.Log($"Current state name (if possible): {stateInfo.ToString()}");
                Debug.Log($"IsWalking parameter value: {avatarAnimator.GetBool("IsWalking")}");
                Debug.Log($"Animator Controller: {avatarAnimator.runtimeAnimatorController?.name ?? "NULL"}");
                
                // Check state change after 1 second
                StartCoroutine(CheckStateAfterDelay());
            }
            else
            {
                Debug.LogWarning("avatarAnimator is null!");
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
            
            // Return to idle animation via Animator parameter
            if (avatarAnimator != null)
            {
                avatarAnimator.SetBool("IsWalking", false);
                Debug.Log("Set IsWalking = false");
            }
            
            Debug.Log($"Movement completed. Arrived at {targetPosition}");
            OnMovementComplete?.Invoke();
        }
        
        public void StopMovement()
        {
            if (isMoving)
            {
                isMoving = false;
                
                // Return to idle via Animator parameter
                if (avatarAnimator != null)
                {
                    avatarAnimator.SetBool("IsWalking", false);
                    Debug.Log("Set IsWalking = false (stopped)");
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
        
        private IEnumerator CheckStateAfterDelay()
        {
            yield return new WaitForSeconds(1f);
            if (avatarAnimator != null)
            {
                var stateInfo = avatarAnimator.GetCurrentAnimatorStateInfo(0);
                Debug.Log($"After 1 second - State hash: {stateInfo.shortNameHash}");
                Debug.Log($"After 1 second - IsWalking value: {avatarAnimator.GetBool("IsWalking")}");
            }
        }
    }
}