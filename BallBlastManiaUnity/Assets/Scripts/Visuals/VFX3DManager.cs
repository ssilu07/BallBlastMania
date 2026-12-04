using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Handles 3D Fracture / Shatter explosions (flying spinning 3D shards with floor bounce),
    /// expanding 3D shockwave rings, hit sparks, and world-space floating damage/combo text.
    /// </summary>
    public class VFX3DManager : MonoBehaviour
    {
        private class ShardItem
        {
            public Transform Transform;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Life;
            public float MaxLife;
            public float StartScale;
        }

        private class ShockwaveItem
        {
            public Transform Transform;
            public Material Mat;
            public Color BaseColor;
            public float Timer;
            public float Duration;
            public float TargetScale;
        }

        private class FloatingTextItem
        {
            public TextMeshPro Tmp;
            public float Life;
            public float MaxLife;
            public float RiseSpeed;
            public float DriftX;
            public float PopTimer;
        }

        private readonly List<ShardItem> _shards = new();
        private readonly List<ShockwaveItem> _rings = new();
        private readonly List<FloatingTextItem> _texts = new();
        private Transform _vfxRoot;

        private void Awake()
        {
            _vfxRoot = new GameObject("VFXRoot").transform;
            _vfxRoot.SetParent(transform, false);
        }

        public void SpawnBallShatter(Vector3 pos, float radius, Color color, bool isBoss, bool useCrystalShard = false)
        {
            // Cap active shards for 60fps smoothness
            int count = isBoss ? 22 : Mathf.Clamp(Mathf.RoundToInt(8 + radius * 8f), 8, 16);
            while (_shards.Count + count > 160 && _shards.Count > 0)
            {
                Destroy(_shards[0].Transform.gameObject);
                _shards.RemoveAt(0);
            }

            string matKey = $"Shard_{ColorUtility.ToHtmlStringRGB(color)}";
            Material shardMat = MaterialLibrary.GetCachedLit(matKey, color, 0.45f, 0.82f, color, 0.85f);

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Shard");
                go.transform.SetParent(_vfxRoot, false);
                Vector3 dir = Random.onUnitSphere;
                dir.z *= 0.65f; // keep shards visible in 3D depth without flying straight into camera
                go.transform.position = pos + dir * (radius * 0.45f);
                go.transform.rotation = Random.rotation;

                float scale = radius * Random.Range(0.24f, 0.48f);
                go.transform.localScale = Vector3.one * scale;

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = useCrystalShard ? ProceduralMeshFactory.OctahedronMesh : ProceduralMeshFactory.ShardMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = shardMat;

                float speed = Random.Range(4.0f, isBoss ? 12.0f : 8.5f);
                float maxLife = Random.Range(0.55f, 1.05f);
                _shards.Add(new ShardItem
                {
                    Transform = go.transform,
                    Velocity = dir * speed + Vector3.up * Random.Range(1.5f, 4.5f),
                    Spin = new Vector3(Random.Range(-420f, 420f), Random.Range(-420f, 420f), Random.Range(-420f, 420f)),
                    Life = maxLife,
                    MaxLife = maxLife,
                    StartScale = scale
                });
            }

            // Expanding 3D glowing shockwave ring
            SpawnShockwave(pos, radius * (isBoss ? 3.2f : 2.2f), color);
        }

        public void SpawnHitSparks(Vector3 pos, Color color, bool isCrit)
        {
            // Every bullet hit chips off crisp colored 3D shell pieces from the ball!
            int count = isCrit ? 7 : 4;
            while (_shards.Count + count > 180 && _shards.Count > 0)
            {
                Destroy(_shards[0].Transform.gameObject);
                _shards.RemoveAt(0);
            }

            Color col = isCrit ? Color.Lerp(color, new Color(1f, 0.92f, 0.35f), 0.55f) : color;
            string matKey = $"HitChip_{ColorUtility.ToHtmlStringRGB(col)}";
            Material mat = MaterialLibrary.GetCachedLit(matKey, col, 0.18f, 0.85f, col, isCrit ? 2.4f : 1.1f);

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("HitChip");
                go.transform.SetParent(_vfxRoot, false);
                go.transform.position = pos + new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(-0.10f, 0.10f), -0.15f);
                float s = isCrit ? Random.Range(0.13f, 0.22f) : Random.Range(0.09f, 0.16f);
                go.transform.localScale = new Vector3(s, s * 0.72f, s * 0.9f);
                go.transform.rotation = Random.rotation;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = (i % 2 == 0) ? ProceduralMeshFactory.ShardMesh : ProceduralMeshFactory.OctahedronMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;

                float life = isCrit ? 0.48f : 0.34f;
                _shards.Add(new ShardItem
                {
                    Transform = go.transform,
                    Velocity = new Vector3(Random.Range(-4.8f, 4.8f), Random.Range(1.2f, 5.8f), Random.Range(-1.8f, 1.8f)),
                    Spin = Random.insideUnitSphere * 620f,
                    Life = life,
                    MaxLife = life,
                    StartScale = s
                });
            }

            if (isCrit)
            {
                SpawnShockwave(pos, 0.85f, col);
            }
        }

        public void SpawnShockwave(Vector3 pos, float targetScale, Color color)
        {
            var go = new GameObject("Shockwave");
            go.transform.SetParent(_vfxRoot, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.2f;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralMeshFactory.TorusMesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = MaterialLibrary.CreateTransparentGlow(color, 0.65f, 2.8f);
            mr.sharedMaterial = mat;

            _rings.Add(new ShockwaveItem
            {
                Transform = go.transform,
                Mat = mat,
                BaseColor = color,
                Timer = 0f,
                Duration = 0.36f,
                TargetScale = targetScale
            });
        }

        public void SpawnFloatingText(Vector3 pos, string text, Color color, float fontSize = 4.2f)
        {
            if (_texts.Count >= 18)
            {
                Destroy(_texts[0].Tmp.gameObject);
                _texts.RemoveAt(0);
            }

            var go = new GameObject("FloatingText");
            go.transform.SetParent(_vfxRoot, false);
            go.transform.position = new Vector3(pos.x + Random.Range(-0.22f, 0.22f), pos.y, -1.2f);
            go.transform.localScale = Vector3.one * 0.4f;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.outlineWidth = 0.26f;
            tmp.outlineColor = new Color32(10, 12, 22, 240);
            tmp.sortingOrder = 25;

            _texts.Add(new FloatingTextItem
            {
                Tmp = tmp,
                Life = 0.92f,
                MaxLife = 0.92f,
                RiseSpeed = 2.4f,
                DriftX = Random.Range(-0.65f, 0.65f),
                PopTimer = 0f
            });
        }

        public void ClearAll()
        {
            foreach (var s in _shards) if (s.Transform != null) Destroy(s.Transform.gameObject);
            _shards.Clear();
            foreach (var r in _rings) { if (r.Transform != null) Destroy(r.Transform.gameObject); if (r.Mat != null) Destroy(r.Mat); }
            _rings.Clear();
            foreach (var t in _texts) if (t.Tmp != null) Destroy(t.Tmp.gameObject);
            _texts.Clear();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            for (int i = _shards.Count - 1; i >= 0; i--)
            {
                var s = _shards[i];
                s.Life -= dt;
                if (s.Life <= 0f || s.Transform == null)
                {
                    if (s.Transform != null) Destroy(s.Transform.gameObject);
                    _shards.RemoveAt(i);
                    continue;
                }

                s.Velocity.y -= 14f * dt;
                s.Transform.position += s.Velocity * dt;
                if (s.Transform.position.y < 0.08f)
                {
                    var p = s.Transform.position;
                    p.y = 0.08f;
                    s.Transform.position = p;
                    s.Velocity.y = Mathf.Abs(s.Velocity.y) * 0.45f;
                    s.Velocity.x *= 0.7f;
                }
                s.Transform.Rotate(s.Spin * dt, Space.Self);
                float t = s.Life / s.MaxLife;
                s.Transform.localScale = Vector3.one * (s.StartScale * t);
            }

            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                var r = _rings[i];
                r.Timer += dt;
                if (r.Timer >= r.Duration || r.Transform == null)
                {
                    if (r.Transform != null) Destroy(r.Transform.gameObject);
                    if (r.Mat != null) Destroy(r.Mat);
                    _rings.RemoveAt(i);
                    continue;
                }

                float t = r.Timer / r.Duration;
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                r.Transform.localScale = Vector3.one * Mathf.Lerp(0.25f, r.TargetScale, eased);
                Color c = r.BaseColor;
                c.a = (1f - t) * 0.7f;
                MaterialLibrary.ApplyProps(r.Mat, c, 0.1f, 0.9f, r.BaseColor, (1f - t) * 2.5f);
            }

            for (int i = _texts.Count - 1; i >= 0; i--)
            {
                var ft = _texts[i];
                ft.Life -= dt;
                if (ft.Life <= 0f || ft.Tmp == null)
                {
                    if (ft.Tmp != null) Destroy(ft.Tmp.gameObject);
                    _texts.RemoveAt(i);
                    continue;
                }

                ft.PopTimer = Mathf.Min(0.22f, ft.PopTimer + dt);
                float k = ft.PopTimer / 0.22f;
                const float c1 = 1.70158f, c3 = c1 + 1f;
                float m = k - 1f;
                float easeBack = 1f + c3 * m * m * m + c1 * m * m;
                ft.Tmp.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, easeBack);

                ft.Tmp.transform.position += new Vector3(ft.DriftX * dt, ft.RiseSpeed * dt, 0f);
                var c = ft.Tmp.color;
                c.a = Mathf.Clamp01(ft.Life / ft.MaxLife * 1.45f);
                ft.Tmp.color = c;
            }
        }
    }
}
