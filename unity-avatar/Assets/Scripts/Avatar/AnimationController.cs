using UnityEngine;
using Avatar.Network.JsonRpc;

namespace UnityAvatar.Avatar {
    public class AnimationController : MonoBehaviour {
        [SerializeField] Animator animator;
        public void Play(AnimPayload anim) {
            animator.Play(anim.clip);
        }
    }
}
