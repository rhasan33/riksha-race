using RikshaRace.Logic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// Builds the 3D models from primitives. All models face +Z with their pivot at road level,
    /// centred across their width, and with Z = 0 at the rear end.
    /// </summary>
    public sealed class Models
    {
        private readonly MaterialLibrary lib;
        private readonly ModelLibrary real;
        private readonly System.Random random = new System.Random(17);

        public Models(MaterialLibrary lib, ModelLibrary real = null)
        {
            this.lib = lib;
            this.real = real;
        }

        public GameObject Build(ObstacleKind kind, Transform parent)
        {
            switch (kind)
            {
                case ObstacleKind.Cow when real != null && real.cow.IsSet: return LiveAnimal(real.cow, 2.3f, "Cow", parent);
                case ObstacleKind.Goat when real != null && real.goat.IsSet: return LiveAnimal(real.goat, 1.2f, "Goat", parent);
                case ObstacleKind.Dog when real != null && real.dog.IsSet: return LiveAnimal(real.dog, 1.0f, "Dog", parent);
                case ObstacleKind.Handcart: return Handcart(parent);
                case ObstacleKind.RubbishPile: return RubbishPile(parent);
            }

            var entry = RealModel(kind);
            if (entry != null && entry.IsSet)
                return ModelFitting.Instantiate(entry, parent, ObstacleSpec.Of(kind).Length, kind.ToString());

            switch (kind)
            {
                case ObstacleKind.Bus: return Bus(parent);
                case ObstacleKind.Cng: return Cng(parent);
                case ObstacleKind.Cow: return Cow(parent);
                case ObstacleKind.Pothole: return Pothole(parent);
                case ObstacleKind.Puddle: return Puddle(parent);
                case ObstacleKind.Rickshaw: return OtherRickshaw(parent);
                default: return RepairKit(parent);
            }
        }

        private ModelEntry RealModel(ObstacleKind kind)
        {
            if (real == null) return null;
            switch (kind)
            {
                case ObstacleKind.Bus: return real.bus;
                case ObstacleKind.Cng: return real.cng;
                case ObstacleKind.Cow: return real.cow;
                case ObstacleKind.Rickshaw: return real.rickshaw;
                default: return null;
            }
        }

        /// <summary>An animal standing in the road, ambling about on the spot as they do.</summary>
        private GameObject LiveAnimal(ModelEntry entry, float length, string name, Transform parent)
        {
            var root = Parts.Group(name, parent);
            var animal = Animal.Spawn(entry, root.transform, length, "Animal", random);
            if (animal == null) return root;
            var amble = root.AddComponent<AmblingAnimal>();
            amble.animal = animal;
            amble.centreZ = length / 2f;
            amble.sway = length * 0.15f;
            return root;
        }

        /// <summary>
        /// A thela gari: a flat wooden handcart on two bicycle wheels, heaped with sacks, hauled
        /// along by a man at the front.
        /// </summary>
        private GameObject Handcart(Transform parent)
        {
            var root = Parts.Group("Handcart", parent).transform;
            Parts.Box(root, lib.wood, new Vector3(0, 0.62f, 0.85f), new Vector3(1.15f, 0.07f, 1.7f));
            foreach (var x in new[] { -0.58f, 0.58f })
            {
                Parts.Box(root, lib.wood, new Vector3(x, 0.72f, 0.85f), new Vector3(0.05f, 0.14f, 1.7f));
                // the shafts run on past the bed as handles
                Parts.Box(root, lib.wood, new Vector3(x * 0.8f, 0.6f, 1.95f), new Vector3(0.05f, 0.05f, 0.6f));
                Parts.Add(root, PrimitiveType.Cylinder, lib.rubber, new Vector3(x + Mathf.Sign(x) * 0.05f, 0.33f, 0.8f),
                    new Vector3(0.66f, 0.025f, 0.66f), new Vector3(0, 0, 90));
                Parts.Add(root, PrimitiveType.Cylinder, lib.chrome, new Vector3(x + Mathf.Sign(x) * 0.06f, 0.33f, 0.8f),
                    new Vector3(0.1f, 0.03f, 0.1f), new Vector3(0, 0, 90), false);
            }

            Parts.Add(root, PrimitiveType.Cylinder, lib.rickshawFrame, new Vector3(0, 0.33f, 0.8f), new Vector3(0.04f, 0.6f, 0.04f), new Vector3(0, 0, 90));
            // a load of jute sacks and a crate or two
            var sack = new[] { new Vector3(-0.27f, 0.8f, 0.45f), new Vector3(0.27f, 0.8f, 0.5f), new Vector3(-0.25f, 0.8f, 1.15f),
                new Vector3(0.28f, 0.8f, 1.2f), new Vector3(0f, 1.08f, 0.8f) };
            foreach (var at in sack)
                Parts.Add(root, PrimitiveType.Sphere, lib.jute, at,
                    new Vector3(0.52f, 0.28f, 0.72f), new Vector3(0, (float)random.NextDouble() * 40f - 20f, 0));
            Parts.Box(root, random.NextDouble() < 0.5 ? lib.crateBlue : lib.crateRed, new Vector3(0.2f, 1.18f, 1.35f), new Vector3(0.45f, 0.32f, 0.38f));

            if (real != null && real.pedestrians.Length > 0)
            {
                var start = random.Next(real.pedestrians.Length);
                for (var i = 0; i < real.pedestrians.Length; i++)
                {
                    var entry = real.pedestrians[(start + i) % real.pedestrians.Length];
                    if (entry.WalkClip < 0) continue;
                    var man = ModelFitting.Instantiate(entry, root, 1.66f, "Puller", fitHeight: true);
                    man.transform.localPosition = new Vector3(0, 0, 2.05f);
                    PersonAnimator.Attach(man, entry, random)?.Walk(ObstacleSpec.Of(ObstacleKind.Handcart).OwnSpeed);
                    break;
                }
            }

            return root.gameObject;
        }

        /// <summary>
        /// A heap of the city's rubbish dumped in the road: a low, lumpy mound of knotted black and
        /// blue polythene bags and jute sacks, a broken box, and litter spread round its foot.
        /// </summary>
        private GameObject RubbishPile(Transform parent)
        {
            var root = Parts.Group("RubbishPile", parent).transform;
            // the wet stain the pile sits in, ragged rather than round
            for (var i = 0; i < 4; i++)
                Parts.Add(root, PrimitiveType.Cylinder, lib.potholeMat, new Vector3(Rand(-0.35f, 0.35f), 0.006f + i * 0.0005f, 0.8f + Rand(-0.3f, 0.3f)),
                    new Vector3(Rand(0.9f, 1.4f), 0.003f, Rand(0.7f, 1.1f)), new Vector3(0, Rand(0f, 180f), 0), false);
            var bags = new[] { lib.blackCanvas, lib.blackCanvas, lib.blackCanvas, lib.rubber, lib.jute, lib.jute, lib.crateBlue, lib.soil };
            for (var i = 0; i < 26; i++)
            {
                var a = Rand(0f, Mathf.PI * 2f);
                var r = Mathf.Sqrt(Rand(0f, 1f)) * 0.7f;
                var size = Rand(0.16f, 0.34f) * (1.1f - r * 0.5f);
                var height = (0.7f - r) * 0.55f;
                Parts.Add(root, PrimitiveType.Sphere, bags[random.Next(bags.Length)],
                    new Vector3(Mathf.Cos(a) * r, height + size * 0.25f, 0.8f + Mathf.Sin(a) * r * 1.1f),
                    new Vector3(size * Rand(1f, 1.6f), size * Rand(0.5f, 0.8f), size * Rand(0.9f, 1.4f)),
                    new Vector3(Rand(-25f, 25f), Rand(0f, 180f), Rand(-25f, 25f)), i < 8);
            }

            // a flattened carton and a crate on the slope
            Parts.Box(root, lib.jute, new Vector3(-0.35f, 0.25f, 0.55f), new Vector3(0.45f, 0.04f, 0.35f), new Vector3(28f, 30f, 10f));
            Parts.Box(root, lib.crateRed, new Vector3(0.3f, 0.28f, 1.05f), new Vector3(0.36f, 0.22f, 0.3f), new Vector3(-15f, 70f, 20f));
            // litter at the foot: peel, wrappers, a bottle
            var litter = new[] { lib.fruitBananas, lib.white, lib.crateBlue, lib.fruitOranges };
            for (var i = 0; i < 14; i++)
            {
                var a = Rand(0f, Mathf.PI * 2f);
                var r = Rand(0.75f, 1.15f);
                Parts.Box(root, litter[random.Next(litter.Length)], new Vector3(Mathf.Cos(a) * r, 0.012f, 0.8f + Mathf.Sin(a) * r),
                    new Vector3(Rand(0.06f, 0.16f), 0.015f, Rand(0.05f, 0.1f)), new Vector3(0, Rand(0f, 180f), 0), false);
            }

            Parts.Add(root, PrimitiveType.Capsule, lib.carGlass, new Vector3(0.85f, 0.04f, 0.3f), new Vector3(0.07f, 0.12f, 0.07f), new Vector3(90f, 40f, 0), false);
            return root.gameObject;
        }

        private float Rand(float min, float max) => min + (float)random.NextDouble() * (max - min);

        /// <summary>Another rickshaw in traffic, ridden slowly ahead of the player.</summary>
        private GameObject OtherRickshaw(Transform parent)
        {
            var model = Rickshaw(parent);
            Parts.Remove(model.shadow.gameObject);
            model.gameObject.AddComponent<IdlePedalling>().model = model;
            return model.gameObject;
        }

        // ------------------------------------------------------------------ rickshaw
        public RickshawModel Rickshaw(Transform parent)
        {
            var root = Parts.Group("Rickshaw", parent);
            var body = Parts.Group("Body", root.transform).transform;
            var model = root.AddComponent<RickshawModel>();
            model.body = body;
            if (real != null && real.rickshaw.IsSet)
            {
                var fitted = ModelFitting.Instantiate(real.rickshaw, body, Tuning.RickshawLength, "Model");
                RickshawPaint.Apply(fitted.transform, body, lib);
                SpinnableWheels(fitted.transform, body, model);
                model.rider = RiderRig.Seat(real.rider, body, 1.72f, lib);
                model.shadow = Parts.Add(root.transform, PrimitiveType.Quad, lib.shadowBlob,
                    new Vector3(0, 0.03f, 1.3f), new Vector3(1.4f, 2.8f, 1f), new Vector3(90, 0, 0), false).transform;
                return model;
            }

            var paint = lib.rickshawPaint;
            // chassis bar from the rear axle to the front fork
            Parts.Box(body, paint, new Vector3(0, 0.45f, 1.3f), new Vector3(0.08f, 0.08f, 1.9f));
            // rear axle and two wheels
            Parts.Box(body, lib.chrome, new Vector3(0, 0.33f, 0.45f), new Vector3(1.15f, 0.05f, 0.05f));
            model.wheels.Add(Parts.Wheel(body, lib.rubber, lib.chrome, new Vector3(-0.58f, 0.33f, 0.45f), 0.33f, 0.06f).transform);
            model.wheels.Add(Parts.Wheel(body, lib.rubber, lib.chrome, new Vector3(0.58f, 0.33f, 0.45f), 0.33f, 0.06f).transform);
            // front wheel and fork
            model.wheels.Add(Parts.Wheel(body, lib.rubber, lib.chrome, new Vector3(0, 0.33f, 2.3f), 0.33f, 0.05f).transform);
            Parts.Box(body, lib.chrome, new Vector3(0, 0.75f, 2.25f), new Vector3(0.05f, 0.85f, 0.05f), new Vector3(-12, 0, 0));
            Parts.Box(body, lib.chrome, new Vector3(0, 1.15f, 2.15f), new Vector3(0.6f, 0.04f, 0.04f));

            // passenger cabin: footboard, painted panels, cushioned seat
            Parts.Box(body, paint, new Vector3(0, 0.62f, 0.9f), new Vector3(1.0f, 0.06f, 0.6f));
            Parts.Box(body, paint, new Vector3(0, 0.82f, 0.25f), new Vector3(1.05f, 0.4f, 0.7f));
            Parts.Box(body, Parts.Pick(lib.signboards, random, paint), new Vector3(0, 0.82f, -0.11f), new Vector3(1.0f, 0.32f, 0.02f));
            Parts.Box(body, lib.hoodFabric.Length > 0 ? lib.hoodFabric[0] : paint, new Vector3(0, 1.07f, 0.3f), new Vector3(0.95f, 0.12f, 0.55f));
            // folding hood: a bulging canopy over the seat
            var hood = Parts.Pick(lib.hoodFabric, random, paint);
            Parts.Add(body, PrimitiveType.Sphere, hood, new Vector3(0, 1.45f, 0.15f), new Vector3(1.12f, 1.0f, 0.95f));
            var band = Parts.Pick(lib.signboards, random, lib.white);
            Parts.Add(body, PrimitiveType.Sphere, band, new Vector3(0, 1.47f, 0.15f), new Vector3(0.35f, 1.0f, 0.97f));
            Parts.Box(body, band, new Vector3(0, 1.38f, 0.64f), new Vector3(1.05f, 0.08f, 0.04f), default, false);
            Parts.Box(body, lib.chrome, new Vector3(-0.55f, 1.2f, 0.3f), new Vector3(0.03f, 0.6f, 0.03f));
            Parts.Box(body, lib.chrome, new Vector3(0.55f, 1.2f, 0.3f), new Vector3(0.03f, 0.6f, 0.03f));

            // rider on the saddle, pedalling
            Parts.Box(body, lib.rubber, new Vector3(0, 1.0f, 1.55f), new Vector3(0.18f, 0.06f, 0.26f));
            var rider = Parts.Group("Rider", body).transform;
            rider.localPosition = new Vector3(0, 1.05f, 1.55f);
            Parts.Add(rider, PrimitiveType.Capsule, lib.shirt, new Vector3(0, 0.42f, 0.08f), new Vector3(0.38f, 0.36f, 0.26f), new Vector3(15, 0, 0));
            Parts.Add(rider, PrimitiveType.Sphere, lib.skin, new Vector3(0, 0.9f, 0.2f), new Vector3(0.22f, 0.25f, 0.24f));
            Parts.Add(rider, PrimitiveType.Sphere, lib.signboards.Length > 0 ? lib.signboards[0] : lib.white,
                new Vector3(0, 1.0f, 0.18f), new Vector3(0.24f, 0.08f, 0.25f));
            Parts.Box(rider, lib.skin, new Vector3(-0.2f, 0.45f, 0.35f), new Vector3(0.08f, 0.08f, 0.5f), new Vector3(20, 0, 0));
            Parts.Box(rider, lib.skin, new Vector3(0.2f, 0.45f, 0.35f), new Vector3(0.08f, 0.08f, 0.5f), new Vector3(20, 0, 0));
            for (var side = -1; side <= 1; side += 2)
            {
                var leg = Parts.Group(side < 0 ? "LeftLeg" : "RightLeg", rider).transform;
                leg.localPosition = new Vector3(0.1f * side, 0, 0);
                Parts.Box(leg, lib.lungi, new Vector3(0, -0.05f, 0.18f), new Vector3(0.13f, 0.14f, 0.4f), new Vector3(30, 0, 0));
                Parts.Box(leg, lib.skin, new Vector3(0, -0.35f, 0.32f), new Vector3(0.08f, 0.4f, 0.08f));
                model.legs.Add(leg);
            }

            // soft contact shadow so the rickshaw reads as grounded and shows its jump height
            model.shadow = Parts.Add(root.transform, PrimitiveType.Quad, lib.shadowBlob,
                new Vector3(0, 0.03f, 1.1f), new Vector3(1.4f, 2.8f, 1f), new Vector3(90, 0, 0), false).transform;
            return model;
        }

        /// <summary>
        /// Regroups the downloaded rickshaw's wheel meshes under pivots at each wheel's hub, so
        /// they can turn: the model has them as loose parts named "tire" and "wheel spoke".
        /// </summary>
        private static void SpinnableWheels(Transform model, Transform body, RickshawModel rickshaw)
        {
            var groups = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Renderer>>();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var n = r.name.ToLowerInvariant();
                if (!n.Contains("tire") && !n.Contains("wheel")) continue;
                var key = n.Contains("front") ? "front" : n.Contains("left") ? "left" : n.Contains("right") ? "right" : null;
                if (key == null) continue;
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new System.Collections.Generic.List<Renderer>();
                list.Add(r);
            }

            foreach (var pair in groups)
            {
                var bounds = pair.Value[0].bounds;
                foreach (var r in pair.Value) bounds.Encapsulate(r.bounds);
                var hub = new GameObject($"{pair.Key}Hub").transform;
                hub.SetParent(body, false);
                hub.position = bounds.center;
                foreach (var r in pair.Value) r.transform.SetParent(hub, true);
                rickshaw.wheels.Add(hub);
            }
        }

        // ------------------------------------------------------------------ traffic
        private GameObject Bus(Transform parent)
        {
            var root = Parts.Group("Bus", parent).transform;
            var paint = Parts.Pick(lib.busPaint, random, lib.white);
            const float len = 10f, w = 2.5f, h = 3.0f;
            Parts.Box(root, paint, new Vector3(0, 0.35f + h / 2, len / 2), new Vector3(w, h, len));
            // window band on both sides and the windscreen
            Parts.Box(root, lib.carGlass, new Vector3(0, 2.4f, len / 2 + 0.3f), new Vector3(w + 0.02f, 0.9f, len - 2.2f));
            Parts.Box(root, lib.carGlass, new Vector3(0, 2.2f, len - 0.02f), new Vector3(w - 0.3f, 1.3f, 0.06f));
            Parts.Box(root, lib.carGlass, new Vector3(0, 2.4f, 0.02f), new Vector3(w - 0.4f, 0.8f, 0.06f));
            // contrasting stripe, roof, rooftop clutter
            Parts.Box(root, Parts.Pick(lib.signboards, random, lib.white), new Vector3(0, 1.45f, len / 2), new Vector3(w + 0.03f, 0.25f, len - 0.2f));
            Parts.Box(root, lib.busRoof, new Vector3(0, 0.35f + h + 0.03f, len / 2), new Vector3(w - 0.2f, 0.06f, len - 0.4f));
            Parts.Box(root, lib.chrome, new Vector3(0, 0.35f + h + 0.2f, len * 0.35f), new Vector3(1.2f, 0.3f, 1.4f));
            Parts.Box(root, lib.chrome, new Vector3(0.6f, 0.35f + h + 0.1f, len * 0.7f), new Vector3(0.7f, 0.15f, 0.7f));
            // bumpers and lights
            Parts.Box(root, lib.rubber, new Vector3(0, 0.55f, len + 0.08f), new Vector3(w, 0.3f, 0.16f));
            Parts.Box(root, lib.rubber, new Vector3(0, 0.55f, -0.08f), new Vector3(w, 0.3f, 0.16f));
            Parts.Box(root, lib.white, new Vector3(-0.9f, 0.9f, len + 0.01f), new Vector3(0.35f, 0.2f, 0.04f), default, false);
            Parts.Box(root, lib.white, new Vector3(0.9f, 0.9f, len + 0.01f), new Vector3(0.35f, 0.2f, 0.04f), default, false);
            foreach (var z in new[] { 2.0f, 8.0f })
            {
                Parts.Wheel(root, lib.rubber, lib.chrome, new Vector3(-w / 2 + 0.05f, 0.5f, z), 0.5f, 0.3f);
                Parts.Wheel(root, lib.rubber, lib.chrome, new Vector3(w / 2 - 0.05f, 0.5f, z), 0.5f, 0.3f);
            }

            return root.gameObject;
        }

        private GameObject Cng(Transform parent)
        {
            var root = Parts.Group("Cng", parent).transform;
            var green = lib.cngPaint;
            Parts.Box(root, green, new Vector3(0, 0.75f, 1.2f), new Vector3(1.35f, 0.75f, 2.2f));
            Parts.Add(root, PrimitiveType.Sphere, green, new Vector3(0, 0.85f, 2.3f), new Vector3(1.2f, 0.8f, 0.8f));
            // black canvas roof and cage sides
            Parts.Box(root, lib.blackCanvas, new Vector3(0, 1.62f, 1.1f), new Vector3(1.45f, 0.08f, 2.1f));
            Parts.Box(root, lib.carGlass, new Vector3(0, 1.35f, 2.2f), new Vector3(1.2f, 0.5f, 0.05f), new Vector3(-15, 0, 0));
            for (var z = 0.3f; z <= 1.9f; z += 0.4f)
            {
                Parts.Box(root, lib.chrome, new Vector3(-0.7f, 1.3f, z), new Vector3(0.03f, 0.6f, 0.03f));
                Parts.Box(root, lib.chrome, new Vector3(0.7f, 1.3f, z), new Vector3(0.03f, 0.6f, 0.03f));
            }

            Parts.Box(root, green, new Vector3(-0.7f, 1.3f, 1.1f), new Vector3(0.04f, 0.04f, 1.8f));
            Parts.Box(root, green, new Vector3(0.7f, 1.3f, 1.1f), new Vector3(0.04f, 0.04f, 1.8f));
            Parts.Box(root, lib.white, new Vector3(0, 0.95f, 2.72f), new Vector3(0.25f, 0.15f, 0.04f), default, false);
            Parts.Wheel(root, lib.rubber, lib.chrome, new Vector3(0, 0.28f, 2.35f), 0.28f, 0.15f);
            Parts.Wheel(root, lib.rubber, lib.chrome, new Vector3(-0.62f, 0.28f, 0.4f), 0.28f, 0.15f);
            Parts.Wheel(root, lib.rubber, lib.chrome, new Vector3(0.62f, 0.28f, 0.4f), 0.28f, 0.15f);
            return root.gameObject;
        }

        private GameObject Cow(Transform parent)
        {
            var root = Parts.Group("Cow", parent).transform;
            // stands across the road at a slight angle, as cows do
            var cow = Parts.Group("Body", root).transform;
            cow.localPosition = new Vector3(0, 0, 1.1f);
            cow.localRotation = Quaternion.Euler(0, 65f + (float)random.NextDouble() * 50f, 0);
            Parts.Add(cow, PrimitiveType.Capsule, lib.cowHide, new Vector3(0, 1.0f, 0), new Vector3(0.75f, 0.9f, 0.75f), new Vector3(90, 0, 0));
            Parts.Add(cow, PrimitiveType.Sphere, lib.cowHide, new Vector3(0, 1.35f, -0.35f), new Vector3(0.45f, 0.35f, 0.5f));
            // brown patches and a hump, visible from above
            Parts.Add(cow, PrimitiveType.Sphere, lib.cowPatch, new Vector3(0.08f, 1.33f, 0.25f), new Vector3(0.55f, 0.2f, 0.5f));
            Parts.Add(cow, PrimitiveType.Sphere, lib.cowPatch, new Vector3(-0.12f, 1.3f, -0.45f), new Vector3(0.45f, 0.2f, 0.4f));
            Parts.Add(cow, PrimitiveType.Sphere, lib.cowHide, new Vector3(0, 1.45f, 0.65f), new Vector3(0.4f, 0.35f, 0.35f));
            Parts.Box(cow, lib.cowHide, new Vector3(0, 1.15f, 1.05f), new Vector3(0.32f, 0.32f, 0.55f), new Vector3(25, 0, 0));
            Parts.Box(cow, lib.cowDark, new Vector3(0, 1.05f, 1.32f), new Vector3(0.24f, 0.2f, 0.12f));
            Parts.Box(cow, lib.white, new Vector3(-0.15f, 1.4f, 0.95f), new Vector3(0.04f, 0.18f, 0.04f), new Vector3(0, 0, 30));
            Parts.Box(cow, lib.white, new Vector3(0.15f, 1.4f, 0.95f), new Vector3(0.04f, 0.18f, 0.04f), new Vector3(0, 0, -30));
            foreach (var x in new[] { -0.22f, 0.22f })
            foreach (var z in new[] { -0.45f, 0.45f })
                Parts.Box(cow, lib.cowDark, new Vector3(x, 0.38f, z), new Vector3(0.1f, 0.76f, 0.1f));
            Parts.Box(cow, lib.cowDark, new Vector3(0, 0.85f, -0.85f), new Vector3(0.04f, 0.6f, 0.04f), new Vector3(15, 0, 0));
            return root.gameObject;
        }

        /// <summary>
        /// A broken patch of road filled with muddy rainwater: a ragged dark hole edged with
        /// broken asphalt chunks, the water lying a little below the road surface.
        /// </summary>
        private GameObject Pothole(Transform parent)
        {
            var root = Parts.Group("Pothole", parent).transform;
            // a ragged hole: several overlapping dark patches rather than one neat disc
            for (var i = 0; i < 5; i++)
            {
                var a = i / 5f * Mathf.PI * 2f + Rand(-0.3f, 0.3f);
                Parts.Add(root, PrimitiveType.Cylinder, lib.potholeMat,
                    new Vector3(Mathf.Cos(a) * 0.32f, 0.004f + i * 0.0004f, 0.7f + Mathf.Sin(a) * 0.3f),
                    new Vector3(Rand(0.8f, 1.2f), 0.003f, Rand(0.7f, 1.05f)), new Vector3(0, Rand(0f, 180f), 0), false);
            }

            Parts.Add(root, PrimitiveType.Cylinder, lib.water, new Vector3(0.05f, 0.012f, 0.72f), new Vector3(1.25f, 0.003f, 1.1f), new Vector3(0, 25f, 0), false);
            Parts.Add(root, PrimitiveType.Cylinder, lib.water, new Vector3(-0.3f, 0.013f, 0.95f), new Vector3(0.7f, 0.003f, 0.55f), default, false);
            // a few broken lumps of asphalt lying loose round the rim, all different
            for (var i = 0; i < 6; i++)
            {
                var a = Rand(0f, Mathf.PI * 2f);
                var r = Rand(0.7f, 0.95f);
                var size = Rand(0.07f, 0.16f);
                Parts.Box(root, lib.potholeMat, new Vector3(Mathf.Cos(a) * r, size * 0.3f, 0.7f + Mathf.Sin(a) * r),
                    new Vector3(size * Rand(1f, 1.8f), size * 0.6f, size), new Vector3(Rand(-20f, 20f), Rand(0f, 180f), Rand(-20f, 20f)), false);
            }

            return root.gameObject;
        }

        private GameObject Puddle(Transform parent)
        {
            var root = Parts.Group("Puddle", parent).transform;
            // a few overlapping, squashed blobs make an irregular puddle outline
            for (var i = 0; i < 5; i++)
            {
                var x = (float)(random.NextDouble() - 0.5) * 1.2f;
                var z = 0.4f + (float)random.NextDouble() * 1.4f;
                var sx = 0.8f + (float)random.NextDouble() * 1.0f;
                var sz = 0.6f + (float)random.NextDouble() * 0.8f;
                Parts.Add(root, PrimitiveType.Cylinder, lib.water, new Vector3(x, 0.008f + i * 0.0005f, z),
                    new Vector3(sx, 0.003f, sz), new Vector3(0, (float)random.NextDouble() * 180f, 0), false);
            }
            return root.gameObject;
        }

        private GameObject RepairKit(Transform parent)
        {
            var root = Parts.Group("RepairKit", parent).transform;
            var spin = Parts.Group("Spin", root).transform;
            spin.localPosition = new Vector3(0, 0.6f, 0.5f);
            spin.gameObject.AddComponent<Spinner>();
            Parts.Box(spin, lib.repairKit, Vector3.zero, new Vector3(0.7f, 0.45f, 0.5f));
            Parts.Box(spin, lib.white, new Vector3(0, 0, -0.26f), new Vector3(0.12f, 0.32f, 0.02f), default, false);
            Parts.Box(spin, lib.white, new Vector3(0, 0, -0.26f), new Vector3(0.32f, 0.12f, 0.02f), default, false);
            Parts.Box(spin, lib.chrome, new Vector3(0, 0.27f, 0), new Vector3(0.3f, 0.06f, 0.06f));
            return root.gameObject;
        }
    }

    /// <summary>Animates the rickshaw: wheels, pedalling, lean and the jump shadow.</summary>
    public sealed class RickshawModel : MonoBehaviour
    {
        public Transform body;
        public Transform shadow;
        public readonly System.Collections.Generic.List<Transform> wheels = new System.Collections.Generic.List<Transform>();
        public readonly System.Collections.Generic.List<Transform> legs = new System.Collections.Generic.List<Transform>();
        public RiderRig rider;

        /// <summary>0..1: how hard the puller is sprinting (stands on the pedals) and braking (sits back).</summary>
        public float Sprint, Braking;

        private float crank;
        private Renderer[] renderers;

        public void Animate(float speed, float height, float lean, bool wrecked, bool visible, float dt)
        {
            crank += speed * dt * 2.2f;
            foreach (var w in wheels) w.localRotation = Quaternion.Euler(crank * Mathf.Rad2Deg / 1.5f, 0, 0);
            if (rider != null)
            {
                rider.CrankAngle = crank;
                rider.Effort = Mathf.Clamp01(speed / 10f);
                rider.Stand = Sprint;
                rider.Brace = Braking;
            }
            for (var i = 0; i < legs.Count; i++)
                legs[i].localRotation = Quaternion.Euler(Mathf.Sin(crank + i * Mathf.PI) * 25f, 0, 0);

            body.localPosition = new Vector3(0, height, 0);
            body.localRotation = wrecked
                ? Quaternion.Euler(0, 25f, 70f)
                : Quaternion.Euler(-height * 6f, lean * 4f, -lean * 10f);
            var s = Mathf.Clamp01(1f - height / 3f);
            if (shadow != null) shadow.localScale = new Vector3(1.4f * s, 2.8f * s, 1f);
            if (renderers == null) renderers = body.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers) r.enabled = visible;
        }
    }

    /// <summary>Keeps a traffic rickshaw's wheels and rider moving.</summary>
    public sealed class IdlePedalling : MonoBehaviour
    {
        public RickshawModel model;

        private void Update() => model.Animate(4f, 0f, 0f, false, true, Time.deltaTime);
    }

    /// <summary>Turns and bobs a pickup so it catches the eye.</summary>
    public sealed class Spinner : MonoBehaviour
    {
        private Vector3 basePosition;

        private void Awake() => basePosition = transform.localPosition;

        private void Update()
        {
            transform.Rotate(0, 120f * Time.deltaTime, 0, Space.World);
            transform.localPosition = basePosition + Vector3.up * (0.15f * Mathf.Sin(Time.time * 4f));
        }
    }
}
