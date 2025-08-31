using System;
using UnityEngine;
using Avatar.Network.JsonRpc;

namespace UnityAvatar.Network.JsonRpc {
    public class RpcDispatcher {
        public void Dispatch(RpcMessage msg) {
            // TODO: handle incoming message
        }

        public static bool TryDispatch(string json, Action<PosePayload> onPose, Action<AnimPayload> onAnim, Action<BlendPayload> onBlend, out string ackId) {
            ackId = null;
            
            try {
                // Basic JSON-RPC parsing
                var rpcMsg = JsonUtility.FromJson<JsonRpcMessage>(json);
                if (rpcMsg == null || string.IsNullOrEmpty(rpcMsg.method)) {
                    return false;
                }

                ackId = rpcMsg.id;

                switch (rpcMsg.method) {
                    case "set_pose":
                        if (rpcMsg.@params != null) {
                            var posePayload = JsonUtility.FromJson<PosePayload>(JsonUtility.ToJson(rpcMsg.@params));
                            onPose?.Invoke(posePayload);
                            return true;
                        }
                        break;

                    case "play_animation":
                        if (rpcMsg.@params != null) {
                            var animPayload = JsonUtility.FromJson<AnimPayload>(JsonUtility.ToJson(rpcMsg.@params));
                            onAnim?.Invoke(animPayload);
                            return true;
                        }
                        break;

                    case "set_blendshape":
                        if (rpcMsg.@params != null) {
                            var blendPayload = JsonUtility.FromJson<BlendPayload>(JsonUtility.ToJson(rpcMsg.@params));
                            onBlend?.Invoke(blendPayload);
                            return true;
                        }
                        break;
                }
            } catch (System.Exception e) {
                Debug.LogError($"Failed to dispatch RPC: {e.Message}");
            }

            return false;
        }
    }

    [System.Serializable]
    public class JsonRpcMessage {
        public string jsonrpc;
        public string method;
        public string id;
        public object @params;
    }
}
