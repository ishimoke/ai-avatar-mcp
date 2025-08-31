using UnityEngine;
using Avatar.Network.JsonRpc;

namespace UnityAvatar.Avatar {
    public class PoseController : MonoBehaviour {
        [SerializeField] Transform avatarRoot;
        public void Apply(PosePayload p) {
            if (p.position != null && p.position.Length >= 3) {
                avatarRoot.position = new Vector3(p.position[0], p.position[1], p.position[2]);
            }
            if (p.rotation_q != null && p.rotation_q.Length >= 4) {
                avatarRoot.rotation = new Quaternion(p.rotation_q[0], p.rotation_q[1], p.rotation_q[2], p.rotation_q[3]);
            }
        }
    }
}
