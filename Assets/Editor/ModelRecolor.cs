using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace RikshaRace.EditorTools
{
    /// <summary>
    /// Recolours one hue of a glTF model, for example a yellow auto-rickshaw body to CNG green.
    /// A slot folder can hold recolor.txt with two hex colours, "from to" (e.g. "#d8c21c #1e8c3c").
    /// Texels and colour factors whose hue is close to "from" take the hue of "to" and keep their
    /// own shading. The result is saved as a prefab in Assets/Generated/Models/&lt;slot&gt;/ because
    /// the imported model itself is read-only. Works without a GPU: textures are decoded on the CPU
    /// straight from the .glb.
    /// </summary>
    public static class ModelRecolor
    {
        private const float HueTolerance = 30f / 360f;
        private const float MinSaturation = 0.3f;
        private const float MinValue = 0.15f;

        public static bool TryReadRule(string dir, out Color from, out Color to)
        {
            from = to = default;
            var file = Path.Combine(dir, "recolor.txt");
            if (!File.Exists(file)) return false;
            var parts = File.ReadAllText(file).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2 && ColorUtility.TryParseHtmlString(parts[0], out from) && ColorUtility.TryParseHtmlString(parts[1], out to);
        }

        /// <summary>Returns <paramref name="c"/> with its hue moved from <paramref name="from"/>'s to <paramref name="to"/>'s if it is close.</summary>
        public static Color RecolorPixel(Color c, Color from, Color to)
        {
            Color.RGBToHSV(c, out var h, out var s, out var v);
            Color.RGBToHSV(from, out var hf, out _, out _);
            Color.RGBToHSV(to, out var ht, out var st, out var vt);
            var dh = Mathf.Abs(h - hf);
            dh = Mathf.Min(dh, 1f - dh);
            if (dh > HueTolerance || s < MinSaturation || v < MinValue) return c;
            Color.RGBToHSV(from, out _, out var sf, out var vf);
            // keep the texel's shading relative to the source colour
            var ns = Mathf.Clamp01(st * s / Mathf.Max(sf, 1e-3f));
            var nv = Mathf.Clamp01(vt * v / Mathf.Max(vf, 1e-3f));
            var result = Color.HSVToRGB(ht, ns, nv);
            result.a = c.a;
            return result;
        }

        /// <summary>Makes a recoloured prefab copy of the model at <paramref name="modelPath"/> and returns it.</summary>
        public static GameObject Apply(GameObject prefab, string modelPath, string outDir, Color from, Color to)
        {
            Directory.CreateDirectory(outDir);
            var images = modelPath.EndsWith(".glb", StringComparison.OrdinalIgnoreCase)
                ? BaseColorImagesByMaterial(File.ReadAllBytes(modelPath))
                : new Dictionary<string, byte[]>();

            var instance = UnityEngine.Object.Instantiate(prefab);
            var copies = new Dictionary<Material, Material>();
            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (!copies.TryGetValue(m, out var copy))
                    {
                        copy = Recolor(m, images, outDir, from, to);
                        copies[m] = copy;
                    }

                    mats[i] = copy;
                }

                r.sharedMaterials = mats;
            }

            var prefabPath = $"{outDir}/{Path.GetFileNameWithoutExtension(modelPath)}_recolored.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            return saved;
        }

        private static readonly string[] ColorProps = { "baseColorFactor", "_BaseColor", "_Color" };
        private static readonly string[] TextureProps = { "baseColorTexture", "_BaseMap", "_MainTex" };

        private static Material Recolor(Material source, Dictionary<string, byte[]> images, string outDir, Color from, Color to)
        {
            var copy = new Material(source) { name = source.name + "_recolored" };
            foreach (var p in ColorProps)
                if (copy.HasProperty(p)) copy.SetColor(p, RecolorPixel(copy.GetColor(p), from, to));

            if (images.TryGetValue(source.name, out var bytes))
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes))
                {
                    var px = tex.GetPixels();
                    for (var i = 0; i < px.Length; i++) px[i] = RecolorPixel(px[i], from, to);
                    tex.SetPixels(px);
                    tex.Apply();
                    var texPath = $"{outDir}/{Safe(source.name)}_baseColor.png";
                    File.WriteAllBytes(texPath, tex.EncodeToPNG());
                    AssetDatabase.ImportAsset(texPath);
                    var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                    foreach (var p in TextureProps)
                        if (copy.HasProperty(p) && copy.GetTexture(p) != null) copy.SetTexture(p, imported);
                }

                UnityEngine.Object.DestroyImmediate(tex);
            }

            var matPath = $"{outDir}/{Safe(source.name)}.mat";
            AssetDatabase.DeleteAsset(matPath);
            AssetDatabase.CreateAsset(copy, matPath);
            return copy;
        }

        private static string Safe(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name;
        }

        // ------------------------------------------------------------------ minimal glb reading

        [Serializable] private class TextureInfo { public int index = -1; }
        [Serializable] private class Pbr { public TextureInfo baseColorTexture; }
        [Serializable] private class GltfMaterial { public string name; public Pbr pbrMetallicRoughness; }
        [Serializable] private class GltfTexture { public int source = -1; }
        [Serializable] private class GltfImage { public int bufferView = -1; }
        [Serializable] private class BufferView { public int byteOffset; public int byteLength; }
        [Serializable]
        private class Gltf
        {
            public GltfMaterial[] materials;
            public GltfTexture[] textures;
            public GltfImage[] images;
            public BufferView[] bufferViews;
        }

        /// <summary>Base colour image bytes per material name, read from a binary glTF.</summary>
        private static Dictionary<string, byte[]> BaseColorImagesByMaterial(byte[] glb)
        {
            var result = new Dictionary<string, byte[]>();
            if (glb.Length < 20 || Encoding.ASCII.GetString(glb, 0, 4) != "glTF") return result;
            var jsonLength = BitConverter.ToInt32(glb, 12);
            var gltf = JsonUtility.FromJson<Gltf>(Encoding.UTF8.GetString(glb, 20, jsonLength));
            var binStart = 20 + jsonLength + 8; // skip the BIN chunk header
            if (gltf.materials == null || gltf.textures == null || gltf.images == null || gltf.bufferViews == null) return result;

            foreach (var m in gltf.materials)
            {
                var t = m.pbrMetallicRoughness?.baseColorTexture?.index ?? -1;
                if (m.name == null || t < 0 || t >= gltf.textures.Length) continue;
                var img = gltf.textures[t].source;
                if (img < 0 || img >= gltf.images.Length) continue;
                var bv = gltf.images[img].bufferView;
                if (bv < 0 || bv >= gltf.bufferViews.Length) continue;
                var view = gltf.bufferViews[bv];
                var bytes = new byte[view.byteLength];
                Buffer.BlockCopy(glb, binStart + view.byteOffset, bytes, 0, view.byteLength);
                result[m.name] = bytes;
            }

            return result;
        }
    }
}
