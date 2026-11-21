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
    /// Pooled conveyor scrap piece whose visual tint, scale, and base coin value evolve as it passes machines.
    /// </summary>
    public class ScrapItemView : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;

        private int _waypointIndex;
        private ScrapProcessStage _stage;
        private double _valueMultiplier = 1.0;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private static readonly Color[] StageColors =
        {
            new Color(0.88f, 0.36f, 0.25f), // Raw mixed scrap
            new Color(0.24f, 0.62f, 0.96f), // Sorted plastic/metal
            new Color(0.95f, 0.72f, 0.20f), // Shredded flakes
            new Color(0.22f, 0.88f, 0.56f)  // Washed eco pellets
        };

        public int WaypointIndex
        {
            get => _waypointIndex;
            set => _waypointIndex = value;
        }

        public ScrapProcessStage ProcessStage => _stage;
        public double ValueMultiplier => _valueMultiplier;

        private void Awake()
        {
            if (_renderer == null)
                _renderer = GetComponentInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        public void ResetForSpawn(int variantSeed)
        {
            _waypointIndex = 0;
            _stage = ScrapProcessStage.Raw;
            _valueMultiplier = 1.0;

            float s = 0.28f + (variantSeed % 3) * 0.04f;
            transform.localScale = new Vector3(s, s * 0.8f, s);
            transform.rotation = Quaternion.Euler(0f, (variantSeed * 37) % 360, 0f);
            ApplyStageColor();
        }

        public void AdvanceStage(ScrapProcessStage nextStage, double stageValueMultiplier = 1.45)
        {
            if (nextStage <= _stage) return;
            _stage = nextStage;
            _valueMultiplier *= stageValueMultiplier;

            float baseScale = 0.30f - (int)_stage * 0.03f;
            transform.localScale = _stage == ScrapProcessStage.Washed
                ? new Vector3(baseScale * 1.15f, baseScale * 0.55f, baseScale * 1.15f)
                : new Vector3(baseScale, baseScale, baseScale);

            ApplyStageColor();
        }

        private void ApplyStageColor()
        {
            if (_renderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color col = StageColors[Mathf.Clamp((int)_stage, 0, StageColors.Length - 1)];
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, col);
            _mpb.SetColor(ColorId, col);
            _renderer.SetPropertyBlock(_mpb);
        }
    }
}
