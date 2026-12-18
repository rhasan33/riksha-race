using System;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>A downloaded 3D model and how to orient it so it faces +Z.</summary>
    [Serializable]
    public sealed class ModelEntry
    {
        public GameObject prefab;

        [Tooltip("Degrees to turn the model about Y so its front faces +Z.")]
        public float yaw;

        [Tooltip("Animation clips that came with the model, if any.")]
        public AnimationClip[] clips = Array.Empty<AnimationClip>();

        [Tooltip("What each clip is: \"walk\" or \"idle\".")]
        public string[] clipRoles = Array.Empty<string>();

        [Tooltip("For walk clips, the metres per second the stride covers.")]
        public float[] clipSpeeds = Array.Empty<float>();

        public bool IsSet => prefab != null;

        /// <summary>Index of the walk clip, or -1.</summary>
        public int WalkClip => Array.IndexOf(clipRoles, "walk");

        /// <summary>Indices of the idle clips.</summary>
        public int[] IdleClips
        {
            get
            {
                var list = new System.Collections.Generic.List<int>();
                for (var i = 0; i < clipRoles.Length; i++)
                    if (clipRoles[i] == "idle") list.Add(i);
                return list.ToArray();
            }
        }
    }

    /// <summary>
    /// Real 3D models that replace the primitive-built ones when present. Filled in by the
    /// editor setup from Assets/Models; any entry left empty falls back to the built model.
    /// </summary>
    [CreateAssetMenu(menuName = "Riksha Race/Model Library")]
    public sealed class ModelLibrary : ScriptableObject
    {
        public ModelEntry rickshaw = new ModelEntry();
        public ModelEntry bus = new ModelEntry();
        public ModelEntry cng = new ModelEntry();
        public ModelEntry cow = new ModelEntry();
        public ModelEntry goat = new ModelEntry();
        public ModelEntry dog = new ModelEntry();
        public ModelEntry[] trees = Array.Empty<ModelEntry>();
        public ModelEntry[] pedestrians = Array.Empty<ModelEntry>();

        [Tooltip("The rigged character who pedals the player's rickshaw.")]
        public ModelEntry rider = new ModelEntry();
    }

    public static class ModelFitting
    {
        /// <summary>
        /// Instantiates <paramref name="entry"/> under <paramref name="parent"/>, turned to face +Z and
        /// scaled uniformly so it is <paramref name="length"/> metres long (or tall, with
        /// <paramref name="fitHeight"/>), standing on y = 0,
        /// centred on x = 0 and with its rear end at z = 0.
        /// </summary>
        public static GameObject Instantiate(ModelEntry entry, Transform parent, float length, string name, bool fitHeight = false)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            var model = UnityEngine.Object.Instantiate(entry.prefab, holder.transform, false);
            model.transform.localRotation = Quaternion.Euler(0, entry.yaw, 0) * model.transform.localRotation;
            foreach (var c in model.GetComponentsInChildren<Collider>()) Parts.Remove(c);
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            var bounds = LocalBounds(holder.transform);
            var measured = fitHeight ? bounds.size.y : bounds.size.z;
            if (measured > 1e-4f)
            {
                var s = length / measured;
                model.transform.localScale *= s;
                bounds = LocalBounds(holder.transform);
            }

            model.transform.localPosition += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.min.z);
            return holder;
        }

        /// <summary>Bounds of all renderers under <paramref name="root"/>, in root's local space.</summary>
        public static Bounds LocalBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            var has = false;
            var bounds = new Bounds();
            foreach (var r in renderers)
            {
                var b = r.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var local = root.InverseTransformPoint(corner);
                    if (!has)
                    {
                        bounds = new Bounds(local, Vector3.zero);
                        has = true;
                    }
                    else
                    {
                        bounds.Encapsulate(local);
                    }
                }
            }

            return bounds;
        }
    }
}
