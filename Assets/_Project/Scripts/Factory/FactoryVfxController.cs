using System.Collections.Generic;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;

namespace ScrapRecyclingFactoryTycoon.Factory
{
    /// <summary>
    /// Lightweight mobile-friendly 3D particle VFX coordinator for M10 polish:
    /// emits color-matched machine sparks, truck exhaust puffs, export crate dispatch bursts,
    /// and Stage Unlock / Rebirth celebrations using a single URP particle material.
    /// </summary>
    public class FactoryVfxController : MonoBehaviour
    {
        public static FactoryVfxController Instance { get; private set; }

        [SerializeField] private Material _particleMaterial;
        [SerializeField] private Transform _celebrationAnchor;

        private ParticleSystem _burstPs;
        private ParticleSystem.MainModule _burstMain;
        private ParticleSystem.EmitParams _emitParams;

        public Material ParticleMaterial => _particleMaterial;
        public int TotalBurstsTriggered { get; private set; }

        private void Awake()
        {
            Instance = this;
            CreateParticleSystem();
        }

        private void OnEnable()
        {
            EventBus.OnStageUnlocked += OnStageUnlockedHandler;
            EventBus.OnRebirth += OnRebirthHandler;
        }

        private void OnDisable()
        {
            EventBus.OnStageUnlocked -= OnStageUnlockedHandler;
            EventBus.OnRebirth -= OnRebirthHandler;
        }

        public void PlayMachineBurst(Vector3 worldPos, Color tint)
        {
            EmitBurst(worldPos, tint, 6, 0.24f, 0.42f, 2.2f);
        }

        public void PlayTruckPuff(Vector3 worldPos)
        {
            EmitBurst(worldPos, new Color(0.88f, 0.92f, 0.98f, 0.85f), 6, 0.30f, 0.55f, 1.4f);
        }

        public void PlayExportConfetti(Vector3 worldPos)
        {
            EmitBurst(worldPos, new Color(1f, 0.84f, 0.22f, 1f), 10, 0.28f, 0.65f, 3.6f);
            EmitBurst(worldPos, new Color(0.18f, 0.92f, 0.54f, 1f), 8, 0.26f, 0.62f, 3.3f);
        }

        public void PlayStageCelebration(Vector3 worldPos)
        {
            EmitBurst(worldPos, new Color(0.24f, 0.94f, 0.52f, 1f), 12, 0.35f, 0.80f, 4.4f);
            EmitBurst(worldPos, new Color(0.25f, 0.80f, 1f, 1f), 10, 0.32f, 0.78f, 4.2f);
            EmitBurst(worldPos, new Color(1f, 0.85f, 0.24f, 1f), 10, 0.30f, 0.75f, 4.0f);
        }

        /// <summary>
        /// Emits a celebratory Indian tricolor (Saffron, White, Green) confetti burst for M15 Green India finale.
        /// </summary>
        public void PlayTricolorConfettiBurst(Vector3 worldPos)
        {
            EmitBurst(worldPos, new Color(1.00f, 0.60f, 0.20f, 1f), 16, 0.40f, 1.05f, 5.2f); // Saffron
            EmitBurst(worldPos, new Color(0.98f, 0.99f, 1.00f, 1f), 14, 0.36f, 1.00f, 4.9f); // White
            EmitBurst(worldPos, new Color(0.08f, 0.58f, 0.16f, 1f), 16, 0.40f, 1.05f, 5.2f); // Green
        }

        private void EmitBurst(Vector3 worldPos, Color color, int count, float startSize, float lifetime, float speed)
        {
            if (_burstPs == null) return;
            TotalBurstsTriggered++;

            _emitParams = new ParticleSystem.EmitParams
            {
                applyShapeToPosition = false,
                startColor = color,
                startSize = startSize,
                startLifetime = lifetime
            };

            for (int i = 0; i < count; i++)
            {
                Vector3 dir = new Vector3(
                    Random.Range(-0.85f, 0.85f),
                    Random.Range(0.55f, 1.35f),
                    Random.Range(-0.85f, 0.85f)).normalized;
                _emitParams.position = worldPos + new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.08f, 0.15f), Random.Range(-0.18f, 0.18f));
                _emitParams.velocity = dir * Random.Range(speed * 0.55f, speed);
                _burstPs.Emit(_emitParams, 1);
            }
        }

        private void CreateParticleSystem()
        {
            if (_particleMaterial == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                if (sh != null)
                    _particleMaterial = new Material(sh);
            }

            var go = new GameObject("FactoryBurstParticles");
            go.transform.SetParent(transform, false);
            _burstPs = go.AddComponent<ParticleSystem>();
            _burstMain = _burstPs.main;
            _burstMain.playOnAwake = false;
            _burstMain.loop = false;
            _burstMain.simulationSpace = ParticleSystemSimulationSpace.World;
            _burstMain.gravityModifier = 0.65f;
            _burstMain.maxParticles = 160;

            var emission = _burstPs.emission;
            emission.enabled = false;

            var shape = _burstPs.shape;
            shape.enabled = false;

            var sizeOverLife = _burstPs.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve curve = new AnimationCurve(
                new Keyframe(0f, 0.5f),
                new Keyframe(0.25f, 1.0f),
                new Keyframe(1f, 0.0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var ren = go.GetComponent<ParticleSystemRenderer>();
            if (ren != null)
            {
                ren.renderMode = ParticleSystemRenderMode.Billboard;
                if (_particleMaterial != null)
                    ren.sharedMaterial = _particleMaterial;
            }
        }

        private void OnStageUnlockedHandler(int _)
        {
            Vector3 pos = _celebrationAnchor != null ? _celebrationAnchor.position + Vector3.up * 1.5f : new Vector3(2.4f, 1.5f, 0f);
            PlayStageCelebration(pos);
        }

        private void OnRebirthHandler(int _, int __)
        {
            Vector3 pos = _celebrationAnchor != null ? _celebrationAnchor.position + Vector3.up * 1.8f : new Vector3(-4.0f, 1.8f, 2.0f);
            PlayStageCelebration(pos);
        }
    }
}
