using System.Collections.Generic;
using BallBlastMania.Data;
using TMPro;
using UnityEngine;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// High-Clarity Arcade 3D Ball & Block View:
    /// - Crisp glossy/faceted 3D spheres with pure vibrant colors (zero muddy noise or blocking dark discs)
    /// - 3-Stage progressive breakage cracks (Pristine -> Hairline Cracks <70% -> Deep Shatter Fissures <35%)
    /// - Dynamic hit-by-hit shrink + elastic squash/pop + pre-shatter tremble
    /// - Bold camera-facing white HP number with crisp dark outline
    /// </summary>
    public class Ball3DView : MonoBehaviour
    {
        private Transform _meshTransform;
        private Material _material;
        private GameObject _armorRig;
        private Transform _gyroRingA;
        private Transform _gyroRingB;
        private Transform _bossCrown;
        private TextMeshPro _hpText;
        private TextMeshPro _armorText;

        private BallArchetype _archetype;
        private Color _baseColor;
        private Color _emissiveBaseColor;
        private float _baseMetallic = 0.12f;
        private float _baseSmoothness = 0.78f;
        private float _baseEmissive = 0.08f;
        private bool _glowCracks;
        private int _crackStage = -1;
        private int _maxHp = 1;
        private int _currentHp = 1;

        private bool _isGolden;
        private bool _isBoss;
        private bool _isBlock;
        private Vector3 _spinAxis;
        private float _spinSpeed;
        private float _squashTimer;
        private float _hitFlash;
        private float _baseScaleX = 1f;
        private float _baseScaleY = 1f;
        private float _baseScaleZ = 1f;

        public BallArchetype Archetype => _archetype;

        public void Initialize(float radius, float blockWidth, Color color, int hp, int armorHp, bool isGolden, bool isBoss, BallArchetype archetype = BallArchetype.PaintedStone)
        {
            _baseColor = color;
            _isGolden = isGolden;
            _isBoss = isBoss;
            _isBlock = blockWidth > 0.01f;
            _maxHp = Mathf.Max(1, hp);
            _currentHp = _maxHp;
            _crackStage = -1;

            if (isBoss && !_isBlock) _archetype = BallArchetype.BossTitanV2;
            else if (isGolden) _archetype = BallArchetype.GoldOre;
            else if (armorHp > 0 && archetype == BallArchetype.PaintedStone) _archetype = BallArchetype.ArmoredGranite;
            else _archetype = archetype;

            var meshObj = new GameObject("BallBodyMesh");
            meshObj.transform.SetParent(transform, false);
            _meshTransform = meshObj.transform;

            var mf = meshObj.AddComponent<MeshFilter>();
            mf.sharedMesh = ResolveMesh();

            ConfigureSurface(color);

            var mr = meshObj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _material;

            if (!_isBlock)
            {
                BuildArchetypeDetails(radius, armorHp);
            }

            UpdateDimensions(radius, blockWidth);
            BuildHpReadout(radius, hp, armorHp);

            _spinAxis = _archetype == BallArchetype.BossTitanV2
                ? Vector3.up
                : new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.55f, 1f), Random.Range(-0.35f, 0.35f)).normalized;
            _spinSpeed = _isBlock ? 0f : Random.Range(24f, 52f);
        }

        private Mesh ResolveMesh()
        {
            if (_isBlock) return ProceduralMeshFactory.BeveledBlockMesh;
            return _archetype switch
            {
                BallArchetype.GemCrystal => ProceduralMeshFactory.FacetedSphere,
                BallArchetype.FrostIce => ProceduralMeshFactory.FacetedSphere,
                BallArchetype.BossTitanV2 => ProceduralMeshFactory.FacetedSphere,
                _ => ProceduralMeshFactory.SmoothSphereMesh
            };
        }

        private void ConfigureSurface(Color color)
        {
            switch (_archetype)
            {
                case BallArchetype.BossTitanV2:
                    _baseColor = new Color(0.88f, 0.14f, 0.28f);
                    _glowCracks = true;
                    _baseMetallic = 0.24f;
                    _baseSmoothness = 0.78f;
                    _baseEmissive = 0.22f;
                    break;
                case BallArchetype.GoldOre:
                    _baseColor = new Color(1.0f, 0.78f, 0.08f);
                    _glowCracks = true;
                    _baseMetallic = 0.65f;
                    _baseSmoothness = 0.88f;
                    _baseEmissive = 0.20f;
                    break;
                case BallArchetype.ArmoredGranite:
                    _baseColor = new Color(0.38f, 0.48f, 0.60f);
                    _glowCracks = true;
                    _baseMetallic = 0.42f;
                    _baseSmoothness = 0.72f;
                    _baseEmissive = 0.12f;
                    break;
                case BallArchetype.FrostIce:
                    _baseColor = new Color(0.18f, 0.80f, 1.0f);
                    _glowCracks = true;
                    _baseMetallic = 0.12f;
                    _baseSmoothness = 0.92f;
                    _baseEmissive = 0.18f;
                    break;
                case BallArchetype.SpikedBomb:
                    _baseColor = new Color(0.95f, 0.22f, 0.24f);
                    _glowCracks = true;
                    _baseMetallic = 0.28f;
                    _baseSmoothness = 0.76f;
                    _baseEmissive = 0.20f;
                    break;
                default:
                    // Crisp, vibrant candy-gloss arcade balls (Voodoo Ball Blast clarity!)
                    _baseColor = BoostVibrance(color);
                    _glowCracks = false;
                    _baseMetallic = 0.10f;
                    _baseSmoothness = 0.80f;
                    _baseEmissive = 0.08f;
                    break;
            }

            _emissiveBaseColor = _baseColor;
            _material = MaterialLibrary.CreateLit(Color.white, _baseMetallic, _baseSmoothness, _emissiveBaseColor, _baseEmissive);
            ApplyCrackStage(0);
        }

        private static Color BoostVibrance(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            s = Mathf.Clamp01(Mathf.Max(s, 0.72f));
            v = Mathf.Clamp01(Mathf.Max(v, 0.88f));
            return Color.HSVToRGB(h, s, v);
        }

        private void ApplyCrackStage(int stage)
        {
            if (_material == null || stage == _crackStage) return;
            _crackStage = stage;
            Texture2D tex = ProceduralMeshFactory.GetCleanCrackTexture(_baseColor, stage, _glowCracks);
            if (_material.HasProperty("_BaseMap")) _material.SetTexture("_BaseMap", tex);
            if (_material.HasProperty("_MainTex")) _material.SetTexture("_MainTex", tex);
        }

        private void BuildArchetypeDetails(float radius, int armorHp)
        {
            // Keep regular balls super clean & iconic; only add signature accents to special/boss balls
            if (_archetype == BallArchetype.SpikedBomb)
            {
                var tipMat = MaterialLibrary.GetCachedLit("BombSpikeClean", new Color(1f, 0.88f, 0.2f), 0.7f, 0.85f, new Color(1f, 0.45f, 0.05f), 1.4f);
                foreach (var d in FibDirections(8))
                {
                    if (Mathf.Abs(d.z) > 0.55f) continue;
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, d);
                    var sp = new GameObject("HazardSpike");
                    sp.transform.SetParent(_meshTransform, false);
                    sp.transform.localPosition = d * 0.94f;
                    sp.transform.localRotation = rot;
                    sp.transform.localScale = new Vector3(0.45f, 0.28f, 0.45f);
                    sp.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshFactory.ConeMesh;
                    sp.AddComponent<MeshRenderer>().sharedMaterial = tipMat;
                }
            }
            else if (_archetype == BallArchetype.NeonGyro)
            {
                var ringCyan = MaterialLibrary.GetCachedLit("GyroRingClean", new Color(0.05f, 0.92f, 1f), 0.75f, 0.90f, new Color(0f, 0.92f, 1f), 1.2f);
                _gyroRingA = new GameObject("GyroRingA").transform;
                _gyroRingA.SetParent(transform, false);
                _gyroRingA.localRotation = Quaternion.Euler(26f, 0f, 0f);
                ProceduralMeshFactory.CreateMeshObject("RingA", ProceduralMeshFactory.ThinBevelRingMesh, _gyroRingA, ringCyan, Vector3.zero, Vector3.zero, Vector3.one);
            }

            if (armorHp > 0 && _archetype != BallArchetype.BossTitanV2)
            {
                _armorRig = new GameObject("ArmorBands");
                _armorRig.transform.SetParent(transform, false);
                var ironMat = MaterialLibrary.GetCachedLit("ForgedIronBand", new Color(0.75f, 0.84f, 0.92f), 0.92f, 0.84f, new Color(0.22f, 0.78f, 1f), 0.45f);
                ProceduralMeshFactory.CreateMeshObject("IronBand1", ProceduralMeshFactory.ThinBevelRingMesh, _armorRig.transform, ironMat,
                    Vector3.zero, new Vector3(72f, 0f, 0f), Vector3.one * (radius * 1.08f));
            }

            if (_archetype == BallArchetype.BossTitanV2)
            {
                var eyeMat = MaterialLibrary.GetCachedLit("BossAngryEye", new Color(1f, 0.94f, 0.25f), 0.1f, 0.95f, new Color(1f, 0.76f, 0.08f), 3.6f);
                foreach (float side in new[] { -1f, 1f })
                {
                    ProceduralMeshFactory.CreateMeshObject(
                        side < 0 ? "BossEyeL" : "BossEyeR",
                        ProceduralMeshFactory.CubeMesh, transform, eyeMat,
                        new Vector3(side * radius * 0.30f, -radius * 0.22f, -radius * 0.95f),
                        new Vector3(0f, 0f, side * 16f),
                        new Vector3(radius * 0.28f, radius * 0.12f, radius * 0.08f));
                }

                _bossCrown = new GameObject("BossGoldCrown").transform;
                _bossCrown.SetParent(transform, false);
                _bossCrown.localPosition = new Vector3(0f, radius * 0.98f, 0f);

                var crownMat = MaterialLibrary.GetCachedLit("BossGoldCrown", new Color(1.0f, 0.78f, 0.10f), 0.92f, 0.88f, new Color(1f, 0.65f, 0f), 0.65f);
                ProceduralMeshFactory.CreateMeshObject("CrownRing", ProceduralMeshFactory.TorusMesh, _bossCrown, crownMat,
                    Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one * (radius * 0.46f));

                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad;
                    ProceduralMeshFactory.CreateMeshObject($"CrownSpike_{i}", ProceduralMeshFactory.ConeMesh, _bossCrown, crownMat,
                        new Vector3(Mathf.Cos(a) * radius * 0.42f, radius * 0.22f, Mathf.Sin(a) * radius * 0.42f),
                        Vector3.zero, new Vector3(radius * 0.24f, radius * 0.36f, radius * 0.24f));
                }
            }
        }

        private void BuildHpReadout(float radius, int hp, int armorHp)
        {
            float zText = -(_isBlock ? 0.56f : radius + 0.16f);

            // Clean, pure bold white HP number with crisp dark outline (no blocking dark oval disc!)
            var textObj = new GameObject("HPText");
            textObj.transform.SetParent(transform, false);
            textObj.transform.localPosition = new Vector3(0f, 0f, zText);
            _hpText = textObj.AddComponent<TextMeshPro>();
            _hpText.alignment = TextAlignmentOptions.Center;
            _hpText.fontStyle = FontStyles.Bold;
            _hpText.color = Color.white;
            _hpText.outlineWidth = 0.36f;
            _hpText.outlineColor = new Color32(10, 14, 24, 255);
            _hpText.text = hp.ToString();
            _hpText.fontSize = Mathf.Clamp(radius * 8.2f, 3.2f, 8.6f);
            _hpText.sortingOrder = 14;

            if (armorHp > 0)
            {
                var aObj = new GameObject("ArmorText");
                aObj.transform.SetParent(transform, false);
                aObj.transform.localPosition = new Vector3(0f, radius * 0.52f, zText - 0.02f);
                _armorText = aObj.AddComponent<TextMeshPro>();
                _armorText.alignment = TextAlignmentOptions.Center;
                _armorText.fontStyle = FontStyles.Bold;
                _armorText.color = new Color(0.65f, 0.94f, 1f);
                _armorText.outlineWidth = 0.30f;
                _armorText.outlineColor = new Color32(10, 14, 24, 255);
                _armorText.fontSize = Mathf.Clamp(radius * 3.8f, 1.9f, 3.8f);
                _armorText.text = $"[{armorHp}]";
                _armorText.sortingOrder = 15;
            }
        }

        private static List<Vector3> FibDirections(int count)
        {
            var dirs = new List<Vector3>(count);
            float phi = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < count; i++)
            {
                float y = 1f - ((float)i / Mathf.Max(1, count - 1)) * 2f;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float theta = phi * i;
                dirs.Add(new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r).normalized);
            }
            return dirs;
        }

        public void UpdateDimensions(float radius, float blockWidth)
        {
            if (_isBlock)
            {
                _baseScaleX = blockWidth;
                _baseScaleY = radius * 2f;
                _baseScaleZ = 0.88f;
            }
            else
            {
                _baseScaleX = radius;
                _baseScaleY = radius;
                _baseScaleZ = radius;
            }
            if (_meshTransform != null)
                _meshTransform.localScale = new Vector3(_baseScaleX, _baseScaleY, _baseScaleZ);

            if (_gyroRingA != null) _gyroRingA.localScale = Vector3.one * (radius * 1.24f);
            if (_gyroRingB != null) _gyroRingB.localScale = Vector3.one * (radius * 1.38f);

            float zText = -(_isBlock ? 0.56f : radius + 0.16f);
            if (_hpText != null)
            {
                _hpText.transform.localPosition = new Vector3(0f, 0f, zText);
                _hpText.fontSize = Mathf.Clamp(radius * 8.2f, 3.2f, 8.6f);
            }
            if (_bossCrown != null)
                _bossCrown.localPosition = new Vector3(0f, radius * 0.98f, 0f);
        }

        public void UpdateStats(int hp, int armorHp)
        {
            _currentHp = Mathf.Max(0, hp);
            if (_hpText != null) _hpText.text = _currentHp.ToString();
            if (_armorText != null)
            {
                if (armorHp > 0) _armorText.text = $"[{armorHp}]";
                else _armorText.gameObject.SetActive(false);
            }
            if (_armorRig != null && armorHp <= 0)
                _armorRig.SetActive(false);

            // Progressive visible breakage crack stages!
            float hpRatio = Mathf.Clamp01((float)_currentHp / Mathf.Max(1, _maxHp));
            int desiredStage = hpRatio <= 0.35f ? 2 : (hpRatio <= 0.72f ? 1 : 0);
            ApplyCrackStage(desiredStage);
            ApplyDamageGlow();
        }

        private void ApplyDamageGlow(float extraPulse = 0f)
        {
            if (_material == null) return;
            float dmg = 1f - Mathf.Clamp01((float)_currentHp / _maxHp);
            float dmgMult = 1f + dmg * 1.6f + extraPulse;
            Color emCol = Color.Lerp(_emissiveBaseColor, Color.white, _hitFlash * 0.85f);
            float targetEm = Mathf.Lerp(_baseEmissive * dmgMult, 2.2f, _hitFlash);
            MaterialLibrary.ApplyProps(_material, Color.white, _baseMetallic, _baseSmoothness, emCol, targetEm);
        }

        public void TriggerHitFlash()
        {
            _hitFlash = 1f;
            _squashTimer = 0.13f;
        }

        public void TriggerBounceSquash()
        {
            _squashTimer = 0.16f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_meshTransform != null && !_isBlock)
                _meshTransform.Rotate(_spinAxis, _spinSpeed * dt, Space.Self);

            if (_armorRig != null && _armorRig.activeSelf)
                _armorRig.transform.Rotate(new Vector3(28f, 58f, 20f) * dt, Space.Self);

            if (_gyroRingA != null)
                _gyroRingA.Rotate(new Vector3(18f, 25f, 82f) * dt, Space.Self);

            if (_bossCrown != null)
                _bossCrown.Rotate(Vector3.up, 40f * dt, Space.Self);

            // Smooth progressive shrink as HP drops + elastic punch on hit + critical tremble
            float hpRatio = Mathf.Clamp01((float)_currentHp / Mathf.Max(1, _maxHp));
            float hpShrink = _isBlock ? 1f : Mathf.Lerp(0.84f, 1.0f, hpRatio);

            if (_meshTransform != null)
            {
                if (_squashTimer > 0f)
                {
                    _squashTimer -= dt;
                    float t = Mathf.Clamp01(_squashTimer / 0.14f);
                    float pulse = 1f + Mathf.Sin(t * Mathf.PI) * 0.16f;
                    _meshTransform.localScale = new Vector3(
                        _baseScaleX * hpShrink * pulse,
                        _baseScaleY * hpShrink * (2f - pulse),
                        _baseScaleZ * hpShrink * pulse);
                }
                else
                {
                    _meshTransform.localScale = new Vector3(_baseScaleX * hpShrink, _baseScaleY * hpShrink, _baseScaleZ * hpShrink);
                }

                // Subtle pre-break tremble when HP < 30%
                if (hpRatio > 0f && hpRatio <= 0.30f && !_isBlock)
                {
                    float jitter = 0.025f * (1f - hpRatio / 0.30f);
                    _meshTransform.localPosition = new Vector3(
                        Mathf.Sin(Time.time * 48f) * jitter,
                        Mathf.Cos(Time.time * 54f) * jitter,
                        0f);
                }
                else
                {
                    _meshTransform.localPosition = Vector3.zero;
                }
            }

            bool criticalPulse = hpRatio > 0f && hpRatio <= 0.30f;
            if (_hitFlash > 0f || criticalPulse)
            {
                _hitFlash = Mathf.Max(0f, _hitFlash - dt * 8.5f);
                float pulse = criticalPulse ? (0.35f + 0.35f * Mathf.Sin(Time.time * 14f)) : 0f;
                ApplyDamageGlow(pulse);
            }
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
