using UnityEngine;
using System.IO;

namespace AiAvatar.Environment
{
    /// <summary>
    /// Displays poster images on a plane surface.
    /// Supports both internal project files and external file paths.
    /// </summary>
    public class PosterDisplay : MonoBehaviour
    {
        [Header("Poster Settings")]
        [SerializeField] private string imagePath = "";
        [SerializeField] private bool useExternalPath = false;
        [SerializeField] private Color backgroundColor = Color.white;

        [Header("Board Dimensions")]
        [SerializeField] private float boardWidth = 0.384f; // 384cm in meters
        [SerializeField] private float boardHeight = 0.216f; // 216cm in meters

        private Material posterMaterial;
        private Renderer planeRenderer;

        private void OnEnable()
        {
            InitializeDisplay();
        }

        private void InitializeDisplay()
        {
            // Get or create material
            if (posterMaterial == null)
            {
                planeRenderer = GetComponent<Renderer>();
                if (planeRenderer == null)
                {
                    Debug.LogError("[PosterDisplay] No Renderer found on this object");
                    return;
                }

                posterMaterial = planeRenderer.sharedMaterial;
            }

            // Set board scale
            transform.localScale = new Vector3(boardWidth, 1, boardHeight);

            // Load and apply texture if path is specified
            if (!string.IsNullOrEmpty(imagePath))
            {
                LoadPosterImage();
            }
        }

        private void LoadPosterImage()
        {
            Texture2D texture = null;

            if (useExternalPath)
            {
                // Load from external file path
                if (File.Exists(imagePath))
                {
                    byte[] fileData = File.ReadAllBytes(imagePath);
                    texture = new Texture2D(2, 2);
                    texture.LoadImage(fileData);
                    Debug.Log($"[PosterDisplay] Loaded external image: {imagePath}");
                }
                else
                {
                    Debug.LogError($"[PosterDisplay] External file not found: {imagePath}");
                    return;
                }
            }
            else
            {
                // Load from project assets
                texture = Resources.Load<Texture2D>(imagePath);
                if (texture == null)
                {
                    // Try alternative path without Resources folder
                    string assetsPath = Path.Combine("Assets", imagePath);
                    texture = Resources.Load<Texture2D>(imagePath.Replace("Assets/", "").Replace(".png", ""));
                }

                if (texture != null)
                {
                    Debug.Log($"[PosterDisplay] Loaded project image: {imagePath}");
                }
                else
                {
                    Debug.LogError($"[PosterDisplay] Project image not found: {imagePath}");
                    return;
                }
            }

            if (texture != null)
            {
                posterMaterial.mainTexture = texture;
                posterMaterial.color = Color.white; // Ensure material is visible
            }
        }

        /// <summary>
        /// Update poster image at runtime
        /// </summary>
        public void SetPosterImage(string path, bool isExternalPath = false)
        {
            imagePath = path;
            useExternalPath = isExternalPath;
            LoadPosterImage();
        }

        /// <summary>
        /// Clear poster display
        /// </summary>
        public void ClearPoster()
        {
            if (posterMaterial != null)
            {
                posterMaterial.mainTexture = null;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Auto-update in editor when parameters change
            if (Application.isEditor && !Application.isPlaying)
            {
                InitializeDisplay();
            }
        }
#endif
    }
}
