using UnityEngine;
using Avatar.Network.JsonRpc;

namespace UnityAvatar.Avatar {
    public class BlendshapeController : MonoBehaviour {
        [SerializeField] SkinnedMeshRenderer skinnedRenderer;
        public void Apply(BlendPayload blend) {
            int blendIndex = skinnedRenderer.sharedMesh.GetBlendShapeIndex(blend.name);
            if (blendIndex >= 0) {
                skinnedRenderer.SetBlendShapeWeight(blendIndex, blend.value);
            }
        }
    }
}
