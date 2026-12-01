using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Creates URP-safe PBR Lit and HDR Emissive materials using GraphicsSettings.currentRenderPipeline.defaultMaterial
    /// so materials never render pink under URP.
    /// </summary>
    public static class MaterialLibrary
    {
        private static Material _baseLit;
        private static readonly Dictionary<string, Material> Cache = new();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public static void SetBaseLitMaterial(Material mat)
        {
            if (mat != null) _baseLit = mat;
        }

        private static Material GetBaseLit()
        {
            if (_baseLit != null) return _baseLit;

            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null && rp.defaultMaterial != null)
            {
                _baseLit = rp.defaultMaterial;
                return _baseLit;
            }

            Shader s = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Standard");
            if (s != null)
            {
                _baseLit = new Material(s);
                return _baseLit;
            }

            // Guaranteed runtime fallback from a temporary primitive renderer
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var mr = tmp.GetComponent<MeshRenderer>();
            _baseLit = mr != null && mr.sharedMaterial != null ? new Material(mr.sharedMaterial) : null;
            Object.Destroy(tmp);
            return _baseLit;
        }

        public static Material CreateLit(Color baseColor, float metallic = 0.25f, float smoothness = 0.72f, Color? emission = null, float emissionIntensity = 0f)
        {
            var mat = new Material(GetBaseLit());
            ApplyProps(mat, baseColor, metallic, smoothness, emission, emissionIntensity);
            return mat;
        }

        public static Material GetCachedLit(string key, Color baseColor, float metallic = 0.25f, float smoothness = 0.72f, Color? emission = null, float emissionIntensity = 0f)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var mat = CreateLit(baseColor, metallic, smoothness, emission, emissionIntensity);
            Cache[key] = mat;
            return mat;
        }

        public static Material CreateTransparentGlow(Color color, float alpha = 0.28f, float emissionIntensity = 1.6f)
        {
            var mat = CreateLit(new Color(color.r, color.g, color.b, alpha), 0.1f, 0.9f, color, emissionIntensity);
            // Configure URP Lit transparent surface
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetFloat("_Blend", 0f);   // Alpha
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            return mat;
        }

        public static void ApplyProps(Material mat, Color baseColor, float metallic, float smoothness, Color? emission = null, float emissionIntensity = 0f)
        {
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, baseColor);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, baseColor);
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, metallic);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, smoothness);

            if (emission.HasValue && emissionIntensity > 0.001f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (mat.HasProperty(EmissionColorId))
                    mat.SetColor(EmissionColorId, emission.Value * emissionIntensity);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty(EmissionColorId))
                    mat.SetColor(EmissionColorId, Color.black);
            }
        }
    }
}
