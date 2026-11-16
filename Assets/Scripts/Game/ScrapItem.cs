using UnityEngine;
using ScrapTycoon.Core;

namespace ScrapTycoon.Game
{
    /// <summary>
    /// A single scrap/recycled product moving along the conveyor chain.
    /// </summary>
    public class ScrapItem : MonoBehaviour
    {
        public ScrapType Type { get; private set; }
        public ProcessStage Stage { get; private set; }
        public int CurrentWaypointIndex { get; set; }
        public bool IsPausedAtMachine { get; set; }

        private Renderer _renderer;
        private Material _mat;

        private void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
            if (_renderer != null)
            {
                _mat = Palette.CreateLitMaterial("ScrapItemMat", Palette.SorterBlue, 0.35f, 0.1f);
                _renderer.sharedMaterial = _mat;
            }
        }

        public void Initialize(ScrapType type)
        {
            Type = type;
            Stage = ProcessStage.Raw;
            CurrentWaypointIndex = 0;
            IsPausedAtMachine = false;
            UpdateVisual();
        }

        public void AdvanceProcessStage(ProcessStage newStage)
        {
            if (newStage > Stage)
            {
                Stage = newStage;
                UpdateVisual();
            }
        }

        public double GetSellValue()
        {
            double raw = ScrapCatalog.GetBaseRawPrice(Type);
            double processed = ScrapCatalog.GetProcessedPrice(Type);
            float t = (float)Stage / (float)ProcessStage.Packed;
            return Mathf.Lerp((float)raw, (float)processed, t);
        }

        private void UpdateVisual()
        {
            Color c = ScrapCatalog.GetColor(Type);
            if (_mat != null)
            {
                if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
                else _mat.color = c;
            }

            // Visually morph scale as it gets sorted -> shredded -> pressed -> packed
            transform.localScale = Stage switch
            {
                ProcessStage.Raw => new Vector3(0.35f, 0.45f, 0.35f),
                ProcessStage.Sorted => new Vector3(0.38f, 0.38f, 0.38f),
                ProcessStage.Shredded => new Vector3(0.45f, 0.22f, 0.45f),
                ProcessStage.Pressed => new Vector3(0.42f, 0.30f, 0.42f),
                ProcessStage.Packed => new Vector3(0.50f, 0.45f, 0.50f),
                _ => Vector3.one * 0.35f
            };
        }
    }
}
