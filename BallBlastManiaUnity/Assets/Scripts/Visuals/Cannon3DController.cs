using BallBlastMania.Data;
using UnityEngine;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Sculpted multi-part 3D Cannon with rolling spoked wheels, tapered armored hull,
    /// glowing energy core, recoiling barrel, muzzle flash light, and holographic shield dome.
    /// Also supports swapping in a custom 3D model prefab (e.g. from user's Drive reference).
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
        private Material _glowMat;

        private float _recoil;
        private float _muzzleFlashTimer;
        private float _lastX;
        private bool _showcaseSpin;

        public Vector3 MuzzleWorldPosition => _muzzlePoint != null
            ? _muzzlePoint.position
            : transform.position + Vector3.up * 1.35f;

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
                _muzzlePoint.localPosition = new Vector3(0f, 1.4f, 0f);
                return;
            }

            _primaryMat = MaterialLibrary.CreateLit(Color.gray, 0.7f, 0.65f);
            _accentMat = MaterialLibrary.CreateLit(Color.white, 0.8f, 0.75f);
            _darkMat = MaterialLibrary.CreateLit(new Color(0.15f, 0.17f, 0.22f), 0.5f, 0.5f);
            _glowMat = MaterialLibrary.CreateLit(Color.yellow, 0.2f, 0.9f, Color.yellow, 2.8f);

            // Axle connecting twin wheels
            var axle = CreatePart("Axle", PrimitiveType.Cylinder, _visualRoot, _darkMat,
                new Vector3(0f, 0.0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.14f, 0.68f, 0.14f));

            // Left & Right 3D Spoked Wheels (wheels centered at y=0, radius=0.42)
            _leftWheel = BuildWheel("LeftWheel", new Vector3(-0.62f, 0f, 0f));
            _rightWheel = BuildWheel("RightWheel", new Vector3(0.62f, 0f, 0f));

            // Armored Lower Carriage Chassis
            CreatePart("ChassisBase", PrimitiveType.Cube, _visualRoot, _darkMat,
                new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(0.86f, 0.34f, 0.68f));

            // Sculpted Main Body Core
            CreatePart("BodyHull", PrimitiveType.Cylinder, _visualRoot, _primaryMat,
                new Vector3(0f, 0.56f, 0f), Vector3.zero, new Vector3(0.74f, 0.36f, 0.74f));

            // Side Armor Cheek Plates
            CreatePart("LeftPlate", PrimitiveType.Cube, _visualRoot, _accentMat,
                new Vector3(-0.40f, 0.52f, 0f), new Vector3(0f, 0f, -12f), new Vector3(0.14f, 0.46f, 0.48f));
            CreatePart("RightPlate", PrimitiveType.Cube, _visualRoot, _accentMat,
                new Vector3(0.40f, 0.52f, 0f), new Vector3(0f, 0f, 12f), new Vector3(0.14f, 0.46f, 0.48f));

            // Glowing Energy Core Ring around Body
            var coreRing = new GameObject("EnergyCoreRing");
            coreRing.transform.SetParent(_visualRoot, false);
            coreRing.transform.localPosition = new Vector3(0f, 0.58f, 0f);
            coreRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            coreRing.transform.localScale = Vector3.one * 0.39f;
            var mf = coreRing.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralMeshFactory.TorusMesh;
            var mr = coreRing.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _glowMat;

            // Recoiling Barrel Assembly
            _barrelGroup = new GameObject("BarrelGroup").transform;
            _barrelGroup.SetParent(_visualRoot, false);
            _barrelGroup.localPosition = new Vector3(0f, 0.90f, 0f);

            // Outer Barrel
            CreatePart("BarrelShaft", PrimitiveType.Cylinder, _barrelGroup, _primaryMat,
                new Vector3(0f, 0.16f, 0f), Vector3.zero, new Vector3(0.46f, 0.28f, 0.46f));

            // Reinforced Muzzle Collar
            CreatePart("MuzzleCollar", PrimitiveType.Cylinder, _barrelGroup, _accentMat,
                new Vector3(0f, 0.40f, 0f), Vector3.zero, new Vector3(0.56f, 0.09f, 0.56f));

            // Glowing Inner Bore
            CreatePart("MuzzleGlow", PrimitiveType.Cylinder, _barrelGroup, _glowMat,
                new Vector3(0f, 0.45f, 0f), Vector3.zero, new Vector3(0.34f, 0.05f, 0.34f));

            _muzzlePoint = new GameObject("MuzzlePoint").transform;
            _muzzlePoint.SetParent(_barrelGroup, false);
            _muzzlePoint.localPosition = new Vector3(0f, 0.56f, 0f);

            // Muzzle Flash Point Light
            var lightObj = new GameObject("MuzzleLight");
            lightObj.transform.SetParent(_muzzlePoint, false);
            _muzzleLight = lightObj.AddComponent<Light>();
            _muzzleLight.type = LightType.Point;
            _muzzleLight.range = 4.5f;
            _muzzleLight.intensity = 0f;

            // Holographic 3D Shield Dome
            _shieldDome = new GameObject("ShieldDome");
            _shieldDome.transform.SetParent(_visualRoot, false);
            _shieldDome.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            _shieldDome.transform.localScale = Vector3.one * 1.15f;
            var smf = _shieldDome.AddComponent<MeshFilter>();
            smf.sharedMesh = ProceduralMeshFactory.FacetedSphere;
            var smr = _shieldDome.AddComponent<MeshRenderer>();
            smr.sharedMaterial = MaterialLibrary.CreateTransparentGlow(new Color(0.18f, 0.92f, 0.55f), 0.22f, 1.8f);
            _shieldDome.SetActive(false);
        }

        private Transform BuildWheel(string name, Vector3 localPos)
        {
            var wheel = new GameObject(name).transform;
            wheel.SetParent(_visualRoot, false);
            wheel.localPosition = localPos;

            // Tire
            CreatePart("Tire", PrimitiveType.Cylinder, wheel, _darkMat,
                Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.84f, 0.12f, 0.84f));

            // Rim
            CreatePart("Rim", PrimitiveType.Cylinder, wheel, _accentMat,
                Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.56f, 0.14f, 0.56f));

            // Hubcap glow
            CreatePart("Hub", PrimitiveType.Cylinder, wheel, _glowMat,
                Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.22f, 0.16f, 0.22f));

            // Cross Spokes so rolling rotation is clearly visible!
            CreatePart("SpokeA", PrimitiveType.Cube, wheel, _primaryMat,
                Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.62f, 0.10f));
            CreatePart("SpokeB", PrimitiveType.Cube, wheel, _primaryMat,
                Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.24f, 0.62f, 0.10f));

            return wheel;
        }

        private static GameObject CreatePart(string name, PrimitiveType type, Transform parent, Material mat, Vector3 pos, Vector3 rot, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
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
            MaterialLibrary.ApplyProps(_primaryMat, spec.Primary, spec.Metallic, spec.Smoothness);
            MaterialLibrary.ApplyProps(_accentMat, spec.Accent, Mathf.Min(1f, spec.Metallic + 0.1f), Mathf.Min(1f, spec.Smoothness + 0.08f));
            MaterialLibrary.ApplyProps(_darkMat, spec.Dark, 0.55f, 0.55f);
            MaterialLibrary.ApplyProps(_glowMat, spec.Glow, 0.15f, 0.95f, spec.Glow, 3.0f);
            if (_muzzleLight != null) _muzzleLight.color = spec.Glow;
        }

        public void TriggerRecoil()
        {
            _recoil = 0.22f;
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
            {
                _visualRoot.Rotate(Vector3.up, 38f * dt, Space.Self);
            }

            // Wheel rotation synced to horizontal movement
            float dx = transform.position.x - _lastX;
            _lastX = transform.position.x;
            if (Mathf.Abs(dx) > 0.0001f && _leftWheel != null && _rightWheel != null)
            {
                float rollDeg = -(dx / 0.42f) * Mathf.Rad2Deg;
                _leftWheel.Rotate(Vector3.right, rollDeg, Space.Self);
                _rightWheel.Rotate(Vector3.right, rollDeg, Space.Self);
            }

            // Barrel recoil spring-back
            if (_barrelGroup != null)
            {
                _recoil = Mathf.Lerp(_recoil, 0f, 18f * dt);
                _barrelGroup.localPosition = new Vector3(0f, 0.90f - _recoil, 0f);
                float stretch = 1f + _recoil * 0.65f;
                _barrelGroup.localScale = new Vector3(stretch, 1f - _recoil * 0.5f, stretch);
            }

            // Muzzle flash fade
            if (_muzzleLight != null)
            {
                if (_muzzleFlashTimer > 0f)
                {
                    _muzzleFlashTimer -= dt;
                    _muzzleLight.intensity = 6.5f * (_muzzleFlashTimer / 0.055f);
                }
                else
                {
                    _muzzleLight.intensity = 0f;
                }
            }

            // Shield dome pulse
            if (_shieldDome != null && _shieldDome.activeSelf)
            {
                _shieldDome.transform.Rotate(Vector3.up, 45f * dt, Space.Self);
                float pulse = 1.15f + Mathf.Sin(Time.time * 5f) * 0.04f;
                _shieldDome.transform.localScale = Vector3.one * pulse;
            }
        }
    }
}
