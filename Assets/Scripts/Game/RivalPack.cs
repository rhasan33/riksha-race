using System.Collections.Generic;
using RikshaRace.Logic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// The rival rickshaws of a race, drawn from <see cref="Race.Rivals"/>: each one the full
    /// painted rickshaw with its own puller, its hood painted in a colour of its own so you can tell them apart,
    /// sliding smoothly between lanes as it changes. Also puts a chequered start and finish line
    /// across the road, with a banner over the finish.
    /// </summary>
    public sealed class RivalPack
    {
        private readonly Models models;
        private readonly MaterialLibrary lib;
        private readonly Transform root;
        private readonly List<RickshawModel> pool = new List<RickshawModel>();
        private readonly List<float> lanePositions = new List<float>();
        private readonly Material chequer;
        private Transform startLine;
        private Transform finishLine;
        private Race race;
        private readonly List<float> bellCooldown = new List<float>();
        private readonly List<float> jostle = new List<float>();

        public RivalPack(Models models, MaterialLibrary lib, Transform parent)
        {
            this.models = models;
            this.lib = lib;
            root = Parts.Group("Rivals", parent).transform;
            chequer = new Material(lib.white) { name = "Chequer", mainTexture = ChequerTexture() };
            chequer.SetTexture("_BaseMap", chequer.mainTexture);
            chequer.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
        }

        /// <summary>Shows the pack for <paramref name="newRace"/>, or hides it all when null.</summary>
        public void Begin(Race newRace)
        {
            race = newRace;
            var count = race?.Rivals.Count ?? 0;
            while (pool.Count < count)
            {
                var model = models.Rickshaw(root);
                model.name = $"Rival{pool.Count}";
                if (lib.rivalHoods != null && lib.rivalHoods.Length > 0) Rehood(model, lib.rivalHoods[pool.Count % lib.rivalHoods.Length]);
                pool.Add(model);
                lanePositions.Add(0f);
                bellCooldown.Add(0f);
                jostle.Add(Random.value * 10f);
            }

            for (var i = 0; i < pool.Count; i++)
            {
                pool[i].gameObject.SetActive(i < count);
                if (i < count) lanePositions[i] = race.Rivals[i].Lane;
            }

            if (startLine == null) startLine = Line("StartLine", false);
            if (finishLine == null) finishLine = Line("FinishLine", true);
            startLine.gameObject.SetActive(race != null);
            finishLine.gameObject.SetActive(race != null);
            if (race == null) return;
            startLine.localPosition = new Vector3(0, 0, Tuning.RickshawLength / 2f + 0.3f);
            finishLine.localPosition = new Vector3(0, 0, race.Stage.Length);
        }

        /// <summary>
        /// Moves each rival to its place on the road. <paramref name="playerZ"/> and
        /// <paramref name="playerX"/> are the player's distance and position across the road.
        /// </summary>
        /// <returns>True when a rival close alongside rings its bell at the player.</returns>
        public bool Update(float playerZ, float playerX, float dt)
        {
            var bell = false;
            if (race == null) return false;
            var racing = race.Phase == RacePhase.Racing;
            for (var i = 0; i < race.Rivals.Count; i++)
            {
                var rival = race.Rivals[i];
                var model = pool[i];
                // a lane change takes about a second, like the player's
                lanePositions[i] = Mathf.MoveTowards(lanePositions[i], rival.Lane, dt * 1.6f);
                var lean = rival.Lane - lanePositions[i];
                var z = rival.Distance - Tuning.RickshawLength / 2f;
                // keep the ones far behind or far ahead out of sight and off the GPU
                var near = z > playerZ - 40f && z < playerZ + 220f;
                model.gameObject.SetActive(near);
                if (!near) continue;
                // alongside the player: weave and wobble for position, and ring the bell
                var x = Street.LaneX(lanePositions[i]);
                var gap = Mathf.Abs(rival.Distance - playerZ);
                var close = racing && gap < 5f && Mathf.Abs(x - playerX) < Street.LaneWidth * 1.3f;
                jostle[i] += dt * (close ? 7f : 1.5f);
                var weave = Mathf.Sin(jostle[i]) * (close ? 0.25f : 0.08f);
                model.transform.position = new Vector3(x + weave, 0, z);
                bellCooldown[i] -= dt;
                if (close && bellCooldown[i] <= 0f)
                {
                    bell = true;
                    bellCooldown[i] = Random.Range(2.5f, 5f);
                }

                var speed = racing && !rival.Finished ? rival.Speed(race.Elapsed) : rival.Finished ? 2f : 0f;
                model.Sprint = close ? 1f : 0f;
                model.Animate(speed, 0f, lean + weave * 0.6f, false, true, dt);
            }

            return bell;
        }

        /// <summary>Gives a rival's hood its own colour, so the pack can be told apart.</summary>
        private void Rehood(RickshawModel model, Material hood)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials = r.sharedMaterials;
                var changed = false;
                for (var i = 0; i < materials.Length; i++)
                    if (materials[i] == lib.rickshawHood) { materials[i] = hood; changed = true; }
                if (changed) r.sharedMaterials = materials;
            }
        }

        /// <summary>A chequered stripe right across both carriageways, and for the finish a banner on two poles.</summary>
        private Transform Line(string name, bool banner)
        {
            var line = Parts.Group(name, root).transform;
            var width = Street.RoadHalfWidth * 2f;
            var stripe = Parts.Add(line, PrimitiveType.Quad, chequer, new Vector3(0, 0.012f, 0), new Vector3(width, 1.2f, 1f), new Vector3(90, 0, 0), false);
            stripe.GetComponent<Renderer>().material.SetTextureScale("_BaseMap", new Vector2(width / 0.6f, 2f));
            if (!banner) return line;

            foreach (var side in new[] { -1f, 1f })
                Parts.Add(line, PrimitiveType.Cylinder, lib.pole, new Vector3(side * (Street.RoadHalfWidth + 0.2f), 2.8f, 0),
                    new Vector3(0.22f, 2.8f, 0.22f));
            var cloth = Parts.Box(line, chequer, new Vector3(0, 5.1f, 0), new Vector3(width + 0.4f, 0.9f, 0.06f));
            cloth.GetComponent<Renderer>().material.SetTextureScale("_BaseMap", new Vector2((width + 0.4f) / 0.45f, 2f));
            return line;
        }

        private static Texture2D ChequerTexture()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            tex.SetPixels(new[] { Color.white, new Color(0.08f, 0.08f, 0.08f), new Color(0.08f, 0.08f, 0.08f), Color.white });
            tex.Apply();
            return tex;
        }
    }
}
