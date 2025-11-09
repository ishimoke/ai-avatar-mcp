// Assets/Scripts/Network/McpBridge.cs
using System.Text;
using UnityEngine;
using NativeWebSocket;
using AiAvatar.Avatar;
using Avatar.Network.JsonRpc;
using UnityAvatar.Network.JsonRpc;
using AiAvatar.Utils;              

namespace AiAvatar.Network
{
    [DefaultExecutionOrder(-100)]
    public class McpBridge : MonoBehaviour
    {
        [Header("Connection")]
        [SerializeField] private string serverUrl = "ws://localhost:8080/mcp";
        [SerializeField] private string authToken = "dev-token";
        [SerializeField, Range(1, 60)] private int statePushHz = 15;

        [Header("Avatar Binding")]
        [SerializeField] private string avatarId = "hero01";
        [SerializeField] private Transform avatarRoot;
        [SerializeField] private Animator animator;
        [SerializeField] private SkinnedMeshRenderer faceSmr;

        [Header("Controllers")]
        [SerializeField] private PoseController pose;
        [SerializeField] private AnimationController anim;
        [SerializeField] private BlendshapeController blend;
        [SerializeField] private MovementController movement;
        [SerializeField] private VrmLoader vrmLoader;

        [Header("User Management")]
        [SerializeField] private AiAvatar.Systems.UserManager userManager;

        private WebSocket _ws;
        private float _statePushAccum;

        private async void Start()
        {
            // Subscribe to VRM loader events
            if (vrmLoader != null)
            {
                vrmLoader.OnAvatarLoaded += OnVrmLoaded;
            }

            // Try to find existing avatar root if not set
            if (avatarRoot == null)
            {
                TryFindAvatarRoot();
            }

            // Try to find existing controllers if not set
            TryFindControllers();

            Debug.Log($"[McpBridge] Connecting to {serverUrl} with token {authToken}");
            _ws = new WebSocket(serverUrl);
            _ws.OnOpen += OnWsOpen;
            _ws.OnError += (e) => Debug.LogError($"[McpBridge] WS error {e}");
            _ws.OnClose += (c) => Debug.Log($"[McpBridge] WS close {c}");
            _ws.OnMessage += OnWsMessage;

            await _ws.Connect();
        }

        private void OnDestroy()
        {
            // Unsubscribe from VRM loader events
            if (vrmLoader != null)
            {
                vrmLoader.OnAvatarLoaded -= OnVrmLoaded;
            }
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
            // State push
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

        // ---- Message Handling
        private void OnWsMessage(byte[] data)
        {
            var json = Encoding.UTF8.GetString(data);
            Debug.Log($"[McpBridge] Received message: {json}");

            // Try RpcDispatcher first for basic commands
            if (RpcDispatcher.TryDispatch(
                json,
                onPose: p => MainThreadQueue.Enqueue(() => pose?.Apply(p)),
                onAnim: a => MainThreadQueue.Enqueue(() => anim?.Play(a)),
                onBlend: b => MainThreadQueue.Enqueue(() => blend?.Apply(b)),
                out var ackId))
            {
                Debug.Log($"[McpBridge] RpcDispatcher handled message, ackId: {ackId}");
                // Send ACK for messages with ID
                if (!string.IsNullOrEmpty(ackId) && _ws?.State == WebSocketState.Open)
                {
                    try
                    {
                        var ack = $"{{\"jsonrpc\":\"2.0\",\"method\":\"ack\",\"params\":{{\"id\":\"{ackId}\",\"ok\":true}}}}";
                        _ws.SendText(ack);
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"[McpBridge] Failed to send ACK: {ex.Message}");
                    }
                }
                return;
            }

            Debug.Log($"[McpBridge] RpcDispatcher did not handle message, processing manually");

            // Handle new MCP commands
            var inc = JsonUtility.FromJson<RpcBase>(json);
            if (inc == null || string.IsNullOrEmpty(inc.method)) return;

            switch (inc.method)
            {
                case "get_avatar_state":
                    Debug.Log($"[McpBridge] Processing get_avatar_state with id: {inc.id}");
                    ReplyState(inc.id);
                    break;

                case "subscribe_state":
                    // State push is automatic, just send ACK
                    if (!string.IsNullOrEmpty(inc.id) && _ws?.State == WebSocketState.Open)
                    {
                        try
                        {
                            var ack = $"{{\"jsonrpc\":\"2.0\",\"method\":\"ack\",\"params\":{{\"id\":\"{inc.id}\",\"ok\":true}}}}";
                            _ws.SendText(ack);
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogWarning($"[McpBridge] Failed to send subscribe ACK: {ex.Message}");
                        }
                    }
                    break;

                // New MCP commands
                case "load_vrm":
                    HandleLoadVrm(inc, json);
                    break;

                case "move_to":
                    HandleMoveTo(inc, json);
                    break;

                case "stop_movement":
                    HandleStopMovement(inc);
                    break;

                case "get_available_animations":
                    HandleGetAvailableAnimations(inc);
                    break;

                case "get_available_expressions":
                    HandleGetAvailableExpressions(inc);
                    break;

                case "get_user_info":
                    HandleGetUserInfo(inc);
                    break;

                case "play_waving":
                    HandlePlayWaving(inc);
                    break;

                case "stop_waving":
                    HandleStopWaving(inc);
                    break;

                case "list_available_vrms":
                    HandleListAvailableVrms(inc);
                    break;

                case "set_rotation":
                    HandleSetRotation(inc, json);
                    break;

                case "play_animation":
                    HandlePlayAnimation(inc, json);
                    break;

                case "set_expression":
                    HandleSetExpression(inc, json);
                    break;

                default:
                    Debug.Log($"[McpBridge] Unknown method: {inc.method}");
                    // Send error response for unhandled commands
                    if (!string.IsNullOrEmpty(inc.id) && _ws?.State == WebSocketState.Open)
                    {
                        try
                        {
                            var error = $"{{\"jsonrpc\":\"2.0\",\"id\":\"{inc.id}\",\"error\":{{\"code\":-32601,\"message\":\"Method not found: {inc.method}\"}}}}";
                            _ws.SendText(error);
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogWarning($"[McpBridge] Failed to send error for unknown method: {ex.Message}");
                        }
                    }
                    break;
            }
        }

        // ---- New Command Handlers
        private async void HandleLoadVrm(RpcBase msg, string json)
        {
            if (vrmLoader == null)
            {
                SendErrorResponse(msg.id, "VrmLoader not found");
                return;
            }

            try
            {
                Debug.Log($"[McpBridge] Processing load_vrm with raw JSON: {json}");

                // Use regex to extract filePath value from the original JSON
                var filePathMatch = System.Text.RegularExpressions.Regex.Match(json, @"""filePath""\s*:\s*""([^""]+)""");
                if (!filePathMatch.Success)
                {
                    SendErrorResponse(msg.id, "filePath not found in params");
                    return;
                }

                var filePath = filePathMatch.Groups[1].Value;
                Debug.Log($"[McpBridge] Extracted filePath: '{filePath}'");

                if (string.IsNullOrEmpty(filePath))
                {
                    SendErrorResponse(msg.id, "filePath is empty");
                    return;
                }

                Debug.Log($"[McpBridge] Loading VRM with filePath: {filePath}");

                GameObject result;
                // Check if filePath is a relative filename (no path separators) or absolute path
                if (filePath.IndexOfAny(new char[] { '/', '\\' }) == -1)
                {
                    // This is a filename only (like "Rabbit.vrm"), use StreamingAssets loader
                    Debug.Log($"[McpBridge] Using StreamingAssets loader for filename: {filePath}");
                    result = await vrmLoader.LoadVrmFromStreamingAssetsAsync(filePath);
                }
                else
                {
                    // This is a full path, use direct loader
                    Debug.Log($"[McpBridge] Using direct loader for path: {filePath}");
                    result = await vrmLoader.LoadVrmAsync(filePath);
                }

                if (result != null)
                {
                    Debug.Log($"[McpBridge] VRM loaded successfully: {result.name}");

                    // Automatically set the loaded VRM as the avatar root
                    avatarRoot = result.transform;
                    Debug.Log($"[McpBridge] Avatar root automatically set to: {result.name}");

                    SendSuccessResponse(msg.id, new { loaded = true, path = filePath, avatarName = result.name });
                }
                else
                {
                    Debug.LogError($"[McpBridge] Failed to load VRM from: {filePath}");
                    SendErrorResponse(msg.id, "Failed to load VRM");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[McpBridge] VRM load error: {e.Message}");
                SendErrorResponse(msg.id, $"VRM load error: {e.Message}");
            }
        }

        private void HandleMoveTo(RpcBase msg, string json)
        {
            if (movement == null)
            {
                SendErrorResponse(msg.id, "MovementController not found");
                return;
            }

            try
            {
                Debug.Log($"[McpBridge] Processing move_to with raw JSON: {json}");
                Debug.Log($"[McpBridge] Parsed msg.@params: {JsonUtility.ToJson(msg.@params)}");
                
                // Try to parse position from original JSON since params might be empty
                if (json.Contains("\"position\""))
                {
                    // Extract position manually from JSON
                    var positionMatch = System.Text.RegularExpressions.Regex.Match(json, @"""position"":\s*\[([^\]]+)\]");
                    if (positionMatch.Success)
                    {
                        var positionStr = positionMatch.Groups[1].Value;
                        var positionParts = positionStr.Split(',');
                        if (positionParts.Length >= 3)
                        {
                            if (float.TryParse(positionParts[0].Trim(), out float x) &&
                                float.TryParse(positionParts[1].Trim(), out float y) &&
                                float.TryParse(positionParts[2].Trim(), out float z))
                            {
                                Vector3 targetPos = new Vector3(x, y, z);
                                Debug.Log($"[McpBridge] Parsed position manually: {targetPos}");
                                
                                MovementController.MovementType moveType = MovementController.MovementType.Walk;
                                if (json.Contains("\"run\"")) moveType = MovementController.MovementType.Run;
                                
                                movement.MoveTo(targetPos, moveType);
                                SendSuccessResponse(msg.id, new { 
                                    started = true, 
                                    target = new float[] { x, y, z },
                                    type = moveType.ToString().ToLower()
                                });
                                return;
                            }
                        }
                    }
                }
                
                SendErrorResponse(msg.id, "Could not parse position from message");
            }
            catch (System.Exception e)
            {
                SendErrorResponse(msg.id, $"Movement error: {e.Message}");
            }
        }

        private void HandleStopMovement(RpcBase msg)
        {
            if (movement == null)
            {
                SendErrorResponse(msg.id, "MovementController not found");
                return;
            }

            movement.StopMovement();
            SendSuccessResponse(msg.id, new { stopped = true });
        }

        private void HandleGetAvailableAnimations(RpcBase msg)
        {
            Debug.Log($"[McpBridge] HandleGetAvailableAnimations called. anim is null: {anim == null}");

            if (anim == null)
            {
                Debug.LogError("[McpBridge] AnimationController is null! Cannot get available animations");
                SendErrorResponse(msg.id, "AnimationController not found");
                return;
            }

            Debug.Log($"[McpBridge] AnimationController found: {anim.gameObject.name}");
            var animationsList = anim.GetAvailableAnimations();
            Debug.Log($"[McpBridge] Retrieved {animationsList.Count} animations: [{string.Join(", ", animationsList)}]");

            var response = new AnimationListResponse { animations = animationsList.ToArray() };
            SendSuccessResponse(msg.id, response);
        }

        private void HandleGetAvailableExpressions(RpcBase msg)
        {
            Debug.Log("[McpBridge] HandleGetAvailableExpressions called");

            if (blend == null)
            {
                Debug.LogError("[McpBridge] BlendshapeController is null!");
                SendErrorResponse(msg.id, "BlendshapeController not found");
                return;
            }

            var expressionsList = blend.GetAvailableExpressions();
            Debug.Log($"[McpBridge] Retrieved {expressionsList.Count} expressions: [{string.Join(", ", expressionsList)}]");

            var response = new ExpressionListResponse { expressions = expressionsList.ToArray() };
            SendSuccessResponse(msg.id, response);
        }

        private void HandleGetUserInfo(RpcBase msg)
        {
            Debug.Log("[McpBridge] HandleGetUserInfo called");

            if (userManager == null)
            {
                Debug.LogError("[McpBridge] UserManager is null! Cannot get user info");
                SendErrorResponse(msg.id, "UserManager not found");
                return;
            }

            try
            {
                var user = userManager.GetCurrentUser();
                Debug.Log($"[McpBridge] Retrieved user info: {user.name} at {user.position}");

                // Calculate relative position to avatar
                Vector3 avatarPosition = avatarRoot != null ? avatarRoot.position : Vector3.zero;
                Quaternion avatarRotation = avatarRoot != null ? avatarRoot.rotation : Quaternion.identity;

                var relativePos = userManager.GetRelativePositionTo(avatarPosition, avatarRotation);

                var response = new UserInfoResponse
                {
                    name = user.name,
                    position = new float[] { user.position.x, user.position.y, user.position.z },
                    rotation = new float[] { user.rotation.x, user.rotation.y, user.rotation.z, user.rotation.w },
                    is_active = user.is_active,
                    distance_to_avatar = relativePos.distance,
                    direction_from_avatar = relativePos.relative_direction,
                    angle_from_avatar_forward = relativePos.angle_from_forward,
                    detailed_direction = relativePos.direction_description
                };

                SendSuccessResponse(msg.id, response);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[McpBridge] Error getting user info: {e.Message}");
                SendErrorResponse(msg.id, $"User info error: {e.Message}");
            }
        }

        private void HandlePlayWaving(RpcBase msg)
        {
            if (anim == null)
            {
                SendErrorResponse(msg.id, "AnimationController not found");
                return;
            }

            MainThreadQueue.Enqueue(() => anim.PlayWaving());
            SendSuccessResponse(msg.id, new { playing = "waving" });
        }

        private void HandleStopWaving(RpcBase msg)
        {
            if (anim == null)
            {
                SendErrorResponse(msg.id, "AnimationController not found");
                return;
            }

            MainThreadQueue.Enqueue(() => anim.StopWaving());
            SendSuccessResponse(msg.id, new { stopped = "waving" });
        }

        private void HandlePlayAnimation(RpcBase msg, string json)
        {
            if (anim == null)
            {
                SendErrorResponse(msg.id, "AnimationController not found");
                return;
            }

            try
            {
                Debug.Log($"[McpBridge] Processing play_animation with raw JSON: {json}");

                // Use regex to extract animationName and play parameters from the original JSON
                var animationNameMatch = System.Text.RegularExpressions.Regex.Match(json, @"""animationName""\s*:\s*""([^""]+)""");
                var playMatch = System.Text.RegularExpressions.Regex.Match(json, @"""play""\s*:\s*(true|false)");

                if (!animationNameMatch.Success)
                {
                    SendErrorResponse(msg.id, "animationName not found in params");
                    return;
                }

                string animationName = animationNameMatch.Groups[1].Value;
                bool play = !playMatch.Success || playMatch.Groups[1].Value == "true"; // Default to true

                Debug.Log($"[McpBridge] Extracted animationName: '{animationName}', play: {play}");

                if (string.IsNullOrEmpty(animationName))
                {
                    SendErrorResponse(msg.id, "animationName is empty");
                    return;
                }

                // Use the new PlayAnimation method
                MainThreadQueue.Enqueue(() => anim.PlayAnimation(animationName, play));

                SendSuccessResponse(msg.id, new {
                    animationName = animationName,
                    play = play,
                    action = play ? "started" : "stopped"
                });
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[McpBridge] Error playing animation: {e.Message}");
                SendErrorResponse(msg.id, $"Animation error: {e.Message}");
            }
        }

        private void HandleListAvailableVrms(RpcBase msg)
        {
            try
            {
                var streamingAssetsPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Models");

                if (!System.IO.Directory.Exists(streamingAssetsPath))
                {
                    Debug.LogWarning($"[McpBridge] StreamingAssets/Models directory not found: {streamingAssetsPath}");
                    SendSuccessResponse(msg.id, new VrmListResponse { vrmFiles = new VrmFileInfo[0] });
                    return;
                }

                var vrmFiles = new System.Collections.Generic.List<VrmFileInfo>();

                // Get all .vrm files in the Models directory and subdirectories
                var vrmFilePaths = System.IO.Directory.GetFiles(streamingAssetsPath, "*.vrm", System.IO.SearchOption.AllDirectories);

                foreach (var fullPath in vrmFilePaths)
                {
                    // Get relative path from StreamingAssets/Models/
                    var relativePath = System.IO.Path.GetRelativePath(streamingAssetsPath, fullPath);
                    // Normalize path separators for cross-platform compatibility
                    relativePath = relativePath.Replace('\\', '/');

                    var fileInfo = new System.IO.FileInfo(fullPath);
                    var fileEntry = new VrmFileInfo
                    {
                        path = relativePath,
                        size = FormatFileSize(fileInfo.Length),
                        lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss")
                    };
                    vrmFiles.Add(fileEntry);
                }

                var responseData = new VrmListResponse { vrmFiles = vrmFiles.ToArray() };
                SendSuccessResponse(msg.id, responseData);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[McpBridge] Error listing VRM files: {e.Message}");
                SendErrorResponse(msg.id, $"Error listing VRM files: {e.Message}");
            }
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        private void HandleSetRotation(RpcBase msg, string json)
        {
            try
            {
                Debug.Log($"[McpBridge] Processing set_rotation with raw JSON: {json}");

                // Parse yaw, pitch, roll from JSON
                var yawMatch = System.Text.RegularExpressions.Regex.Match(json, @"""yaw""\s*:\s*([+-]?\d*\.?\d+)");
                var pitchMatch = System.Text.RegularExpressions.Regex.Match(json, @"""pitch""\s*:\s*([+-]?\d*\.?\d+)");
                var rollMatch = System.Text.RegularExpressions.Regex.Match(json, @"""roll""\s*:\s*([+-]?\d*\.?\d+)");

                if (!yawMatch.Success)
                {
                    SendErrorResponse(msg.id, "Yaw parameter is required");
                    return;
                }

                float yaw = float.Parse(yawMatch.Groups[1].Value);
                float pitch = pitchMatch.Success ? float.Parse(pitchMatch.Groups[1].Value) : 0f;
                float roll = rollMatch.Success ? float.Parse(rollMatch.Groups[1].Value) : 0f;

                Debug.Log($"[McpBridge] Setting rotation - Yaw: {yaw}°, Pitch: {pitch}°, Roll: {roll}°");

                // Convert degrees to quaternion
                var rotation = Quaternion.Euler(pitch, yaw, roll);

                // Apply rotation to avatar with animation
                if (avatarRoot != null)
                {
                    MainThreadQueue.Enqueue(() =>
                    {
                        StartCoroutine(PlayTurnAnimationAndRotate(rotation, yaw, pitch, roll, msg.id));
                    });
                }
                else
                {
                    SendErrorResponse(msg.id, "Avatar root not found");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[McpBridge] Error setting rotation: {e.Message}");
                SendErrorResponse(msg.id, $"Rotation error: {e.Message}");
            }
        }

        private System.Collections.IEnumerator PlayTurnAnimationAndRotate(Quaternion targetRotation, float targetYaw, float targetPitch, float targetRoll, string messageId)
        {
            if (avatarRoot == null || anim == null)
            {
                SendErrorResponse(messageId, "Avatar root or AnimationController not found");
                yield break;
            }

            // Calculate turn direction based on current and target yaw
            float currentYaw = avatarRoot.rotation.eulerAngles.y;
            float yawDifference = Mathf.DeltaAngle(currentYaw, targetYaw);

            string turnAnimationName = yawDifference > 0 ? "LeftTurn" : "RightTurn";
            Debug.Log($"[McpBridge] Current Yaw: {currentYaw}°, Target Yaw: {targetYaw}°, Difference: {yawDifference}°, Turn: {turnAnimationName}");

            // Play turn animation
            anim.PlayAnimation(turnAnimationName, true);
            Debug.Log($"[McpBridge] Playing {turnAnimationName} animation");

            // Get animation duration from the animation clip
            float animationDuration = anim.GetAnimationDuration(turnAnimationName);
            if (animationDuration <= 0)
            {
                // Default to 1 second if duration not found
                animationDuration = 1f;
                Debug.LogWarning($"[McpBridge] Animation duration not found for {turnAnimationName}, using default: {animationDuration}s");
            }

            // Wait for animation to complete
            yield return new WaitForSeconds(animationDuration);

            // Get the rotation after animation completes
            // The animation's root motion should have already updated the rotation
            float finalYaw = avatarRoot.rotation.eulerAngles.y;
            float rotationDifference = Mathf.Abs(Mathf.DeltaAngle(finalYaw, targetYaw));

            Debug.Log($"[McpBridge] Animation completed. Final Yaw: {finalYaw}°, Target Yaw: {targetYaw}°, Difference: {rotationDifference}°");

            // Only apply rotation adjustment if the difference is significant (> 2 degrees)
            // This allows the animation's root motion to take effect
            if (rotationDifference > 2f)
            {
                avatarRoot.rotation = targetRotation;
                Debug.Log($"[McpBridge] Avatar rotation fine-tuned to: {targetRotation}");
            }
            else
            {
                // Keep the animation's rotation result
                Debug.Log($"[McpBridge] Animation rotation is close to target, keeping animation result");
            }

            // Return to Idle state
            anim.StopAnimation(0);
            Debug.Log($"[McpBridge] Returned to Idle state");

            // Get final rotation after animation
            Quaternion finalRotation = avatarRoot.rotation;

            // Send success response
            SendSuccessResponse(messageId, new {
                rotated = true,
                yaw = targetYaw,
                pitch = targetPitch,
                roll = targetRoll,
                quaternion = new float[] { finalRotation.x, finalRotation.y, finalRotation.z, finalRotation.w },
                animation = turnAnimationName,
                duration = animationDuration,
                finalYaw = finalYaw
            });
        }

        private void HandleSetExpression(RpcBase msg, string json)
        {
            if (blend == null)
            {
                SendErrorResponse(msg.id, "BlendshapeController not found");
                return;
            }

            try
            {
                Debug.Log($"[McpBridge] Processing set_expression with raw JSON: {json}");

                // Parse expressionName and weight from JSON
                var expressionNameMatch = System.Text.RegularExpressions.Regex.Match(json, @"""expressionName""\s*:\s*""([^""]+)""");
                var weightMatch = System.Text.RegularExpressions.Regex.Match(json, @"""weight""\s*:\s*([+-]?\d*\.?\d+)");

                if (!expressionNameMatch.Success)
                {
                    SendErrorResponse(msg.id, "expressionName parameter is required");
                    return;
                }

                if (!weightMatch.Success)
                {
                    SendErrorResponse(msg.id, "weight parameter is required");
                    return;
                }

                string expressionName = expressionNameMatch.Groups[1].Value;
                float weight = float.Parse(weightMatch.Groups[1].Value);

                // VRM expressions use 0-1 range, need to convert from 0-100 if necessary
                float normalizedWeight = weight > 1f ? weight / 100f : weight;

                Debug.Log($"[McpBridge] Setting expression '{expressionName}' to weight {normalizedWeight}");

                // Create BlendPayload for BlendshapeController
                var blendPayload = new BlendPayload
                {
                    name = expressionName,
                    value = normalizedWeight * 100f // BlendshapeController expects 0-100 range
                };

                MainThreadQueue.Enqueue(() => blend.Apply(blendPayload));

                SendSuccessResponse(msg.id, new {
                    expressionName = expressionName,
                    weight = normalizedWeight,
                    applied = true
                });
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[McpBridge] Error setting expression: {e.Message}");
                SendErrorResponse(msg.id, $"Expression error: {e.Message}");
            }
        }

        private void OnVrmLoaded(GameObject loadedAvatar)
        {
            if (loadedAvatar != null)
            {
                avatarRoot = loadedAvatar.transform;
                Debug.Log($"[McpBridge] Avatar root automatically set via VrmLoader event: {loadedAvatar.name}");

                // Auto-detect and set AnimationController
                if (anim == null)
                {
                    anim = FindFirstObjectByType<AnimationController>();
                    if (anim != null)
                    {
                        Debug.Log($"[McpBridge] AnimationController automatically found and set: {anim.gameObject.name}");
                    }
                    else
                    {
                        Debug.LogWarning("[McpBridge] AnimationController not found in scene");
                    }
                }

                // Auto-detect and set BlendshapeController
                if (blend == null)
                {
                    blend = FindFirstObjectByType<BlendshapeController>();
                    if (blend != null)
                    {
                        Debug.Log($"[McpBridge] BlendshapeController automatically found and set: {blend.gameObject.name}");
                    }
                    else
                    {
                        Debug.LogWarning("[McpBridge] BlendshapeController not found in scene");
                    }
                }
            }
        }

        private void TryFindAvatarRoot()
        {
            // Try to find VRM objects in the scene
            // Look for objects with common VRM names or components
            var candidates = new string[] { "VRM1", "VrmAvatar", "Avatar" };

            foreach (var candidateName in candidates)
            {
                var candidate = GameObject.Find(candidateName);
                if (candidate != null)
                {
                    avatarRoot = candidate.transform;
                    Debug.Log($"[McpBridge] Auto-detected avatar root: {candidateName}");
                    return;
                }
            }

            // Try to find any GameObject with VRM-related components
            var allObjects = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var obj in allObjects)
            {
                // Look for objects that might be VRM roots
                if (obj.name.Contains("VRM") || obj.name.Contains("vrm") ||
                    obj.name.Contains("Avatar") || obj.name.Contains("Character"))
                {
                    // Check if this has child bones (typical VRM structure)
                    if (obj.Find("Hips") != null || obj.Find("Root") != null ||
                        obj.GetComponentInChildren<SkinnedMeshRenderer>() != null)
                    {
                        avatarRoot = obj;
                        Debug.Log($"[McpBridge] Auto-detected avatar root by structure: {obj.name}");
                        return;
                    }
                }
            }

            // Debug: List all top-level objects to help identify the default VRM
            Debug.Log("[McpBridge] Available GameObjects in scene:");
            foreach (var obj in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (obj.parent == null) // Only top-level objects
                {
                    Debug.Log($"  - {obj.name}");
                }
            }

            Debug.Log("[McpBridge] Could not auto-detect avatar root. Manual assignment may be needed.");
        }

        private void TryFindControllers()
        {
            // Auto-detect and set AnimationController
            if (anim == null)
            {
                anim = FindFirstObjectByType<AnimationController>();
                if (anim != null)
                {
                    Debug.Log($"[McpBridge] AnimationController automatically found at startup: {anim.gameObject.name}");
                }
                else
                {
                    Debug.LogWarning("[McpBridge] AnimationController not found at startup");
                }
            }

            // Auto-detect and set BlendshapeController
            if (blend == null)
            {
                blend = FindFirstObjectByType<BlendshapeController>();
                if (blend != null)
                {
                    Debug.Log($"[McpBridge] BlendshapeController automatically found at startup: {blend.gameObject.name}");
                }
                else
                {
                    Debug.LogWarning("[McpBridge] BlendshapeController not found at startup");
                }
            }

            // Auto-detect and set UserManager
            if (userManager == null)
            {
                userManager = FindFirstObjectByType<AiAvatar.Systems.UserManager>();
                if (userManager != null)
                {
                    Debug.Log($"[McpBridge] UserManager automatically found at startup: {userManager.gameObject.name}");
                }
                else
                {
                    Debug.LogWarning("[McpBridge] UserManager not found at startup");
                }
            }
        }

        // ---- Response Helpers
        private async void SendSuccessResponse(string id, object result)
        {
            if (string.IsNullOrEmpty(id)) return;
            var resultJson = JsonUtility.ToJson(result);
            var response = $"{{\"jsonrpc\":\"2.0\",\"id\":\"{id}\",\"result\":{resultJson}}}";
            await _ws.SendText(response);
        }

        private async void SendErrorResponse(string id, string message)
        {
            if (string.IsNullOrEmpty(id) || _ws?.State != WebSocketState.Open) return;
            
            try
            {
                var response = $"{{\"jsonrpc\":\"2.0\",\"id\":\"{id}\",\"error\":{{\"code\":-32000,\"message\":\"{message}\"}}}}";
                await _ws.SendText(response);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[McpBridge] Failed to send error response: {ex.Message}");
            }
        }

        // ---- State Push & Reply
        private async void ReplyState(string id)
        {
            if (string.IsNullOrEmpty(id) || _ws?.State != WebSocketState.Open) return;
            
            try
            {
                var state = BuildStatePayload();
                var stateJson = JsonUtility.ToJson(state);
                var jsonResp = $"{{\"jsonrpc\":\"2.0\",\"id\":\"{id}\",\"result\":{stateJson}}}";
                Debug.Log($"[McpBridge] Sending state reply: {jsonResp}");
                await _ws.SendText(jsonResp);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[McpBridge] Failed to send state reply: {ex.Message}");
            }
        }

        private async void PushState()
        {
            if (_ws?.State != WebSocketState.Open) return;
            
            try
            {
                var state = BuildStatePayload();
                var push = new { jsonrpc = "2.0", method = "state_update", @params = state };
                await _ws.SendText(JsonUtility.ToJson(push));
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[McpBridge] Failed to push state: {ex.Message}");
            }
        }

        private AvatarStatePayload BuildStatePayload()
        {
            return new AvatarStatePayload
            {
                avatar_id = avatarId,
                tick = Time.frameCount,
                pose = new PoseState
                {
                    position = new float[] { 
                        avatarRoot ? avatarRoot.position.x : 0f, 
                        avatarRoot ? avatarRoot.position.y : 0f, 
                        avatarRoot ? avatarRoot.position.z : 0f 
                    },
                    rotation_q = new float[] { 
                        avatarRoot ? avatarRoot.rotation.x : 0f, 
                        avatarRoot ? avatarRoot.rotation.y : 0f, 
                        avatarRoot ? avatarRoot.rotation.z : 0f, 
                        avatarRoot ? avatarRoot.rotation.w : 1f 
                    }
                },
                anim = new AnimState
                {
                    state = GetCurrentStateName(0),
                    normalizedTime = GetCurrentNormalizedTime(0)
                },
                movement = new MovementState
                {
                    isMoving = movement ? movement.IsMoving() : false,
                    currentPosition = movement ? new float[] { 
                        movement.GetCurrentPosition().x,
                        movement.GetCurrentPosition().y,
                        movement.GetCurrentPosition().z
                    } : new float[3],
                    targetPosition = movement ? new float[] { 
                        movement.GetTargetPosition().x,
                        movement.GetTargetPosition().y,
                        movement.GetTargetPosition().z
                    } : new float[3]
                },
                hasVrmLoaded = vrmLoader ? vrmLoader.HasAvatar() : false
            };
        }

        private string GetCurrentStateName(int layer)
        {
            if (animator == null) return "";
            var st = animator.GetCurrentAnimatorStateInfo(layer);
            return st.shortNameHash.ToString();
        }

        private float GetCurrentNormalizedTime(int layer)
        {
            if (animator == null) return 0f;
            return animator.GetCurrentAnimatorStateInfo(layer).normalizedTime % 1f;
        }
    }

    // ---- Payload Classes
    [System.Serializable]
    internal class RpcBase
    {
        public string id;
        public string method;
        public string jsonrpc;
        public object @params;
    }

    [System.Serializable]
    internal class LoadVrmPayload
    {
        public string filePath;
    }

    [System.Serializable]
    internal class MoveToPayload
    {
        public string id;
        public string method;
        public float[] position;
        public string movementType;
    }

    [System.Serializable]
    public class AvatarStatePayload
    {
        public string avatar_id;
        public int tick;
        public PoseState pose;
        public AnimState anim;
        public MovementState movement;
        public bool hasVrmLoaded;
    }

    [System.Serializable]
    public class PoseState
    {
        public float[] position;
        public float[] rotation_q;
    }

    [System.Serializable]
    public class AnimState
    {
        public string state;
        public float normalizedTime;
    }

    [System.Serializable]
    public class MovementState
    {
        public bool isMoving;
        public float[] currentPosition;
        public float[] targetPosition;
    }

    [System.Serializable]
    public class VrmFileInfo
    {
        public string path;
        public string size;
        public string lastModified;
    }

    [System.Serializable]
    public class VrmListResponse
    {
        public VrmFileInfo[] vrmFiles;
    }

    [System.Serializable]
    public class AnimationListResponse
    {
        public string[] animations;
    }

    [System.Serializable]
    public class ExpressionListResponse
    {
        public string[] expressions;
    }

    [System.Serializable]
    public class UserInfoResponse
    {
        public string name;
        public float[] position;
        public float[] rotation;
        public bool is_active;
        public float distance_to_avatar;
        public string direction_from_avatar;
        public float angle_from_avatar_forward;
        public string detailed_direction;
    }
}