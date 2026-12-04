using System.Collections.Generic;
using UnityEngine;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Generates sculpted 3D meshes and procedural stone/metal textures matching
    /// our approved 3D Cannon Studio & 3D Stone Balls Studio designs:
    /// - Sculpted organic 3D Stone Boulder meshes (4 variations)
    /// - Smooth Lathe-turned flared 3D Cannon Barrel mesh
    /// - Jagged 3D Rock Shatter Chunk mesh
    /// - Torus rings, beveled blocks, coins, and procedural stone grain/crack Texture2Ds
    /// </summary>
    public static class ProceduralMeshFactory
    {
        private static Mesh _facetedSphere;
        private static Mesh _crystalGemMesh;
        private static Mesh[] _stoneBoulders;
        private static Mesh _latheBarrel;
        private static Mesh _shardMesh;
        private static Mesh _torusMesh;
        private static Mesh _thinRingMesh;
        private static Mesh _coinMesh;
        private static Mesh _beveledBlockMesh;
        private static Mesh _octahedronMesh;
        private static Mesh _coneMesh;
        private static Mesh _hazardSpikeMesh;
        private static Mesh _cubeMesh;
        private static Mesh _quadMesh;
        private static Mesh _cylinderMesh;
        private static Mesh _capsuleMesh;
        private static Mesh _smoothSphereMesh;
        private static Mesh _wingBladeMesh;
        private static Mesh _hexPrismMesh;
        private static Mesh _sleekRailBarrelMesh;
        private static Mesh _curvedHornMesh;

        private static readonly Dictionary<string, Texture2D> StoneTexCache = new();

        public static Mesh FacetedSphere => _facetedSphere ??= CreateIcosphere(subdivisions: 2, flatShaded: true);
        public static Mesh CrystalGemMesh => _crystalGemMesh ??= CreateIcosphere(subdivisions: 1, flatShaded: true);
        public static Mesh LatheCannonBarrel => _latheBarrel ??= CreateLatheCannonBarrel();
        public static Mesh SleekRailBarrelMesh => _sleekRailBarrelMesh ??= CreateSleekRailBarrel();
        public static Mesh WingBladeMesh => _wingBladeMesh ??= CreateWingBladeMesh();
        public static Mesh HexPrismMesh => _hexPrismMesh ??= CreateHexPrismMesh();
        public static Mesh CurvedHornMesh => _curvedHornMesh ??= CreateCurvedHornMesh();
        public static Mesh ShardMesh => _shardMesh ??= CreateRockChunkShard();
        public static Mesh TorusMesh => _torusMesh ??= CreateTorus(1.0f, 0.085f, 32, 14);
        public static Mesh ThinBevelRingMesh => _thinRingMesh ??= CreateTorus(1.0f, 0.048f, 24, 10);
        public static Mesh CoinMesh => _coinMesh ??= CreateCylinderMesh(0.24f, 0.07f, 18);
        public static Mesh BeveledBlockMesh => _beveledBlockMesh ??= CreateBeveledCube();
        public static Mesh OctahedronMesh => _octahedronMesh ??= CreateIcosphere(subdivisions: 0, flatShaded: true);
        public static Mesh ConeMesh => _coneMesh ??= CreateCone(0.5f, 1.0f, 12);
        public static Mesh HazardSpikeMesh => _hazardSpikeMesh ??= CreateHazardSpike();
        public static Mesh CubeMesh => _cubeMesh ??= CreateUnitCube();
        public static Mesh QuadMesh => _quadMesh ??= CreateUnitQuad();
        public static Mesh CylinderMesh => _cylinderMesh ??= CreateUnitCylinder(20);
        public static Mesh CapsuleMesh => _capsuleMesh ??= CreateUnitCapsule(16, 6);
        public static Mesh SmoothSphereMesh => _smoothSphereMesh ??= CreateIcosphere(subdivisions: 2, flatShaded: false);

        public static GameObject CreateMeshObject(string name, Mesh mesh, Transform parent, Material mat, Vector3 pos, Vector3 rot, Vector3 scale)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static Mesh GetPrimitiveMesh(PrimitiveType type) => type switch
        {
            PrimitiveType.Cube => CubeMesh,
            PrimitiveType.Quad => QuadMesh,
            PrimitiveType.Cylinder => CylinderMesh,
            PrimitiveType.Capsule => CapsuleMesh,
            PrimitiveType.Sphere => SmoothSphereMesh,
            _ => CubeMesh
        };

        public static Mesh GetStoneBoulder(int variant)
        {
            if (_stoneBoulders == null)
            {
                _stoneBoulders = new[]
                {
                    CreateSculptedStone(1.4f, 0.075f, 3),
                    CreateSculptedStone(3.2f, 0.090f, 3),
                    CreateSculptedStone(5.1f, 0.095f, 3),
                    CreateSculptedStone(7.7f, 0.105f, 3)
                };
            }
            return _stoneBoulders[Mathf.Abs(variant) % _stoneBoulders.Length];
        }

        public static Texture2D GetStoneTexture(string key, Color baseColor, Color darkColor, Color crackColor, bool glowingCracks, string pattern = "stone")
        {
            if (StoneTexCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color[size * size];

            var rng = new System.Random(key.GetHashCode());

            if (pattern == "crystal")
            {
                // Luminous crystalline gradient with sharp diagonal facets
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float f = Mathf.Abs(Mathf.Sin(x * 0.055f + y * 0.042f) * Mathf.Cos(y * 0.06f - x * 0.03f));
                        Color c = Color.Lerp(darkColor, baseColor, 0.45f + f * 0.55f);
                        if (f > 0.72f) c = Color.Lerp(c, Color.white, 0.22f);
                        pixels[y * size + x] = c;
                    }
                }
            }
            else if (pattern == "frost")
            {
                // Glacial ice striations & frosty pale patches
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float streak = 0.5f + 0.5f * Mathf.Sin(x * 0.07f + Mathf.Sin(y * 0.09f) * 2.2f);
                        Color c = Color.Lerp(darkColor, baseColor, 0.48f + streak * 0.52f);
                        if (streak > 0.85f) c = Color.Lerp(c, Color.white, 0.28f);
                        pixels[y * size + x] = c;
                    }
                }
            }
            else
            {
                // Base fill + mineral grain
                for (int i = 0; i < pixels.Length; i++)
                {
                    float n = (float)rng.NextDouble();
                    Color c = Color.Lerp(darkColor, baseColor, 0.58f + n * 0.42f);
                    if (n > 0.92f) c = Color.Lerp(c, Color.white, 0.14f);
                    pixels[i] = c;
                }

                // Mottled rock mineral patches
                for (int p = 0; p < 140; p++)
                {
                    int cx = rng.Next(size);
                    int cy = rng.Next(size);
                    int rad = rng.Next(5, 18);
                    bool isDark = rng.NextDouble() > 0.42;
                    Color patchCol = isDark ? darkColor : Color.Lerp(baseColor, Color.white, 0.18f);
                    float alpha = isDark ? 0.24f : 0.15f;

                    for (int dy = -rad; dy <= rad; dy++)
                    {
                        int py = (cy + dy + size) % size;
                        for (int dx = -rad; dx <= rad; dx++)
                        {
                            if (dx * dx + dy * dy > rad * rad) continue;
                            int px = (cx + dx + size) % size;
                            int idx = py * size + px;
                            pixels[idx] = Color.Lerp(pixels[idx], patchCol, alpha);
                        }
                    }
                }
            }

            // Carved stone cracks / glowing fissures
            int crackCount = glowingCracks ? 12 : 8;
            for (int c = 0; c < crackCount; c++)
            {
                float x = (float)rng.NextDouble() * size;
                float y = (float)rng.NextDouble() * size;
                for (int s = 0; s < 5; s++)
                {
                    float nx = x + (float)(rng.NextDouble() - 0.5) * 48f;
                    float ny = y + (float)(rng.NextDouble() - 0.5) * 48f;
                    DrawLine(pixels, size, x, y, nx, ny, glowingCracks ? crackColor : Color.Lerp(darkColor, Color.black, 0.55f), glowingCracks ? 2 : 1);
                    x = nx; y = ny;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            StoneTexCache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Ultra-clean glossy arcade ball texture with 3 crisp progressive breakage crack stages:
        /// stage 0 = pristine smooth candy/gem gradient,
        /// stage 1 = crisp hairline impact cracks (<70% HP),
        /// stage 2 = deep branching shatter fissures (<35% HP).
        /// </summary>
        public static Texture2D GetCleanCrackTexture(Color baseColor, int crackStage, bool glowCracks = false)
        {
            crackStage = Mathf.Clamp(crackStage, 0, 2);
            string key = $"CleanBall_{ColorUtility.ToHtmlStringRGB(baseColor)}_S{crackStage}_{(glowCracks ? "G" : "N")}";
            if (StoneTexCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color[size * size];

            Color lightTop = Color.Lerp(baseColor, Color.white, 0.24f);
            Color deepBot  = Color.Lerp(baseColor, Color.black, 0.22f);

            // Smooth, spotless studio gradient (zero muddy noise!)
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                Color rowCol = ny > 0.5f
                    ? Color.Lerp(baseColor, lightTop, (ny - 0.5f) * 2f)
                    : Color.Lerp(deepBot, baseColor, ny * 2f);
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = rowCol;
            }

            if (crackStage >= 1)
            {
                var rng = new System.Random(1337 + crackStage * 97);
                Color crackDark = glowCracks
                    ? Color.Lerp(baseColor, Color.white, 0.85f)
                    : Color.Lerp(baseColor, new Color(0.05f, 0.06f, 0.10f), 0.72f);
                Color crackRim = Color.Lerp(baseColor, Color.white, 0.52f);

                int branches = crackStage == 1 ? 5 : 12;
                int segsPerBranch = crackStage == 1 ? 4 : 6;
                int thick = crackStage == 1 ? 1 : 2;

                for (int b = 0; b < branches; b++)
                {
                    float x = (float)rng.NextDouble() * size;
                    float y = (float)rng.NextDouble() * size;
                    float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                    for (int s = 0; s < segsPerBranch; s++)
                    {
                        angle += (float)(rng.NextDouble() - 0.5) * 1.15f;
                        float len = 18f + (float)rng.NextDouble() * 26f;
                        float nx = x + Mathf.Cos(angle) * len;
                        float ny = y + Mathf.Sin(angle) * len;
                        // Subtle bright bevel edge beside the dark crack for crisp 3D depth
                        DrawLine(pixels, size, x + 2f, y + 2f, nx + 2f, ny + 2f, crackRim, 1);
                        DrawLine(pixels, size, x, y, nx, ny, crackDark, thick);
                        x = nx; y = ny;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            StoneTexCache[key] = tex;
            return tex;
        }

        private static void DrawLine(Color[] pixels, int size, float x0, float y0, float x1, float y1, Color col, int thickness)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1))));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                int px = ((Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)) % size) + size) % size;
                int py = ((Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)) % size) + size) % size;
                for (int oy = -thickness; oy <= thickness; oy++)
                {
                    int yy = (py + oy + size) % size;
                    for (int ox = -thickness; ox <= thickness; ox++)
                    {
                        int xx = (px + ox + size) % size;
                        pixels[yy * size + xx] = col;
                    }
                }
            }
        }

        private static Mesh CreateSculptedStone(float seed, float roughnessAmp, int subdivisions)
        {
            var baseMesh = CreateIcosphere(subdivisions, flatShaded: true);
            var verts = baseMesh.vertices;
            var uvs = new Vector2[verts.Length];

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 n = verts[i].normalized;
                float f1 = Mathf.Sin(n.x * 3.1f + seed) * Mathf.Cos(n.y * 2.9f - seed * 0.7f) * Mathf.Sin(n.z * 3.3f + seed * 1.3f);
                float f2 = Mathf.Sin(n.x * 6.4f - seed * 1.2f) * Mathf.Sin(n.y * 5.8f + seed) * Mathf.Cos(n.z * 6.1f);
                float ridge = 1.0f - Mathf.Abs(Mathf.Sin(n.x * 4.2f + n.y * 3.6f + seed));
                float disp = (f1 * 0.55f + f2 * 0.22f + (ridge - 0.5f) * 0.28f) * roughnessAmp;
                verts[i] = n * (1.0f + disp);

                // Spherical UV mapping for procedural stone grain texture
                float u = 0.5f + Mathf.Atan2(n.z, n.x) / (2f * Mathf.PI);
                float v = 0.5f - Mathf.Asin(Mathf.Clamp(n.y, -1f, 1f)) / Mathf.PI;
                uvs[i] = new Vector2(u, v);
            }

            baseMesh.name = $"SculptedStone_{seed:0.0}";
            baseMesh.vertices = verts;
            baseMesh.uv = uvs;
            baseMesh.RecalculateNormals();
            baseMesh.RecalculateBounds();
            return baseMesh;
        }

        private static Mesh CreateLatheCannonBarrel()
        {
            // Exact smooth flared profile from our approved 3D Cannon Studio
            Vector2[] profile =
            {
                new(0.01f, 0.00f), new(0.42f, 0.03f), new(0.49f, 0.16f),
                new(0.47f, 0.36f), new(0.39f, 0.58f), new(0.33f, 0.84f),
                new(0.31f, 1.04f), new(0.39f, 1.14f), new(0.39f, 1.26f),
                new(0.28f, 1.28f), new(0.22f, 1.12f)
            };
            const int segs = 36;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int s = 0; s <= segs; s++)
            {
                float a = (float)s / segs * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                for (int p = 0; p < profile.Length; p++)
                {
                    verts.Add(new Vector3(profile[p].x * ca, profile[p].y, profile[p].x * sa));
                }
            }

            int stride = profile.Length;
            for (int s = 0; s < segs; s++)
            {
                for (int p = 0; p < stride - 1; p++)
                {
                    int a = s * stride + p;
                    int b = (s + 1) * stride + p;
                    int c = (s + 1) * stride + (p + 1);
                    int d = s * stride + (p + 1);
                    tris.AddRange(new[] { a, d, b, b, d, c });
                }
            }
            return BuildMesh("LatheCannonBarrel", verts, tris, flatShaded: false);
        }

        private static Mesh CreateSleekRailBarrel()
        {
            Vector2[] profile =
            {
                new(0.01f, 0.00f), new(0.46f, 0.04f), new(0.42f, 0.24f),
                new(0.32f, 0.36f), new(0.35f, 0.56f), new(0.28f, 0.72f),
                new(0.27f, 1.06f), new(0.34f, 1.18f), new(0.31f, 1.32f),
                new(0.22f, 1.34f), new(0.18f, 1.14f)
            };
            const int segs = 24;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int s = 0; s <= segs; s++)
            {
                float a = (float)s / segs * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                for (int p = 0; p < profile.Length; p++)
                    verts.Add(new Vector3(profile[p].x * ca, profile[p].y, profile[p].x * sa));
            }
            int stride = profile.Length;
            for (int s = 0; s < segs; s++)
            {
                for (int p = 0; p < stride - 1; p++)
                {
                    int a = s * stride + p;
                    int b = (s + 1) * stride + p;
                    int c = (s + 1) * stride + (p + 1);
                    int d = s * stride + (p + 1);
                    tris.AddRange(new[] { a, d, b, b, d, c });
                }
            }
            return BuildMesh("SleekRailBarrel", verts, tris, flatShaded: false);
        }

        private static Mesh CreateWingBladeMesh()
        {
            // Sculpted swept feather/blade extending outward (+X) and upward (+Y)
            var verts = new List<Vector3>
            {
                new(0.00f, -0.06f,  0.05f), // 0 root bottom front
                new(0.00f,  0.22f,  0.05f), // 1 root top front
                new(0.58f,  0.54f,  0.00f), // 2 outer tip
                new(0.32f,  0.02f,  0.00f), // 3 trailing edge
                new(0.00f, -0.06f, -0.05f), // 4 root bottom back
                new(0.00f,  0.22f, -0.05f)  // 5 root top back
            };
            var tris = new List<int>
            {
                // Front face (+Z)
                0, 1, 2,  0, 2, 3,
                // Back face (-Z)
                4, 2, 5,  4, 3, 2,
                // Root cap (-X)
                0, 4, 5,  0, 5, 1,
                // Leading top ridge
                1, 5, 2,
                // Trailing bottom ridge
                0, 3, 4
            };
            return BuildMesh("WingBlade", verts, tris, flatShaded: true);
        }

        private static Mesh CreateHexPrismMesh()
        {
            var verts = new List<Vector3>
            {
                new(0f, -0.5f, 0f), // bottom center
                new(0f,  0.65f, 0f) // pointed top tip
            };
            var tris = new List<int>();
            const int segs = 6;
            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                float r = 0.48f;
                float rTop = 0.38f;
                verts.Add(new Vector3(Mathf.Cos(a) * r, -0.5f, Mathf.Sin(a) * r));
                verts.Add(new Vector3(Mathf.Cos(a) * rTop, 0.35f, Mathf.Sin(a) * rTop));
            }
            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                int b0 = 2 + i * 2, t0 = b0 + 1, b1 = 2 + next * 2, t1 = b1 + 1;
                tris.AddRange(new[] { 0, b0, b1, b0, t0, b1, b1, t0, t1, 1, t1, t0 });
            }
            return BuildMesh("HexCrystalPrism", verts, tris, flatShaded: true);
        }

        private static Mesh CreateCurvedHornMesh()
        {
            // Tapered swept horn curving upward (+Y) and outward (+X)
            Vector3[] centers =
            {
                new(0.00f, 0.00f, 0f),
                new(0.08f, 0.22f, 0f),
                new(0.22f, 0.46f, 0f),
                new(0.18f, 0.74f, 0f),
                new(0.04f, 0.96f, 0f)
            };
            float[] radii = { 0.16f, 0.13f, 0.095f, 0.055f, 0.006f };
            const int segs = 10;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int r = 0; r < centers.Length; r++)
            {
                for (int s = 0; s <= segs; s++)
                {
                    float a = (float)s / segs * Mathf.PI * 2f;
                    verts.Add(centers[r] + new Vector3(Mathf.Cos(a) * radii[r], 0f, Mathf.Sin(a) * radii[r]));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < centers.Length - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = r * stride + (s + 1);
                    int c = (r + 1) * stride + (s + 1);
                    int d = (r + 1) * stride + s;
                    tris.AddRange(new[] { a, d, b, b, d, c });
                }
            }
            return BuildMesh("CurvedHorn", verts, tris, flatShaded: false);
        }

        private static Mesh CreateIcosphere(int subdivisions, bool flatShaded)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0).normalized, new Vector3(1, t, 0).normalized,
                new Vector3(-1, -t, 0).normalized, new Vector3(1, -t, 0).normalized,
                new Vector3(0, -1, t).normalized, new Vector3(0, 1, t).normalized,
                new Vector3(0, -1, -t).normalized, new Vector3(0, 1, -t).normalized,
                new Vector3(t, 0, -1).normalized, new Vector3(t, 0, 1).normalized,
                new Vector3(-t, 0, -1).normalized, new Vector3(-t, 0, 1).normalized
            };

            var tris = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            var midCache = new Dictionary<long, int>();
            int GetMid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                if (midCache.TryGetValue(key, out int idx)) return idx;
                Vector3 mid = (verts[a] + verts[b]).normalized;
                idx = verts.Count;
                verts.Add(mid);
                midCache[key] = idx;
                return idx;
            }

            for (int s = 0; s < subdivisions; s++)
            {
                var next = new List<int>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = GetMid(a, b);
                    int bc = GetMid(b, c);
                    int ca = GetMid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }

            return BuildMesh("FacetedSphere", verts, tris, flatShaded);
        }

        private static Mesh CreateRockChunkShard()
        {
            var verts = new List<Vector3>
            {
                new(0.05f, 0.52f, -0.04f),
                new(0.42f, 0.10f, 0.24f),
                new(-0.34f, 0.14f, 0.36f),
                new(-0.38f, -0.08f, -0.28f),
                new(0.32f, -0.10f, -0.34f),
                new(0.02f, -0.44f, 0.06f)
            };
            var tris = new List<int>
            {
                0,1,2, 0,2,3, 0,3,4, 0,4,1,
                5,2,1, 5,3,2, 5,4,3, 5,1,4
            };
            return BuildMesh("RockChunkShard", verts, tris, true);
        }

        private static Mesh CreateCone(float radius, float height, int segs)
        {
            var verts = new List<Vector3> { new(0, height * 0.5f, 0), new(0, -height * 0.5f, 0) };
            var tris = new List<int>();
            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, -height * 0.5f, Mathf.Sin(a) * radius));
            }
            for (int i = 0; i < segs; i++)
            {
                int cur = 2 + i;
                int nxt = 2 + (i + 1) % segs;
                tris.AddRange(new[] { 0, nxt, cur, 1, cur, nxt });
            }
            return BuildMesh("CrownSpike", verts, tris, true);
        }

        private static Mesh CreateHazardSpike()
        {
            // Turned flared collar spike (base radius 0.22 -> tapered tip y=1.0)
            Vector2[] profile =
            {
                new(0.24f, 0.00f), new(0.22f, 0.16f), new(0.13f, 0.36f),
                new(0.05f, 0.78f), new(0.001f, 1.00f)
            };
            const int segs = 12;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int s = 0; s <= segs; s++)
            {
                float a = (float)s / segs * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                for (int p = 0; p < profile.Length; p++)
                    verts.Add(new Vector3(profile[p].x * ca, profile[p].y, profile[p].x * sa));
            }
            int stride = profile.Length;
            for (int s = 0; s < segs; s++)
            {
                for (int p = 0; p < stride - 1; p++)
                {
                    int a = s * stride + p;
                    int b = (s + 1) * stride + p;
                    int c = (s + 1) * stride + (p + 1);
                    int d = s * stride + (p + 1);
                    tris.AddRange(new[] { a, d, b, b, d, c });
                }
            }
            return BuildMesh("HazardSpike", verts, tris, flatShaded: false);
        }

        private static Mesh CreateTorus(float majorR, float minorR, int radialSegs, int tubeSegs)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i <= radialSegs; i++)
            {
                float u = (float)i / radialSegs * Mathf.PI * 2f;
                float cu = Mathf.Cos(u), su = Mathf.Sin(u);
                for (int j = 0; j <= tubeSegs; j++)
                {
                    float v = (float)j / tubeSegs * Mathf.PI * 2f;
                    float cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                    verts.Add(new Vector3((majorR + minorR * cv) * cu, (majorR + minorR * cv) * su, minorR * sv));
                }
            }

            int stride = tubeSegs + 1;
            for (int i = 0; i < radialSegs; i++)
            {
                for (int j = 0; j < tubeSegs; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + (j + 1);
                    int d = i * stride + (j + 1);
                    tris.AddRange(new[] { a, b, d, b, c, d });
                }
            }
            return BuildMesh("TorusRing", verts, tris, false);
        }

        private static Mesh CreateCylinderMesh(float radius, float thickness, int segs)
        {
            var verts = new List<Vector3> { new(0, 0, -thickness * 0.5f), new(0, 0, thickness * 0.5f) };
            var tris = new List<int>();
            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, -thickness * 0.5f));
                verts.Add(new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, thickness * 0.5f));
            }
            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                int f0 = 2 + i * 2, b0 = f0 + 1, f1 = 2 + next * 2, b1 = f1 + 1;
                tris.AddRange(new[] { 0, f1, f0, 1, b0, b1, f0, f1, b0, f1, b1, b0 });
            }
            return BuildMesh("CoinDisc", verts, tris, true);
        }

        private static Mesh CreateBeveledCube()
        {
            var cVerts = new List<Vector3>
            {
                new(-0.5f,-0.5f,-0.5f), new(0.5f,-0.5f,-0.5f), new(0.5f,0.5f,-0.5f), new(-0.5f,0.5f,-0.5f),
                new(-0.5f,-0.5f,0.5f), new(0.5f,-0.5f,0.5f), new(0.5f,0.5f,0.5f), new(-0.5f,0.5f,0.5f)
            };
            var cTris = new List<int>
            {
                0,2,1, 0,3,2, 5,7,4, 5,6,7, 4,3,0, 4,7,3,
                1,6,5, 1,2,6, 3,6,2, 3,7,6, 4,1,5, 4,0,1
            };
            return BuildMesh("BeveledBlock", cVerts, cTris, true);
        }

        private static Mesh BuildMesh(string name, List<Vector3> verts, List<int> tris, bool flatShaded)
        {
            var mesh = new Mesh { name = name };
            if (!flatShaded)
            {
                mesh.SetVertices(verts);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }

            var flatVerts = new Vector3[tris.Count];
            var flatTris = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++)
            {
                flatVerts[i] = verts[tris[i]];
                flatTris[i] = i;
            }
            mesh.vertices = flatVerts;
            mesh.triangles = flatTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateUnitQuad()
        {
            var mesh = new Mesh { name = "UnitQuad" };
            mesh.vertices = new Vector3[]
            {
                new(-0.5f, -0.5f, 0f), new(0.5f, -0.5f, 0f),
                new(0.5f, 0.5f, 0f), new(-0.5f, 0.5f, 0f)
            };
            mesh.uv = new Vector2[]
            {
                new(0f, 0f), new(1f, 0f), new(1f, 1f), new(0f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateUnitCube()
        {
            var verts = new Vector3[]
            {
                // Front (-Z)
                new(-0.5f,-0.5f,-0.5f), new(0.5f,-0.5f,-0.5f), new(0.5f,0.5f,-0.5f), new(-0.5f,0.5f,-0.5f),
                // Back (+Z)
                new(0.5f,-0.5f,0.5f), new(-0.5f,-0.5f,0.5f), new(-0.5f,0.5f,0.5f), new(0.5f,0.5f,0.5f),
                // Left (-X)
                new(-0.5f,-0.5f,0.5f), new(-0.5f,-0.5f,-0.5f), new(-0.5f,0.5f,-0.5f), new(-0.5f,0.5f,0.5f),
                // Right (+X)
                new(0.5f,-0.5f,-0.5f), new(0.5f,-0.5f,0.5f), new(0.5f,0.5f,0.5f), new(0.5f,0.5f,-0.5f),
                // Top (+Y)
                new(-0.5f,0.5f,-0.5f), new(0.5f,0.5f,-0.5f), new(0.5f,0.5f,0.5f), new(-0.5f,0.5f,0.5f),
                // Bottom (-Y)
                new(-0.5f,-0.5f,0.5f), new(0.5f,-0.5f,0.5f), new(0.5f,-0.5f,-0.5f), new(-0.5f,-0.5f,-0.5f)
            };
            var uvs = new Vector2[24];
            for (int f = 0; f < 6; f++)
            {
                uvs[f * 4 + 0] = new Vector2(0, 0);
                uvs[f * 4 + 1] = new Vector2(1, 0);
                uvs[f * 4 + 2] = new Vector2(1, 1);
                uvs[f * 4 + 3] = new Vector2(0, 1);
            }
            var tris = new int[36];
            for (int f = 0; f < 6; f++)
            {
                int b = f * 4;
                tris[f * 6 + 0] = b + 0; tris[f * 6 + 1] = b + 2; tris[f * 6 + 2] = b + 1;
                tris[f * 6 + 3] = b + 0; tris[f * 6 + 4] = b + 3; tris[f * 6 + 5] = b + 2;
            }
            var mesh = new Mesh { name = "UnitCube" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateUnitCylinder(int segs)
        {
            // Unity PrimitiveType.Cylinder has radius=0.5, height=2 (y in [-1, 1])
            var verts = new List<Vector3> { new(0, -1f, 0), new(0, 1f, 0) };
            var tris = new List<int>();
            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * 0.5f, z = Mathf.Sin(a) * 0.5f;
                verts.Add(new Vector3(x, -1f, z));
                verts.Add(new Vector3(x, 1f, z));
            }
            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                int b0 = 2 + i * 2, t0 = b0 + 1, b1 = 2 + next * 2, t1 = b1 + 1;
                tris.AddRange(new[] { 0, b0, b1, 1, t1, t0, b0, t0, b1, b1, t0, t1 });
            }
            return BuildMesh("UnitCylinder", verts, tris, flatShaded: false);
        }

        private static Mesh CreateUnitCapsule(int radialSegs, int capRings)
        {
            // Unity PrimitiveType.Capsule has radius=0.5, total height=2 (body y in [-0.5, 0.5], caps radius 0.5)
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float r = 0.5f;
            float halfBody = 0.5f;

            // Build rings from bottom pole (-1) to top pole (+1)
            int totalRings = capRings * 2 + 2;
            for (int ring = 0; ring <= totalRings; ring++)
            {
                float y, ringR;
                if (ring <= capRings)
                {
                    float phi = -Mathf.PI * 0.5f + ((float)ring / capRings) * (Mathf.PI * 0.5f);
                    y = -halfBody + Mathf.Sin(phi) * r;
                    ringR = Mathf.Cos(phi) * r;
                }
                else if (ring == capRings + 1)
                {
                    y = halfBody;
                    ringR = r;
                }
                else
                {
                    float phi = ((float)(ring - (capRings + 1)) / capRings) * (Mathf.PI * 0.5f);
                    y = halfBody + Mathf.Sin(phi) * r;
                    ringR = Mathf.Cos(phi) * r;
                }

                for (int s = 0; s <= radialSegs; s++)
                {
                    float theta = (float)s / radialSegs * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(theta) * ringR, y, Mathf.Sin(theta) * ringR));
                }
            }

            int stride = radialSegs + 1;
            for (int ring = 0; ring < totalRings; ring++)
            {
                for (int s = 0; s < radialSegs; s++)
                {
                    int a = ring * stride + s;
                    int b = (ring + 1) * stride + s;
                    int c = (ring + 1) * stride + (s + 1);
                    int d = ring * stride + (s + 1);
                    tris.AddRange(new[] { a, b, d, b, c, d });
                }
            }
            return BuildMesh("UnitCapsule", verts, tris, flatShaded: false);
        }
    }
}
