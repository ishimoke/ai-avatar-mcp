using UnityEngine;
using Avatar.Network.JsonRpc;
using System.Collections;
using System.Collections.Generic;

namespace AiAvatar.Avatar {
    public class AnimationController : MonoBehaviour {
        [SerializeField] Animator animator;
        [SerializeField] VrmLoader vrmLoader;
        
        private Dictionary<string, AnimationClip> availableClips = new Dictionary<string, AnimationClip>();
        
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
            animator = avatarGameObject.GetComponent<Animator>();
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
        
        public void StopAnimation(int layer = 0)
        {
            if (animator != null)
            {
                animator.Play("Idle", layer);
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
    }
}
