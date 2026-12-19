using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>Sparks on crashes, smoke from a damaged rickshaw and splashes from puddles.</summary>
    public sealed class Effects
    {
        private readonly ParticleSystem sparks;
        private readonly ParticleSystem smoke;
        private readonly ParticleSystem droplets;
        private readonly ParticleSystem spray;
        private readonly ParticleSystem speedLines;
        private readonly ParticleSystem dust;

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

            // muddy water thrown up and out by a wheel: fast streaking droplets that fall back,
            // and a short-lived sheet of spray
            droplets = Create("SplashDroplets", lib.smoke, parent);
            var dm = droplets.main;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.5f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            dm.gravityModifier = 2.2f;
            dm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.92f, 0.9f, 1f), new Color(0.62f, 0.58f, 0.5f, 0.95f));
            var ds = droplets.shape;
            ds.shapeType = ParticleSystemShapeType.Cone;
            ds.angle = 38f;
            ds.radius = 0.15f;
            ds.rotation = new Vector3(-90f, 0, 0);
            var dr = droplets.GetComponent<ParticleSystemRenderer>();
            dr.renderMode = ParticleSystemRenderMode.Stretch;
            dr.velocityScale = 0.06f;
            dr.lengthScale = 1.2f;

            spray = Create("SplashSpray", lib.smoke, parent);
            var pm = spray.main;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.6f);
            pm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            pm.gravityModifier = 0.6f;
            pm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.85f, 0.82f, 0.55f), new Color(0.7f, 0.68f, 0.62f, 0.4f));
            var ps = spray.shape;
            ps.shapeType = ParticleSystemShapeType.Hemisphere;
            ps.radius = 0.25f;
            var pc = spray.colorOverLifetime;
            pc.enabled = true;
            var sprayFade = new Gradient();
            sprayFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0f, 1) });
            pc.color = sprayFade;
            var psz = spray.sizeOverLifetime;
            psz.enabled = true;
            psz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));

            speedLines = Create("SpeedLines", lib.smoke, parent);
            var lr = speedLines.GetComponent<ParticleSystemRenderer>();
            lr.renderMode = ParticleSystemRenderMode.Stretch;
            lr.velocityScale = 0.05f;
            lr.lengthScale = 2f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // dry-season road dust: tan puffs that hang and spread
            dust = Create("BrakeDust", lib.smoke, parent);
            var um = dust.main;
            um.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            um.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            um.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            um.gravityModifier = -0.05f;
            um.startColor = new ParticleSystem.MinMaxGradient(new Color(0.72f, 0.62f, 0.48f, 0.5f), new Color(0.6f, 0.52f, 0.4f, 0.35f));
            var ush = dust.shape;
            ush.shapeType = ParticleSystemShapeType.Hemisphere;
            ush.radius = 0.15f;
            var uc = dust.colorOverLifetime;
            uc.enabled = true;
            uc.color = sprayFade;
            var usz = dust.sizeOverLifetime;
            usz.enabled = true;
            usz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2.4f));
        }

        /// <summary>
        /// Thin streaks of wind rushing past the camera once the rickshaw is really moving,
        /// more of them the faster it goes. Call every frame.
        /// </summary>
        public void SpeedLines(Transform camera, float speedFraction, float speed, float dt)
        {
            var amount = Mathf.InverseLerp(0.2f, 0.9f, speedFraction);
            if (amount <= 0f) return;
            var count = Mathf.FloorToInt(amount * 70f * dt + Random.value);
            for (var i = 0; i < count; i++)
            {
                // a hollow tube around the view, so nothing crosses the middle of the screen
                var angle = Random.value * Mathf.PI * 2f;
                var radius = Random.Range(2.2f, 5f);
                var local = new Vector3(Mathf.Cos(angle) * radius * 1.5f, Mathf.Sin(angle) * radius * 0.8f, Random.Range(10f, 22f));
                var p = new ParticleSystem.EmitParams
                {
                    position = camera.TransformPoint(local),
                    velocity = -camera.forward * (speed * 2.5f + 20f),
                    startLifetime = 0.35f,
                    startSize = Random.Range(0.02f, 0.04f),
                    startColor = new Color(1f, 1f, 1f, 0.35f * amount),
                };
                speedLines.Emit(p, 1);
            }
        }

        /// <summary>Dust kicked up by the rear wheels skidding under hard braking. Call every frame while braking.</summary>
        public void BrakeDust(Vector3 leftWheel, Vector3 rightWheel, float strength, float dt)
        {
            if (strength <= 0.05f) return;
            var count = Mathf.FloorToInt(strength * 40f * dt + Random.value);
            for (var i = 0; i < count; i++)
            {
                dust.transform.position = i % 2 == 0 ? leftWheel : rightWheel;
                dust.Emit(1);
            }
        }

        /// <summary>A splash of puddle water at a wheel, bigger the faster it hits.</summary>
        public void Splash(Vector3 at, float strength)
        {
            droplets.transform.position = at;
            droplets.Emit(Mathf.RoundToInt(Mathf.Lerp(50f, 140f, strength)));
            spray.transform.position = at;
            spray.Emit(Mathf.RoundToInt(Mathf.Lerp(8f, 20f, strength)));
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
            droplets.Clear();
            spray.Clear();
            speedLines.Clear();
            dust.Clear();
        }
    }
}
