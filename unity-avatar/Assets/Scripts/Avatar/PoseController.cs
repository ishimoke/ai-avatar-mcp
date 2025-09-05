using UnityEngine;
using Avatar.Network.JsonRpc;
using UniVRM10;

namespace AiAvatar.Avatar {
    public class PoseController : MonoBehaviour {
        [SerializeField] Transform avatarRoot;
        [SerializeField] VrmLoader vrmLoader;
        
        private Vrm10Instance vrm10Instance;
        private Animator avatarAnimator;
        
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
            vrm10Instance = avatarGameObject.GetComponent<Vrm10Instance>();
            avatarAnimator = avatarGameObject.GetComponent<Animator>();
            
            if (avatarRoot == null)
                avatarRoot = avatarGameObject.transform;
        }
        
        public void Apply(PosePayload p) {
            if (avatarRoot == null) return;
            
            // Apply root transform
            if (p.position != null && p.position.Length >= 3) {
                avatarRoot.position = new Vector3(p.position[0], p.position[1], p.position[2]);
            }
            if (p.rotation_q != null && p.rotation_q.Length >= 4) {
                avatarRoot.rotation = new Quaternion(p.rotation_q[0], p.rotation_q[1], p.rotation_q[2], p.rotation_q[3]);
            }
            
            // Apply humanoid bone rotations if available
            if (p.bone_rotations != null && avatarAnimator != null && avatarAnimator.isHuman)
            {
                ApplyHumanoidBoneRotations(p.bone_rotations);
            }
        }
        
        private void ApplyHumanoidBoneRotations(System.Collections.Generic.Dictionary<string, float[]> boneRotations)
        {
            foreach (var kvp in boneRotations)
            {
                if (kvp.Value != null && kvp.Value.Length >= 4)
                {
                    var rotation = new Quaternion(kvp.Value[0], kvp.Value[1], kvp.Value[2], kvp.Value[3]);
                    
                    // Map bone names to HumanBodyBones
                    if (TryGetHumanBodyBone(kvp.Key, out HumanBodyBones bone))
                    {
                        var boneTransform = avatarAnimator.GetBoneTransform(bone);
                        if (boneTransform != null)
                        {
                            boneTransform.localRotation = rotation;
                        }
                    }
                }
            }
        }
        
        private bool TryGetHumanBodyBone(string boneName, out HumanBodyBones bone)
        {
            switch (boneName.ToLower())
            {
                case "head": bone = HumanBodyBones.Head; return true;
                case "neck": bone = HumanBodyBones.Neck; return true;
                case "spine": bone = HumanBodyBones.Spine; return true;
                case "chest": bone = HumanBodyBones.Chest; return true;
                case "upperchest": bone = HumanBodyBones.UpperChest; return true;
                case "leftupperarm": bone = HumanBodyBones.LeftUpperArm; return true;
                case "leftlowerarm": bone = HumanBodyBones.LeftLowerArm; return true;
                case "lefthand": bone = HumanBodyBones.LeftHand; return true;
                case "rightupperarm": bone = HumanBodyBones.RightUpperArm; return true;
                case "rightlowerarm": bone = HumanBodyBones.RightLowerArm; return true;
                case "righthand": bone = HumanBodyBones.RightHand; return true;
                default:
                    bone = HumanBodyBones.LastBone;
                    return false;
            }
        }
    }
}
