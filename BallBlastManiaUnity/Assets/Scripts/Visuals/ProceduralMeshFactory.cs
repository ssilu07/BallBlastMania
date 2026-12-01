using System.Collections.Generic;
using UnityEngine;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Generates crisp, stylized 3D meshes at runtime (faceted geodesic spheres,
    /// crystal fracture shards, torus rings, beveled blocks, coins) with flat-shaded
    /// normals so every face catches specular highlights and rim lighting.
    /// </summary>
    public static class ProceduralMeshFactory
    {
        private static Mesh _facetedSphere;
        private static Mesh _shardMesh;
        private static Mesh _torusMesh;
        private static Mesh _coinMesh;
        private static Mesh _beveledBlockMesh;
        private static Mesh _octahedronMesh;

        public static Mesh FacetedSphere => _facetedSphere ??= CreateIcosphere(subdivisions: 2, flatShaded: true);
        public static Mesh ShardMesh => _shardMesh ??= CreateCrystalShard();
        public static Mesh TorusMesh => _torusMesh ??= CreateTorus(1.0f, 0.08f, 32, 12);
        public static Mesh CoinMesh => _coinMesh ??= CreateCylinderMesh(0.24f, 0.07f, 18);
        public static Mesh BeveledBlockMesh => _beveledBlockMesh ??= CreateBeveledCube(0.08f);
        public static Mesh OctahedronMesh => _octahedronMesh ??= CreateIcosphere(subdivisions: 0, flatShaded: true);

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

        private static Mesh CreateCrystalShard()
        {
            var verts = new List<Vector3>
            {
                new Vector3(0f, 0.55f, 0f),
                new Vector3(0.32f, 0.05f, 0.22f),
                new Vector3(-0.28f, 0.08f, 0.30f),
                new Vector3(-0.30f, -0.06f, -0.24f),
                new Vector3(0.28f, -0.04f, -0.26f),
                new Vector3(0.04f, -0.45f, 0.02f)
            };
            var tris = new List<int>
            {
                0,1,2, 0,2,3, 0,3,4, 0,4,1,
                5,2,1, 5,3,2, 5,4,3, 5,1,4
            };
            return BuildMesh("CrystalShard", verts, tris, true);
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
                    float x = (majorR + minorR * cv) * cu;
                    float y = (majorR + minorR * cv) * su;
                    float z = minorR * sv;
                    verts.Add(new Vector3(x, y, z));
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
            var verts = new List<Vector3> { new Vector3(0, 0, -thickness * 0.5f), new Vector3(0, 0, thickness * 0.5f) };
            var tris = new List<int>();

            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * radius;
                float y = Mathf.Sin(a) * radius;
                verts.Add(new Vector3(x, y, -thickness * 0.5f));
                verts.Add(new Vector3(x, y, thickness * 0.5f));
            }

            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                int f0 = 2 + i * 2;
                int b0 = f0 + 1;
                int f1 = 2 + next * 2;
                int b1 = f1 + 1;

                tris.AddRange(new[] { 0, f1, f0 });
                tris.AddRange(new[] { 1, b0, b1 });
                tris.AddRange(new[] { f0, f1, b0, f1, b1, b0 });
            }
            return BuildMesh("CoinDisc", verts, tris, true);
        }

        private static Mesh CreateBeveledCube(float bevel)
        {
            // Clean chamfered-feel cube using inset faces
            float o = 0.5f;
            float b = o - bevel;
            var verts = new List<Vector3>
            {
                // Front face
                new(-b,-b,-o), new(b,-b,-o), new(b,b,-o), new(-b,b,-o),
                // Back face
                new(-b,-b,o), new(b,-b,o), new(b,b,o), new(-b,b,o),
                // Mid corners
                new(-o,-b,-b), new(o,-b,-b), new(o,b,-b), new(-o,b,-b),
                new(-o,-b,b), new(o,-b,b), new(o,b,b), new(-o,b,b),
                // Top/Bottom inset
                new(-b,o,-b), new(b,o,-b), new(b,o,b), new(-b,o,b),
                new(-b,-o,-b), new(b,-o,-b), new(b,-o,b), new(-b,-o,b)
            };

            // Fallback to clean flat-shaded unit cube with crisp beveled look
            var cVerts = new List<Vector3>
            {
                new(-0.5f,-0.5f,-0.5f), new(0.5f,-0.5f,-0.5f), new(0.5f,0.5f,-0.5f), new(-0.5f,0.5f,-0.5f),
                new(-0.5f,-0.5f,0.5f), new(0.5f,-0.5f,0.5f), new(0.5f,0.5f,0.5f), new(-0.5f,0.5f,0.5f)
            };
            var cTris = new List<int>
            {
                0,2,1, 0,3,2, // front
                5,7,4, 5,6,7, // back
                4,3,0, 4,7,3, // left
                1,6,5, 1,2,6, // right
                3,6,2, 3,7,6, // top
                4,1,5, 4,0,1  // bottom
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
    }
}
