using TMPro;
using UnityEngine;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Sculpted 3D Stone Boulder Enemy View (matching our approved 3D Stone Balls Studio):
    /// - Painted Stone Boulder (with procedural stone grain & carved cracks)
    /// - Armored Granite Boulder (glowing cyan fissures + dual crossed forged-iron armor bands)
    /// - Golden Ore Meteor (basalt rock studded with 6 gleaming 3D gold crystal nuggets)
    /// - Lava Boss Titan (obsidian volcanic boulder with molten lava fissures + 3D gold crown!)
    /// - Beveled 3D Stone Blocks (for Tetris Drop & Boss Spawner levels)
    /// </summary>
    public class Ball3DView : MonoBehaviour
    {
        private Transform _meshTransform;
        private Material _material;
        private GameObject _armorRig;
        private Transform _bossCrown;
        private TextMeshPro _hpText;
        private TextMeshPro _armorText;

        private Color _baseColor;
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

        public void Initialize(float radius, float blockWidth, Color color, int hp, int armorHp, bool isGolden, bool isBoss)
        {
            _baseColor = color;
            _isGolden = isGolden;
            _isBoss = isBoss;
            _isBlock = blockWidth > 0.01f;

            var meshObj = new GameObject("StoneBodyMesh");
            meshObj.transform.SetParent(transform, false);
            _meshTransform = meshObj.transform;

            var mf = meshObj.AddComponent<MeshFilter>();
            int variant = isBoss ? 3 : (isGolden ? 2 : (armorHp > 0 ? 1 : Random.Range(0, 4)));
            mf.sharedMesh = _isBlock ? ProceduralMeshFactory.BeveledBlockMesh : ProceduralMeshFactory.GetStoneBoulder(variant);

            // Build authentic procedural stone texture per archetype
            Color texBase, texDark, crackCol;
            bool glowCracks = false;
            float metallic = 0.12f;
            float smoothness = 0.34f;
            float emIntensity = 0.08f;

            if (isBoss && !_isBlock)
            {
                texBase = new Color(0.20f, 0.16f, 0.26f);
                texDark = new Color(0.07f, 0.05f, 0.10f);
                crackCol = new Color(1.0f, 0.34f, 0.04f);
                glowCracks = true;
                metallic = 0.24f;
                smoothness = 0.38f;
                emIntensity = 0.45f;
                _baseColor = new Color(1f, 0.42f, 0.16f);
            }
            else if (isGolden)
            {
                texBase = new Color(0.36f, 0.29f, 0.18f);
                texDark = new Color(0.14f, 0.10f, 0.05f);
                crackCol = new Color(1.0f, 0.84f, 0.0f);
                glowCracks = true;
                metallic = 0.42f;
                smoothness = 0.52f;
                emIntensity = 0.35f;
            }
            else if (armorHp > 0)
            {
                texBase = new Color(0.36f, 0.41f, 0.47f);
                texDark = new Color(0.14f, 0.18f, 0.23f);
                crackCol = new Color(0.22f, 0.78f, 1.0f);
                glowCracks = true;
                metallic = 0.32f;
                smoothness = 0.36f;
                emIntensity = 0.25f;
            }
            else
            {
                texBase = color;
                texDark = Color.Lerp(color, new Color(0.08f, 0.08f, 0.12f), 0.58f);
                crackCol = Color.Lerp(color, Color.white, 0.35f);
            }

            string texKey = $"StoneTex_{ColorUtility.ToHtmlStringRGB(texBase)}_{(glowCracks ? "G" : "N")}";
            Texture2D stoneTex = ProceduralMeshFactory.GetStoneTexture(texKey, texBase, texDark, crackCol, glowCracks);

            _material = MaterialLibrary.CreateLit(Color.white, metallic, smoothness, glowCracks ? crackCol : color, emIntensity);
            if (_material.HasProperty("_BaseMap")) _material.SetTexture("_BaseMap", stoneTex);
            if (_material.HasProperty("_MainTex")) _material.SetTexture("_MainTex", stoneTex);

            var mr = meshObj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _material;

            // Golden Ore Rock: embed 6 protruding 3D Gold Crystal Nuggets!
            if (isGolden && !_isBlock)
            {
                var goldMat = MaterialLibrary.GetCachedLit("GoldOreNugget", new Color(1f, 0.84f, 0.08f), 0.94f, 0.88f, new Color(1f, 0.68f, 0f), 0.85f);
                Vector3[] oreDirs =
                {
                    new(0.74f, 0.55f, 0.16f), new(-0.76f, 0.48f, 0.22f), new(0.55f, -0.66f, 0.28f),
                    new(-0.56f, -0.60f, -0.32f), new(0.08f, 0.84f, -0.22f), new(0.80f, -0.14f, -0.36f)
                };
                foreach (var d in oreDirs)
                {
                    var nugget = new GameObject("GoldNugget");
                    nugget.transform.SetParent(_meshTransform, false);
                    nugget.transform.localPosition = d.normalized * 0.96f;
                    nugget.transform.localRotation = Quaternion.LookRotation(d.normalized);
                    nugget.transform.localScale = new Vector3(0.24f, 0.24f, 0.36f);
                    nugget.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshFactory.OctahedronMesh;
                    nugget.AddComponent<MeshRenderer>().sharedMaterial = goldMat;
                }
            }

            // Armored Granite: dual crossed forged-iron armor bands
            if (armorHp > 0 && !_isBlock)
            {
                _armorRig = new GameObject("ArmorBands");
                _armorRig.transform.SetParent(transform, false);
                var ironMat = MaterialLibrary.GetCachedLit("ForgedIronBand", new Color(0.62f, 0.70f, 0.78f), 0.90f, 0.78f, new Color(0.22f, 0.72f, 1f), 0.35f);

                var band1 = new GameObject("IronBand1");
                band1.transform.SetParent(_armorRig.transform, false);
                band1.transform.localRotation = Quaternion.Euler(72f, 0f, 0f);
                band1.transform.localScale = Vector3.one * (radius * 1.07f);
                band1.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshFactory.TorusMesh;
                band1.AddComponent<MeshRenderer>().sharedMaterial = ironMat;

                var band2 = new GameObject("IronBand2");
                band2.transform.SetParent(_armorRig.transform, false);
                band2.transform.localRotation = Quaternion.Euler(26f, 82f, 0f);
                band2.transform.localScale = Vector3.one * (radius * 1.09f);
                band2.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshFactory.TorusMesh;
                band2.AddComponent<MeshRenderer>().sharedMaterial = ironMat;
            }

            // Lava Boss Stone: Forged 3D Gold Crown + Fiery Angry Eyes (like Titan Boss!)
            if (isBoss && !_isBlock)
            {
                var eyeMat = MaterialLibrary.GetCachedLit("BossAngryEye", new Color(1f, 0.90f, 0.15f), 0.1f, 0.95f, new Color(1f, 0.72f, 0.05f), 4.0f);
                foreach (float side in new[] { -1f, 1f })
                {
                    var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    eye.name = side < 0 ? "BossEyeL" : "BossEyeR";
                    var ec = eye.GetComponent<Collider>(); if (ec != null) Destroy(ec);
                    eye.transform.SetParent(transform, false);
                    eye.transform.localPosition = new Vector3(side * radius * 0.30f, -radius * 0.22f, -radius * 0.94f);
                    eye.transform.localRotation = Quaternion.Euler(0f, 0f, side * 16f);
                    eye.transform.localScale = new Vector3(radius * 0.30f, radius * 0.13f, radius * 0.08f);
                    eye.GetComponent<Renderer>().sharedMaterial = eyeMat;
                }

                _bossCrown = new GameObject("BossGoldCrown").transform;
                _bossCrown.SetParent(transform, false);
                _bossCrown.localPosition = new Vector3(0f, radius * 0.98f, 0f);

                var crownMat = MaterialLibrary.GetCachedLit("BossGoldCrown", new Color(0.98f, 0.72f, 0.08f), 0.92f, 0.86f, new Color(1f, 0.65f, 0f), 0.65f);
                var baseRing = new GameObject("CrownRing");
                baseRing.transform.SetParent(_bossCrown, false);
                baseRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                baseRing.transform.localScale = Vector3.one * (radius * 0.46f);
                baseRing.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshFactory.TorusMesh;
                baseRing.AddComponent<MeshRenderer>().sharedMaterial = crownMat;

                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad;
                    var spike = new GameObject($"CrownSpike_{i}");
                    spike.transform.SetParent(_bossCrown, false);
                    spike.transform.localPosition = new Vector3(Mathf.Cos(a) * radius * 0.42f, radius * 0.22f, Mathf.Sin(a) * radius * 0.42f);
                    spike.transform.localScale = new Vector3(radius * 0.24f, radius * 0.36f, radius * 0.24f);
                    spike.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshFactory.ConeMesh;
                    spike.AddComponent<MeshRenderer>().sharedMaterial = crownMat;
                }
            }

            UpdateDimensions(radius, blockWidth);

            // Crisp camera-facing 3D HP readout
            var textObj = new GameObject("HPText");
            textObj.transform.SetParent(transform, false);
            textObj.transform.localPosition = new Vector3(0f, 0f, -(_isBlock ? 0.65f : radius + 0.16f));
            _hpText = textObj.AddComponent<TextMeshPro>();
            _hpText.alignment = TextAlignmentOptions.Center;
            _hpText.fontStyle = FontStyles.Bold;
            _hpText.color = Color.white;
            _hpText.outlineWidth = 0.28f;
            _hpText.outlineColor = new Color32(10, 14, 24, 245);
            _hpText.text = hp.ToString();
            _hpText.fontSize = Mathf.Clamp(radius * 7.4f, 2.8f, 7.8f);
            _hpText.sortingOrder = 12;

            if (armorHp > 0)
            {
                var aObj = new GameObject("ArmorText");
                aObj.transform.SetParent(transform, false);
                aObj.transform.localPosition = new Vector3(0f, radius * 0.50f, -(radius + 0.18f));
                _armorText = aObj.AddComponent<TextMeshPro>();
                _armorText.alignment = TextAlignmentOptions.Center;
                _armorText.fontStyle = FontStyles.Bold;
                _armorText.color = new Color(0.55f, 0.90f, 1f);
                _armorText.fontSize = Mathf.Clamp(radius * 3.8f, 1.9f, 3.8f);
                _armorText.text = $"[{armorHp}]";
                _armorText.sortingOrder = 13;
            }

            _spinAxis = new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0.45f, 1f), Random.Range(-0.45f, 0.45f)).normalized;
            _spinSpeed = _isBlock ? 0f : Random.Range(28f, 68f);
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

            if (_hpText != null)
            {
                _hpText.transform.localPosition = new Vector3(0f, 0f, -(_isBlock ? 0.56f : radius + 0.16f));
                _hpText.fontSize = Mathf.Clamp(radius * 7.4f, 2.8f, 7.8f);
            }
            if (_bossCrown != null)
                _bossCrown.localPosition = new Vector3(0f, radius * 0.98f, 0f);
        }

        public void UpdateStats(int hp, int armorHp)
        {
            if (_hpText != null) _hpText.text = Mathf.Max(0, hp).ToString();
            if (_armorText != null)
            {
                if (armorHp > 0) _armorText.text = $"[{armorHp}]";
                else _armorText.gameObject.SetActive(false);
            }
            if (_armorRig != null && armorHp <= 0)
                _armorRig.SetActive(false);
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

            if (_hitFlash > 0f && _material != null)
            {
                _hitFlash = Mathf.Max(0f, _hitFlash - dt * 7f);
                Color emCol = Color.Lerp(_baseColor, Color.white, _hitFlash);
                float emInt = Mathf.Lerp(_isBoss ? 0.45f : (_isGolden ? 0.35f : 0.08f), 2.8f, _hitFlash);
                MaterialLibrary.ApplyProps(_material, Color.white, _isGolden ? 0.42f : 0.14f, 0.36f, emCol, emInt);
            }
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
