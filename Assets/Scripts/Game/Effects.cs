using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>Sparks on crashes and smoke from a damaged rickshaw.</summary>
    public sealed class Effects
    {
        private readonly ParticleSystem sparks;
        private readonly ParticleSystem smoke;

        public Effects(MaterialLibrary lib, Transform parent)
        {
            sparks = Create("Sparks", lib.sparks, parent);
            var main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.gravityModifier = 2.5f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.1f));
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.3f;
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.012f;
            renderer.lengthScale = 1f;
            // a short glowing trail behind each spark instead of a long stick
            var trails = sparks.trails;
            trails.enabled = true;
            trails.lifetime = new ParticleSystem.MinMaxCurve(0.08f);
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
            trails.dieWithParticles = true;
            renderer.trailMaterial = lib.sparks;

            smoke = Create("Smoke", lib.smoke, parent);
            var sm = smoke.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            sm.gravityModifier = -0.15f;
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.25f, 0.25f, 0.25f, 0.6f), new Color(0.45f, 0.45f, 0.45f, 0.4f));
            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.2f));
            var color = smoke.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0.8f, 0), new GradientAlphaKey(0f, 1) });
            color.color = fade;
            var emission = smoke.emission;
            emission.rateOverTime = 0f;
        }

        private static ParticleSystem Create(string name, Material material, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return ps;
        }

        public void Sparks(Vector3 at, int count)
        {
            sparks.transform.position = at;
            sparks.Emit(count);
        }

        /// <summary>Emits smoke at a rate that grows with damage once past half.</summary>
        public void Smoke(Vector3 at, float damageFraction, float dt)
        {
            smoke.transform.position = at;
            if (damageFraction < 0.5f) return;
            var rate = Mathf.Lerp(4f, 24f, (damageFraction - 0.5f) * 2f);
            var count = Mathf.FloorToInt(rate * dt + Random.value);
            if (count > 0) smoke.Emit(count);
        }

        public void Clear()
        {
            sparks.Clear();
            smoke.Clear();
        }
    }
}
