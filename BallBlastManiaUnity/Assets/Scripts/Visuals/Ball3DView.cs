using TMPro;
using UnityEngine;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// 3D Visual representation of an enemy Ball or Tetris/Boss Block:
    /// faceted crystal/metallic 3D sphere or beveled 3D block, spinning, squash-and-stretch
    /// on hit/bounce, HDR hit flash, armor halo ring, and crisp camera-facing 3D HP readout.
    /// </summary>
    public class Ball3DView : MonoBehaviour
    {
        private Transform _meshTransform;
        private MeshRenderer _meshRenderer;
        private Material _material;
        private GameObject _armorRing;
        private TextMeshPro _hpText;
        private TextMeshPro _armorText;

        private Color _baseColor;
        private bool _isGolden;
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
            _isBlock = blockWidth > 0.01f;

            var meshObj = new GameObject("BodyMesh");
            meshObj.transform.SetParent(transform, false);
            _meshTransform = meshObj.transform;

            var mf = meshObj.AddComponent<MeshFilter>();
            mf.sharedMesh = _isBlock ? ProceduralMeshFactory.BeveledBlockMesh : ProceduralMeshFactory.FacetedSphere;

            float metallic = isGolden ? 0.92f : (armorHp > 0 ? 0.78f : 0.35f);
            float smoothness = isGolden ? 0.90f : (isBoss ? 0.85f : 0.78f);
            Color? emissive = isGolden ? color : (isBoss ? color : (Color?)null);
            float emIntensity = isGolden ? 0.55f : (isBoss ? 0.40f : 0.15f);

            _material = MaterialLibrary.CreateLit(color, metallic, smoothness, emissive ?? color, emIntensity);
            _meshRenderer = meshObj.AddComponent<MeshRenderer>();
            _meshRenderer.sharedMaterial = _material;

            UpdateDimensions(radius, blockWidth);

            // Armor Halo Ring
            if (armorHp > 0)
            {
                _armorRing = new GameObject("ArmorRing");
                _armorRing.transform.SetParent(transform, false);
                var amf = _armorRing.AddComponent<MeshFilter>();
                amf.sharedMesh = ProceduralMeshFactory.TorusMesh;
                var amr = _armorRing.AddComponent<MeshRenderer>();
                amr.sharedMaterial = MaterialLibrary.GetCachedLit("ArmorSteel", new Color(0.76f, 0.84f, 0.90f), 0.95f, 0.85f, new Color(0.45f, 0.75f, 1f), 0.9f);
                _armorRing.transform.localScale = Vector3.one * (radius * 1.15f);
            }

            // World-space 3D HP label floating slightly in front of sphere
            var textObj = new GameObject("HPText");
            textObj.transform.SetParent(transform, false);
            textObj.transform.localPosition = new Vector3(0f, 0f, -(_isBlock ? 0.65f : radius + 0.14f));
            _hpText = textObj.AddComponent<TextMeshPro>();
            _hpText.alignment = TextAlignmentOptions.Center;
            _hpText.fontStyle = FontStyles.Bold;
            _hpText.color = Color.white;
            _hpText.outlineWidth = 0.25f;
            _hpText.outlineColor = new Color32(10, 14, 24, 235);
            _hpText.text = hp.ToString();
            _hpText.fontSize = Mathf.Clamp(radius * 7.2f, 2.6f, 7.5f);
            _hpText.sortingOrder = 10;

            if (armorHp > 0)
            {
                var aObj = new GameObject("ArmorText");
                aObj.transform.SetParent(transform, false);
                aObj.transform.localPosition = new Vector3(0f, radius * 0.48f, -(radius + 0.16f));
                _armorText = aObj.AddComponent<TextMeshPro>();
                _armorText.alignment = TextAlignmentOptions.Center;
                _armorText.fontStyle = FontStyles.Bold;
                _armorText.color = new Color(0.75f, 0.92f, 1f);
                _armorText.fontSize = Mathf.Clamp(radius * 3.8f, 1.8f, 3.8f);
                _armorText.text = $"[{armorHp}]";
                _armorText.sortingOrder = 11;
            }

            _spinAxis = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.4f, 1f), Random.Range(-0.5f, 0.5f)).normalized;
            _spinSpeed = _isBlock ? 0f : Random.Range(35f, 85f);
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
                _hpText.transform.localPosition = new Vector3(0f, 0f, -(_isBlock ? 0.55f : radius + 0.14f));
                _hpText.fontSize = Mathf.Clamp(radius * 7.2f, 2.6f, 7.5f);
            }
        }

        public void UpdateStats(int hp, int armorHp)
        {
            if (_hpText != null) _hpText.text = Mathf.Max(0, hp).ToString();
            if (_armorText != null)
            {
                if (armorHp > 0) _armorText.text = $"[{armorHp}]";
                else _armorText.gameObject.SetActive(false);
            }
            if (_armorRing != null && armorHp <= 0)
                _armorRing.SetActive(false);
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
            {
                _meshTransform.Rotate(_spinAxis, _spinSpeed * dt, Space.Self);
            }

            if (_armorRing != null && _armorRing.activeSelf)
            {
                _armorRing.transform.Rotate(new Vector3(45f, 80f, 30f) * dt, Space.Self);
            }

            // Squash & stretch punch
            if (_squashTimer > 0f && _meshTransform != null)
            {
                _squashTimer -= dt;
                float t = Mathf.Clamp01(_squashTimer / 0.16f);
                float pulse = 1f + Mathf.Sin(t * Mathf.PI) * 0.16f;
                _meshTransform.localScale = new Vector3(_baseScaleX * pulse, _baseScaleY * (2f - pulse), _baseScaleZ * pulse);
            }
            else if (_meshTransform != null)
            {
                _meshTransform.localScale = new Vector3(_baseScaleX, _baseScaleY, _baseScaleZ);
            }

            // HDR Hit flash
            if (_hitFlash > 0f && _material != null)
            {
                _hitFlash = Mathf.Max(0f, _hitFlash - dt * 7f);
                Color flashCol = Color.Lerp(_baseColor, Color.white, _hitFlash);
                float emInt = Mathf.Lerp(_isGolden ? 0.55f : 0.15f, 3.2f, _hitFlash);
                MaterialLibrary.ApplyProps(_material, flashCol, _isGolden ? 0.9f : 0.35f, 0.8f, flashCol, emInt);
            }
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
