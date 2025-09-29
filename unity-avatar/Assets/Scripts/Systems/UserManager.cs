using UnityEngine;
using System.Collections.Generic;

namespace AiAvatar.Systems
{
    [System.Serializable]
    public class UserInfo
    {
        public string name;
        public Vector3 position;
        public Quaternion rotation;
        public bool is_active;
    }

    [System.Serializable]
    public class RelativePositionInfo
    {
        public float distance;
        public string direction_description;
        public string relative_direction;
        public float angle_from_forward;
    }

    public class UserManager : MonoBehaviour
    {
        [Header("User Tracking")]
        [SerializeField] private Camera userCamera;
        [SerializeField] private string userName = "User";

        private void Start()
        {
            // Auto-detect main camera if not assigned
            if (userCamera == null)
            {
                userCamera = Camera.main;
                if (userCamera != null)
                {
                    Debug.Log($"[UserManager] Auto-detected main camera: {userCamera.gameObject.name}");
                }
                else
                {
                    Debug.LogWarning("[UserManager] No main camera found! Please assign userCamera manually.");
                }
            }
        }

        public UserInfo GetCurrentUser()
        {
            if (userCamera == null)
            {
                Debug.LogWarning("[UserManager] User camera is not assigned");
                return new UserInfo
                {
                    name = userName,
                    position = Vector3.zero,
                    rotation = Quaternion.identity,
                    is_active = false
                };
            }

            return new UserInfo
            {
                name = userName,
                position = userCamera.transform.position,
                rotation = userCamera.transform.rotation,
                is_active = true
            };
        }

        public Vector3 GetUserPosition()
        {
            return GetCurrentUser().position;
        }

        public Quaternion GetUserRotation()
        {
            return GetCurrentUser().rotation;
        }

        public Vector3 GetUserForward()
        {
            return userCamera != null ? userCamera.transform.forward : Vector3.forward;
        }

        public float GetDistanceToUser(Vector3 targetPosition)
        {
            Vector3 userPosition = GetUserPosition();
            return Vector3.Distance(userPosition, targetPosition);
        }

        public RelativePositionInfo GetRelativePositionTo(Vector3 targetPosition, Quaternion targetRotation)
        {
            Vector3 userPosition = GetUserPosition();
            Vector3 direction = userPosition - targetPosition;
            float distance = direction.magnitude;

            if (distance == 0)
            {
                return new RelativePositionInfo
                {
                    distance = 0,
                    direction_description = "at the same position",
                    relative_direction = "same",
                    angle_from_forward = 0
                };
            }

            // Normalize direction
            Vector3 normalizedDirection = direction.normalized;

            // Calculate angle from target's forward direction
            Vector3 targetForward = targetRotation * Vector3.forward;
            float angle = Vector3.SignedAngle(targetForward, normalizedDirection, Vector3.up);

            // Convert to positive angle (0-360)
            if (angle < 0) angle += 360;

            // Determine relative direction
            string relativeDirection = GetRelativeDirectionName(angle);
            string directionDescription = GetDirectionDescription(normalizedDirection, distance);

            return new RelativePositionInfo
            {
                distance = distance,
                direction_description = directionDescription,
                relative_direction = relativeDirection,
                angle_from_forward = angle
            };
        }

        private string GetRelativeDirectionName(float angle)
        {
            // 8-direction system
            if (angle >= 337.5f || angle < 22.5f) return "front";
            else if (angle >= 22.5f && angle < 67.5f) return "front-right";
            else if (angle >= 67.5f && angle < 112.5f) return "right";
            else if (angle >= 112.5f && angle < 157.5f) return "back-right";
            else if (angle >= 157.5f && angle < 202.5f) return "back";
            else if (angle >= 202.5f && angle < 247.5f) return "back-left";
            else if (angle >= 247.5f && angle < 292.5f) return "left";
            else return "front-left"; // 292.5f to 337.5f
        }

        private string GetDirectionDescription(Vector3 direction, float distance)
        {
            return $"{distance:F2}m away in direction (X:{direction.x:F2}, Y:{direction.y:F2}, Z:{direction.z:F2})";
        }

        // For debugging and inspection
        public void LogCurrentUserInfo()
        {
            UserInfo user = GetCurrentUser();
            Debug.Log($"[UserManager] User Info:\n" +
                     $"Name: {user.name}\n" +
                     $"Position: {user.position}\n" +
                     $"Rotation: {user.rotation.eulerAngles}\n" +
                     $"Active: {user.is_active}");
        }

        private void Update()
        {
            // Optional: Add key for debugging (commented out to avoid Input System conflicts)
            // if (Input.GetKeyDown(KeyCode.U))
            // {
            //     LogCurrentUserInfo();
            // }
        }
    }
}