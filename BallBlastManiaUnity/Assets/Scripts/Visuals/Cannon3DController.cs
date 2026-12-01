using BallBlastMania.Data;
using UnityEngine;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Sculpted smooth 3D Cannon matching the approved 3D Cannon Studio design:
    /// - Smooth Lathe-turned flared barrel + chrome muzzle collar + glowing plasma ring + gold emblem crest
    /// - Armored rounded carriage chassis + glowing side energy vents
    /// - Chunky 12-tread rubber tires + 6-spoke alloy rims + glowing hubs (rolls synced with movement)
    /// - Recoil spring-back + muzzle flash light + holographic shield dome + all 12 unlockable skins
    /// </summary>
    public class Cannon3DController : MonoBehaviour
    {
        [Header("Optional Custom 3D Cannon Prefab")]
        public GameObject customCannonPrefab;

        private Transform _visualRoot;
        private Transform _barrelGroup;
        private Transform _leftWheel;
        private Transform _rightWheel;
        private Transform _muzzlePoint;
        private GameObject _shieldDome;
        private Light _muzzleLight;

        private Material _primaryMat;
        private Material _accentMat;
        private Material _darkMat;
        private Material _rubberMat;
        private Material _rimMat;
        private Material _glowMat;

        private float _recoil;
        private float _muzzleFlashTimer;
        private float _lastX;
        private bool _showcaseSpin;

        public Vector3 MuzzleWorldPosition => _muzzlePoint != null
            ? _muzzlePoint.position
            : transform.position + Vector3.up * 1.48f;

        public void Initialize(CannonType cannonType)
        {
            BuildModel();
            ApplySkin(cannonType);
            _lastX = transform.position.x;
        }

        public void SetShowcaseMode(bool spin)
        {
            _showcaseSpin = spin;
            if (!spin && _visualRoot != null)
                _visualRoot.localRotation = Quaternion.identity;
        }

        private void BuildModel()
        {
            if (_visualRoot != null) Destroy(_visualRoot.gameObject);

            _visualRoot = new GameObject("CannonVisual").transform;
            _visualRoot.SetParent(transform, false);

            if (customCannonPrefab != null)
            {
                var inst = Instantiate(customCannonPrefab, _visualRoot);
                inst.transform.localPosition = Vector3.zero;
                _muzzlePoint = new GameObject("MuzzlePoint").transform;
                _muzzlePoint.SetParent(_visualRoot, false);
                _muzzlePoint.localPosition = new Vector3(0f, 1.5f, 0f);
                return;
            }

            _primaryMat = MaterialLibrary.CreateLit(new Color(0.23f, 0.30f, 0.40f), 0.68f, 0.78f);
            _accentMat  = MaterialLibrary.CreateLit(new Color(0.80f, 0.84f, 0.89f), 0.88f, 0.82f);
            _darkMat    = MaterialLibrary.CreateLit(new Color(0.12f, 0.16f, 0.23f), 0.48f, 0.55f);
            _rubberMat  = MaterialLibrary.CreateLit(new Color(0.08f, 0.10f, 0.13f), 0.08f, 0.22f);
            _rimMat     = MaterialLibrary.CreateLit(new Color(0.96f, 0.62f, 0.05f), 0.90f, 0.82f);
            _glowMat    = MaterialLibrary.CreateLit(new Color(0.0f, 0.90f, 1.0f), 0.15f, 0.95f, new Color(0.0f, 0.90f, 1.0f), 2.8f);

            // Heavy Steel Axle
            CreatePrimitivePart("Axle", PrimitiveType.Cylinder, _visualRoot, _darkMat,
                Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.14f, 0.72f, 0.14f));

            // Twin Chunky Treaded + 6-Spoke Alloy Wheels
            _leftWheel = BuildSculptedWheel("LeftWheel", -0.66f);
            _rightWheel = BuildSculptedWheel("RightWheel", 0.66f);

            // Armored Carriage Chassis
            CreatePrimitivePart("ChassisBody", PrimitiveType.Cube, _visualRoot, _darkMat,
                new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(0.92f, 0.42f, 0.76f));

            // Sculpted Side Armor Cheek Capsules + Glowing Energy Vents
            foreach (float side in new[] { -1f, 1f })
            {
                CreatePrimitivePart(side < 0 ? "LeftCheek" : "RightCheek", PrimitiveType.Capsule, _visualRoot, _accentMat,
                    new Vector3(side * 0.44f, 0.44f, 0f), new Vector3(0f, 0f, side * 14f), new Vector3(0.18f, 0.24f, 0.18f));
                CreatePrimitivePart(side < 0 ? "LeftVent" : "RightVent", PrimitiveType.Capsule, _visualRoot, _glowMat,
                    new Vector3(side * 0.50f, 0.44f, 0f), new Vector3(0f, 0f, side * 14f), new Vector3(0.06f, 0.16f, 0.06f));
            }

            // Recoiling Smooth Lathe-Turned Barrel Assembly
            _barrelGroup = new GameObject("BarrelGroup").transform;
            _barrelGroup.SetParent(_visualRoot, false);
            _barrelGroup.localPosition = new Vector3(0f, 0.28f, 0f);

            var barrelMeshObj = CreateMeshPart("SculptedLatheBarrel", ProceduralMeshFactory.LatheCannonBarrel, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, Vector3.one);

            // Gold Lower Collar Ring + Crest Emblem
            CreateMeshPart("LowerGoldCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _rimMat,
                new Vector3(0f, 0.26f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.46f);
            CreateMeshPart("FrontCrest", ProceduralMeshFactory.OctahedronMesh, _barrelGroup, _rimMat,
                new Vector3(0f, 0.28f, -0.46f), Vector3.zero, new Vector3(0.13f, 0.16f, 0.06f));

            // Glowing Plasma Energy Ring mid-barrel
            CreateMeshPart("MidGlowRing", ProceduralMeshFactory.TorusMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 0.66f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.36f);

            // Flared Chrome Muzzle Collar + Glowing Bore
            CreateMeshPart("MuzzleCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 1.20f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.38f);
            CreatePrimitivePart("MuzzleGlowCore", PrimitiveType.Sphere, _barrelGroup, _glowMat,
                new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.42f, 0.18f, 0.42f));

            _muzzlePoint = new GameObject("MuzzlePoint").transform;
            _muzzlePoint.SetParent(_barrelGroup, false);
            _muzzlePoint.localPosition = new Vector3(0f, 1.32f, 0f);

            var lightObj = new GameObject("MuzzleLight");
            lightObj.transform.SetParent(_muzzlePoint, false);
            _muzzleLight = lightObj.AddComponent<Light>();
            _muzzleLight.type = LightType.Point;
            _muzzleLight.range = 5.0f;
            _muzzleLight.intensity = 0f;

            // Holographic 3D Shield Dome
            _shieldDome = CreateMeshPart("ShieldDome", ProceduralMeshFactory.FacetedSphere, _visualRoot,
                MaterialLibrary.CreateTransparentGlow(new Color(0.18f, 0.92f, 0.55f), 0.22f, 1.8f),
                new Vector3(0f, 0.65f, 0f), Vector3.zero, Vector3.one * 1.22f);
            _shieldDome.SetActive(false);
        }

        private Transform BuildSculptedWheel(string name, float xPos)
        {
            var wheel = new GameObject(name).transform;
            wheel.SetParent(_visualRoot, false);
            wheel.localPosition = new Vector3(xPos, 0f, 0f);

            // Chunky Rubber Tire Torus
            CreateMeshPart("Tire", ProceduralMeshFactory.TorusMesh, wheel, _rubberMat,
                Vector3.zero, new Vector3(0f, 90f, 0f), new Vector3(0.35f, 0.35f, 0.95f));

            // 12 Molded Rubber Tread Ribs
            for (int i = 0; i < 12; i++)
            {
                float a = i * (360f / 12f) * Mathf.Deg2Rad;
                var tread = CreatePrimitivePart($"Tread_{i}", PrimitiveType.Cube, wheel, _rubberMat,
                    new Vector3(0f, Mathf.Sin(a) * 0.41f, Mathf.Cos(a) * 0.41f),
                    new Vector3(-i * 30f, 0f, 0f),
                    new Vector3(0.20f, 0.055f, 0.075f));
            }

            // Inner Glossy Alloy Rim + Gold Hub + Glowing Center Cap
            CreateMeshPart("AlloyRim", ProceduralMeshFactory.TorusMesh, wheel, _accentMat,
                Vector3.zero, new Vector3(0f, 90f, 0f), Vector3.one * 0.25f);
            CreatePrimitivePart("GoldHub", PrimitiveType.Cylinder, wheel, _rimMat,
                Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.22f, 0.11f, 0.22f));
            CreatePrimitivePart("GlowCap", PrimitiveType.Cylinder, wheel, _glowMat,
                new Vector3(Mathf.Sign(xPos) * 0.115f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.11f, 0.02f, 0.11f));

            // 6 Sculpted Alloy Spokes
            for (int i = 0; i < 3; i++)
            {
                CreatePrimitivePart($"Spoke_{i}", PrimitiveType.Cylinder, wheel, _accentMat,
                    Vector3.zero, new Vector3(i * 60f, 0f, 0f), new Vector3(0.05f, 0.24f, 0.05f));
            }

            return wheel;
        }

        private static GameObject CreateMeshPart(string name, Mesh mesh, Transform parent, Material mat, Vector3 pos, Vector3 rot, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreatePrimitivePart(string name, PrimitiveType type, Transform parent, Material mat, Vector3 pos, Vector3 rot, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public void ApplySkin(CannonType type)
        {
            if (_primaryMat == null) return;
            var spec = CannonDatabase.Get(type);
            MaterialLibrary.ApplyProps(_primaryMat, spec.Primary, Mathf.Max(0.6f, spec.Metallic), Mathf.Max(0.72f, spec.Smoothness));
            MaterialLibrary.ApplyProps(_accentMat, spec.Accent, Mathf.Min(1f, spec.Metallic + 0.12f), Mathf.Min(1f, spec.Smoothness + 0.08f));
            MaterialLibrary.ApplyProps(_darkMat, spec.Dark, 0.48f, 0.55f);
            MaterialLibrary.ApplyProps(_glowMat, spec.Glow, 0.15f, 0.95f, spec.Glow, 3.0f);
            if (_muzzleLight != null) _muzzleLight.color = spec.Glow;
        }

        public void TriggerRecoil()
        {
            _recoil = 0.20f;
            _muzzleFlashTimer = 0.055f;
        }

        public void SetShieldActive(bool active)
        {
            if (_shieldDome != null && _shieldDome.activeSelf != active)
                _shieldDome.SetActive(active);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_showcaseSpin && _visualRoot != null)
                _visualRoot.Rotate(Vector3.up, 42f * dt, Space.Self);

            float dx = transform.position.x - _lastX;
            _lastX = transform.position.x;
            if (Mathf.Abs(dx) > 0.0001f && _leftWheel != null && _rightWheel != null)
            {
                float rollDeg = -(dx / 0.42f) * Mathf.Rad2Deg;
                _leftWheel.Rotate(Vector3.right, rollDeg, Space.Self);
                _rightWheel.Rotate(Vector3.right, rollDeg, Space.Self);
            }

            if (_barrelGroup != null)
            {
                _recoil = Mathf.Lerp(_recoil, 0f, 16f * dt);
                _barrelGroup.localPosition = new Vector3(0f, 0.28f - _recoil, 0f);
                float stretch = 1f + _recoil * 0.45f;
                _barrelGroup.localScale = new Vector3(stretch, 1f - _recoil * 0.35f, stretch);
            }

            if (_muzzleLight != null)
            {
                if (_muzzleFlashTimer > 0f)
                {
                    _muzzleFlashTimer -= dt;
                    _muzzleLight.intensity = 6.5f * (_muzzleFlashTimer / 0.055f);
                }
                else _muzzleLight.intensity = 0f;
            }

            if (_shieldDome != null && _shieldDome.activeSelf)
            {
                _shieldDome.transform.Rotate(Vector3.up, 45f * dt, Space.Self);
                _shieldDome.transform.localScale = Vector3.one * (1.22f + Mathf.Sin(Time.time * 5f) * 0.04f);
            }
        }
    }
}
