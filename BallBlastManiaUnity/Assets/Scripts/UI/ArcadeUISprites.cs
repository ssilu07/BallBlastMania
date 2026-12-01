using System.Collections.Generic;
using UnityEngine;

namespace BallBlastMania.UI
{
    /// <summary>
    /// Generates crisp, high-resolution 9-sliced procedural UI sprites at runtime:
    /// - Glossy 3D Beveled Arcade Buttons (vertical gradient + top specular sheen + bottom 3D lip + border)
    /// - Glassmorphic Cards with luminous rim borders
    /// - Capsule Pills and glossy progress fills
    /// Zero external texture dependencies and ultra-crisp at any resolution.
    /// </summary>
    public static class ArcadeUISprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new();

        public static Sprite GetGlossyButton(string key, Color topColor, Color bottomColor, Color lipColor, Color rimColor)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;

            const int w = 128;
            const int h = 128;
            const int r = 30;
            const int lipH = 12;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1); // 0 = bottom, 1 = top
                for (int x = 0; x < w; x++)
                {
                    float distOuter = RoundedRectSDF(x, y, w, h, r);
                    float alphaOuter = Mathf.Clamp01(0.5f - distOuter);
                    if (alphaOuter <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Bottom 3D extrusion lip vs main button face
                    float distFace = RoundedRectSDF(x, y - lipH, w, h - lipH, r - 2);
                    bool inFace = distFace < 0f && y >= lipH;

                    Color col;
                    if (inFace)
                    {
                        float faceT = Mathf.Clamp01((float)(y - lipH) / (h - lipH - 1));
                        col = Color.Lerp(bottomColor, topColor, faceT);

                        // Soft glossy top specular highlight arc
                        if (faceT > 0.56f)
                        {
                            float gloss = Mathf.SmoothStep(0.56f, 0.96f, faceT) * 0.24f;
                            col = Color.Lerp(col, Color.white, gloss);
                        }

                        // Crisp inner top rim shine
                        if (distFace > -3.2f && faceT > 0.35f)
                        {
                            col = Color.Lerp(col, rimColor, 0.55f);
                        }
                    }
                    else
                    {
                        // Darker 3D bottom lip
                        col = lipColor;
                    }

                    // Crisp outer rim
                    if (distOuter > -2.5f)
                    {
                        col = Color.Lerp(col, rimColor, 0.35f);
                    }

                    col.a = alphaOuter;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(r + 4, r + lipH + 4, r + 4, r + 4));
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetGlassCard(string key, Color topColor, Color bottomColor, Color borderColor, int radius = 32)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float dist = RoundedRectSDF(x, y, size, size, radius);
                    float alphaMask = Mathf.Clamp01(0.5f - dist);
                    if (alphaMask <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col = Color.Lerp(bottomColor, topColor, ny);

                    // Subtle top glass sheen
                    if (ny > 0.72f)
                    {
                        float sheen = Mathf.SmoothStep(0.72f, 1.0f, ny) * 0.10f;
                        col = Color.Lerp(col, Color.white, sheen);
                    }

                    // Crisp luminous rim border (3px)
                    if (dist > -3.2f)
                    {
                        float borderBlend = Mathf.Clamp01((dist + 3.2f) / 1.8f);
                        col = Color.Lerp(col, borderColor, borderBlend * borderColor.a);
                        col.a = Mathf.Max(col.a, borderColor.a * borderBlend);
                    }

                    col.a *= alphaMask;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius + 4, radius + 4, radius + 4, radius + 4));
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetPill(string key, Color topColor, Color bottomColor, Color borderColor)
        {
            return GetGlassCard(key, topColor, bottomColor, borderColor, radius: 56);
        }

        public static Sprite GetStarIcon()
        {
            if (Cache.TryGetValue("Icon_Star", out var existing) && existing != null) return existing;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new(s * 0.5f, s * 0.5f);
            Color goldTop = new(1.0f, 0.88f, 0.22f);
            Color goldBot = new(0.96f, 0.62f, 0.04f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new(x - c.x, y - c.y);
                    float ang = Mathf.Atan2(p.y, p.x) - Mathf.PI * 0.5f;
                    float seg = Mathf.PI * 2f / 5f;
                    float a = Mathf.Repeat(ang + seg * 0.5f, seg) - seg * 0.5f;
                    float r = p.magnitude;
                    float starR = Mathf.Lerp(26f, 11.5f, Mathf.Abs(a) / (seg * 0.5f));
                    float alpha = Mathf.Clamp01((starR - r) * 0.85f);
                    Color col = Color.Lerp(goldBot, goldTop, (float)y / s);
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            Cache["Icon_Star"] = sp;
            return sp;
        }

        public static Sprite GetCoinIcon()
        {
            if (Cache.TryGetValue("Icon_Coin", out var existing) && existing != null) return existing;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new(s * 0.5f, s * 0.5f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d > 28f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float alpha = Mathf.Clamp01(28f - d);
                    Color col = d > 22f ? new Color(0.95f, 0.62f, 0.04f) : Color.Lerp(new Color(0.98f, 0.72f, 0.08f), new Color(1.0f, 0.94f, 0.42f), (float)y / s);
                    if (d < 16f && d > 13.5f) col = Color.Lerp(col, Color.white, 0.45f);
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            Cache["Icon_Coin"] = sp;
            return sp;
        }

        public static Sprite GetPlayIcon()
        {
            if (Cache.TryGetValue("Icon_Play", out var existing) && existing != null) return existing;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - 16f) / 36f;
                    float ny = Mathf.Abs(y - 32f) / 22f;
                    bool inside = nx >= 0f && nx <= 1f && ny <= (1f - nx);
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            Cache["Icon_Play"] = sp;
            return sp;
        }

        private static float RoundedRectSDF(float x, float y, float w, float h, float r)
        {
            float cx = x - (w - 1) * 0.5f;
            float cy = y - (h - 1) * 0.5f;
            float bx = (w - 1) * 0.5f - r;
            float by = (h - 1) * 0.5f - r;
            float qx = Mathf.Abs(cx) - bx;
            float qy = Mathf.Abs(cy) - by;
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                   + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }
    }
}
