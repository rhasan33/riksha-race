using System.IO;
using System.Linq;
using RikshaRace.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RikshaRace.EditorTools
{
    /// <summary>
    /// Generates everything that would otherwise be hand-made in the editor: render pipeline,
    /// materials from the CC0 textures, post-processing, the main scene and Android settings.
    /// Run from the menu (Riksha Race > Set Up Project) or in batch mode with
    /// -executeMethod RikshaRace.EditorTools.ProjectSetup.Run
    /// </summary>
    public static class ProjectSetup
    {
        private const string SettingsDir = "Assets/Settings";
        private const string MaterialsDir = "Assets/Generated/Materials";
        private const string GeneratedDir = "Assets/Generated";
        private const string TexturesDir = "Assets/Textures";
        public const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Riksha Race/Set Up Project")]
        public static void Run()
        {
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory("Assets/Scenes");

            ConfigureTextureImports();
            var pipeline = CreatePipeline();
            var library = CreateMaterials();
            var profile = CreatePostProcessing();
            var realModels = CreateModelLibrary();
            CreateScene(library, profile, realModels);
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log($"Riksha Race set up with {pipeline.name}");
        }

        // ------------------------------------------------------------------ textures
        private static void ConfigureTextureImports()
        {
            if (!Directory.Exists(TexturesDir)) return;
            foreach (var path in Directory.GetFiles(TexturesDir, "*.*", SearchOption.AllDirectories))
            {
                if (path.EndsWith(".meta")) continue;
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                var file = Path.GetFileNameWithoutExtension(path);
                var changed = false;
                if (file == "normal" && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    changed = true;
                }

                if ((file == "flametree" || file == "leaves" || file == "hedge") && !importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }

                // the AO map, and the grime detail map (URP doubles detail albedo, so it must be linear)
                if ((file == "ao" || file == "grime") && importer.sRGBTexture)
                {
                    importer.sRGBTexture = false;
                    changed = true;
                }

                // drawn textures keep their full size: the signboard atlas is 1024 x 4096
                var maxSize = path.Replace('\\', '/').Contains("/generated/") ? 4096 : 1024;
                if (importer.maxTextureSize != maxSize)
                {
                    importer.maxTextureSize = maxSize;
                    changed = true;
                }

                // the chase camera sees the road and footpaths at grazing angles
                if (importer.anisoLevel != 8 || !importer.mipmapEnabled)
                {
                    importer.anisoLevel = 8;
                    importer.mipmapEnabled = true;
                    changed = true;
                }

                if (changed) importer.SaveAndReimport();
            }
        }

        private static Texture2D Tex(string slot, string map) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/{slot}/{map}.jpg") ??
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/{slot}/{map}.png");

        // ------------------------------------------------------------------ pipeline
        private static UniversalRenderPipelineAsset CreatePipeline()
        {
            var assetPath = $"{SettingsDir}/URP.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(renderer, $"{SettingsDir}/URP_Renderer.asset");
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            // tuned for flagship phones (Galaxy S24 Ultra class) at a steady 60 fps: 4x MSAA at
            // native resolution, soft shadows in two cascades (the near one sharp around the
            // rickshaw, the far one covering the street into the haze) and half-resolution AO.
            // 4K shadows in three cascades cost about a third of the frame for no visible gain.
            asset.supportsHDR = true;
            asset.msaaSampleCount = 4;
            asset.shadowDistance = 90f;
            asset.shadowCascadeCount = 2;
            asset.cascade2Split = 0.22f;
            asset.mainLightShadowmapResolution = 2048;
            asset.renderScale = 1f;
            var so = new SerializedObject(asset);
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_SoftShadowQuality").intValue = (int)SoftShadowQuality.Medium;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AddAmbientOcclusion(asset);

            GraphicsSettings.defaultRenderPipeline = asset;
            var current = QualitySettings.GetQualityLevel();
            for (var i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }

            QualitySettings.SetQualityLevel(current, false);
            return asset;
        }

        /// <summary>Adds a screen-space ambient occlusion feature to the renderer, once.</summary>
        /// <summary>Half-resolution AO from depth alone, with few samples: cheap enough for a phone.</summary>
        private static void ConfigureAmbientOcclusion(ScreenSpaceAmbientOcclusion ssao)
        {
            var feature = new SerializedObject(ssao);
            void Set(string name, System.Action<SerializedProperty> apply)
            {
                var p = feature.FindProperty($"m_Settings.{name}");
                if (p != null) apply(p);
                else Debug.LogWarning($"SSAO setting {name} not found");
            }

            Set("Intensity", p => p.floatValue = 1.2f);
            Set("Radius", p => p.floatValue = 0.3f);
            Set("DirectLightingStrength", p => p.floatValue = 0.2f);
            Set("Falloff", p => p.floatValue = 60f);
            Set("Downsample", p => p.boolValue = true);
            Set("Source", p => p.enumValueIndex = 0);
            Set("Samples", p => p.enumValueIndex = 2);
            Set("BlurQuality", p => p.enumValueIndex = 2);
            feature.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ssao);
        }

        private static void AddAmbientOcclusion(UniversalRenderPipelineAsset asset)
        {
            var path = $"{SettingsDir}/URP_Renderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (renderer == null) return;
            var existing = renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
            if (existing != null)
            {
                ConfigureAmbientOcclusion(existing);
                EditorUtility.SetDirty(renderer);
                return;
            }

            var ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ssao.name = "SSAO";
            AssetDatabase.AddObjectToAsset(ssao, renderer);
            ConfigureAmbientOcclusion(ssao);

            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out long localId);
            var data = new SerializedObject(renderer);
            var features = data.FindProperty("m_RendererFeatures");
            var map = data.FindProperty("m_RendererFeatureMap");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = ssao;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ materials
        private static Material Lit(string name, Color color, float smoothness = 0.3f, float metallic = 0f,
            string slot = null, Vector2? tiling = null)
        {
            var path = $"{MaterialsDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }

            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (slot != null)
            {
                var albedo = Tex(slot, "albedo");
                var normal = Tex(slot, "normal");
                var ao = Tex(slot, "ao");
                if (albedo != null) m.SetTexture("_BaseMap", albedo);
                if (normal != null)
                {
                    m.SetTexture("_BumpMap", normal);
                    m.SetFloat("_BumpScale", 1f);
                    m.EnableKeyword("_NORMALMAP");
                }

                if (ao != null)
                {
                    m.SetTexture("_OcclusionMap", ao);
                    m.EnableKeyword("_OCCLUSIONMAP");
                }

                m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            }

            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Color Paint(string hex)
        {
            var c = Hex(hex) * 1.45f;
            c.a = 1f;
            return c;
        }

        /// <summary>A material showing one of the textures drawn by tools/make_art.swift.</summary>
        private static Material Drawn(string name, string texture, float smoothness, float glow)
        {
            var m = Lit(name, Color.white, smoothness);
            var tex = Tex("generated", texture);
            m.SetTexture("_BaseMap", tex);
            if (glow > 0f)
            {
                m.SetTexture("_EmissionMap", tex);
                Glow(m, new Color(glow, glow, glow));
            }

            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Alpha-clipped and two-sided, for leaf cards.</summary>
        private static void Cutout(Material m)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.45f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_ReceiveShadows", 1f);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
        }

        private static void Glow(Material m, Color emission)
        {
            m.SetColor("_EmissionColor", emission);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
        }

        /// <summary>Darkens a wall with monsoon streaks and damp, through the detail map.</summary>
        private static void Grime(Material m)
        {
            var grime = Tex("generated", "grime");
            if (grime == null) return;
            m.SetTexture("_DetailAlbedoMap", grime);
            m.SetTextureScale("_DetailAlbedoMap", new Vector2(0.45f, 0.3f));
            m.SetFloat("_DetailAlbedoMapScale", 1f);
            m.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(m);
        }

        private static Material Particle(string name, Texture2D texture, bool additive)
        {
            var path = $"{MaterialsDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }

            m.SetTexture("_BaseMap", texture);
            m.SetFloat("_Surface", 1f); // transparent
            m.SetFloat("_Blend", additive ? 2f : 0f); // additive or alpha
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            m.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A soft round dot used for sparks, smoke and the contact shadow.</summary>
        private static Texture2D SoftDot()
        {
            var path = $"{GeneratedDir}/soft_dot.png";
            if (!File.Exists(path))
            {
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    var a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }

                File.WriteAllBytes(path, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        private static MaterialLibrary CreateMaterials()
        {
            var path = $"{GeneratedDir}/MaterialLibrary.asset";
            var lib = AssetDatabase.LoadAssetAtPath<MaterialLibrary>(path);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<MaterialLibrary>();
                AssetDatabase.CreateAsset(lib, path);
            }

            var dot = SoftDot();

            lib.asphalt = Lit("Asphalt", Color.white, 0.25f, slot: "asphalt", tiling: new Vector2(2.7f, 6f));
            lib.asphaltPatch = Lit("AsphaltPatch", Hex("#8a8680"), 0.3f, slot: "asphalt", tiling: new Vector2(0.5f, 1.2f));
            lib.manhole = Lit("Manhole", Hex("#4a4744"), 0.55f, 0.8f, slot: "metal", tiling: new Vector2(0.5f, 0.5f));
            lib.lakeWater = Lit("LakeWater", Hex("#3d5a3a"), 0.95f, 0.05f);
            lib.railing = Lit("Railing", Hex("#2f6a8a"), 0.5f, 0.6f);
            lib.bridge = Lit("Bridge", Hex("#b9b4aa"), 0.15f, slot: "concrete", tiling: new Vector2(6f, 1.5f));
            lib.flameFoliage = Drawn("FlameFoliage", "flametree", 0.15f, 0f);
            Cutout(lib.flameFoliage);
            lib.laneMarking = Lit("LaneMarking", Hex("#e8e4d4"), 0.35f);
            lib.kerb = Lit("Kerb", Hex("#9c968a"), 0.2f, slot: "concrete", tiling: new Vector2(1f, 6f));
            lib.sidewalk = Lit("Sidewalk", Color.white, 0.2f, slot: "sidewalk", tiling: new Vector2(1.5f, 10f));
            lib.potholeMat = Lit("Pothole", Hex("#2a2622"), 0.5f, slot: "asphalt", tiling: new Vector2(0.6f, 0.6f));
            // muddy monsoon rainwater: brown, but glassy enough to mirror the sky
            lib.water = Lit("Water", Hex("#3a342b"), 0.985f, 0.35f);

            // building walls are UV-mapped in 2.5 m tiles by BuildingKit
            lib.facades = new[]
            {
                // the plaster texture is a mid grey, so the paint colours are lifted to read as paint
                Lit("FacadeCream", Paint("#f3e4c4"), 0.15f, slot: "plaster", tiling: Vector2.one),
                Lit("FacadePink", Paint("#eab9aa"), 0.15f, slot: "plaster", tiling: Vector2.one),
                Lit("FacadeMint", Paint("#c4e2cc"), 0.15f, slot: "plaster", tiling: Vector2.one),
                Lit("FacadeWhite", Paint("#f2f0ea"), 0.15f, slot: "plaster", tiling: Vector2.one),
                Lit("FacadeYellow", Paint("#f2d48a"), 0.15f, slot: "plaster", tiling: Vector2.one),
                Lit("FacadeSky", Paint("#b5d3ea"), 0.15f, slot: "plaster", tiling: Vector2.one),
                Lit("FacadeOld", Hex("#d8cfc0"), 0.15f, slot: "plaster2", tiling: Vector2.one),
                Lit("FacadeBrick", Color.white, 0.15f, slot: "brick", tiling: new Vector2(1.6f, 1.6f)),
            };
            lib.brick = Lit("Brick", Color.white, 0.15f, slot: "brick", tiling: new Vector2(2f, 1f));
            lib.roof = Lit("Roof", Hex("#a8a49c"), 0.15f, slot: "concrete", tiling: new Vector2(3f, 3f));
            lib.windowGlass = Lit("WindowGlass", Hex("#3d4f5c"), 0.93f, 0.25f);
            lib.signboards = new[]
            {
                Lit("SignRed", Hex("#c8282d"), 0.6f),
                Lit("SignGreen", Hex("#1f8a4c"), 0.6f),
                Lit("SignBlue", Hex("#2456a6"), 0.6f),
                Lit("SignYellow", Hex("#f2c21b"), 0.6f),
                Lit("SignPink", Hex("#d6337f"), 0.6f),
            };
            lib.shutter = Lit("Shutter", Hex("#7d7f82"), 0.45f, 0.6f, slot: "metal", tiling: new Vector2(2f, 2f));
            lib.waterTank = Lit("WaterTank", Hex("#1d1f24"), 0.35f);
            lib.signs = Drawn("Signboards", "signs", 0.35f, 0.3f);
            lib.goods = Drawn("Goods", "goods", 0.2f, 0.12f);
            lib.awning = Drawn("Awning", "awning", 0.15f, 0f);
            lib.cloth = Drawn("Laundry", "cloth", 0.1f, 0f);
            lib.clothShop = Drawn("ClothShop", "cloth", 0.1f, 0.12f);
            lib.kerbStriped = Drawn("KerbStriped", "kerb_stripes", 0.25f, 0f);
            // one yellow and one black block every 1.6 m along a 24 m kerb
            lib.kerbStriped.SetTextureScale("_BaseMap", new Vector2(15f, 1f));
            lib.soil = Lit("Soil", Hex("#5a4632"), 0.05f, slot: "concrete", tiling: new Vector2(1f, 8f));
            lib.hedge = Drawn("Hedge", "hedge", 0.15f, 0f);
            Cutout(lib.hedge);
            lib.leaves = Drawn("Leaves", "leaves", 0.15f, 0f);
            Cutout(lib.leaves);
            lib.wood = Lit("Wood", Hex("#8a6440"), 0.15f, slot: "bark", tiling: Vector2.one);
            lib.jute = Lit("Jute", Hex("#a88a5c"), 0.08f);
            lib.fruitOranges = Drawn("FruitOranges", "fruit", 0.35f, 0f);
            lib.fruitOranges.SetTextureScale("_BaseMap", new Vector2(0.5f, 1f));
            lib.fruitBananas = Drawn("FruitBananas", "fruit", 0.3f, 0f);
            lib.fruitBananas.SetTextureScale("_BaseMap", new Vector2(0.5f, 1f));
            lib.fruitBananas.SetTextureOffset("_BaseMap", new Vector2(0.5f, 0f));
            lib.crateBlue = Drawn("CrateBlue", "crate_blue", 0.4f, 0f);
            lib.crateRed = Drawn("CrateRed", "crate_red", 0.4f, 0f);
            lib.umbrellaBlue = Lit("UmbrellaBlue", Hex("#2f6fd6"), 0.3f);
            lib.umbrellaBlue.SetFloat("_Cull", 0f);
            lib.umbrellaRed = Lit("UmbrellaRed", Hex("#d63a2f"), 0.3f);
            lib.umbrellaRed.SetFloat("_Cull", 0f);
            lib.riderLungi = Drawn("RiderLungi", "lungi", 0.08f, 0f);
            lib.riderFace = Drawn("RiderFace", "rider_face", 0.35f, 0f);
            lib.riderSkin = Lit("RiderSkin", Hex("#9a6a4c"), 0.35f);
            lib.riderHair = Lit("RiderHair", Hex("#121010"), 0.45f);
            lib.riderShirt = Lit("RiderShirt", Hex("#e3d6b8"), 0.1f);
            lib.gamchha = Drawn("Gamchha", "gamchha", 0.08f, 0f);
            // hand-painted rickshaw: glossy enamel and vinyl
            lib.rickshawHood = Drawn("RickshawHood", "rickshaw_hood", 0.55f, 0f);
            lib.rivalHoods = new[] { "blue", "black", "purple", "orange", "teal", "pink" }
                .Select(c => Drawn($"RickshawHood_{c}", $"rickshaw_hood_{c}", 0.55f, 0f)).ToArray();
            lib.rickshawBody = Drawn("RickshawBody", "rickshaw_body", 0.6f, 0f);
            lib.rickshawSeat = Lit("RickshawSeat", Hex("#c4161c"), 0.6f);
            lib.rickshawFrame = Lit("RickshawFrame", Hex("#141414"), 0.55f, 0.6f);
            lib.shopInterior = Lit("ShopInterior", Hex("#e6d9c0"), 0.2f, slot: "plaster", tiling: Vector2.one);
            Glow(lib.shopInterior, Hex("#4a3d2a"));
            lib.tubeLight = Lit("TubeLight", Color.white, 0.5f);
            Glow(lib.tubeLight, new Color(4f, 4f, 3.8f));
            lib.grille = Lit("Grille", Hex("#1f2a26"), 0.45f, 0.6f);
            lib.rust = Lit("Rebar", Hex("#6b3a1f"), 0.25f, 0.4f);
            foreach (var facade in lib.facades) Grime(facade);

            lib.busPaint = new[]
            {
                Lit("BusRed", Hex("#b4232a"), 0.55f, 0.2f),
                Lit("BusGreen", Hex("#1e6b43"), 0.55f, 0.2f),
                Lit("BusBlue", Hex("#1f4d8f"), 0.55f, 0.2f),
            };
            lib.cngPaint = Lit("CngGreen", Hex("#2f8f3a"), 0.6f, 0.2f);
            // rickshaw hoods are glossy, brightly coloured vinyl
            lib.hoodFabric = new[]
            {
                Lit("HoodRed", Hex("#e0262f"), 0.55f),
                Lit("HoodBlue", Hex("#2f5fe0"), 0.55f),
                Lit("HoodYellow", Hex("#f5c518"), 0.55f),
            };
            lib.busRoof = Lit("BusRoof", Hex("#d9dad6"), 0.45f, 0.3f);
            lib.rickshawPaint = Lit("RickshawPaint", Hex("#1e57b8"), 0.6f, 0.3f);
            lib.chrome = Lit("Chrome", Hex("#c9ccd1"), 0.85f, 1f);
            lib.rubber = Lit("Rubber", Hex("#1a1a1a"), 0.2f);
            lib.carGlass = Lit("CarGlass", Hex("#1a252c"), 0.95f, 0.4f);
            lib.blackCanvas = Lit("BlackCanvas", Hex("#202020"), 0.15f, slot: "fabric", tiling: new Vector2(2f, 2f));

            lib.skin = Lit("Skin", Hex("#8d5a3b"), 0.35f);
            lib.lungi = Lit("Lungi", Hex("#2c4a8a"), 0.2f, slot: "fabric", tiling: new Vector2(3f, 3f));
            lib.shirt = Lit("Shirt", Hex("#e9e6dc"), 0.2f, slot: "fabric", tiling: new Vector2(3f, 3f));
            lib.cowHide = Lit("CowHide", Hex("#efe9dd"), 0.25f);
            lib.cowPatch = Lit("CowPatch", Hex("#7a4a2a"), 0.25f);
            lib.cowDark = Lit("CowDark", Hex("#5b4636"), 0.25f);
            lib.bark = Lit("Bark", Color.white, 0.1f, slot: "bark", tiling: new Vector2(1f, 2f));
            lib.foliage = Lit("Foliage", Hex("#3f6e2c"), 0.1f);

            lib.repairKit = Lit("RepairKit", Hex("#f07a1a"), 0.55f);
            lib.white = Lit("White", Hex("#efefe8"), 0.4f);
            lib.pole = Lit("Pole", Hex("#6e6a64"), 0.2f, slot: "concrete", tiling: new Vector2(1f, 4f));
            lib.wire = Lit("Wire", Hex("#121212"), 0.3f);
            lib.sparks = Particle("Sparks", dot, true);
            lib.smoke = Particle("Smoke", dot, false);
            lib.shadowBlob = Particle("ShadowBlob", dot, false);
            lib.shadowBlob.SetColor("_BaseColor", new Color(0, 0, 0, 0.55f));

            EditorUtility.SetDirty(lib);
            return lib;
        }

        // ------------------------------------------------------------------ post-processing
        private static VolumeProfile CreatePostProcessing()
        {
            var path = $"{SettingsDir}/PostProcessing.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.5f);
            bloom.threshold.Override(1.0f);
            var colour = profile.Add<ColorAdjustments>(true);
            colour.postExposure.Override(0.3f);
            colour.contrast.Override(8f);
            colour.saturation.Override(14f);
            colour.colorFilter.Override(new Color(1f, 0.96f, 0.9f));
            var balance = profile.Add<WhiteBalance>(true);
            balance.temperature.Override(8f);
            var blur = profile.Add<MotionBlur>(true);
            blur.mode.Override(MotionBlurMode.CameraOnly);
            blur.quality.Override(MotionBlurQuality.Low);
            blur.intensity.Override(0.35f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.5f);

            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ------------------------------------------------------------------ scene
        // ------------------------------------------------------------------ real models
        private const string ModelsDir = "Assets/Models";

        /// <summary>
        /// Fills the model library from Assets/Models/&lt;slot&gt;/. A slot folder holds one model
        /// file (glb, gltf, fbx or obj) and optionally yaw.txt with the degrees to turn it so it
        /// faces +Z, and recolor.txt to change one of its colours (see <see cref="ModelRecolor"/>).
        /// trees/ and pedestrians/ hold one sub-folder per model.
        /// </summary>
        private static ModelLibrary CreateModelLibrary()
        {
            var path = $"{GeneratedDir}/ModelLibrary.asset";
            var lib = AssetDatabase.LoadAssetAtPath<ModelLibrary>(path);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<ModelLibrary>();
                AssetDatabase.CreateAsset(lib, path);
            }

            lib.rickshaw = Entry($"{ModelsDir}/rickshaw");
            lib.bus = Entry($"{ModelsDir}/bus");
            lib.cng = Entry($"{ModelsDir}/cng");
            // walking Brahman (zebu) cows, a goat and a street dog, all with their own walk cycles
            lib.cow = Entry($"{ModelsDir}/animals/cow");
            lib.goat = Entry($"{ModelsDir}/animals/goat");
            lib.dog = Entry($"{ModelsDir}/animals/dog");
            lib.trees = Entries($"{ModelsDir}/trees");
            lib.pedestrians = Entries($"{ModelsDir}/pedestrians");
            lib.rider = Entry($"{ModelsDir}/pedestrians/old_man");
            EditorUtility.SetDirty(lib);
            return lib;
        }

        private static readonly string[] ModelExtensions = { ".glb", ".gltf", ".fbx", ".obj" };

        private static ModelEntry Entry(string dir)
        {
            var entry = new ModelEntry();
            if (!Directory.Exists(dir)) return entry;
            var file = Directory.GetFiles(dir)
                .Where(f => ModelExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(f => f).FirstOrDefault();
            if (file == null) return entry;
            entry.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(file.Replace('\\', '/'));
            var yawFile = Path.Combine(dir, "yaw.txt");
            if (File.Exists(yawFile) && float.TryParse(File.ReadAllText(yawFile).Trim(),
                    System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var yaw))
                entry.yaw = yaw;
            if (entry.prefab == null) Debug.LogWarning($"Could not load a model from {file}");
            else ReadClips(entry, dir, file.Replace('\\', '/'));
            if (entry.prefab != null && ModelRecolor.TryReadRule(dir, out var from, out var to))
            {
                var slot = dir.Replace('\\', '/').Substring(ModelsDir.Length).Trim('/');
                entry.prefab = ModelRecolor.Apply(entry.prefab, file.Replace('\\', '/'), $"{GeneratedDir}/Models/{slot}", from, to);
            }

            return entry;
        }

        /// <summary>
        /// Picks up the model's animation clips. A clips.txt beside the model lists the ones to use,
        /// one per line as "walk &lt;metres per second&gt; &lt;clip name&gt;" or "idle &lt;clip name&gt;";
        /// without it every clip is an idle.
        /// </summary>
        private static void ReadClips(ModelEntry entry, string dir, string file)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).OrderBy(c => c.name).ToArray();
            var listFile = Path.Combine(dir, "clips.txt");
            if (!File.Exists(listFile))
            {
                entry.clips = all;
                entry.clipRoles = all.Select(_ => "idle").ToArray();
                entry.clipSpeeds = all.Select(_ => 0f).ToArray();
                return;
            }

            var clips = new System.Collections.Generic.List<AnimationClip>();
            var roles = new System.Collections.Generic.List<string>();
            var speeds = new System.Collections.Generic.List<float>();
            foreach (var raw in File.ReadAllLines(listFile))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var parts = line.Split(new[] { ' ' }, line.StartsWith("walk") ? 3 : 2);
                var clipName = parts[parts.Length - 1];
                var clip = all.FirstOrDefault(c => c.name == clipName);
                if (clip == null)
                {
                    Debug.LogWarning($"{listFile}: no clip named '{clipName}'");
                    continue;
                }

                clips.Add(clip);
                roles.Add(parts[0]);
                speeds.Add(parts[0] == "walk"
                    ? float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture)
                    : 0f);
            }

            entry.clips = clips.ToArray();
            entry.clipRoles = roles.ToArray();
            entry.clipSpeeds = speeds.ToArray();
        }

        private static ModelEntry[] Entries(string dir) =>
            Directory.Exists(dir)
                ? Directory.GetDirectories(dir).OrderBy(d => d).Select(Entry).Where(e => e.IsSet).ToArray()
                : new ModelEntry[0];

        private static void CreateScene(MaterialLibrary library, VolumeProfile profile, ModelLibrary realModels)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            cameraGo.AddComponent<AudioListener>();
            var cameraData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            // bright, slightly warm afternoon sun, high enough that buildings shade the
            // footpaths but leave the road in sunlight
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            // a low, warm late-afternoon sun from behind the rider's left: it lights the shop
            // fronts on the right and throws long building shadows across the road
            sun.color = new Color(1f, 0.86f, 0.7f);
            sun.intensity = 2.9f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sunGo.transform.rotation = Quaternion.Euler(44f, 55f, 0f);

            var volumeGo = new GameObject("Post Processing");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.8f, 0.88f, 1.05f);
            RenderSettings.ambientEquatorColor = new Color(0.9f, 0.8f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.4f, 0.34f, 0.28f);
            // Dhaka's dusty haze: warm, and thick enough to soften the far end of the street
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.9f, 0.8f, 0.68f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 200f;
            var sky = CreateSkybox();
            if (sky != null) RenderSettings.skybox = sky;

            var game = new GameObject("Game").AddComponent<GameBootstrap>();
            game.materials = library;
            game.realModels = realModels;
            game.soundEffects = new[] { "bell", "horn", "crash", "jump", "repair", "game_over", "bonus", "tick", "go", "finish" }
                .Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{n}.wav")).ToArray();
            game.music = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/music.wav");

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>A procedural sky: blue overhead, fading to a warm dusty haze at the horizon.</summary>
        private static Material CreateSkybox()
        {
            var path = $"{MaterialsDir}/Sky.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Skybox/Procedural");
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }

            m.shader = shader;
            m.SetFloat("_SunDisk", 2f);
            m.SetFloat("_SunSize", 0.05f);
            m.SetFloat("_SunSizeConvergence", 4f);
            m.SetFloat("_AtmosphereThickness", 1.05f);
            m.SetColor("_SkyTint", new Color(0.52f, 0.6f, 0.72f));
            m.SetColor("_GroundColor", new Color(0.62f, 0.55f, 0.48f));
            m.SetFloat("_Exposure", 1.35f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ player
        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "rhasan";
            PlayerSettings.productName = "Riksha Race";
            PlayerSettings.bundleVersion = "0.2.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            // landscape, like a racing game; either way up
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.rhasan.riksharace");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 2;
            EditorUserBuildSettings.buildAppBundle = false;
        }
    }
}
