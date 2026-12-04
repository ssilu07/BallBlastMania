using System.Collections.Generic;
using UnityEngine;

namespace BallBlastMania.UI
{
    /// <summary>
    /// Procedural colorful arcade UI sprite & icon factory matching the reference screenshots:
    /// - Glowing Neon-Bordered Glass Cards (amber, magenta, cyan, emerald, gold)
    /// - Glossy 3D Beveled Arcade Buttons
    /// - Custom Colorful Vector Icon Sprites: Lightning (Rapid Fire), Triple Orbs (Multi Shot),
    ///   Shield, Mega Blast Starburst, Snowflake (Freeze), Gold Star, Gold Coin, Play, Boss Emblem, Checkmark
    /// </summary>
    public static class ArcadeUISprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new();

        public static Sprite GetNeonCard(string key, Color topFill, Color botFill, Color neonBorder, int radius = 28)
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
                    if (dist > 6f) { tex.SetPixel(x, y, Color.clear); continue; }

                    // Outer soft neon glow halo
                    if (dist > 0f)
                    {
                        float halo = Mathf.Clamp01(1f - dist / 6f);
                        Color g = neonBorder;
                        g.a = halo * halo * 0.55f;
                        tex.SetPixel(x, y, g);
                        continue;
                    }

                    Color col = Color.Lerp(botFill, topFill, ny);
                    // Subtle inner neon ambient bounce near edges
                    if (dist > -14f)
                    {
                        float innerGlow = Mathf.Clamp01((dist + 14f) / 14f);
                        col = Color.Lerp(col, neonBorder, innerGlow * 0.24f);
                    }
                    // Crisp bright neon rim (3.5px)
                    if (dist > -3.8f)
                    {
                        float rim = Mathf.Clamp01((dist + 3.8f) / 2.2f);
                        col = Color.Lerp(col, Color.Lerp(neonBorder, Color.white, 0.35f), rim);
                        col.a = 1f;
                    }
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius + 8, radius + 8, radius + 8, radius + 8));
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetGlossyButton(string key, Color topColor, Color bottomColor, Color lipColor, Color rimColor)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;

            const int w = 128, h = 128, r = 30, lipH = 12;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float distOuter = RoundedRectSDF(x, y, w, h, r);
                    float alphaOuter = Mathf.Clamp01(0.5f - distOuter);
                    if (alphaOuter <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }

                    float distFace = RoundedRectSDF(x, y - lipH, w, h - lipH, r - 2);
                    bool inFace = distFace < 0f && y >= lipH;
                    Color col;
                    if (inFace)
                    {
                        float faceT = Mathf.Clamp01((float)(y - lipH) / (h - lipH - 1));
                        col = Color.Lerp(bottomColor, topColor, faceT);
                        if (faceT > 0.55f) col = Color.Lerp(col, Color.white, Mathf.SmoothStep(0.55f, 0.96f, faceT) * 0.28f);
                        if (distFace > -3.2f && faceT > 0.35f) col = Color.Lerp(col, rimColor, 0.6f);
                    }
                    else col = lipColor;

                    if (distOuter > -2.5f) col = Color.Lerp(col, rimColor, 0.4f);
                    col.a = alphaOuter;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(r + 4, r + lipH + 4, r + 4, r + 4));
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetPill(string key, Color topColor, Color bottomColor, Color borderColor)
            => GetNeonCard(key, topColor, bottomColor, borderColor, radius: 46);

        public static Sprite GetStageRibbon(string key, Color leftColor, Color rightColor, Color borderColor, Color lipColor)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;

            const int w = 128, h = 128, r = 46, lipH = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float distOuter = RoundedRectSDF(x, y, w, h, r);
                    float alphaOuter = Mathf.Clamp01(0.5f - distOuter);
                    if (alphaOuter <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }

                    float distFace = RoundedRectSDF(x, y - lipH, w, h - lipH, r - 2);
                    bool inFace = distFace < 0f && y >= lipH;
                    Color col;
                    if (inFace)
                    {
                        col = Color.Lerp(leftColor, rightColor, nx);
                        if (ny > 0.6f) col = Color.Lerp(col, Color.white, 0.14f);
                        if (distFace > -3.2f) col = Color.Lerp(col, borderColor, 0.85f);
                    }
                    else
                    {
                        col = lipColor;
                    }
                    col.a = alphaOuter;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(r + 4, r + lipH + 4, r + 4, r + 4));
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetCyanStarIcon()
        {
            if (Cache.TryGetValue("Icon_CyanStar", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new(x - c.x, y - c.y);
                float ang = Mathf.Atan2(p.y, p.x) - Mathf.PI * 0.5f;
                float seg = Mathf.PI * 2f / 5f;
                float a = Mathf.Repeat(ang + seg * 0.5f, seg) - seg * 0.5f;
                float starR = Mathf.Lerp(27f, 11.5f, Mathf.Abs(a) / (seg * 0.5f));
                float d = p.magnitude;
                if (d > starR + 3.5f) { tex.SetPixel(x, y, Color.clear); continue; }
                Color fill = Color.Lerp(new Color(0f, 0.72f, 1f), new Color(0.28f, 0.96f, 1f), (float)y / s);
                Color ink = new(0.03f, 0.04f, 0.10f, 1f);
                Color col = d > starR - 2.2f ? ink : fill;
                col.a = Mathf.Clamp01((starR + 3.5f - d) * 0.9f);
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return Cache["Icon_CyanStar"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GetStarIcon()
        {
            if (Cache.TryGetValue("Icon_Star", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new(x - c.x, y - c.y);
                float ang = Mathf.Atan2(p.y, p.x) - Mathf.PI * 0.5f;
                float seg = Mathf.PI * 2f / 5f;
                float a = Mathf.Repeat(ang + seg * 0.5f, seg) - seg * 0.5f;
                float starR = Mathf.Lerp(27f, 11.5f, Mathf.Abs(a) / (seg * 0.5f));
                float alpha = Mathf.Clamp01((starR - p.magnitude) * 0.9f);
                Color col = Color.Lerp(new Color(1f, 0.62f, 0.04f), new Color(1f, 0.95f, 0.35f), (float)y / s);
                col.a = alpha;
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return Cache["Icon_Star"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GetCoinIcon()
        {
            if (Cache.TryGetValue("Icon_Coin", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                if (d > 28f) { tex.SetPixel(x, y, Color.clear); continue; }
                Color col = d > 22f ? new Color(0.95f, 0.58f, 0.02f) : Color.Lerp(new Color(0.98f, 0.72f, 0.06f), new Color(1f, 0.96f, 0.45f), (float)y / s);
                if (d < 16f && d > 13.5f) col = Color.Lerp(col, Color.white, 0.5f);
                col.a = Mathf.Clamp01(28f - d);
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return Cache["Icon_Coin"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GetPlayIcon()
        {
            if (Cache.TryGetValue("Icon_Play", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float nx = (x - 16f) / 36f;
                float ny = Mathf.Abs(y - 32f) / 22f;
                tex.SetPixel(x, y, (nx >= 0f && nx <= 1f && ny <= (1f - nx)) ? Color.white : Color.clear);
            }
            tex.Apply();
            return Cache["Icon_Play"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GetLightningIcon()
        {
            if (Cache.TryGetValue("Icon_Bolt", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float nx = x / 64f, ny = y / 64f;
                bool topTri = ny >= 0.44f && ny <= 0.92f && nx >= (0.56f - (ny - 0.44f) * 0.65f) && nx <= (0.64f - (ny - 0.44f) * 0.15f);
                bool botTri = ny >= 0.08f && ny <= 0.56f && nx >= (0.36f + (0.56f - ny) * 0.15f) && nx <= (0.68f - (0.56f - ny) * 0.65f);
                if (topTri || botTri)
                    tex.SetPixel(x, y, Color.Lerp(new Color(1f, 0.55f, 0.02f), new Color(1f, 0.96f, 0.45f), ny));
                else tex.SetPixel(x, y, Color.clear);
            }
            tex.Apply();
            return Cache["Icon_Bolt"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GetShieldIcon()
        {
            if (Cache.TryGetValue("Icon_Shield", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float nx = (x - 32f) / 24f;
                float ny = (y - 32f) / 26f;
                float maxW = ny > 0.1f ? 0.92f : Mathf.Lerp(0.0f, 0.92f, Mathf.Clamp01((ny + 1.0f) / 1.1f));
                bool inside = ny >= -0.96f && ny <= 0.88f && Mathf.Abs(nx) <= maxW;
                if (!inside) { tex.SetPixel(x, y, Color.clear); continue; }
                bool border = Mathf.Abs(nx) > maxW - 0.18f || ny > 0.72f || ny < -0.78f;
                Color col = border ? new Color(0.70f, 0.96f, 1f) : Color.Lerp(new Color(0.02f, 0.48f, 0.95f), new Color(0.16f, 0.92f, 1f), (ny + 1f) * 0.5f);
                if (nx > 0f && !border) col = Color.Lerp(col, new Color(0.02f, 0.30f, 0.72f), 0.25f);
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return Cache["Icon_Shield"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GetTripleShotIcon()
        {
            if (Cache.TryGetValue("Icon_Triple", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2[] orbs = { new(32, 46), new(16, 36), new(48, 36) };
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Color col = Color.clear;
                // 3 glowing magenta-purple orbs + trails
                foreach (var o in orbs)
                {
                    float d = Vector2.Distance(new Vector2(x, y), o);
                    if (d < 9.5f)
                    {
                        col = Color.Lerp(new Color(0.75f, 0.20f, 1f), Color.white, Mathf.Clamp01(1f - d / 9.5f));
                        col.a = Mathf.Clamp01(9.5f - d);
                    }
                    else if (y < o.y && y > 10 && Mathf.Abs(x - Mathf.Lerp(32f, o.x, (y - 10f) / (o.y - 10f))) < 2.6f)
                    {
                        col = new Color(0.85f, 0.45f, 1f, Mathf.Clamp01((y - 10f) / 28f));
                    }
                }
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return Cache["Icon_Triple"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GetMegaBlastIcon()
        {
            if (Cache.TryGetValue("Icon_Blast", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new(32, 32);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new(x - c.x, y - c.y);
                float ang = Mathf.Atan2(p.y, p.x);
                float seg = Mathf.PI * 2f / 8f;
                float a = Mathf.Repeat(ang + seg * 0.5f, seg) - seg * 0.5f;
                float rMax = Mathf.Lerp(28f, 12f, Mathf.Abs(a) / (seg * 0.5f));
                float d = p.magnitude;
                if (d > rMax) { tex.SetPixel(x, y, Color.clear); continue; }
                Color col = d < 10f ? Color.white : Color.Lerp(new Color(1f, 0.90f, 0.20f), new Color(1f, 0.28f, 0.05f), d / rMax);
                col.a = Mathf.Clamp01(rMax - d);
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return Cache["Icon_Blast"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GetCyanBoltIcon()
        {
            if (Cache.TryGetValue("Icon_CyanBolt", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color ink = new(0.03f, 0.04f, 0.10f, 1f);
            bool IsBolt(float px, float py, float pad)
            {
                float nx = px / 64f, ny = py / 64f;
                bool top = ny >= 0.43f - pad && ny <= 0.92f + pad && nx >= (0.56f - (ny - 0.44f) * 0.65f) - pad && nx <= (0.64f - (ny - 0.44f) * 0.15f) + pad;
                bool bot = ny >= 0.08f - pad && ny <= 0.57f + pad && nx >= (0.36f + (0.56f - ny) * 0.15f) - pad && nx <= (0.68f - (0.56f - ny) * 0.65f) + pad;
                return top || bot;
            }
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                if (IsBolt(x, y, 0f))
                    tex.SetPixel(x, y, Color.Lerp(new Color(0f, 0.72f, 1f), new Color(0.28f, 0.96f, 1f), y / 64f));
                else if (IsBolt(x, y, 0.042f))
                    tex.SetPixel(x, y, ink);
                else
                    tex.SetPixel(x, y, Color.clear);
            }
            tex.Apply();
            return Cache["Icon_CyanBolt"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GetCoralBlastIcon()
        {
            if (Cache.TryGetValue("Icon_CoralBlast", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new(32, 32);
            Color ink = new(0.03f, 0.04f, 0.10f, 1f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new(x - c.x, y - c.y);
                float ang = Mathf.Atan2(p.y, p.x);
                float seg = Mathf.PI * 2f / 8f;
                float a = Mathf.Repeat(ang + seg * 0.5f, seg) - seg * 0.5f;
                float rMax = Mathf.Lerp(26f, 12.5f, Mathf.Abs(a) / (seg * 0.5f));
                float d = p.magnitude;
                if (d > rMax + 3.2f) { tex.SetPixel(x, y, Color.clear); continue; }
                Color fill = Color.Lerp(new Color(0.95f, 0.12f, 0.36f), new Color(1f, 0.36f, 0.52f), (float)y / s);
                Color col = d > rMax - 1.5f ? ink : fill;
                col.a = Mathf.Clamp01(rMax + 3.2f - d);
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return Cache["Icon_CoralBlast"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite GetCheckIcon()
        {
            if (Cache.TryGetValue("Icon_Check", out var e) && e != null) return e;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32));
                if (d > 28f) { tex.SetPixel(x, y, Color.clear); continue; }
                // Green circle with white checkmark
                bool leg1 = x >= 16 && x <= 28 && Mathf.Abs((y - 20f) - (28f - x) * 1.1f) < 3.8f;
                bool leg2 = x >= 27 && x <= 48 && Mathf.Abs((y - 20f) - (x - 27f) * 1.15f) < 3.8f;
                Color col = (leg1 || leg2) ? Color.white : new Color(0.10f, 0.85f, 0.42f);
                col.a = Mathf.Clamp01(28f - d);
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return Cache["Icon_Check"] = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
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
