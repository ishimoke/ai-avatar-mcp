using System.Collections;
using UnityEngine;
using AiAvatar.Avatar;

namespace AiAvatar.Testing
{
    public class VrmTester : MonoBehaviour
    {
        [Header("Test Settings")]
        [SerializeField] private bool autoLoadOnStart = true;
        [SerializeField] private string defaultVrmFile = "in3D-Kenya.vrm";
        [SerializeField] private string[] availableVrmFiles = { "in3D-Kenya.vrm", "mob-robot3a.vrm", "Rabbit.vrm" };
        
        [Header("Controls")]
        [SerializeField] private KeyCode nextVrmKey = KeyCode.N;
        [SerializeField] private KeyCode previousVrmKey = KeyCode.P;
        [SerializeField] private KeyCode unloadKey = KeyCode.U;
        
        [Header("References")]
        [SerializeField] private VrmLoader vrmLoader;
        
        private int currentVrmIndex = 0;
        
        private void Awake()
        {
            if (vrmLoader == null)
                vrmLoader = GetComponent<VrmLoader>();
                
            if (vrmLoader == null)
                vrmLoader = FindObjectOfType<VrmLoader>();
        }
        
        private void Start()
        {
            if (autoLoadOnStart && vrmLoader != null && availableVrmFiles.Length > 0)
            {
                StartCoroutine(LoadDefaultVrmDelayed());
            }
        }
        
        private IEnumerator LoadDefaultVrmDelayed()
        {
            // Wait a frame to ensure everything is initialized
            yield return null;
            
            Debug.Log($"[VrmTester] Auto-loading default VRM: {defaultVrmFile}");
            await vrmLoader.LoadVrmFromStreamingAssetsAsync(defaultVrmFile);
        }
        
        private void Update()
        {
            if (vrmLoader == null || availableVrmFiles.Length == 0) return;
            
            if (Input.GetKeyDown(nextVrmKey))
            {
                LoadNextVrm();
            }
            else if (Input.GetKeyDown(previousVrmKey))
            {
                LoadPreviousVrm();
            }
            else if (Input.GetKeyDown(unloadKey))
            {
                UnloadVrm();
            }
        }
        
        private async void LoadNextVrm()
        {
            currentVrmIndex = (currentVrmIndex + 1) % availableVrmFiles.Length;
            var fileName = availableVrmFiles[currentVrmIndex];
            Debug.Log($"[VrmTester] Loading next VRM: {fileName}");
            await vrmLoader.LoadVrmFromStreamingAssetsAsync(fileName);
        }
        
        private async void LoadPreviousVrm()
        {
            currentVrmIndex = (currentVrmIndex - 1 + availableVrmFiles.Length) % availableVrmFiles.Length;
            var fileName = availableVrmFiles[currentVrmIndex];
            Debug.Log($"[VrmTester] Loading previous VRM: {fileName}");
            await vrmLoader.LoadVrmFromStreamingAssetsAsync(fileName);
        }
        
        private void UnloadVrm()
        {
            Debug.Log("[VrmTester] Unloading current VRM");
            vrmLoader.UnloadCurrentAvatar();
        }
        
        private void OnGUI()
        {
            if (vrmLoader == null) return;
            
            GUILayout.BeginArea(new Rect(10, 10, 300, 200));
            GUILayout.Label("VRM Tester Controls:", GUI.skin.box);
            GUILayout.Label($"Current: {(vrmLoader.HasAvatar() ? availableVrmFiles[currentVrmIndex] : "None")}");
            GUILayout.Label($"Press '{nextVrmKey}' for Next VRM");
            GUILayout.Label($"Press '{previousVrmKey}' for Previous VRM");
            GUILayout.Label($"Press '{unloadKey}' to Unload");
            GUILayout.EndArea();
        }
    }
}