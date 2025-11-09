using UnityEngine;
using Avatar.Network.JsonRpc;
using System.Collections;
using System.Collections.Generic;

namespace AiAvatar.Avatar {
    public enum AnimationType
    {
        Loop,      // Loop-type animations controlled by bool parameters - continue until explicitly stopped
        OneShot    // One-shot animations controlled by trigger parameters - play once and return to Idle
    }

    public class AnimationController : MonoBehaviour {
        [SerializeField] Animator animator;
        [SerializeField] VrmLoader vrmLoader;
        [SerializeField] RuntimeAnimatorController animatorController;

        private Dictionary<string, AnimationClip> availableClips = new Dictionary<string, AnimationClip>();

        // Animation type definition table
        private Dictionary<string, AnimationType> animationTypes = new Dictionary<string, AnimationType>()
        {
            // Internal animations (not exposed as available animations)
            {"HappyIdle", AnimationType.Loop},
            {"Walk", AnimationType.Loop},
            {"RightTurn", AnimationType.OneShot},
            {"LeftTurn", AnimationType.OneShot},

            // User-controllable animations
            {"Waving", AnimationType.Loop},
            {"Cheering", AnimationType.Loop},
            {"HouseDancing", AnimationType.Loop},
            {"RobotHipHopDance", AnimationType.Loop},
            {"Jumping", AnimationType.OneShot},
            {"HeadNodYes", AnimationType.OneShot},
            {"ShakingHeadNo", AnimationType.OneShot},
            {"QuickFormalBow", AnimationType.OneShot},
            {"Backflip", AnimationType.OneShot},
            {"Disappointed", AnimationType.OneShot}
        };
        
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
            Debug.Log($"[AnimationController] OnAvatarLoaded called for: {avatarGameObject.name}");
            
            animator = avatarGameObject.GetComponent<Animator>();
            
            if (animator == null)
            {
                animator = avatarGameObject.AddComponent<Animator>();
                Debug.Log("[AnimationController] Added Animator component to VRM avatar");
            }
            else
            {
                Debug.Log("[AnimationController] Found existing Animator component");
            }
            
            Debug.Log($"[AnimationController] animatorController assigned: {(animatorController != null ? animatorController.name : "NULL")}");

            if (animatorController != null && animator.runtimeAnimatorController != animatorController)
            {
                animator.runtimeAnimatorController = animatorController;
                Debug.Log($"[AnimationController] Attached AnimatorController to VRM avatar: {animatorController.name}");
            }
            else if (animatorController == null)
            {
                Debug.LogWarning("[AnimationController] AnimatorController is not assigned in AnimationController");
            }
            else
            {
                Debug.Log("[AnimationController] AnimatorController already assigned");
            }

            CacheAvailableClips();
        }
        
        private void CacheAvailableClips()
        {
            availableClips.Clear();
            
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                foreach (var clip in animator.runtimeAnimatorController.animationClips)
                {
                    if (clip != null && !availableClips.ContainsKey(clip.name))
                    {
                        availableClips[clip.name] = clip;
                    }
                }
            }
            
            Debug.Log($"Cached {availableClips.Count} animation clips");
        }
        
        public void Play(AnimPayload anim) {
            if (animator == null) 
            {
                Debug.LogWarning("Animator not found");
                return;
            }
            
            // Handle crossfade
            if (anim.crossfade_ms > 0)
            {
                float crossfadeTime = anim.crossfade_ms / 1000f;
                animator.CrossFade(anim.clip, crossfadeTime, anim.layer);
            }
            else
            {
                animator.Play(anim.clip, anim.layer);
            }
            
            Debug.Log($"Playing animation: {anim.clip} on layer {anim.layer}");
        }
        
        public bool HasClip(string clipName)
        {
            return availableClips.ContainsKey(clipName);
        }
        
        public List<string> GetAvailableClips()
        {
            return new List<string>(availableClips.Keys);
        }

        public List<string> GetAvailableAnimations()
        {
            // Return only user-controllable animations via play_animation command
            // Exclude internal/automatic animations
            var userAnimations = new List<string>();
            foreach (var animName in animationTypes.Keys)
            {
                // Exclude animations that are automatically controlled by other systems
                if (animName != "HappyIdle" && animName != "Walk" && animName != "RightTurn" && animName != "LeftTurn")
                {
                    userAnimations.Add(animName);
                }
            }
            return userAnimations;
        }

        public AnimationType GetAnimationType(string animationName)
        {
            return animationTypes.ContainsKey(animationName) ? animationTypes[animationName] : AnimationType.OneShot;
        }

        public bool IsValidAnimation(string animationName)
        {
            return animationTypes.ContainsKey(animationName);
        }
        
        public void PlayAnimation(string animationName, bool play = true)
        {
            if (animator == null)
            {
                Debug.LogWarning($"[AnimationController] Animator is null, cannot play animation: {animationName}");
                return;
            }

            if (!animationTypes.ContainsKey(animationName))
            {
                Debug.LogWarning($"[AnimationController] Unknown animation type: {animationName}");
                return;
            }

            AnimationType type = animationTypes[animationName];

            if (type == AnimationType.Loop)
            {
                animator.SetBool($"Play{animationName}", play);
                Debug.Log($"{(play ? "Starting" : "Stopping")} {animationName} animation (Loop type)");
            }
            else // OneShot
            {
                if (play)
                {
                    animator.SetTrigger($"Play{animationName}");
                    Debug.Log($"Triggering {animationName} animation (OneShot type)");
                }
                else
                {
                    Debug.Log($"OneShot animation {animationName} cannot be stopped manually - it will complete automatically");
                }
            }
        }

        // Legacy methods for backward compatibility
        public void PlayWaving()
        {
            PlayAnimation("Waving", true);
        }

        public void StopWaving()
        {
            PlayAnimation("Waving", false);
        }
        
        public void StopAnimation(int layer = 0)
        {
            if (animator != null)
            {
                animator.Play("Idle", layer);
                animator.SetBool("PlayWaving", false);
            }
        }
        
        public AnimatorStateInfo GetCurrentAnimationState(int layer = 0)
        {
            if (animator != null)
            {
                return animator.GetCurrentAnimatorStateInfo(layer);
            }
            return default(AnimatorStateInfo);
        }

        public float GetAnimationDuration(string clipName)
        {
            if (availableClips.ContainsKey(clipName))
            {
                return availableClips[clipName].length;
            }
            return 0f;
        }
    }
}
