using System.Collections.Generic;
using BallBlastMania.Data;
using TMPro;
using UnityEngine;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Sculpted 3D Enemy Ball & Block View supporting 8 distinct 3D archetypes:
    /// - PaintedStone, ArmoredGranite, GoldOre, GemCrystal, SpikedBomb, FrostIce, NeonGyro, BossTitanV2
    /// - Beveled 3D Stone Blocks (for TetrisDrop & BossSpawner)
    /// - Progressive damage crack/core glow (100% -> 50% -> critical pulse < 25%)
    /// - Crisp camera-facing HP badge with dark contrast backing & thick outline
    /// </summary>
    public class Ball3DView : MonoBehaviour
    {
        private Transform _meshTransform;
        private Material _material;
        private GameObject _armorRig;
        private Transform _gyroRingA;
        private Transform _gyroRingB;
        private Transform _bossCrown;
        private Transform _hpBacking;
        private TextMeshPro _hpText;
        private TextMeshPro _armorText;

        private BallArchetype _archetype;
        private Color _baseColor;
        private Color _emissiveBaseColor;
        private float _baseMetallic = 0.14f;
        private float _baseSmoothness = 0.36f;
        private float _baseEmissive = 0.10f;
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

            // Respect explicit special flags cleanly
            if (isBoss && !_isBlock) _archetype = BallArchetype.BossTitanV2;
            else if (isGolden) _archetype = BallArchetype.GoldOre;
            else if (armorHp > 0 && archetype == BallArchetype.PaintedStone) _archetype = BallArchetype.ArmoredGranite;
            else _archetype = archetype;

            var meshObj = new GameObject("BallBodyMesh");
            meshObj.transform.SetParent(transform, false);
            _meshTransform = meshObj.transform;

            var mf = meshObj.AddComponent<MeshFilter>();
            mf.sharedMesh = ResolveMesh();

            ConfigureSurface(color, armorHp);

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
                : new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0.45f, 1f), Random.Range(-0.45f, 0.45f)).normalized;
            _spinSpeed = _isBlock ? 0f : (_archetype == BallArchetype.NeonGyro ? Random.Range(24f, 44f) : Random.Range(30f, 68f));
        }

        private Mesh ResolveMesh()
        {
            if (_isBlock) return ProceduralMeshFactory.BeveledBlockMesh;
            return _archetype switch
            {
                BallArchetype.GemCrystal => ProceduralMeshFactory.CrystalGemMesh,
                BallArchetype.NeonGyro => ProceduralMeshFactory.SmoothSphereMesh,
                BallArchetype.BossTitanV2 => ProceduralMeshFactory.GetStoneBoulder(3),
                BallArchetype.GoldOre => ProceduralMeshFactory.GetStoneBoulder(2),
                BallArchetype.ArmoredGranite => ProceduralMeshFactory.GetStoneBoulder(1),
                BallArchetype.FrostIce => ProceduralMeshFactory.GetStoneBoulder(0),
                BallArchetype.SpikedBomb => ProceduralMeshFactory.GetStoneBoulder(1),
                _ => ProceduralMeshFactory.GetStoneBoulder(Random.Range(0, 4))
            };
        }

        private void ConfigureSurface(Color color, int armorHp)
        {
            Color texBase, texDark, crackCol;
            bool glowCracks = false;
            string pattern = "stone";

            switch (_archetype)
            {
                case BallArchetype.BossTitanV2:
                    texBase = new Color(0.16f, 0.11f, 0.22f);
                    texDark = new Color(0.05f, 0.03f, 0.09f);
                    crackCol = new Color(1.0f, 0.34f, 0.04f);
                    glowCracks = true;
                    _baseMetallic = 0.28f;
                    _baseSmoothness = 0.42f;
                    _baseEmissive = 0.48f;
                    _baseColor = new Color(1f, 0.42f, 0.16f);
                    break;
                case BallArchetype.GoldOre:
                    texBase = new Color(0.36f, 0.29f, 0.18f);
                    texDark = new Color(0.14f, 0.10f, 0.05f);
                    crackCol = new Color(1.0f, 0.84f, 0.0f);
                    glowCracks = true;
                    _baseMetallic = 0.44f;
                    _baseSmoothness = 0.56f;
                    _baseEmissive = 0.36f;
                    break;
                case BallArchetype.ArmoredGranite:
                    texBase = new Color(0.36f, 0.41f, 0.47f);
                    texDark = new Color(0.14f, 0.18f, 0.23f);
                    crackCol = new Color(0.22f, 0.78f, 1.0f);
                    glowCracks = true;
                    _baseMetallic = 0.36f;
                    _baseSmoothness = 0.40f;
                    _baseEmissive = 0.28f;
                    break;
                case BallArchetype.GemCrystal:
                    texBase = Color.Lerp(color, Color.white, 0.14f);
                    texDark = Color.Lerp(color, new Color(0.10f, 0.04f, 0.18f), 0.62f);
                    crackCol = Color.Lerp(color, new Color(1f, 0.92f, 0.55f), 0.55f);
                    glowCracks = true;
                    pattern = "crystal";
                    _baseMetallic = 0.22f;
                    _baseSmoothness = 0.92f;
                    _baseEmissive = 0.36f;
                    break;
                case BallArchetype.SpikedBomb:
                    texBase = new Color(0.16f, 0.19f, 0.24f);
                    texDark = new Color(0.05f, 0.07f, 0.10f);
                    crackCol = new Color(1.0f, 0.30f, 0.06f);
                    glowCracks = true;
                    _baseMetallic = 0.65f;
                    _baseSmoothness = 0.46f;
                    _baseEmissive = 0.38f;
                    _baseColor = crackCol;
                    break;
                case BallArchetype.FrostIce:
                    texBase = new Color(0.28f, 0.78f, 0.98f);
                    texDark = new Color(0.06f, 0.28f, 0.48f);
                    crackCol = new Color(0.84f, 0.96f, 1.0f);
                    glowCracks = true;
                    pattern = "frost";
                    _baseMetallic = 0.10f;
                    _baseSmoothness = 0.90f;
                    _baseEmissive = 0.30f;
                    _baseColor = new Color(0.32f, 0.85f, 1f);
                    break;
                case BallArchetype.NeonGyro:
                    texBase = new Color(0.30f, 0.12f, 0.58f);
                    texDark = new Color(0.11f, 0.09f, 0.28f);
                    crackCol = new Color(0.0f, 0.94f, 1.0f);
                    glowCracks = true;
                    pattern = "crystal";
                    _baseMetallic = 0.26f;
                    _baseSmoothness = 0.88f;
                    _baseEmissive = 0.44f;
                    _baseColor = crackCol;
                    break;
                default:
                    texBase = color;
                    texDark = Color.Lerp(color, new Color(0.08f, 0.08f, 0.12f), 0.58f);
                    crackCol = Color.Lerp(color, Color.white, 0.38f);
                    glowCracks = false;
                    _baseMetallic = 0.14f;
                    _baseSmoothness = 0.38f;
                    _baseEmissive = 0.10f;
                    break;
            }

            _emissiveBaseColor = glowCracks ? crackCol : color;
            string texKey = $"BallTex_{_archetype}_{ColorUtility.ToHtmlStringRGB(texBase)}_{(glowCracks ? "G" : "N")}";
            Texture2D tex = ProceduralMeshFactory.GetStoneTexture(texKey, texBase, texDark, crackCol, glowCracks, pattern);

            _material = MaterialLibrary.CreateLit(Color.white, _baseMetallic, _baseSmoothness, _emissiveBaseColor, _baseEmissive);
            if (_material.HasProperty("_BaseMap")) _material.SetTexture("_BaseMap", tex);
            if (_material.HasProperty("_MainTex")) _material.SetTexture("_MainTex", tex);
        }

        private void BuildArchetypeDetails(float radius, int armorHp)
        {
            if (_archetype == BallArchetype.GoldOre)
            {
                var goldMat = MaterialLibrary.GetCachedLit("GoldOreNugget", new Color(1f, 0.84f, 0.08f), 0.94f, 0.88f, new Color(1f, 0.68f, 0f), 0.85f);
                Vector3[] oreDirs =
                {
                    new(0.74f, 0.55f, 0.16f), new(-0.76f, 0.48f, 0.22f), new(0.55f, -0.66f, 0.28f),
                    new(-0.56f, -0.60f, -0.32f), new(0.08f, 0.84f, -0.22f), new(0.80f, -0.14f, -0.36f)
                };
                foreach (var d in oreDirs)
                {
                    ProceduralMeshFactory.CreateMeshObject(
                        "GoldNugget", ProceduralMeshFactory.OctahedronMesh, _meshTransform, goldMat,
                        d.normalized * 0.96f, Quaternion.LookRotation(d.normalized).eulerAngles, new Vector3(0.24f, 0.24f, 0.36f));
                }
            }
            else if (_archetype == BallArchetype.GemCrystal)
            {
                var trimMat = MaterialLibrary.GetCachedLit("GemBevelTrim", new Color(1f, 0.88f, 0.35f), 0.92f, 0.86f, new Color(1f, 0.72f, 0.15f), 0.65f);
                ProceduralMeshFactory.CreateMeshObject(
                    "CrystalBelt", ProceduralMeshFactory.ThinBevelRingMesh, _meshTransform, trimMat,
                    Vector3.zero, new Vector3(90f, 18f, 0f), Vector3.one * 0.99f);
            }
            else if (_archetype == BallArchetype.SpikedBomb)
            {
                var spikeMat = MaterialLibrary.GetCachedLit("BombSpikeIron", new Color(0.24f, 0.29f, 0.38f), 0.88f, 0.76f, new Color(1f, 0.24f, 0.08f), 0.55f);
                var tipMat = MaterialLibrary.GetCachedLit("BombSpikeTip", new Color(1f, 0.42f, 0.14f), 0.2f, 0.9f, new Color(1f, 0.22f, 0.02f), 2.2f);
                foreach (var d in FibDirections(14))
                {
                    if (d.z > 0.62f && Mathf.Abs(d.y) < 0.45f) continue; // keep number window crisp
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, d);
                    var sp = new GameObject("HazardSpike");
                    sp.transform.SetParent(_meshTransform, false);
                    sp.transform.localPosition = d * 0.93f;
                    sp.transform.localRotation = rot;
                    sp.transform.localScale = new Vector3(0.85f, 0.44f, 0.85f);
                    sp.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshFactory.HazardSpikeMesh;
                    sp.AddComponent<MeshRenderer>().sharedMaterial = spikeMat;

                    ProceduralMeshFactory.CreateMeshObject(
                        "SpikeGlowTip", ProceduralMeshFactory.OctahedronMesh, _meshTransform, tipMat,
                        d * 1.32f, Vector3.zero, Vector3.one * 0.06f);
                }
            }
            else if (_archetype == BallArchetype.FrostIce)
            {
                var shardMat = MaterialLibrary.GetCachedLit("FrostIceShard", new Color(0.68f, 0.95f, 1f), 0.12f, 0.95f, new Color(0.12f, 0.82f, 1f), 0.65f);
                int idx = 0;
                foreach (var d in FibDirections(12))
                {
                    idx++;
                    if (d.z > 0.62f && Mathf.Abs(d.y) < 0.45f) continue;
                    float h = 0.34f + (idx % 3) * 0.10f;
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, d);
                    var prism = new GameObject("IceShard");
                    prism.transform.SetParent(_meshTransform, false);
                    prism.transform.localPosition = d * (0.94f + h * 0.36f);
                    prism.transform.localRotation = rot;
                    prism.transform.localScale = new Vector3(0.28f, h, 0.28f);
                    prism.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshFactory.ConeMesh;
                    prism.AddComponent<MeshRenderer>().sharedMaterial = shardMat;
                }
            }
            else if (_archetype == BallArchetype.NeonGyro)
            {
                var ringCyan = MaterialLibrary.GetCachedLit("GyroRingCyan", new Color(0.28f, 0.42f, 0.56f), 0.92f, 0.85f, new Color(0f, 0.92f, 1f), 1.0f);
                var ringMagenta = MaterialLibrary.GetCachedLit("GyroRingMag", new Color(0.36f, 0.30f, 0.54f), 0.92f, 0.85f, new Color(0.92f, 0.42f, 1f), 1.0f);

                _gyroRingA = new GameObject("GyroRingA").transform;
                _gyroRingA.SetParent(transform, false);
                _gyroRingA.localRotation = Quaternion.Euler(28f, 0f, 0f);
                ProceduralMeshFactory.CreateMeshObject("RingA", ProceduralMeshFactory.ThinBevelRingMesh, _gyroRingA, ringCyan, Vector3.zero, Vector3.zero, Vector3.one);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 90f * Mathf.Deg2Rad;
                    ProceduralMeshFactory.CreateMeshObject("NodeA", ProceduralMeshFactory.OctahedronMesh, _gyroRingA, ringCyan,
                        new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), Vector3.zero, Vector3.one * 0.12f);
                }

                _gyroRingB = new GameObject("GyroRingB").transform;
                _gyroRingB.SetParent(transform, false);
                _gyroRingB.localRotation = Quaternion.Euler(-22f, 42f, 0f);
                ProceduralMeshFactory.CreateMeshObject("RingB", ProceduralMeshFactory.ThinBevelRingMesh, _gyroRingB, ringMagenta, Vector3.zero, Vector3.zero, Vector3.one);
            }

            if (armorHp > 0 && _archetype != BallArchetype.BossTitanV2)
            {
                _armorRig = new GameObject("ArmorBands");
                _armorRig.transform.SetParent(transform, false);
                var ironMat = MaterialLibrary.GetCachedLit("ForgedIronBand", new Color(0.62f, 0.70f, 0.78f), 0.90f, 0.78f, new Color(0.22f, 0.72f, 1f), 0.35f);

                ProceduralMeshFactory.CreateMeshObject("IronBand1", ProceduralMeshFactory.TorusMesh, _armorRig.transform, ironMat,
                    Vector3.zero, new Vector3(72f, 0f, 0f), Vector3.one * (radius * 1.07f));
                ProceduralMeshFactory.CreateMeshObject("IronBand2", ProceduralMeshFactory.TorusMesh, _armorRig.transform, ironMat,
                    Vector3.zero, new Vector3(26f, 82f, 0f), Vector3.one * (radius * 1.09f));
            }

            if (_archetype == BallArchetype.BossTitanV2)
            {
                // Beveled dark-steel corner armor plates matching Titan Boss V2 studio
                var plateMat = MaterialLibrary.GetCachedLit("TitanArmorPlate", new Color(0.24f, 0.30f, 0.40f), 0.90f, 0.76f, new Color(0.08f, 0.12f, 0.22f), 0.2f);
                Vector3[] plateDirs =
                {
                    new(0.75f, 0.55f, 0.25f), new(-0.75f, 0.55f, 0.25f),
                    new(0.75f, -0.55f, 0.25f), new(-0.75f, -0.55f, 0.25f)
                };
                foreach (var pd in plateDirs)
                {
                    Vector3 d = pd.normalized;
                    ProceduralMeshFactory.CreateMeshObject(
                        "TitanArmorPlate", ProceduralMeshFactory.CubeMesh, _meshTransform, plateMat,
                        d * 0.96f, Quaternion.LookRotation(d).eulerAngles, new Vector3(0.42f, 0.30f, 0.11f));
                }

                // Fierce glowing angular eyes + heavy brow
                var eyeMat = MaterialLibrary.GetCachedLit("BossAngryEye", new Color(1f, 0.90f, 0.15f), 0.1f, 0.95f, new Color(1f, 0.72f, 0.05f), 4.0f);
                foreach (float side in new[] { -1f, 1f })
                {
                    ProceduralMeshFactory.CreateMeshObject(
                        side < 0 ? "BossEyeL" : "BossEyeR",
                        ProceduralMeshFactory.CubeMesh, transform, eyeMat,
                        new Vector3(side * radius * 0.30f, -radius * 0.20f, -radius * 0.94f),
                        new Vector3(0f, 0f, side * 16f),
                        new Vector3(radius * 0.30f, radius * 0.13f, radius * 0.08f));
                }

                // 6-Spike Forged Gold Crown
                _bossCrown = new GameObject("BossGoldCrown").transform;
                _bossCrown.SetParent(transform, false);
                _bossCrown.localPosition = new Vector3(0f, radius * 0.98f, 0f);

                var crownMat = MaterialLibrary.GetCachedLit("BossGoldCrown", new Color(0.98f, 0.72f, 0.08f), 0.92f, 0.86f, new Color(1f, 0.65f, 0f), 0.65f);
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
            float zText = -(_isBlock ? 0.66f : radius + 0.22f);

            // Subtle dark contrast disc behind HP number so bright crystals & magma never wash out readability
            var backingMat = MaterialLibrary.GetCachedLit("HpBadgeBacking", new Color(0.04f, 0.06f, 0.14f), 0.1f, 0.2f);
            float bs = Mathf.Clamp(radius * 1.25f, 0.85f, 2.4f);
            var backingGo = ProceduralMeshFactory.CreateMeshObject(
                "HPBacking", ProceduralMeshFactory.CoinMesh, transform, backingMat,
                new Vector3(0f, 0f, zText + 0.03f), Vector3.zero, new Vector3(bs * 1.42f, bs, 0.45f));
            _hpBacking = backingGo.transform;

            var textObj = new GameObject("HPText");
            textObj.transform.SetParent(transform, false);
            textObj.transform.localPosition = new Vector3(0f, 0f, zText);
            _hpText = textObj.AddComponent<TextMeshPro>();
            _hpText.alignment = TextAlignmentOptions.Center;
            _hpText.fontStyle = FontStyles.Bold;
            _hpText.color = Color.white;
            _hpText.outlineWidth = 0.34f;
            _hpText.outlineColor = new Color32(6, 10, 20, 255);
            _hpText.text = hp.ToString();
            _hpText.fontSize = Mathf.Clamp(radius * 7.4f, 2.8f, 7.8f);
            _hpText.sortingOrder = 14;

            if (armorHp > 0)
            {
                var aObj = new GameObject("ArmorText");
                aObj.transform.SetParent(transform, false);
                aObj.transform.localPosition = new Vector3(0f, radius * 0.50f, zText - 0.02f);
                _armorText = aObj.AddComponent<TextMeshPro>();
                _armorText.alignment = TextAlignmentOptions.Center;
                _armorText.fontStyle = FontStyles.Bold;
                _armorText.color = new Color(0.55f, 0.90f, 1f);
                _armorText.outlineWidth = 0.28f;
                _armorText.outlineColor = new Color32(6, 10, 20, 255);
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
                _baseScaleZ = 0.95f;
            }
            else
            {
                _baseScaleX = radius;
                _baseScaleY = radius;
                _baseScaleZ = radius;
            }
            if (_meshTransform != null)
                _meshTransform.localScale = new Vector3(_baseScaleX, _baseScaleY, _baseScaleZ);

            if (_gyroRingA != null) _gyroRingA.localScale = Vector3.one * (radius * 1.26f);
            if (_gyroRingB != null) _gyroRingB.localScale = Vector3.one * (radius * 1.40f);

            float zText = -(_isBlock ? 0.60f : radius + 0.22f);
            if (_hpBacking != null)
            {
                float bs = Mathf.Clamp(radius * 1.25f, 0.85f, 2.4f);
                _hpBacking.localPosition = new Vector3(0f, 0f, zText + 0.03f);
                _hpBacking.localScale = new Vector3(bs * 1.42f, bs, 0.45f);
            }
            if (_hpText != null)
            {
                _hpText.transform.localPosition = new Vector3(0f, 0f, zText);
                _hpText.fontSize = Mathf.Clamp(radius * 7.4f, 2.8f, 7.8f);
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

            ApplyDamageGlow();
        }

        private void ApplyDamageGlow(float extraPulse = 0f)
        {
            if (_material == null) return;
            float dmg = 1f - Mathf.Clamp01((float)_currentHp / _maxHp);
            // Progressive crack glow: 1.0x at full HP -> 2.3x at 50% -> 3.6x near shatter
            float dmgMult = 1f + dmg * 2.6f + extraPulse;
            Color emCol = Color.Lerp(_emissiveBaseColor, Color.white, _hitFlash);
            float targetEm = Mathf.Lerp(_baseEmissive * dmgMult, 3.0f, _hitFlash);
            MaterialLibrary.ApplyProps(_material, Color.white, _baseMetallic, _baseSmoothness, emCol, targetEm);
        }

        public void TriggerHitFlash()
        {
            _hitFlash = 1f;
            _squashTimer = 0.14f;
        }

        public void TriggerBounceSquash()
        {
            _squashTimer = 0.18f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_meshTransform != null && !_isBlock)
                _meshTransform.Rotate(_spinAxis, _spinSpeed * dt, Space.Self);

            if (_armorRig != null && _armorRig.activeSelf)
                _armorRig.transform.Rotate(new Vector3(32f, 65f, 24f) * dt, Space.Self);

            if (_gyroRingA != null)
                _gyroRingA.Rotate(new Vector3(18f, 25f, 82f) * dt, Space.Self);

            if (_gyroRingB != null)
                _gyroRingB.Rotate(new Vector3(-22f, -95f, 15f) * dt, Space.Self);

            if (_bossCrown != null)
                _bossCrown.Rotate(Vector3.up, 40f * dt, Space.Self);

            if (_squashTimer > 0f && _meshTransform != null)
            {
                _squashTimer -= dt;
                float t = Mathf.Clamp01(_squashTimer / 0.16f);
                float pulse = 1f + Mathf.Sin(t * Mathf.PI) * 0.15f;
                _meshTransform.localScale = new Vector3(_baseScaleX * pulse, _baseScaleY * (2f - pulse), _baseScaleZ * pulse);
            }
            else if (_meshTransform != null)
            {
                _meshTransform.localScale = new Vector3(_baseScaleX, _baseScaleY, _baseScaleZ);
            }

            float hpRatio = (float)_currentHp / _maxHp;
            bool criticalPulse = hpRatio > 0f && hpRatio <= 0.25f;
            if (_hitFlash > 0f || criticalPulse)
            {
                _hitFlash = Mathf.Max(0f, _hitFlash - dt * 7f);
                float pulse = criticalPulse ? (0.4f + 0.4f * Mathf.Sin(Time.time * 14f)) : 0f;
                ApplyDamageGlow(pulse);
            }
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
