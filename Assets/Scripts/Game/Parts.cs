using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>Helpers for assembling models out of primitive shapes.</summary>
    public static class Parts
    {
        public static GameObject Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        public static GameObject Add(
            Transform parent, PrimitiveType type, Material material,
            Vector3 position, Vector3 scale, Vector3 euler = default, bool castShadows = true)
        {
            var go = GameObject.CreatePrimitive(type);
            Remove(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Box(Transform parent, Material m, Vector3 pos, Vector3 size, Vector3 euler = default, bool shadows = true) =>
            Add(parent, PrimitiveType.Cube, m, pos, size, euler, shadows);

        /// <summary>A wheel lying on its side, axle along X.</summary>
        public static GameObject Wheel(Transform parent, Material tyre, Material hub, Vector3 pos, float radius, float width)
        {
            var wheel = Group("Wheel", parent);
            wheel.transform.localPosition = pos;
            Add(wheel.transform, PrimitiveType.Cylinder, tyre, Vector3.zero, new Vector3(radius * 2, width / 2, radius * 2), new Vector3(0, 0, 90));
            Add(wheel.transform, PrimitiveType.Cylinder, hub, Vector3.zero, new Vector3(radius * 1.1f, width / 2 + 0.01f, radius * 1.1f), new Vector3(0, 0, 90), false);
            return wheel;
        }

        /// <summary>Destroys an object, immediately when outside play mode (as in edit-mode tests).</summary>
        public static void Remove(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        public static Material Pick(Material[] options, System.Random random, Material fallback) =>
            options != null && options.Length > 0 ? options[random.Next(options.Length)] : fallback;
    }
}
