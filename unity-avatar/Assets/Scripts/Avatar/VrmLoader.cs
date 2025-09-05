using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UniVRM10;

namespace AiAvatar.Avatar
{
    public class VrmLoader : MonoBehaviour
    {
        [Header("VRM Settings")]
        public string defaultVrmPath = "StreamingAssets/Models/";
        
        [Header("Runtime References")]
        public Transform avatarParent;
        
        public event Action<GameObject> OnAvatarLoaded;
        public event Action<string> OnLoadError;
        
        private GameObject currentAvatar;
        private CancellationTokenSource cancellationTokenSource;
        
        private void Awake()
        {
            if (avatarParent == null)
                avatarParent = transform;
        }
        
        private void OnDestroy()
        {
            cancellationTokenSource?.Cancel();
            cancellationTokenSource?.Dispose();
        }
        
        public async Task<GameObject> LoadVrmAsync(string filePath)
        {
            try
            {
                cancellationTokenSource?.Cancel();
                cancellationTokenSource = new CancellationTokenSource();
                
                if (!File.Exists(filePath))
                {
                    var error = $"VRM file not found: {filePath}";
                    Debug.LogError(error);
                    OnLoadError?.Invoke(error);
                    return null;
                }
                
                Debug.Log($"Loading VRM from: {filePath}");
                
                var bytes = await File.ReadAllBytesAsync(filePath, cancellationTokenSource.Token);
                
                if (cancellationTokenSource.Token.IsCancellationRequested)
                    return null;
                
                var vrm10Instance = await Vrm10.LoadBytesAsync(
                    bytes,
                    canLoadVrm0X: true,
                    controlRig: true,
                    showMeshes: true,
                    awaitCaller: new RuntimeOnlyAwaitCaller(),
                    ct: cancellationTokenSource.Token
                );
                
                if (cancellationTokenSource.Token.IsCancellationRequested)
                {
                    if (vrm10Instance != null && vrm10Instance.gameObject != null)
                        DestroyImmediate(vrm10Instance.gameObject);
                    return null;
                }
                
                if (vrm10Instance?.gameObject == null)
                {
                    var error = "Failed to create VRM instance";
                    Debug.LogError(error);
                    OnLoadError?.Invoke(error);
                    return null;
                }
                
                // Clean up previous avatar
                if (currentAvatar != null)
                {
                    DestroyImmediate(currentAvatar);
                }
                
                // Setup new avatar
                var avatarGameObject = vrm10Instance.gameObject;
                avatarGameObject.transform.SetParent(avatarParent, false);
                avatarGameObject.transform.localPosition = Vector3.zero;
                avatarGameObject.transform.localRotation = Quaternion.identity;
                
                currentAvatar = avatarGameObject;
                
                Debug.Log($"VRM loaded successfully: {avatarGameObject.name}");
                OnAvatarLoaded?.Invoke(avatarGameObject);
                
                return avatarGameObject;
            }
            catch (OperationCanceledException)
            {
                Debug.Log("VRM loading was cancelled");
                return null;
            }
            catch (Exception ex)
            {
                var error = $"Failed to load VRM: {ex.Message}";
                Debug.LogError(error);
                OnLoadError?.Invoke(error);
                return null;
            }
        }
        
        public async Task<GameObject> LoadVrmFromStreamingAssetsAsync(string fileName)
        {
            var filePath = Path.Combine(Application.streamingAssetsPath, defaultVrmPath, fileName);
            return await LoadVrmAsync(filePath);
        }
        
        public void UnloadCurrentAvatar()
        {
            if (currentAvatar != null)
            {
                DestroyImmediate(currentAvatar);
                currentAvatar = null;
                Debug.Log("Avatar unloaded");
            }
        }
        
        public GameObject GetCurrentAvatar()
        {
            return currentAvatar;
        }
        
        public bool HasAvatar()
        {
            return currentAvatar != null;
        }
    }
}