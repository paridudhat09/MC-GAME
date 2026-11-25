using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    public enum ScrapProcessStage
    {
        Raw = 0,
        Sorted = 1,
        Shredded = 2,
        Washed = 3
    }

    /// <summary>
    /// Pooled conveyor scrap piece whose 3D model cluster, tint, and base coin value evolve cleanly
    /// as it passes Sorter, Shredder, and Washer stations.
    /// </summary>
    public class ScrapItemView : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;

        private GameObject _rawVisual;
        private GameObject _sortedVisual;
        private GameObject _shreddedVisual;
        private GameObject _washedVisual;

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
            new Color(0.24f, 0.68f, 0.96f),
            new Color(0.95f, 0.72f, 0.18f),
            new Color(0.45f, 0.85f, 0.42f)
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
        /// Builds multi-piece stage meshes once per pooled instance for clear visual progression.
        /// </summary>
        public void InitializeVisuals(Material scrapMat, Material crateMat, Material metalMat, Material ecoMat)
        {
            if (_rawVisual != null) return;

            Material tintBase = scrapMat != null ? scrapMat : (_renderer != null ? _renderer.sharedMaterial : null);
            Material wood = crateMat != null ? crateMat : tintBase;
            Material metal = metalMat != null ? metalMat : tintBase;
            Material eco = ecoMat != null ? ecoMat : tintBase;

            // 1. Raw mixed scrap cluster (vivid plastic bottle + tilted scrap cube + metal lid)
            _rawVisual = new GameObject("RawCluster");
            _rawVisual.transform.SetParent(transform, false);
            var rawCrate = AddPart(_rawVisual.transform, PrimitiveType.Cube, new Vector3(-0.05f, 0.10f, -0.03f), new Vector3(0.22f, 0.18f, 0.20f), Quaternion.Euler(4f, 16f, -6f), tintBase);
            var bottle = AddPart(_rawVisual.transform, PrimitiveType.Cylinder, new Vector3(0.09f, 0.11f, 0.06f), new Vector3(0.11f, 0.10f, 0.11f), Quaternion.Euler(18f, 10f, 58f), tintBase);
            TintRenderer(bottle, new Color(0.18f, 0.78f, 0.98f));
            var bottleCap = AddPart(_rawVisual.transform, PrimitiveType.Cylinder, new Vector3(0.16f, 0.15f, 0.09f), new Vector3(0.06f, 0.04f, 0.06f), Quaternion.Euler(18f, 10f, 58f), tintBase);
            TintRenderer(bottleCap, new Color(0.95f, 0.30f, 0.22f));
            _renderer = rawCrate;

            // 2. Sorted strapped recycling bale (clean sky-blue/emerald bale + double steel straps)
            _sortedVisual = new GameObject("SortedBale");
            _sortedVisual.transform.SetParent(transform, false);
            var sortedCore = AddPart(_sortedVisual.transform, PrimitiveType.Cube, new Vector3(0f, 0.13f, 0f), new Vector3(0.32f, 0.22f, 0.28f), Quaternion.identity, tintBase);
            TintRenderer(sortedCore, new Color(0.16f, 0.72f, 0.98f));
            AddPart(_sortedVisual.transform, PrimitiveType.Cube, new Vector3(0f, 0.13f, -0.07f), new Vector3(0.34f, 0.24f, 0.045f), Quaternion.identity, metal);
            AddPart(_sortedVisual.transform, PrimitiveType.Cube, new Vector3(0f, 0.13f, 0.07f), new Vector3(0.34f, 0.24f, 0.045f), Quaternion.identity, metal);

            // 3. Shredded metallic flake tray
            _shreddedVisual = new GameObject("ShreddedTray");
            _shreddedVisual.transform.SetParent(transform, false);
            AddPart(_shreddedVisual.transform, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.34f, 0.08f, 0.30f), Quaternion.identity, metal);
            var n1 = AddPart(_shreddedVisual.transform, PrimitiveType.Cube, new Vector3(-0.06f, 0.16f, -0.03f), new Vector3(0.14f, 0.14f, 0.14f), Quaternion.Euler(20f, 35f, 12f), tintBase);
            var n2 = AddPart(_shreddedVisual.transform, PrimitiveType.Cube, new Vector3(0.07f, 0.15f, 0.04f), new Vector3(0.13f, 0.12f, 0.13f), Quaternion.Euler(-15f, 18f, 24f), tintBase);
            TintRenderer(n1, new Color(0.96f, 0.72f, 0.20f));
            TintRenderer(n2, new Color(0.84f, 0.88f, 0.94f));

            // 4. Washed eco ingots / refined pellet pack
            _washedVisual = new GameObject("WashedIngots");
            _washedVisual.transform.SetParent(transform, false);
            AddPart(_washedVisual.transform, PrimitiveType.Cube, new Vector3(-0.08f, 0.08f, 0f), new Vector3(0.13f, 0.11f, 0.30f), Quaternion.identity, metal);
            AddPart(_washedVisual.transform, PrimitiveType.Cube, new Vector3(0.08f, 0.08f, 0f), new Vector3(0.13f, 0.11f, 0.30f), Quaternion.identity, metal);
            AddPart(_washedVisual.transform, PrimitiveType.Cube, new Vector3(0f, 0.19f, 0f), new Vector3(0.14f, 0.10f, 0.30f), Quaternion.identity, eco);
        }

        public void ResetForSpawn(int variantSeed)
        {
            _waypointIndex = 0;
            _stage = ScrapProcessStage.Raw;
            _valueMultiplier = 1.0;
            _isBeingProcessed = false;

            transform.localScale = Vector3.one;
            transform.rotation = Quaternion.Euler(0f, (variantSeed * 37) % 360, 0f);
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
            go.name = type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return r;
        }
    }
}
