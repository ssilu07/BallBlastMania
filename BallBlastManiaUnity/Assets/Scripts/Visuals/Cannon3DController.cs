using BallBlastMania.Data;
using UnityEngine;

namespace BallBlastMania.Visuals
{
    /// <summary>
    /// Sculpted multi-silhouette 3D Cannon renderer supporting all 20 unlockable cannons:
    /// - Distinct 3D barrel, carriage, wheel, wing, horn, crystal, coil, and gyro assemblies per tier
    /// - Animated rotary Gatling barrels, orbiting gyro rings, hovering plasma cores, and pulsing wings
    /// - Recoil squash/stretch + muzzle flash light + holographic shield dome + wheel roll sync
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

        // Animated specialty sub-assemblies
        private Transform _rotaryCluster;
        private Transform _orbitRingA;
        private Transform _orbitRingB;
        private Transform _floatingCore;
        private Transform _wingLeft;
        private Transform _wingRight;
        private float _floatingCoreBaseY;
        private float _spinBoost;

        private Material _primaryMat;
        private Material _accentMat;
        private Material _darkMat;
        private Material _rubberMat;
        private Material _rimMat;
        private Material _glowMat;

        private CannonSilhouette _builtSilhouette = (CannonSilhouette)(-1);
        private float _recoil;
        private float _muzzleFlashTimer;
        private float _lastX;
        private bool _showcaseSpin;

        public Vector3 MuzzleWorldPosition => _muzzlePoint != null
            ? _muzzlePoint.position
            : transform.position + Vector3.up * 1.48f;

        public void Initialize(CannonType cannonType)
        {
            BuildModel(cannonType);
            ApplySkin(cannonType);
            _lastX = transform.position.x;
        }

        public void SetShowcaseMode(bool spin)
        {
            _showcaseSpin = spin;
            if (!spin && _visualRoot != null)
                _visualRoot.localRotation = Quaternion.identity;
        }

        private void EnsureMaterials()
        {
            _primaryMat ??= MaterialLibrary.CreateLit(new Color(0.23f, 0.30f, 0.40f), 0.68f, 0.78f);
            _accentMat  ??= MaterialLibrary.CreateLit(new Color(0.80f, 0.84f, 0.89f), 0.88f, 0.82f);
            _darkMat    ??= MaterialLibrary.CreateLit(new Color(0.12f, 0.16f, 0.23f), 0.48f, 0.55f);
            _rubberMat  ??= MaterialLibrary.CreateLit(new Color(0.08f, 0.10f, 0.13f), 0.08f, 0.22f);
            _rimMat     ??= MaterialLibrary.CreateLit(new Color(0.96f, 0.62f, 0.05f), 0.90f, 0.82f);
            _glowMat    ??= MaterialLibrary.CreateLit(new Color(0.0f, 0.90f, 1.0f), 0.15f, 0.95f, new Color(0.0f, 0.90f, 1.0f), 2.8f);
        }

        private void BuildModel(CannonType type)
        {
            var spec = CannonDatabase.Get(type);
            _builtSilhouette = spec.Silhouette;

            Quaternion prevRot = _visualRoot != null ? _visualRoot.localRotation : Quaternion.identity;
            bool wasShieldActive = _shieldDome != null && _shieldDome.activeSelf;

            if (_visualRoot != null) Destroy(_visualRoot.gameObject);
            _rotaryCluster = null;
            _orbitRingA = null;
            _orbitRingB = null;
            _floatingCore = null;
            _wingLeft = null;
            _wingRight = null;

            _visualRoot = new GameObject("CannonVisual").transform;
            _visualRoot.SetParent(transform, false);
            _visualRoot.localRotation = prevRot;

            if (customCannonPrefab != null)
            {
                var inst = Instantiate(customCannonPrefab, _visualRoot);
                inst.transform.localPosition = Vector3.zero;
                _muzzlePoint = new GameObject("MuzzlePoint").transform;
                _muzzlePoint.SetParent(_visualRoot, false);
                _muzzlePoint.localPosition = new Vector3(0f, 1.5f, 0f);
                return;
            }

            EnsureMaterials();

            // Shared Axle + Wheels + Chassis sculpted to match silhouette flavor
            bool tankTreads = spec.Silhouette == CannonSilhouette.RotaryGatling || spec.Silhouette == CannonSilhouette.VolcanicSpiked;
            bool cyberRims = spec.Silhouette == CannonSilhouette.CyberRailgun || spec.Silhouette == CannonSilhouette.QuantumGyro || spec.Silhouette == CannonSilhouette.NinjaTwinBlade;
            BuildChassisAndWheels(tankTreads, cyberRims, spec.Silhouette == CannonSilhouette.NinjaTwinBlade);

            _barrelGroup = new GameObject("BarrelGroup").transform;
            _barrelGroup.SetParent(_visualRoot, false);
            _barrelGroup.localPosition = new Vector3(0f, 0.28f, 0f);

            float muzzleY = 1.32f;

            switch (spec.Silhouette)
            {
                case CannonSilhouette.StandardMortar:
                case CannonSilhouette.ReinforcedBronze:
                case CannonSilhouette.AeroSilver:
                case CannonSilhouette.RoyalCrownGold:
                    muzzleY = BuildMortarSilhouette(spec.Silhouette);
                    break;

                case CannonSilhouette.GemCluster:
                case CannonSilhouette.DiamondPrism:
                    muzzleY = BuildGemSilhouette(spec.Silhouette == CannonSilhouette.DiamondPrism);
                    break;

                case CannonSilhouette.TwinVanePlatinum:
                    muzzleY = BuildTwinVanePlatinum();
                    break;

                case CannonSilhouette.VolcanicSpiked:
                    muzzleY = BuildVolcanicObsidian();
                    break;

                case CannonSilhouette.PhoenixWinged:
                    muzzleY = BuildPhoenixSilhouette();
                    break;

                case CannonSilhouette.CosmicOrbit:
                    muzzleY = BuildCosmicSilhouette();
                    break;

                case CannonSilhouette.CyberRailgun:
                    muzzleY = BuildCyberRailgun();
                    break;

                case CannonSilhouette.CryoCrystalTower:
                    muzzleY = BuildCryoCrystalTower();
                    break;

                case CannonSilhouette.TeslaArcTower:
                    muzzleY = BuildTeslaArcTower();
                    break;

                case CannonSilhouette.RotaryGatling:
                    muzzleY = BuildRotaryGatling();
                    break;

                case CannonSilhouette.NinjaTwinBlade:
                    muzzleY = BuildNinjaTwinBlade();
                    break;

                case CannonSilhouette.DragonWingedMaw:
                    muzzleY = BuildDragonFury();
                    break;

                case CannonSilhouette.SeraphAngel:
                    muzzleY = BuildSolarAngel();
                    break;

                case CannonSilhouette.QuantumGyro:
                    muzzleY = BuildQuantumNova();
                    break;
            }

            _muzzlePoint = new GameObject("MuzzlePoint").transform;
            _muzzlePoint.SetParent(_barrelGroup, false);
            _muzzlePoint.localPosition = new Vector3(0f, muzzleY, 0f);

            var lightObj = new GameObject("MuzzleLight");
            lightObj.transform.SetParent(_muzzlePoint, false);
            _muzzleLight = lightObj.AddComponent<Light>();
            _muzzleLight.type = LightType.Point;
            _muzzleLight.range = 5.5f;
            _muzzleLight.intensity = 0f;

            _shieldDome = CreateMeshPart("ShieldDome", ProceduralMeshFactory.FacetedSphere, _visualRoot,
                MaterialLibrary.CreateTransparentGlow(new Color(0.18f, 0.92f, 0.55f), 0.22f, 1.8f),
                new Vector3(0f, 0.65f, 0f), Vector3.zero, Vector3.one * 1.24f);
            _shieldDome.SetActive(wasShieldActive);
        }

        private void BuildChassisAndWheels(bool heavyTank, bool neonWheels, bool shurikenSpokes)
        {
            CreatePrimitivePart("Axle", PrimitiveType.Cylinder, _visualRoot, _darkMat,
                Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.14f, 0.72f, 0.14f));

            _leftWheel = BuildSculptedWheel("LeftWheel", -0.66f, neonWheels, shurikenSpokes);
            _rightWheel = BuildSculptedWheel("RightWheel", 0.66f, neonWheels, shurikenSpokes);

            float chassisW = heavyTank ? 1.02f : 0.92f;
            CreatePrimitivePart("ChassisBody", PrimitiveType.Cube, _visualRoot, _darkMat,
                new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(chassisW, 0.42f, 0.76f));

            foreach (float side in new[] { -1f, 1f })
            {
                CreatePrimitivePart(side < 0 ? "LeftCheek" : "RightCheek", PrimitiveType.Capsule, _visualRoot, _accentMat,
                    new Vector3(side * (chassisW * 0.48f), 0.44f, 0f), new Vector3(0f, 0f, side * 14f), new Vector3(0.18f, 0.24f, 0.18f));
                CreatePrimitivePart(side < 0 ? "LeftVent" : "RightVent", PrimitiveType.Capsule, _visualRoot, _glowMat,
                    new Vector3(side * (chassisW * 0.54f), 0.44f, 0f), new Vector3(0f, 0f, side * 14f), new Vector3(0.06f, 0.16f, 0.06f));
            }
        }

        private float BuildMortarSilhouette(CannonSilhouette tier)
        {
            CreateMeshPart("SculptedLatheBarrel", ProceduralMeshFactory.LatheCannonBarrel, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, Vector3.one);

            CreateMeshPart("LowerCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _rimMat,
                new Vector3(0f, 0.26f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.46f);
            CreateMeshPart("FrontCrest", ProceduralMeshFactory.OctahedronMesh, _barrelGroup,
                tier == CannonSilhouette.RoyalCrownGold ? _glowMat : _rimMat,
                new Vector3(0f, 0.28f, -0.46f), Vector3.zero,
                tier == CannonSilhouette.RoyalCrownGold ? new Vector3(0.18f, 0.22f, 0.08f) : new Vector3(0.13f, 0.16f, 0.06f));

            CreateMeshPart("MidGlowRing", ProceduralMeshFactory.TorusMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 0.66f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.36f);

            CreateMeshPart("MuzzleCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 1.20f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.38f);
            CreatePrimitivePart("MuzzleGlowCore", PrimitiveType.Sphere, _barrelGroup, _glowMat,
                new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.42f, 0.18f, 0.42f));

            if (tier == CannonSilhouette.ReinforcedBronze)
            {
                CreateMeshPart("UpperBrassBand", ProceduralMeshFactory.TorusMesh, _barrelGroup, _accentMat,
                    new Vector3(0f, 0.90f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.34f);
            }
            else if (tier == CannonSilhouette.AeroSilver)
            {
                AddSideStabilizerFins(0.44f, 0.56f, 0.72f);
            }
            else if (tier == CannonSilhouette.RoyalCrownGold)
            {
                AddCrownSpikes(6, 1.24f, 0.36f, 0.16f, _accentMat);
                CreateMeshPart("UpperCrownBand", ProceduralMeshFactory.TorusMesh, _barrelGroup, _rimMat,
                    new Vector3(0f, 0.96f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.35f);
            }
            return 1.32f;
        }

        private float BuildGemSilhouette(bool isDiamond)
        {
            CreateMeshPart("GemBarrel", ProceduralMeshFactory.LatheCannonBarrel, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, new Vector3(0.96f, 1.04f, 0.96f));

            // 4 crystal stabilizer fins cradling the barrel
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f;
                float rad = a * Mathf.Deg2Rad;
                CreateMeshPart($"GemFin_{i}", ProceduralMeshFactory.HexPrismMesh, _barrelGroup, _glowMat,
                    new Vector3(Mathf.Cos(rad) * 0.44f, 0.52f, Mathf.Sin(rad) * 0.44f),
                    new Vector3(0f, -a, -12f),
                    new Vector3(0.18f, 0.52f, 0.18f));
            }

            CreateMeshPart("GemCrest", ProceduralMeshFactory.CrystalGemMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 0.36f, -0.49f), new Vector3(0f, 45f, 0f), new Vector3(0.22f, 0.28f, 0.14f));
            CreateMeshPart("GemCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 1.24f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.37f);

            if (isDiamond)
            {
                _floatingCoreBaseY = 1.48f;
                _floatingCore = CreateMeshPart("DiamondPrismCrown", ProceduralMeshFactory.OctahedronMesh, _barrelGroup, _glowMat,
                    new Vector3(0f, _floatingCoreBaseY, 0f), Vector3.zero, new Vector3(0.22f, 0.26f, 0.22f)).transform;
                _orbitRingA = CreateMeshPart("DiamondHalo", ProceduralMeshFactory.ThinBevelRingMesh, _barrelGroup, _accentMat,
                    new Vector3(0f, 0.92f, 0f), new Vector3(72f, 0f, 15f), Vector3.one * 0.58f).transform;
                return 1.54f;
            }
            return 1.36f;
        }

        private float BuildTwinVanePlatinum()
        {
            CreateMeshPart("PlatBarrel", ProceduralMeshFactory.SleekRailBarrelMesh, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, Vector3.one);
            AddSideStabilizerFins(0.55f, 0.62f, 0.88f);
            CreateMeshPart("PlatCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 1.24f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.35f);
            CreateMeshPart("PlatCore", ProceduralMeshFactory.TorusMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 0.64f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.39f);
            return 1.38f;
        }

        private float BuildVolcanicObsidian()
        {
            CreateMeshPart("ObsidianBarrel", ProceduralMeshFactory.LatheCannonBarrel, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, new Vector3(1.06f, 1.0f, 1.06f));
            AddCrownSpikes(8, 0.38f, 0.50f, 0.26f, _glowMat);
            AddCrownSpikes(6, 1.22f, 0.38f, 0.18f, _accentMat);
            CreateMeshPart("MagmaRing", ProceduralMeshFactory.TorusMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 0.72f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.38f);
            CreatePrimitivePart("ObsidianCore", PrimitiveType.Sphere, _barrelGroup, _glowMat,
                new Vector3(0f, 1.18f, 0f), Vector3.zero, new Vector3(0.42f, 0.18f, 0.42f));
            return 1.34f;
        }

        private float BuildPhoenixSilhouette()
        {
            CreateMeshPart("PhoenixBarrel", ProceduralMeshFactory.LatheCannonBarrel, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, Vector3.one);
            CreateMeshPart("PhoenixCrest", ProceduralMeshFactory.OctahedronMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 0.44f, -0.47f), Vector3.zero, new Vector3(0.18f, 0.28f, 0.08f));
            CreateMeshPart("FlameCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 1.22f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.39f);
            AddAnimatedWings(0.44f, new Vector3(1.15f, 1.15f, 1.1f), _accentMat, _glowMat);
            return 1.34f;
        }

        private float BuildCosmicSilhouette()
        {
            CreateMeshPart("CosmicBarrel", ProceduralMeshFactory.SleekRailBarrelMesh, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, Vector3.one);
            CreatePrimitivePart("CosmicMuzzleOrb", PrimitiveType.Sphere, _barrelGroup, _glowMat,
                new Vector3(0f, 1.36f, 0f), Vector3.zero, Vector3.one * 0.34f);

            _orbitRingA = CreateMeshPart("SaturnRingA", ProceduralMeshFactory.ThinBevelRingMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 0.80f, 0f), new Vector3(68f, 0f, 20f), Vector3.one * 0.68f).transform;
            _orbitRingB = CreateMeshPart("SaturnRingB", ProceduralMeshFactory.ThinBevelRingMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 0.80f, 0f), new Vector3(-68f, 45f, -20f), Vector3.one * 0.56f).transform;
            return 1.44f;
        }

        private float BuildCyberRailgun()
        {
            // Futuristic dual-railgun barrel + glowing core + cyan/magenta wings
            CreateMeshPart("CyberCoreBarrel", ProceduralMeshFactory.SleekRailBarrelMesh, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, new Vector3(0.75f, 1.04f, 0.75f));

            foreach (float side in new[] { -1f, 1f })
            {
                CreatePrimitivePart(side < 0 ? "RailLeft" : "RailRight", PrimitiveType.Cube, _barrelGroup, _accentMat,
                    new Vector3(side * 0.34f, 0.78f, 0f), Vector3.zero, new Vector3(0.11f, 1.18f, 0.24f));
                CreatePrimitivePart(side < 0 ? "RailNeonLeft" : "RailNeonRight", PrimitiveType.Cube, _barrelGroup, _glowMat,
                    new Vector3(side * 0.41f, 0.82f, 0f), Vector3.zero, new Vector3(0.04f, 1.10f, 0.12f));
            }
            CreateMeshPart("CyberVisor", ProceduralMeshFactory.TorusMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 0.46f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.44f);
            AddAnimatedWings(0.38f, new Vector3(0.95f, 0.85f, 1f), _accentMat, _glowMat);
            return 1.44f;
        }

        private float BuildCryoCrystalTower()
        {
            // Layered hexagonal ice-crystal tower + orbiting frost shards
            CreateMeshPart("CryoMainHex", ProceduralMeshFactory.HexPrismMesh, _barrelGroup, _primaryMat,
                new Vector3(0f, 0.56f, 0f), Vector3.zero, new Vector3(0.78f, 1.24f, 0.78f));
            CreateMeshPart("CryoUpperHex", ProceduralMeshFactory.HexPrismMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 0.96f, 0f), new Vector3(0f, 30f, 0f), new Vector3(0.56f, 0.72f, 0.56f));

            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f;
                float rad = a * Mathf.Deg2Rad;
                CreateMeshPart($"FrostSpike_{i}", ProceduralMeshFactory.HexPrismMesh, _barrelGroup, _glowMat,
                    new Vector3(Mathf.Cos(rad) * 0.44f, 0.45f, Mathf.Sin(rad) * 0.44f),
                    new Vector3(Mathf.Sin(rad) * 18f, 0f, -Mathf.Cos(rad) * 18f),
                    new Vector3(0.20f, 0.58f, 0.20f));
            }

            _orbitRingA = new GameObject("FrostCrownOrbit").transform;
            _orbitRingA.SetParent(_barrelGroup, false);
            _orbitRingA.localPosition = new Vector3(0f, 1.28f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float rad = i * (120f * Mathf.Deg2Rad);
                CreateMeshPart($"OrbitalCrystal_{i}", ProceduralMeshFactory.OctahedronMesh, _orbitRingA, _glowMat,
                    new Vector3(Mathf.Cos(rad) * 0.42f, 0f, Mathf.Sin(rad) * 0.42f),
                    Vector3.zero, new Vector3(0.13f, 0.22f, 0.13f));
            }
            return 1.46f;
        }

        private float BuildTeslaArcTower()
        {
            // Copper & Neon-Blue Tesla Accelerator with 4 stacked capacitor rings + levitating lightning core
            CreateMeshPart("TeslaStem", ProceduralMeshFactory.SleekRailBarrelMesh, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, new Vector3(0.84f, 1.06f, 0.84f));

            float[] ringHeights = { 0.34f, 0.60f, 0.84f, 1.06f };
            float[] ringScales  = { 0.48f, 0.44f, 0.40f, 0.37f };
            for (int i = 0; i < ringHeights.Length; i++)
            {
                Material mat = (i % 2 == 0) ? _accentMat : _glowMat;
                CreateMeshPart($"TeslaCoil_{i}", ProceduralMeshFactory.TorusMesh, _barrelGroup, mat,
                    new Vector3(0f, ringHeights[i], 0f), new Vector3(90f, 0f, 0f), Vector3.one * ringScales[i]);
            }

            // 3 curved emitter prongs cradling the plasma orb
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                var prongPivot = new GameObject($"ProngPivot_{i}").transform;
                prongPivot.SetParent(_barrelGroup, false);
                prongPivot.localPosition = new Vector3(0f, 1.02f, 0f);
                prongPivot.localRotation = Quaternion.Euler(0f, a, 0f);
                CreateMeshPart("Prong", ProceduralMeshFactory.CurvedHornMesh, prongPivot, _accentMat,
                    new Vector3(0.22f, 0f, 0f), new Vector3(0f, 0f, -8f), new Vector3(0.45f, 0.45f, 0.45f));
            }

            _floatingCoreBaseY = 1.38f;
            _floatingCore = CreatePrimitivePart("TeslaPlasmaOrb", PrimitiveType.Sphere, _barrelGroup, _glowMat,
                new Vector3(0f, _floatingCoreBaseY, 0f), Vector3.zero, Vector3.one * 0.34f).transform;
            return 1.48f;
        }

        private float BuildRotaryGatling()
        {
            // Heavy armored breech + spinning 6-barrel Gatling cluster
            CreateMeshPart("GatlingBreech", ProceduralMeshFactory.CylinderMesh, _barrelGroup, _primaryMat,
                new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.76f, 0.26f, 0.76f));
            CreateMeshPart("AmmoCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 0.36f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.42f);

            _rotaryCluster = new GameObject("RotaryBarrels").transform;
            _rotaryCluster.SetParent(_barrelGroup, false);
            _rotaryCluster.localPosition = new Vector3(0f, 0.38f, 0f);

            const int barrels = 6;
            for (int i = 0; i < barrels; i++)
            {
                float rad = i * (360f / barrels) * Mathf.Deg2Rad;
                float bx = Mathf.Cos(rad) * 0.23f;
                float bz = Mathf.Sin(rad) * 0.23f;
                CreatePrimitivePart($"GBarrel_{i}", PrimitiveType.Cylinder, _rotaryCluster, _accentMat,
                    new Vector3(bx, 0.50f, bz), Vector3.zero, new Vector3(0.11f, 0.50f, 0.11f));
                CreatePrimitivePart($"GTip_{i}", PrimitiveType.Cylinder, _rotaryCluster, _glowMat,
                    new Vector3(bx, 0.99f, bz), Vector3.zero, new Vector3(0.125f, 0.04f, 0.125f));
            }
            // Central drive shaft & muzzle clamp ring
            CreatePrimitivePart("CenterShaft", PrimitiveType.Cylinder, _rotaryCluster, _darkMat,
                new Vector3(0f, 0.50f, 0f), Vector3.zero, new Vector3(0.16f, 0.50f, 0.16f));
            CreateMeshPart("MidClamp", ProceduralMeshFactory.TorusMesh, _rotaryCluster, _primaryMat,
                new Vector3(0f, 0.54f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.33f);
            CreateMeshPart("MuzzleClamp", ProceduralMeshFactory.TorusMesh, _rotaryCluster, _accentMat,
                new Vector3(0f, 0.92f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.33f);
            return 1.44f;
        }

        private float BuildNinjaTwinBlade()
        {
            // Matte-carbon katana-bladed cannon + glowing crimson visor slit
            CreateMeshPart("NinjaBarrel", ProceduralMeshFactory.SleekRailBarrelMesh, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, new Vector3(0.92f, 1.02f, 0.92f));
            CreatePrimitivePart("ShinobiVisor", PrimitiveType.Cube, _barrelGroup, _glowMat,
                new Vector3(0f, 0.52f, -0.36f), Vector3.zero, new Vector3(0.42f, 0.07f, 0.08f));
            CreateMeshPart("NinjaCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 1.18f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.33f);

            // Twin katana blades sweeping upward along left/right flanks
            AddAnimatedWings(0.42f, new Vector3(0.95f, 1.38f, 0.85f), _accentMat, _glowMat);
            AddCrownSpikes(4, 1.16f, 0.32f, 0.15f, _glowMat);
            return 1.38f;
        }

        private float BuildDragonFury()
        {
            // Sculpted crimson & gold Dragon Cannon with sweeping dragon wings + curved golden horns!
            CreateMeshPart("DragonBarrel", ProceduralMeshFactory.LatheCannonBarrel, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, new Vector3(1.06f, 1.06f, 1.06f));
            CreateMeshPart("DragonChest", ProceduralMeshFactory.OctahedronMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 0.40f, -0.49f), Vector3.zero, new Vector3(0.22f, 0.30f, 0.10f));
            CreateMeshPart("DragonCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 1.24f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.41f);
            CreatePrimitivePart("DragonMagmaCore", PrimitiveType.Sphere, _barrelGroup, _glowMat,
                new Vector3(0f, 1.20f, 0f), Vector3.zero, new Vector3(0.42f, 0.22f, 0.42f));

            // Dual Curved Dragon Horns (symmetric via Y=180 rotation, no negative scale!)
            foreach (float side in new[] { -1f, 1f })
            {
                CreateMeshPart(side < 0 ? "HornL" : "HornR", ProceduralMeshFactory.CurvedHornMesh, _barrelGroup, _accentMat,
                    new Vector3(side * 0.28f, 1.10f, 0.06f),
                    new Vector3(12f, side < 0 ? 180f : 0f, 0f),
                    new Vector3(0.68f, 0.56f, 0.68f));
            }
            AddAnimatedWings(0.46f, new Vector3(1.22f, 1.26f, 1.05f), _primaryMat, _accentMat);
            return 1.40f;
        }

        private float BuildSolarAngel()
        {
            // Pearl & Gold Seraphim Cannon with double-feathered Archangel wings + floating halo!
            CreateMeshPart("SeraphBarrel", ProceduralMeshFactory.LatheCannonBarrel, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, Vector3.one);
            CreateMeshPart("SunCollar", ProceduralMeshFactory.TorusMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 1.20f, 0f), new Vector3(90f, 0f, 0f), Vector3.one * 0.39f);
            CreateMeshPart("SunCrest", ProceduralMeshFactory.CrystalGemMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 0.42f, -0.46f), Vector3.zero, new Vector3(0.20f, 0.26f, 0.08f));

            AddAnimatedWings(0.42f, new Vector3(1.25f, 1.28f, 1.0f), _primaryMat, _accentMat, doubleFeathered: true);

            _orbitRingA = CreateMeshPart("AngelHalo", ProceduralMeshFactory.ThinBevelRingMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 1.46f, 0f), new Vector3(84f, 0f, 0f), Vector3.one * 0.54f).transform;
            _floatingCoreBaseY = 1.24f;
            _floatingCore = CreatePrimitivePart("SolarOrb", PrimitiveType.Sphere, _barrelGroup, _glowMat,
                new Vector3(0f, _floatingCoreBaseY, 0f), Vector3.zero, Vector3.one * 0.38f).transform;
            return 1.44f;
        }

        private float BuildQuantumNova()
        {
            // Forked magnetic prongs cradling dual intersecting 3D gyroscope rings + glowing singularity core
            CreateMeshPart("QuantumBase", ProceduralMeshFactory.SleekRailBarrelMesh, _barrelGroup, _primaryMat,
                Vector3.zero, Vector3.zero, new Vector3(1.0f, 0.62f, 1.0f));

            foreach (float side in new[] { -1f, 1f })
            {
                CreateMeshPart(side < 0 ? "MagForkL" : "MagForkR", ProceduralMeshFactory.CurvedHornMesh, _barrelGroup, _accentMat,
                    new Vector3(side * 0.30f, 0.52f, 0f),
                    new Vector3(0f, side < 0 ? 180f : 0f, 0f),
                    new Vector3(0.75f, 0.82f, 0.75f));
            }

            _floatingCoreBaseY = 1.12f;
            _floatingCore = CreatePrimitivePart("SingularityOrb", PrimitiveType.Sphere, _barrelGroup, _glowMat,
                new Vector3(0f, _floatingCoreBaseY, 0f), Vector3.zero, Vector3.one * 0.40f).transform;

            _orbitRingA = CreateMeshPart("GyroRingA", ProceduralMeshFactory.ThinBevelRingMesh, _barrelGroup, _glowMat,
                new Vector3(0f, 1.12f, 0f), new Vector3(65f, 0f, 18f), Vector3.one * 0.62f).transform;
            _orbitRingB = CreateMeshPart("GyroRingB", ProceduralMeshFactory.ThinBevelRingMesh, _barrelGroup, _accentMat,
                new Vector3(0f, 1.12f, 0f), new Vector3(-65f, 35f, -22f), Vector3.one * 0.50f).transform;
            return 1.46f;
        }

        private void AddSideStabilizerFins(float xOffset, float yOffset, float scale)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                CreateMeshPart(side < 0 ? "FinL" : "FinR", ProceduralMeshFactory.WingBladeMesh, _barrelGroup, _accentMat,
                    new Vector3(side * xOffset, yOffset, 0f),
                    new Vector3(0f, side < 0 ? 180f : 0f, 0f),
                    new Vector3(0.55f * scale, 0.75f * scale, 1.0f));
            }
        }

        private void AddAnimatedWings(float xStart, Vector3 wingScale, Material mainMat, Material trimMat, bool doubleFeathered = false)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var pivot = new GameObject(side < 0 ? "WingPivotL" : "WingPivotR").transform;
                pivot.SetParent(_barrelGroup, false);
                pivot.localPosition = new Vector3(side * xStart, 0.48f, 0.14f);
                pivot.localRotation = Quaternion.Euler(0f, side < 0 ? 180f : 0f, 0f);

                CreateMeshPart("PrimaryWing", ProceduralMeshFactory.WingBladeMesh, pivot, mainMat,
                    Vector3.zero, Vector3.zero, wingScale);
                CreateMeshPart("LowerWing", ProceduralMeshFactory.WingBladeMesh, pivot, trimMat,
                    new Vector3(0.05f, -0.14f, -0.02f), new Vector3(0f, 0f, -18f), wingScale * 0.72f);
                if (doubleFeathered)
                {
                    CreateMeshPart("UpperPlume", ProceduralMeshFactory.WingBladeMesh, pivot, trimMat,
                        new Vector3(-0.02f, 0.14f, 0.02f), new Vector3(0f, 0f, 14f), wingScale * 0.85f);
                }

                if (side < 0) _wingLeft = pivot;
                else _wingRight = pivot;
            }
        }

        private void AddCrownSpikes(int count, float yPos, float radius, float scale, Material mat)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * (360f / count);
                float rad = a * Mathf.Deg2Rad;
                CreateMeshPart($"Spike_{i}", ProceduralMeshFactory.ConeMesh, _barrelGroup, mat,
                    new Vector3(Mathf.Cos(rad) * radius, yPos, Mathf.Sin(rad) * radius),
                    new Vector3(Mathf.Sin(rad) * 24f, 0f, -Mathf.Cos(rad) * 24f),
                    new Vector3(scale, scale * 1.9f, scale));
            }
        }

        private Transform BuildSculptedWheel(string name, float xPos, bool neonRim, bool shurikenSpokes)
        {
            var wheel = new GameObject(name).transform;
            wheel.SetParent(_visualRoot, false);
            wheel.localPosition = new Vector3(xPos, 0f, 0f);

            CreateMeshPart("Tire", ProceduralMeshFactory.TorusMesh, wheel, _rubberMat,
                Vector3.zero, new Vector3(0f, 90f, 0f), new Vector3(0.35f, 0.35f, 0.95f));

            for (int i = 0; i < 12; i++)
            {
                float a = i * (360f / 12f) * Mathf.Deg2Rad;
                CreatePrimitivePart($"Tread_{i}", PrimitiveType.Cube, wheel, _rubberMat,
                    new Vector3(0f, Mathf.Sin(a) * 0.41f, Mathf.Cos(a) * 0.41f),
                    new Vector3(-i * 30f, 0f, 0f),
                    new Vector3(0.20f, 0.055f, 0.075f));
            }

            CreateMeshPart("AlloyRim", ProceduralMeshFactory.TorusMesh, wheel, neonRim ? _glowMat : _accentMat,
                Vector3.zero, new Vector3(0f, 90f, 0f), Vector3.one * 0.25f);
            CreatePrimitivePart("GoldHub", PrimitiveType.Cylinder, wheel, _rimMat,
                Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.22f, 0.11f, 0.22f));
            CreatePrimitivePart("GlowCap", PrimitiveType.Cylinder, wheel, _glowMat,
                new Vector3(Mathf.Sign(xPos) * 0.115f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.11f, 0.02f, 0.11f));

            int spokes = shurikenSpokes ? 4 : 3;
            for (int i = 0; i < spokes; i++)
            {
                float angle = i * (180f / spokes);
                CreatePrimitivePart($"Spoke_{i}", shurikenSpokes ? PrimitiveType.Cube : PrimitiveType.Cylinder, wheel,
                    shurikenSpokes ? _accentMat : _accentMat,
                    Vector3.zero, new Vector3(angle, 0f, 0f),
                    shurikenSpokes ? new Vector3(0.06f, 0.46f, 0.06f) : new Vector3(0.05f, 0.24f, 0.05f));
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
            return ProceduralMeshFactory.CreateMeshObject(name, ProceduralMeshFactory.GetPrimitiveMesh(type), parent, mat, pos, rot, scale);
        }

        public void ApplySkin(CannonType type)
        {
            var spec = CannonDatabase.Get(type);
            if (_primaryMat == null || _builtSilhouette != spec.Silhouette)
            {
                BuildModel(type);
            }
            if (_primaryMat == null) return;

            MaterialLibrary.ApplyProps(_primaryMat, spec.Primary, Mathf.Max(0.55f, spec.Metallic), Mathf.Max(0.72f, spec.Smoothness));
            MaterialLibrary.ApplyProps(_accentMat, spec.Accent, Mathf.Min(1f, spec.Metallic + 0.12f), Mathf.Min(1f, spec.Smoothness + 0.08f));
            MaterialLibrary.ApplyProps(_darkMat, spec.Dark, 0.48f, 0.55f);
            MaterialLibrary.ApplyProps(_rimMat, spec.Accent, 0.90f, 0.84f);
            MaterialLibrary.ApplyProps(_glowMat, spec.Glow, 0.15f, 0.95f, spec.Glow, 3.1f);
            if (_muzzleLight != null) _muzzleLight.color = spec.Glow;
        }

        public void TriggerRecoil()
        {
            _recoil = 0.20f;
            _muzzleFlashTimer = 0.055f;
            _spinBoost = 720f;
        }

        public void SetShieldActive(bool active)
        {
            if (_shieldDome != null && _shieldDome.activeSelf != active)
                _shieldDome.SetActive(active);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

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
                _recoil = Mathf.Lerp(_recoil, 0f, 18f * dt);
                _barrelGroup.localPosition = new Vector3(0f, 0.28f - _recoil, 0f);
                float stretch = 1f + _recoil * 0.55f;
                float squashY = Mathf.Max(0.75f, 1f - _recoil * 0.42f);
                _barrelGroup.localScale = new Vector3(stretch, squashY, stretch);
            }
            if (_visualRoot != null && !_showcaseSpin)
            {
                float rootSquash = 1f + _recoil * 0.28f;
                _visualRoot.localScale = new Vector3(rootSquash, 1f - _recoil * 0.20f, rootSquash);
            }

            // Specialty Cannon Animations
            if (_rotaryCluster != null)
            {
                _spinBoost = Mathf.Lerp(_spinBoost, 110f, 3.5f * dt);
                _rotaryCluster.Rotate(Vector3.up, _spinBoost * dt, Space.Self);
            }
            if (_orbitRingA != null)
            {
                _orbitRingA.Rotate(new Vector3(22f, 95f, 14f) * dt, Space.Self);
            }
            if (_orbitRingB != null)
            {
                _orbitRingB.Rotate(new Vector3(-34f, -110f, 20f) * dt, Space.Self);
            }
            if (_floatingCore != null)
            {
                _floatingCore.localPosition = new Vector3(0f, _floatingCoreBaseY + Mathf.Sin(t * 3.6f) * 0.045f, 0f);
                _floatingCore.Rotate(Vector3.up, 78f * dt, Space.Self);
            }
            if (_wingLeft != null && _wingRight != null)
            {
                float flap = Mathf.Sin(t * 3.2f) * 6.5f + _recoil * 45f;
                _wingLeft.localRotation = Quaternion.Euler(0f, 180f, flap);
                _wingRight.localRotation = Quaternion.Euler(0f, 0f, flap);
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
                _shieldDome.transform.localScale = Vector3.one * (1.24f + Mathf.Sin(t * 5f) * 0.04f);
            }
        }
    }
}
