using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    public enum ScrapProcessStage
    {
        Raw = 0,
        Sorted = 1,
        Shredded = 2,
        Washed = 3,
        Melted = 4,
        Packed = 5
    }

    /// <summary>
    /// Pooled conveyor scrap piece using custom sculpted 3D meshes (gears, tires, bottles, drums,
    /// jagged metallic shards, pellets, trapezoid ingots, and eco canisters) across all 6 stages.
    /// </summary>
    public class ScrapItemView : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;

        private GameObject _rawVisual;
        private GameObject[] _rawVariants;
        private GameObject _sortedVisual;
        private GameObject _shreddedVisual;
        private GameObject _washedVisual;
        private GameObject _meltedVisual;
        private GameObject _packedVisual;

        private int _waypointIndex;
        private ScrapProcessStage _stage;
        private double _valueMultiplier = 1.0;
        private bool _isBeingProcessed;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private static readonly Color[] RawAccentColors =
        {
            new Color(0.92f, 0.36f, 0.22f),
            new Color(0.24f, 0.72f, 0.96f),
            new Color(0.95f, 0.74f, 0.18f),
            new Color(0.26f, 0.86f, 0.48f)
        };

        public int WaypointIndex
        {
            get => _waypointIndex;
            set => _waypointIndex = value;
        }

        public bool IsBeingProcessed
        {
            get => _isBeingProcessed;
            set => _isBeingProcessed = value;
        }

        public ScrapProcessStage ProcessStage => _stage;
        public double ValueMultiplier => _valueMultiplier;

        private void Awake()
        {
            if (_renderer == null)
                _renderer = GetComponentInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        /// <summary>
        /// Builds distinct multi-part sculpted 3D recycling assets per stage once per pooled instance.
        /// </summary>
        public void InitializeVisuals(Material scrapMat, Material crateMat, Material metalMat, Material ecoMat)
        {
            if (_rawVisual != null) return;

            Material baseMat = scrapMat != null ? scrapMat : (_renderer != null ? _renderer.sharedMaterial : null);
            Material wood = crateMat != null ? crateMat : baseMat;
            Material metal = metalMat != null ? metalMat : baseMat;
            Material eco = ecoMat != null ? ecoMat : baseMat;

            // 1. RAW SCRAP (4 distinct junk varieties - NO plain cubes!)
            _rawVisual = new GameObject("RawCluster");
            _rawVisual.transform.SetParent(transform, false);
            _rawVariants = new GameObject[4];

            // Variant 0: Crushed Beverage Bottle + Red Aluminum Can
            var v0 = new GameObject("Raw_BottleAndCan");
            v0.transform.SetParent(_rawVisual.transform, false);
            var btl = AddMeshPart(v0.transform, ScrapMeshLibrary.BottleMesh, new Vector3(-0.07f, 0.10f, 0.02f), Vector3.one * 1.15f, Quaternion.Euler(14f, 20f, 78f), baseMat);
            TintRenderer(btl, new Color(0.18f, 0.78f, 0.98f));
            var can = AddMeshPart(v0.transform, ScrapMeshLibrary.DrumMesh, new Vector3(0.09f, 0.10f, -0.05f), new Vector3(0.95f, 0.82f, 0.85f), Quaternion.Euler(0f, -24f, 0f), baseMat);
            TintRenderer(can, new Color(0.94f, 0.30f, 0.24f));
            _rawVariants[0] = v0;

            // Variant 1: Industrial Steel Cog Gear + Copper Pipe Section
            var v1 = new GameObject("Raw_GearAndPipe");
            v1.transform.SetParent(_rawVisual.transform, false);
            var gear = AddMeshPart(v1.transform, ScrapMeshLibrary.GearMesh, new Vector3(-0.03f, 0.055f, 0f), Vector3.one * 1.25f, Quaternion.Euler(10f, 15f, 0f), metal);
            var pipe = AddPart(v1.transform, PrimitiveType.Cylinder, new Vector3(0.08f, 0.13f, 0.04f), new Vector3(0.09f, 0.14f, 0.09f), Quaternion.Euler(42f, 18f, 62f), baseMat);
            TintRenderer(pipe, new Color(0.95f, 0.56f, 0.18f));
            _rawVariants[1] = v1;

            // Variant 2: Hollow Rubber Scrap Tire + Gold Microchip Plate
            var v2 = new GameObject("Raw_TireAndEwaste");
            v2.transform.SetParent(_rawVisual.transform, false);
            var tire = AddMeshPart(v2.transform, ScrapMeshLibrary.TireMesh, new Vector3(0f, 0.075f, 0f), new Vector3(1.22f, 1.30f, 1.22f), Quaternion.Euler(14f, 0f, 8f), baseMat);
            TintRenderer(tire, new Color(0.14f, 0.18f, 0.24f));
            var chip = AddMeshPart(v2.transform, ScrapMeshLibrary.HexPelletMesh, new Vector3(0.04f, 0.11f, 0.02f), new Vector3(1.2f, 0.45f, 1.2f), Quaternion.Euler(-16f, 22f, 0f), baseMat);
            TintRenderer(chip, new Color(0.96f, 0.78f, 0.20f));
            _rawVariants[2] = v2;

            // Variant 3: Dented Steel Drum + Emerald Glass Flask
            var v3 = new GameObject("Raw_DrumAndGlass");
            v3.transform.SetParent(_rawVisual.transform, false);
            var drum = AddMeshPart(v3.transform, ScrapMeshLibrary.DrumMesh, new Vector3(-0.06f, 0.13f, -0.02f), Vector3.one * 1.05f, Quaternion.Euler(10f, 0f, -12f), baseMat);
            TintRenderer(drum, new Color(0.24f, 0.58f, 0.96f));
            var glass = AddMeshPart(v3.transform, ScrapMeshLibrary.BottleMesh, new Vector3(0.09f, 0.12f, 0.06f), Vector3.one * 0.92f, Quaternion.Euler(-22f, 40f, 65f), baseMat);
            TintRenderer(glass, new Color(0.22f, 0.88f, 0.52f));
            _rawVariants[3] = v3;
            _renderer = gear;

            // 2. SORTED SCRAP — Cylindrical sorted pipe/can bundle tied with twin steel hoops (NOT a box!)
            _sortedVisual = new GameObject("SortedCylinderBundle");
            _sortedVisual.transform.SetParent(transform, false);
            var c1 = AddMeshPart(v: _sortedVisual.transform, ScrapMeshLibrary.DrumMesh, new Vector3(-0.07f, 0.095f, 0f), new Vector3(0.85f, 1.22f, 0.85f), Quaternion.Euler(90f, 0f, 0f), baseMat);
            var c2 = AddMeshPart(v: _sortedVisual.transform, ScrapMeshLibrary.DrumMesh, new Vector3(0.07f, 0.095f, 0f), new Vector3(0.85f, 1.22f, 0.85f), Quaternion.Euler(90f, 0f, 0f), baseMat);
            var c3 = AddMeshPart(v: _sortedVisual.transform, ScrapMeshLibrary.BottleMesh, new Vector3(0f, 0.19f, 0.02f), new Vector3(0.95f, 1.10f, 0.95f), Quaternion.Euler(90f, 0f, 0f), baseMat);
            TintRenderer(c1, new Color(0.18f, 0.72f, 0.98f));
            TintRenderer(c2, new Color(0.14f, 0.82f, 0.72f));
            TintRenderer(c3, new Color(0.94f, 0.76f, 0.22f));
            AddMeshPart(v: _sortedVisual.transform, ScrapMeshLibrary.TireMesh, new Vector3(0f, 0.125f, 0.02f), new Vector3(1.18f, 0.45f, 1.18f), Quaternion.Euler(90f, 0f, 0f), metal);

            // 3. SHREDDED SCRAP — Flared metal hopper tray overflowing with jagged metallic shards & copper rings!
            _shreddedVisual = new GameObject("ShreddedShardsTray");
            _shreddedVisual.transform.SetParent(transform, false);
            AddMeshPart(_shreddedVisual.transform, ScrapMeshLibrary.PanMesh, new Vector3(0f, 0.01f, 0f), Vector3.one * 1.15f, Quaternion.identity, metal);
            var sh1 = AddMeshPart(_shreddedVisual.transform, ScrapMeshLibrary.ShardMesh, new Vector3(-0.07f, 0.095f, -0.04f), new Vector3(1.15f, 1.1f, 1.15f), Quaternion.Euler(18f, 25f, -15f), baseMat);
            var sh2 = AddMeshPart(_shreddedVisual.transform, ScrapMeshLibrary.ShardMesh, new Vector3(0.06f, 0.11f, 0.04f), new Vector3(1.05f, 1.2f, 0.95f), Quaternion.Euler(-24f, 70f, 20f), metal);
            var sh3 = AddMeshPart(_shreddedVisual.transform, ScrapMeshLibrary.ShardMesh, new Vector3(0.01f, 0.125f, -0.05f), new Vector3(0.95f, 1.0f, 1.10f), Quaternion.Euler(35f, -45f, 12f), baseMat);
            var coil = AddMeshPart(_shreddedVisual.transform, ScrapMeshLibrary.GearMesh, new Vector3(-0.02f, 0.105f, 0.06f), Vector3.one * 0.62f, Quaternion.Euler(32f, 10f, -20f), baseMat);
            TintRenderer(sh1, new Color(0.96f, 0.68f, 0.18f));
            TintRenderer(sh2, new Color(0.84f, 0.90f, 0.96f));
            TintRenderer(sh3, new Color(0.24f, 0.80f, 0.98f));
            TintRenderer(coil, new Color(0.94f, 0.44f, 0.22f));

            // 4. WASHED SCRAP — Clean Eco-Pellet hexagonal pucks & glossy spheres in clean shallow tray
            _washedVisual = new GameObject("WashedEcoPellets");
            _washedVisual.transform.SetParent(transform, false);
            AddMeshPart(_washedVisual.transform, ScrapMeshLibrary.PanMesh, new Vector3(0f, 0.01f, 0f), Vector3.one * 1.10f, Quaternion.identity, metal);
            var pel1 = AddMeshPart(_washedVisual.transform, ScrapMeshLibrary.HexPelletMesh, new Vector3(-0.07f, 0.04f, -0.03f), Vector3.one * 1.05f, Quaternion.identity, eco);
            var pel2 = AddMeshPart(_washedVisual.transform, ScrapMeshLibrary.HexPelletMesh, new Vector3(0.07f, 0.04f, -0.03f), Vector3.one * 1.05f, Quaternion.identity, baseMat);
            var pel3 = AddMeshPart(_washedVisual.transform, ScrapMeshLibrary.HexPelletMesh, new Vector3(0f, 0.04f, 0.07f), Vector3.one * 1.05f, Quaternion.identity, metal);
            var topPearl = AddPart(_washedVisual.transform, PrimitiveType.Sphere, new Vector3(0f, 0.145f, 0f), new Vector3(0.13f, 0.11f, 0.13f), Quaternion.identity, eco);
            TintRenderer(pel1, new Color(0.16f, 0.86f, 0.64f));
            TintRenderer(pel2, new Color(0.22f, 0.78f, 0.98f));
            TintRenderer(pel3, new Color(0.86f, 0.92f, 0.98f));
            TintRenderer(topPearl, new Color(0.30f, 0.95f, 0.68f));

            // 5. MELTED SCRAP — Stacked Beveled Trapezoid Gold & Platinum Bullion Ingots!
            _meltedVisual = new GameObject("MeltedBullionIngots");
            _meltedVisual.transform.SetParent(transform, false);
            var ing1 = AddMeshPart(_meltedVisual.transform, ScrapMeshLibrary.IngotMesh, new Vector3(-0.095f, 0.02f, 0f), Vector3.one * 1.05f, Quaternion.identity, baseMat);
            var ing2 = AddMeshPart(_meltedVisual.transform, ScrapMeshLibrary.IngotMesh, new Vector3(0.095f, 0.02f, 0f), Vector3.one * 1.05f, Quaternion.identity, baseMat);
            var ing3 = AddMeshPart(_meltedVisual.transform, ScrapMeshLibrary.IngotMesh, new Vector3(0f, 0.115f, 0f), Vector3.one * 1.05f, Quaternion.Euler(0f, 90f, 0f), metal);
            TintRenderer(ing1, new Color(0.98f, 0.76f, 0.18f));
            TintRenderer(ing2, new Color(0.98f, 0.76f, 0.18f));
            TintRenderer(ing3, new Color(0.92f, 0.96f, 1.0f));

            // 6. PACKED SCRAP — Twin Sealed Emerald Eco Canisters with Glowing Caps on Wood Pallet Skid!
            _packedVisual = new GameObject("PackedEcoCanisters");
            _packedVisual.transform.SetParent(transform, false);
            AddPart(_packedVisual.transform, PrimitiveType.Cube, new Vector3(-0.09f, 0.025f, 0f), new Vector3(0.09f, 0.045f, 0.32f), Quaternion.identity, wood);
            AddPart(_packedVisual.transform, PrimitiveType.Cube, new Vector3(0.09f, 0.025f, 0f), new Vector3(0.09f, 0.045f, 0.32f), Quaternion.identity, wood);
            var pod1 = AddMeshPart(_packedVisual.transform, ScrapMeshLibrary.DrumMesh, new Vector3(-0.085f, 0.165f, 0f), new Vector3(0.96f, 1.0f, 0.96f), Quaternion.identity, eco);
            var pod2 = AddMeshPart(_packedVisual.transform, ScrapMeshLibrary.DrumMesh, new Vector3(0.085f, 0.165f, 0f), new Vector3(0.96f, 1.0f, 0.96f), Quaternion.identity, eco);
            var cap1 = AddMeshPart(_packedVisual.transform, ScrapMeshLibrary.HexPelletMesh, new Vector3(-0.085f, 0.275f, 0f), new Vector3(0.65f, 0.45f, 0.65f), Quaternion.identity, baseMat);
            var cap2 = AddMeshPart(_packedVisual.transform, ScrapMeshLibrary.HexPelletMesh, new Vector3(0.085f, 0.275f, 0f), new Vector3(0.65f, 0.45f, 0.65f), Quaternion.identity, baseMat);
            TintRenderer(pod1, new Color(0.14f, 0.84f, 0.50f));
            TintRenderer(pod2, new Color(0.14f, 0.84f, 0.50f));
            TintRenderer(cap1, new Color(0.98f, 0.82f, 0.20f));
            TintRenderer(cap2, new Color(0.24f, 0.84f, 0.98f));
        }

        public void ResetForSpawn(int variantSeed)
        {
            _waypointIndex = 0;
            _stage = ScrapProcessStage.Raw;
            _valueMultiplier = 1.0;
            _isBeingProcessed = false;

            transform.localScale = Vector3.one;
            transform.rotation = Quaternion.Euler(0f, (variantSeed * 37) % 360, 0f);
            if (_rawVariants != null && _rawVariants.Length > 0)
            {
                int pick = Mathf.Abs(variantSeed) % _rawVariants.Length;
                for (int i = 0; i < _rawVariants.Length; i++)
                {
                    if (_rawVariants[i] != null)
                        _rawVariants[i].SetActive(i == pick);
                }
            }
            SetActiveStageVisual(ScrapProcessStage.Raw);

            if (_renderer != null)
                TintRenderer(_renderer, RawAccentColors[Mathf.Abs(variantSeed) % RawAccentColors.Length]);
        }

        public void AdvanceStage(ScrapProcessStage nextStage, double stageValueMultiplier = 1.45)
        {
            if (nextStage <= _stage) return;
            _stage = nextStage;
            _valueMultiplier *= stageValueMultiplier;

            transform.rotation = Quaternion.identity;
            SetActiveStageVisual(_stage);
        }

        private void SetActiveStageVisual(ScrapProcessStage stage)
        {
            if (_rawVisual != null) _rawVisual.SetActive(stage == ScrapProcessStage.Raw);
            if (_sortedVisual != null) _sortedVisual.SetActive(stage == ScrapProcessStage.Sorted);
            if (_shreddedVisual != null) _shreddedVisual.SetActive(stage == ScrapProcessStage.Shredded);
            if (_washedVisual != null) _washedVisual.SetActive(stage == ScrapProcessStage.Washed);
            if (_meltedVisual != null) _meltedVisual.SetActive(stage == ScrapProcessStage.Melted);
            if (_packedVisual != null) _packedVisual.SetActive(stage == ScrapProcessStage.Packed);
        }

        private void TintRenderer(Renderer ren, Color col)
        {
            if (ren == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            ren.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, col);
            _mpb.SetColor(ColorId, col);
            ren.SetPropertyBlock(_mpb);
        }

        private static Renderer AddPart(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Quaternion rot, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot;
            Object.Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
                r.sharedMaterial = mat;
            return r;
        }

        private static Renderer AddMeshPart(Transform v, Mesh mesh, Vector3 localPos, Vector3 scale, Quaternion rot, Material mat)
        {
            var go = new GameObject(mesh != null ? mesh.name : "ScrapPart");
            go.transform.SetParent(v, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null)
                mr.sharedMaterial = mat;
            return mr;
        }
    }
}
