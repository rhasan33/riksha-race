using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// A live animal on the street: a cow, goat or dog playing its own walk cycle. Some models
    /// come as a small herd in one file (the Brahman cows are three, in white, brown and pied):
    /// one of them is picked and the rest are switched off, so each animal looks different.
    /// </summary>
    public sealed class Animal : MonoBehaviour
    {
        public PersonAnimator animator;
        private Transform model;

        /// <summary>
        /// Builds an animal <paramref name="length"/> metres long, nose towards +Z, standing on
        /// the ground at the holder's origin.
        /// </summary>
        public static Animal Spawn(ModelEntry entry, Transform parent, float length, string name, System.Random random)
        {
            if (entry == null || !entry.IsSet) return null;
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            var model = Instantiate(entry.prefab, holder.transform, false);
            model.transform.localRotation = Quaternion.Euler(0, entry.yaw, 0) * model.transform.localRotation;
            foreach (var c in model.GetComponentsInChildren<Collider>()) Parts.Remove(c);

            // one animal from a herd file
            var bodies = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (bodies.Length > 1)
            {
                var keep = random.Next(bodies.Length);
                for (var i = 0; i < bodies.Length; i++)
                    if (i != keep) bodies[i].gameObject.SetActive(false);
            }

            foreach (var r in model.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            // fit the one that is left: scale to length, centre it, feet on the ground
            var bounds = VisibleBounds(holder.transform);
            var longest = Mathf.Max(bounds.size.x, bounds.size.z);
            if (longest > 1e-4f) model.transform.localScale *= length / longest;
            bounds = VisibleBounds(holder.transform);
            model.transform.localPosition += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);

            var animal = holder.AddComponent<Animal>();
            animal.model = model.transform;
            animal.animator = PersonAnimator.Attach(holder, entry, random);
            foreach (var skinned in model.GetComponentsInChildren<SkinnedMeshRenderer>()) skinned.updateWhenOffscreen = false;
            return animal;
        }

        private static Bounds VisibleBounds(Transform root)
        {
            var any = false;
            var bounds = new Bounds();
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                var b = r.bounds;
                foreach (var corner in Corners(b))
                {
                    var p = root.InverseTransformPoint(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }

            return bounds;
        }

        private static Vector3[] Corners(Bounds b)
        {
            var c = new Vector3[8];
            for (var i = 0; i < 8; i++)
                c[i] = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, (i / 2) % 2 == 0 ? b.min.y : b.max.y, i / 4 == 0 ? b.min.z : b.max.z);
            return c;
        }
    }

    /// <summary>
    /// Keeps an animal that is standing in the rickshaw's lane alive: it ambles on the spot,
    /// turned across the road, swinging a little from side to side.
    /// </summary>
    public sealed class AmblingAnimal : MonoBehaviour
    {
        public Animal animal;
        public float centreZ = 1.1f;
        public float sway = 0.35f;
        private float phase;
        private float yaw;

        private void OnEnable()
        {
            phase = Random.value * 10f;
            yaw = (Random.value < 0.5f ? -1f : 1f) * Random.Range(30f, 80f);
            if (animal != null && animal.animator != null) animal.animator.Walk(animal.animator.WalkSpeed * 0.6f);
        }

        private void Update()
        {
            if (animal == null) return;
            phase += Time.deltaTime;
            var t = animal.transform;
            t.localRotation = Quaternion.Euler(0, yaw + Mathf.Sin(phase * 0.4f) * 15f, 0);
            t.localPosition = new Vector3(Mathf.Sin(phase * 0.3f) * sway, 0, centreZ);
        }
    }
}
