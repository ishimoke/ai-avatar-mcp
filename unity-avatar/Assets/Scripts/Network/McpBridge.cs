// Assets/Scripts/Network/McpBridge.cs
using System.Text;
using UnityEngine;
using NativeWebSocket;                 // UPM �œ������Ă�������
using UnityAvatar.Avatar;             // Pose/Animation/Blend �R���g���[��
using UnityAvatar.Network.JsonRpc;    // RpcDispatcher / �p�����[�^�^
using UnityAvatar.Utils;              // MainThreadQueue

namespace UnityAvatar.Network
{
    [DefaultExecutionOrder(-100)]
    public class McpBridge : MonoBehaviour
    {
        [Header("Connection")]
        [SerializeField] private string serverUrl = "ws://localhost:8080/mcp";
        [SerializeField] private string authToken = "dev-token"; // Sec-WebSocket-Protocol �ɐς�
        [SerializeField, Range(1, 60)] private int statePushHz = 15;

        [Header("Avatar Binding")]
        [SerializeField] private string avatarId = "hero01";
        [SerializeField] private Transform avatarRoot;               // �ʒu�E��]
        [SerializeField] private Animator animator;                  // �A�j������
        [SerializeField] private SkinnedMeshRenderer faceSmr;        // �\�� (State�\���p�ɎQ�ƕێ�)

        [Header("Controllers")]
        [SerializeField] private PoseController pose;
        [SerializeField] private AnimationController anim;
        [SerializeField] private BlendshapeController blend;

        private WebSocket _ws;
        private float _statePushAccum;

        private async void Start()
        {
            Debug.Log($"[McpBridge] Connecting to {serverUrl} with token {authToken}");
            _ws = new WebSocket(serverUrl);
            _ws.OnOpen += OnWsOpen;
            _ws.OnError += (e) => Debug.LogError($"[McpBridge] WS error {e}");
            _ws.OnClose += (c) => Debug.Log($"[McpBridge] WS close {c}");
            _ws.OnMessage += OnWsMessage;

            await _ws.Connect();
        }

        private async void OnWsOpen()
        {
            Debug.Log("[McpBridge] WS open");
            
            // hello (role: unity)
            var hello = "{\"jsonrpc\":\"2.0\",\"method\":\"hello\",\"params\":{\"role\":\"unity\"}}";
            Debug.Log($"[McpBridge] Sending hello: {hello}");
            await _ws.SendText(hello);
        }

        private void Update()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            _ws?.DispatchMessageQueue();
#endif
            // ��� state push
            _statePushAccum += Time.deltaTime;
            if (_statePushAccum >= (1f / Mathf.Max(1, statePushHz)))
            {
                _statePushAccum = 0f;
                PushState();
            }
        }

        private async void OnApplicationQuit()
        {
            if (_ws != null) await _ws.Close();
        }

        // ---- ��M
        private void OnWsMessage(byte[] data)
        {
            var json = Encoding.UTF8.GetString(data);

            // RpcDispatcher �� JSON �����S�Ɍy�ʃp�[�X �� �e�R���g���[���ֈϏ�
            if (RpcDispatcher.TryDispatch(
                json,
                onPose: p => MainThreadQueue.Enqueue(() => pose?.Apply(p)),
                onAnim: a => MainThreadQueue.Enqueue(() => anim?.Play(a)),
                onBlend: b => MainThreadQueue.Enqueue(() => blend?.Apply(b)),
                out var ackId))
            {
                // ACK�iid �t�����b�Z�[�W�ɑ΂��āj
                if (!string.IsNullOrEmpty(ackId))
                {
                    var ack = $"{{\"jsonrpc\":\"2.0\",\"method\":\"ack\",\"params\":{{\"id\":\"{ackId}\",\"ok\":true}}}}";
                    _ws.SendText(ack);
                }
                return;
            }

            // ��̃f�B�X�p�b�`�ΏۊO�̃��\�b�h�iget_avatar_state / subscribe_state ���j�͂����ŏ���
            var inc = JsonUtility.FromJson<RpcBase>(json);
            if (inc == null || string.IsNullOrEmpty(inc.method)) return;

            switch (inc.method)
            {
                case "get_avatar_state":
                    ReplyState(inc.id);
                    break;

                case "subscribe_state":
                    // ���Push�O��Ȃ̂�ACK�̂�
                    if (!string.IsNullOrEmpty(inc.id))
                    {
                        var ack = $"{{\"jsonrpc\":\"2.0\",\"method\":\"ack\",\"params\":{{\"id\":\"{inc.id}\",\"ok\":true}}}}";
                        _ws.SendText(ack);
                    }
                    break;

                default:
                    // ���Ή����\�b�h�̓��O�̂�
                    Debug.Log($"[McpBridge] Unknown method: {inc.method}");
                    break;
            }
        }

        // ---- State Push & Reply
        private async void ReplyState(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            var state = BuildStatePayload();
            var resp = new { jsonrpc = "2.0", id, result = state };
            await _ws.SendText(JsonUtility.ToJson(resp));
        }

        private async void PushState()
        {
            var state = BuildStatePayload();
            var push = new { jsonrpc = "2.0", method = "state_update", @params = state };
            await _ws.SendText(JsonUtility.ToJson(push));
        }

        private object BuildStatePayload()
        {
            var poseObj = new
            {
                position = new float[] { avatarRoot ? avatarRoot.position.x : 0f, avatarRoot ? avatarRoot.position.y : 0f, avatarRoot ? avatarRoot.position.z : 0f },
                rotation_q = new float[] { avatarRoot ? avatarRoot.rotation.x : 0f, avatarRoot ? avatarRoot.rotation.y : 0f, avatarRoot ? avatarRoot.rotation.z : 0f, avatarRoot ? avatarRoot.rotation.w : 1f }
            };

            var animInfo = new
            {
                state = GetCurrentStateName(0),
                normalizedTime = GetCurrentNormalizedTime(0)
            };

            // �K�v�Ȃ��v�u�����h�l���l�߂�i�����ł͋�̎����j
            var blendObj = new System.Collections.Generic.Dictionary<string, float>();

            return new
            {
                avatar_id = avatarId,
                tick = Time.frameCount,
                pose = poseObj,
                anim = animInfo,
                blend = blendObj
            };
        }

        private string GetCurrentStateName(int layer)
        {
            if (animator == null) return "";
            var st = animator.GetCurrentAnimatorStateInfo(layer);
            // ���^�p�ł̓X�e�[�g���ɍ��킹�Ď擾���@�𒲐�
            return st.shortNameHash.ToString();
        }

        private float GetCurrentNormalizedTime(int layer)
        {
            if (animator == null) return 0f;
            return animator.GetCurrentAnimatorStateInfo(layer).normalizedTime % 1f;
        }
    }

    // JsonUtility �Ōy����ǂ݂��邽�߂̍ŏ��x�[�X
    [System.Serializable]
    internal class RpcBase
    {
        public string id;
        public string method;
    }
}
