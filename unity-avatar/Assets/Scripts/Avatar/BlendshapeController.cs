using UnityEngine;
using Avatar.Network.JsonRpc;
using UniVRM10;
using System.Collections.Generic;

namespace AiAvatar.Avatar {
    public class BlendshapeController : MonoBehaviour {
        [SerializeField] SkinnedMeshRenderer skinnedRenderer;
        [SerializeField] VrmLoader vrmLoader;
        
        private Vrm10Instance vrm10Instance;
        private Vrm10RuntimeExpression runtimeExpression;
        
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
            if (vrm10Instance?.Runtime?.Expression != null)
            {
                runtimeExpression = vrm10Instance.Runtime.Expression;
            }
            
            // Fallback to traditional blendshape if no VRM expression controller
            if (skinnedRenderer == null)
            {
                skinnedRenderer = avatarGameObject.GetComponentInChildren<SkinnedMeshRenderer>();
            }
        }
        
        public void Apply(BlendPayload blend) {
            // Try VRM expression first
            if (runtimeExpression != null)
            {
                ApplyVrmExpression(blend);
            }
            // Fallback to traditional blendshape
            else if (skinnedRenderer != null)
            {
                ApplyTraditionalBlendshape(blend);
            }
        }
        
        private void ApplyVrmExpression(BlendPayload blend)
        {
            // Map common expression names to VRM expressions
            var expressionKey = GetVrmExpressionKey(blend.name);
            if (expressionKey.HasValue)
            {
                // VRM SetWeight expects 0-1 range, blend.value is 0-100
                float normalizedWeight = blend.value / 100f;
                runtimeExpression.SetWeight(expressionKey.Value, normalizedWeight);
            }
            else
            {
                Debug.LogWarning($"Unknown VRM expression: {blend.name}");
            }
        }
        
        private void ApplyTraditionalBlendshape(BlendPayload blend)
        {
            int blendIndex = skinnedRenderer.sharedMesh.GetBlendShapeIndex(blend.name);
            if (blendIndex >= 0) {
                skinnedRenderer.SetBlendShapeWeight(blendIndex, blend.value);
            }
        }
        
        private ExpressionKey? GetVrmExpressionKey(string expressionName)
        {
            switch (expressionName.ToLower())
            {
                case "happy": return ExpressionKey.Happy;
                case "angry": return ExpressionKey.Angry;
                case "sad": return ExpressionKey.Sad;
                case "relaxed": return ExpressionKey.Relaxed;
                case "surprised": return ExpressionKey.Surprised;
                case "aa": return ExpressionKey.Aa;
                case "ih": return ExpressionKey.Ih;
                case "ou": return ExpressionKey.Ou;
                case "ee": return ExpressionKey.Ee;
                case "oh": return ExpressionKey.Oh;
                case "blink": return ExpressionKey.Blink;
                case "blinklist": return ExpressionKey.BlinkLeft;
                case "blinkright": return ExpressionKey.BlinkRight;
                case "lookdown": return ExpressionKey.LookDown;
                case "lookup": return ExpressionKey.LookUp;
                case "lookleft": return ExpressionKey.LookLeft;
                case "lookright": return ExpressionKey.LookRight;
                default:
                    // Try to find custom expression
                    if (vrm10Instance?.Vrm?.Expression?.Clips != null)
                    {
                        foreach (var clip in vrm10Instance.Vrm.Expression.Clips)
                        {
                            if (clip.Clip.name.Equals(expressionName, System.StringComparison.OrdinalIgnoreCase))
                            {
                                return ExpressionKey.CreateCustom(clip.Clip.name);
                            }
                        }
                    }
                    return null;
            }
        }
        
        public List<string> GetAvailableExpressions()
        {
            var expressions = new List<string>();
            
            if (vrm10Instance?.Vrm?.Expression != null)
            {
                // Add preset expressions
                expressions.AddRange(new[] { "happy", "angry", "sad", "relaxed", "surprised", 
                                           "aa", "ih", "ou", "ee", "oh", 
                                           "blink", "blinklist", "blinkright",
                                           "lookdown", "lookup", "lookleft", "lookright" });
                
                // Add custom expressions
                foreach (var clip in vrm10Instance.Vrm.Expression.Clips)
                {
                    if (!expressions.Contains(clip.Clip.name))
                    {
                        expressions.Add(clip.Clip.name);
                    }
                }
            }
            else if (skinnedRenderer != null && skinnedRenderer.sharedMesh != null)
            {
                // Add traditional blendshapes
                for (int i = 0; i < skinnedRenderer.sharedMesh.blendShapeCount; i++)
                {
                    expressions.Add(skinnedRenderer.sharedMesh.GetBlendShapeName(i));
                }
            }
            
            return expressions;
        }
    }
}
