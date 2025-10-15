using UnityEngine;
using UnityEditor;
using System.IO;

namespace AiAvatar.Editor
{
    /// <summary>
    /// Editor utility to generate checkerboard pattern texture for ground visualization.
    /// </summary>
    public class CheckerboardTextureGenerator : EditorWindow
    {
        private int textureSize = 512;
        private int checkerSize = 256; // 256 = half of 512, creates 2x2 checkerboard
        private Color lightColor = new Color(0.7f, 0.7f, 0.7f); // Light gray
        private Color darkColor = new Color(0.5f, 0.5f, 0.5f); // Dark gray

        [MenuItem("Tools/Generate Checkerboard Texture")]
        public static void ShowWindow()
        {
            GetWindow<CheckerboardTextureGenerator>("Checkerboard Generator");
        }

        private void OnGUI()
        {
            GUILayout.Label("Checkerboard Texture Generator", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            textureSize = EditorGUILayout.IntField("Texture Size", textureSize);
            checkerSize = EditorGUILayout.IntField("Checker Size", checkerSize);

            EditorGUILayout.Space();
            lightColor = EditorGUILayout.ColorField("Light Color", lightColor);
            darkColor = EditorGUILayout.ColorField("Dark Color", darkColor);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "This will generate a checkerboard texture and save it to Assets/Textures/CheckerboardTexture.png",
                MessageType.Info
            );

            EditorGUILayout.Space();
            if (GUILayout.Button("Generate Texture", GUILayout.Height(30)))
            {
                GenerateCheckerboardTexture();
            }
        }

        private void GenerateCheckerboardTexture()
        {
            // Create texture
            Texture2D texture = new Texture2D(textureSize, textureSize);

            // Fill with checkerboard pattern
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    // Determine if this pixel is in a light or dark checker
                    bool isLight = ((x / checkerSize) + (y / checkerSize)) % 2 == 0;
                    texture.SetPixel(x, y, isLight ? lightColor : darkColor);
                }
            }

            texture.Apply();

            // Save to file
            string directoryPath = "Assets/Textures";
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            string filePath = Path.Combine(directoryPath, "CheckerboardTexture.png");
            byte[] bytes = texture.EncodeToPNG();
            File.WriteAllBytes(filePath, bytes);

            // Cleanup
            DestroyImmediate(texture);

            // Refresh AssetDatabase
            AssetDatabase.Refresh();

            Debug.Log($"Checkerboard texture generated at: {filePath}");
            EditorUtility.DisplayDialog("Success", $"Checkerboard texture saved to:\n{filePath}", "OK");
        }
    }
}
