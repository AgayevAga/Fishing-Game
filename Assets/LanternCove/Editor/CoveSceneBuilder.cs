using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LanternCove.EditorTools
{
    /// Builds Assets/LanternCove/Scenes/Cove.unity: one big cozy toon island (Island.cs) explored in first person,
    /// with its landmarks, forests, wildlife, and the game systems. Ground, water and grass are generated at
    /// load time by IslandTerrain / GrassField; this builder places everything else.
    /// Re-run from the menu "Lantern Cove/Rebuild Scene"; it only writes inside Assets/LanternCove.
    public static partial class CoveSceneBuilder
    {
        const string Root = "Assets/LanternCove";
        const string MatDir = Root + "/Materials";
        const string SettingsDir = Root + "/Settings";
        const string SceneDir = Root + "/Scenes";
        const string ScenePath = SceneDir + "/Cove.unity";

        static readonly Color ShadowTint = new Color(0.66f, 0.62f, 0.9f);
        static readonly Color OutlineInk = new Color(0.16f, 0.11f, 0.14f);
        static System.Random rng;
        static float R() => (float)rng.NextDouble();
        static float R(float a, float b) => a + (b - a) * R();
        static int detailLayer;

        static Material mTerrain, mVertex, mVertexWind, mGrass, mCloud, mWater, mWood, mWoodAlt, mWoodDark, mWall, mRoof, mRoofDark,
            mStone, mCream, mCoral, mYellow, mFur, mEye, mWhite, mLantern, mWindow, mFish, mOutline,
            mLeaf, mOutlineFoliage, mPetalPinkTS, mPetalYellowTS, mPetalLilacTS, mPuff, mRope, mFar, mFall, mAwningA, mAwningB, mWallBlue, mWallMint, mRoofBlue;

        static Mesh shBall, shBallLow, shCube, shCyl, shPlank, shPost, shRope, shBarrel, shLily, shRodLathe, shTower,
            shDome, shMillTower, shQuad;

        static readonly List<Vector2> reservedPts = new List<Vector2>();
        static readonly List<float> reservedRad = new List<float>();

        [MenuItem("Lantern Cove/Rebuild Scene")]
        public static string Build()
        {
            Folder(Root, "Materials"); Folder(Root, "Settings"); Folder(Root, "Scenes"); Folder(Root, "Meshes");
            rng = new System.Random(20261213);
            meshCache.Clear();
            reservedPts.Clear(); reservedRad.Clear();
            detailLayer = EnsureLayer("Detail");
            MakeMaterials();
            MakeMeshes();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------- light, sky, fog
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Palette.SunGold;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sunGo.transform.rotation = Quaternion.Euler(44f, 230f, 0f);

            var sky = Mat("Sky", "LanternCove/GradientSky");
            sky.SetColor("_TopColor", Palette.SkyDay);
            sky.SetColor("_HorizonColor", Palette.Horizon);
            sky.SetColor("_MidColor", Palette.SkyWarm);
            sky.SetFloat("_HorizonSharpness", 1.5f);
            sky.SetColor("_BottomColor", Palette.WaterDeep);
            sky.SetColor("_SunColor", Palette.SunGold);
            sky.SetVector("_SunDir", -sunGo.transform.forward);
            sky.SetFloat("_StarAmount", 0f);
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.Horizon * 0.9f;
            RenderSettings.ambientGroundColor = Palette.AmbientGround * 0.8f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0028f;
            RenderSettings.fogColor = Color.Lerp(Palette.Horizon, Palette.SkyWarm, 0.6f);

            var post = new GameObject("PostFX").AddComponent<Volume>();
            post.isGlobal = true;
            post.sharedProfile = MakeProfile();

            // ---------------- world
            var world = new GameObject("World").transform;
            var ground = new GameObject("IslandGround");
            ground.transform.SetParent(world, false);
            var terrain = ground.AddComponent<IslandTerrain>();
            terrain.terrainMaterial = mTerrain;
            terrain.waterMaterial = mWater;

            var lanterns = new List<Light>();
            Vector3 spawn = BuildVillage(world, lanterns, out float spawnYaw);
            BuildLighthouse(world, lanterns);
            BuildWindmill(world, Island.Windmill, -150f);
            BuildBridge(world, lanterns);
            BuildWaterfall(world);
            BuildPondDeck(world, lanterns);
            BuildDressing(world, lanterns);
            BuildVegetation(world);
            BuildRocks(world);
            BuildLilyPads(world);
            BuildFloaters(world);
            var cloudRoot = BuildClouds(world);
            BuildFarIslands(world);
            BuildLife(world);

            // ---------------- player: first-person body, camera, rod viewmodel
            var player = new GameObject("Player");
            player.transform.position = spawn;
            player.transform.rotation = Quaternion.Euler(0f, spawnYaw, 0f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 44f;
            cc.stepOffset = 0.45f;
            cc.skinWidth = 0.05f;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            camGo.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1600f;
            camGo.AddComponent<AudioListener>();
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;
            camData.requiresDepthTexture = true;

            var pc = player.AddComponent<PlayerController>();
            pc.head = camGo.transform;

            var rodPivot = BuildViewmodel(camGo.transform, out var rodTip, out var crank);

            var bobber = new GameObject("Bobber").transform;
            bobber.SetParent(world, false);
            bobber.position = rodTip.position + Vector3.down * 0.3f;
            NoShadow(Shape(shBall, "Float", bobber, Vector3.zero, Vector3.one * 0.26f, mWhite, default, true));
            NoShadow(Shape(shBall, "Cap", bobber, new Vector3(0f, 0.06f, 0f), new Vector3(0.25f, 0.17f, 0.25f), mCoral, default, true));
            NoShadow(Shape(shCyl, "Stem", bobber, new Vector3(0f, 0.19f, 0f), new Vector3(0.035f, 0.12f, 0.035f), mCoral));
            NoShadow(Shape(shBall, "Tip", bobber, new Vector3(0f, 0.27f, 0f), Vector3.one * 0.06f, mYellow));

            var lineGo = new GameObject("FishingLine");
            lineGo.transform.SetParent(world, false);
            var line = lineGo.AddComponent<LineRenderer>();
            line.sharedMaterial = MatParticle("Line", null, false);
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.008f), new Keyframe(1f, 0.02f));
            line.positionCount = 20;
            line.useWorldSpace = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.numCapVertices = 2;

            // ---------------- systems
            var game = new GameObject("Game");
            game.AddComponent<GameLoop>();
            var clock = game.AddComponent<WorldClock>();
            clock.dayMinutes = 14f;
            clock.startHour = 7f;
            var weather = game.AddComponent<Weather>();
            var rainMat = MatParticle("Rain", MakeTexture("DotTex", false), true);
            rainMat.SetColor("_BaseColor", new Color(0.85f, 0.93f, 1f, 0.55f));
            weather.rainMaterial = rainMat;

            var fc = game.AddComponent<FishingController>();
            fc.view = camGo.transform;
            fc.rodPivot = rodPivot;
            fc.rodTip = rodTip;
            fc.reelCrank = crank;
            fc.bobber = bobber;
            fc.line = line;
            fc.fishMaterial = mFish;
            fc.outlineMaterial = mOutline;

            var day = game.AddComponent<DayCycle>();
            day.sun = sun;
            day.lanterns = lanterns.ToArray();
            day.lanternMaterial = mLantern;
            day.cloudMaterial = mCloud;
            day.waterMaterial = mWater;
            day.windowMaterial = mWindow;
            day.cloudRoot = cloudRoot;
            day.baseFogDensity = 0.0028f;

            new GameObject("Audio").AddComponent<AudioHub>();

            var fx = new GameObject("FX").AddComponent<FxLibrary>();
            fx.particleMaterial = MatParticle("FxDot", MakeTexture("DotTex", false), true);
            fx.ringMaterial = MatParticle("FxRing", MakeTexture("RingTex", true), true);

            BuildGrassField(world);

            var hud = new GameObject("HUD").AddComponent<HudView>();
            hud.uiCamera = cam;
            hud.font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Nunito-ExtraBold.ttf");
            hud.titleFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/LilitaOne-Regular.ttf");
            var god = new GameObject("GodMode").AddComponent<GodMode>();
            god.font = hud.font;
            god.titleFont = hud.titleFont;

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            return $"Built {ScenePath}: {CountTag("Tree")} trees, {CountTag("Bush")} bushes, {CountTag("Rock")} rocks";
        }

        static int CountTag(string name)
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>()) if (t.name == name) n++;
            return n;
        }

        static Vector3 Ground(float x, float z) => new Vector3(x, Island.Height(x, z), z);
        static Vector3 Ground(Vector2 p) => Ground(p.x, p.y);

        static void Reserve(Vector2 p, float r) { reservedPts.Add(p); reservedRad.Add(r); }

        static bool Reserved(Vector2 p)
        {
            for (int i = 0; i < reservedPts.Count; i++)
                if ((reservedPts[i] - p).sqrMagnitude < reservedRad[i] * reservedRad[i]) return true;
            return false;
        }

        static void NoShadow(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Detail(GameObject go)
        {
            if (detailLayer < 0) return;
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = detailLayer;
        }

        static float YawTo(Vector2 from, Vector2 to) => Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg;

        // ======================================================================= village

        static Vector3 BuildVillage(Transform world, List<Light> lanterns, out float spawnYaw)
        {
            var v = Island.Village;
            var village = new GameObject("LanternVillage").transform;
            village.SetParent(world, false);
            Reserve(v, 40f);

            // Dock: from where the plaza meets the beach, straight out to sea.
            float startZ = v.y;
            while (Island.Height(v.x, startZ) > 1.0f && startZ > v.y - 80f) startZ -= 0.5f;
            float endZ = startZ - 24f;
            BuildDock(village, new Vector3(v.x, 0f, startZ), endZ - startZ, lanterns);
            Reserve(new Vector2(v.x, (startZ + endZ) * 0.5f), 16f);

            // Cottages around the plaza, doors facing the middle.
            Vector2 plaza = v;
            var houses = new[] { new Vector2(-17f, 2f), new Vector2(16f, -1f), new Vector2(-8f, 19f), new Vector2(11f, 18f) };
            Material[] walls = { mWall, mWallBlue, mWallMint, mWall };
            Material[] roofs = { mRoof, mRoofBlue, mRoof, mRoofBlue };
            for (int i = 0; i < houses.Length; i++)
            {
                var p = plaza + houses[i];
                BuildCottage(village, p, YawTo(p, plaza), lanterns, walls[i], roofs[i]);
            }

            BuildStall(village, plaza + new Vector2(-12f, -8f), YawTo(plaza + new Vector2(-12f, -8f), plaza));

            // Lantern posts ringing the plaza, a well in the middle.
            for (int i = 0; i < 5; i++)
            {
                float a = (i / 5f) * Mathf.PI * 2f + 0.5f;
                var p = plaza + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 10.5f;
                lanterns.Add(LanternPost(village, Ground(p)));
            }
            var well = new GameObject("Well").transform;
            well.SetParent(village, false);
            well.position = Ground(plaza);
            Shape(Msh("WellRing", () => CozyMeshes.RoundedCylinder(1.1f, 0.9f, 0.12f, 24)), "Ring", well, new Vector3(0f, 0.4f, 0f), Vector3.one, mStone, default, true);
            Shape(shCyl, "Water", well, new Vector3(0f, 0.75f, 0f), new Vector3(1.8f, 0.05f, 1.8f), mWater);
            foreach (float s in new[] { -1f, 1f })
                Shape(shCube, "Post", well, new Vector3(0.95f * s, 1.4f, 0f), new Vector3(0.14f, 1.9f, 0.14f), mWoodDark, default, true);
            Shape(shCube, "RoofL", well, new Vector3(0f, 2.45f, -0.45f), new Vector3(2.6f, 0.12f, 1.1f), mRoof, new Vector3(-35f, 0f, 0f), true);
            Shape(shCube, "RoofR", well, new Vector3(0f, 2.45f, 0.45f), new Vector3(2.6f, 0.12f, 1.1f), mRoof, new Vector3(35f, 0f, 0f), true);
            var wc = well.gameObject.AddComponent<CapsuleCollider>();
            wc.center = new Vector3(0f, 1f, 0f); wc.radius = 1.15f; wc.height = 2f;

            // Flower pots and crates around the plaza.
            for (int i = 0; i < 8; i++)
            {
                var p = plaza + Random2() * 15f;
                if ((p - plaza).magnitude < 4f) continue;
                if (R() < 0.5f)
                {
                    var pot = Shape(Msh("Pot", () => CozyMeshes.RoundedCylinder(0.22f, 0.32f, 0.05f, 18, -0.02f)), "Pot", village, Ground(p) + Vector3.up * 0.15f, Vector3.one * 1.3f, mCoral, default, true);
                    FlowerCluster(pot.transform, new Vector3(0f, 0.16f, 0f), 6, 0.15f, 0.9f);
                    Detail(pot);
                }
                else
                {
                    var crate = Shape(Msh("Crate", () => CozyMeshes.RoundedBox(new Vector3(0.62f, 0.56f, 0.62f), 0.08f)), "Crate", village, Ground(p) + Vector3.up * 0.28f, Vector3.one, mWood, new Vector3(0, R(0, 90), 0), true);
                    crate.AddComponent<BoxCollider>();
                    Detail(crate);
                }
            }

            // Spawn: at the land end of the dock, looking out to sea.
            spawnYaw = 180f;
            return Ground(v.x + 0.4f, startZ + 4f) + Vector3.up * 0.1f;
        }

        static void BuildDock(Transform parent, Vector3 start, float length, List<Light> lanterns)
        {
            var dock = new GameObject("Dock").transform;
            dock.SetParent(parent, false);
            dock.position = new Vector3(start.x, 0f, start.z);
            float len = Mathf.Abs(length);
            int i = 0;
            for (float z = 0.5f; z <= len; z += 0.5f, i++)
            {
                var p = Shape(shPlank, "Plank", dock, new Vector3(R(-0.04f, 0.04f), 0.93f + R(-0.012f, 0.012f), -z), Vector3.one,
                    i % 3 == 0 ? mWoodAlt : mWood, default, true);
                p.transform.localEulerAngles = new Vector3(R(-0.6f, 0.6f), R(-1.3f, 1.3f), R(-0.8f, 0.8f));
            }
            Shape(shCube, "BeamL", dock, new Vector3(-1.2f, 0.78f, -len * 0.5f), new Vector3(0.2f, 0.18f, len), mWoodDark);
            Shape(shCube, "BeamR", dock, new Vector3(1.2f, 0.78f, -len * 0.5f), new Vector3(0.2f, 0.18f, len), mWoodDark);
            for (float z = 2f; z <= len; z += 3.5f)
            {
                foreach (float x in new[] { -1.55f, 1.55f })
                {
                    float floor = Island.Height(start.x + x, start.z - z);
                    float h = Mathf.Max(0.6f, 1.25f - floor);
                    Shape(Msh("DockPost", () => CozyMeshes.RoundedCylinder(0.14f, 1f, 0.05f, 14)), "Post", dock,
                        new Vector3(x, 1.25f - h * 0.5f, -z), new Vector3(1f, h, 1f), mWoodDark, default, true);
                    Shape(shRope, "Rope", dock, new Vector3(x, 1.05f, -z), Vector3.one, mRope);
                }
            }
            var col = dock.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.88f, -len * 0.5f);
            col.size = new Vector3(3.1f, 0.3f, len);

            var barrel = Shape(shBarrel, "Barrel", dock, new Vector3(1.0f, 1.4f, -6f), Vector3.one, mWood, default, true);
            Shape(shRope, "Hoop", barrel.transform, new Vector3(0f, 0.25f, 0f), new Vector3(2.05f, 1f, 2.05f), mWoodDark);
            Shape(shRope, "Hoop", barrel.transform, new Vector3(0f, -0.25f, 0f), new Vector3(2.05f, 1f, 2.05f), mWoodDark);
            barrel.AddComponent<CapsuleCollider>();
            for (int k = 0; k < 4; k++)
                Shape(shRope, "Coil", dock, new Vector3(-0.95f, 1.03f + k * 0.045f, -len + 2f), Vector3.one * (2.4f - k * 0.35f), mRope);
            var pail = Shape(Msh("Bucket", () => CozyMeshes.RoundedCylinder(0.2f, 0.3f, 0.05f, 20, 0.02f)), "Bucket", dock, new Vector3(-0.9f, 1.16f, -3f), Vector3.one, mCoral, default, true);
            Shape(shCyl, "BucketWater", pail.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.34f, 0.02f, 0.34f), mWater);

            lanterns.Add(LanternPost(dock, new Vector3(-1.4f, 1f, -2.5f)));
            lanterns.Add(LanternPost(dock, new Vector3(1.4f, 1f, -len * 0.55f)));
            lanterns.Add(LanternPost(dock, new Vector3(-1.4f, 1f, -len + 0.8f)));
        }

        static Light LanternPost(Transform parent, Vector3 basePos)
        {
            var post = new GameObject("LanternPost").transform;
            post.SetParent(parent, false);
            post.localPosition = basePos;
            Shape(shCyl, "Pole", post, new Vector3(0f, 1.0f, 0f), new Vector3(0.1f, 2.0f, 0.1f), mWoodDark, default, true);
            Shape(shBall, "Knob", post, new Vector3(0f, 2.05f, 0f), Vector3.one * 0.14f, mWoodDark);
            Shape(shCube, "Arm", post, new Vector3(0f, 1.95f, 0.2f), new Vector3(0.06f, 0.06f, 0.42f), mWoodDark);
            var hang = new GameObject("Hanging").transform;
            hang.SetParent(post, false);
            hang.localPosition = new Vector3(0f, 1.9f, 0.38f);
            var sway = hang.gameObject.AddComponent<Bob>();
            sway.amplitude = 0.004f; sway.frequency = 0.4f; sway.roll = 4f;
            Shape(shCube, "Cap", hang, new Vector3(0f, -0.08f, 0f), new Vector3(0.24f, 0.07f, 0.24f), mWoodDark, default, true);
            Shape(shCube, "Glass", hang, new Vector3(0f, -0.24f, 0f), new Vector3(0.18f, 0.24f, 0.18f), mLantern, default, true);
            Shape(shCube, "Base", hang, new Vector3(0f, -0.38f, 0f), new Vector3(0.22f, 0.05f, 0.22f), mWoodDark);
            var pcol = post.gameObject.AddComponent<CapsuleCollider>();
            pcol.center = new Vector3(0f, 1f, 0f); pcol.radius = 0.12f; pcol.height = 2f;
            var lightGo = new GameObject("LanternLight");
            lightGo.transform.SetParent(hang, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.24f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.Lantern;
            l.range = 7f;
            l.intensity = 0.2f;
            l.shadows = LightShadows.None;
            return l;
        }

        static void BuildCottage(Transform parent, Vector2 at, float yaw, List<Light> lanterns, Material wall, Material roof)
        {
            var c = new GameObject("Cottage").transform;
            c.SetParent(parent, false);
            c.position = Ground(at) + Vector3.down * 0.15f;
            c.eulerAngles = new Vector3(0f, yaw, 0f);
            Reserve(at, 7f);

            Shape(shCube, "Foundation", c, new Vector3(0f, 0.2f, 0f), new Vector3(3.5f, 0.5f, 2.9f), mStone, default, true);
            Shape(shCube, "Walls", c, new Vector3(0f, 1.4f, 0f), new Vector3(3.1f, 2.0f, 2.5f), wall, default, true);
            Shape(shCube, "Gable", c, new Vector3(0f, 2.4f, 0f), new Vector3(3.0f, 1.55f, 1.55f), wall, new Vector3(45f, 0f, 0f), true);
            for (int s = -1; s <= 1; s += 2)
                Shape(shCube, "Roof", c, new Vector3(0f, 2.95f, 0.72f * s), new Vector3(3.8f, 0.26f, 2.05f), roof, new Vector3(45f * s, 0f, 0f), true);
            Shape(shCyl, "Ridge", c, new Vector3(0f, 3.66f, 0f), new Vector3(0.3f, 3.9f, 0.3f), mRoofDark, new Vector3(0f, 0f, 90f), true);
            Shape(shCube, "Door", c, new Vector3(0.55f, 1.15f, 1.26f), new Vector3(0.72f, 1.35f, 0.14f), mWoodDark, default, true);
            Shape(shBall, "DoorTop", c, new Vector3(0.55f, 1.82f, 1.26f), new Vector3(0.72f, 0.5f, 0.14f), mWoodDark);
            Shape(shBall, "Knob", c, new Vector3(0.78f, 1.1f, 1.35f), Vector3.one * 0.09f, mYellow);
            float wx = -0.85f;
            Shape(shCube, "WindowFrame", c, new Vector3(wx, 1.55f, 1.27f), new Vector3(0.85f, 0.8f, 0.1f), mWoodDark, default, true);
            Shape(shCube, "Window", c, new Vector3(wx, 1.55f, 1.31f), new Vector3(0.66f, 0.6f, 0.06f), mWindow);
            Shape(shCube, "Mullion", c, new Vector3(wx, 1.55f, 1.35f), new Vector3(0.06f, 0.6f, 0.04f), mWoodDark);
            Shape(shCube, "Mullion", c, new Vector3(wx, 1.55f, 1.35f), new Vector3(0.66f, 0.06f, 0.04f), mWoodDark);
            Shape(shCube, "FlowerBox", c, new Vector3(wx, 1.08f, 1.42f), new Vector3(0.9f, 0.22f, 0.26f), mCoral, default, true);
            FlowerCluster(c, new Vector3(wx, 1.2f, 1.42f), 7, 0.35f, 1f);
            Shape(shCube, "WindowFrame", c, new Vector3(1.56f, 1.55f, 0f), new Vector3(0.1f, 0.8f, 0.85f), mWoodDark, default, true);
            Shape(shCube, "Window", c, new Vector3(1.6f, 1.55f, 0f), new Vector3(0.06f, 0.6f, 0.66f), mWindow);
            Shape(shCube, "Chimney", c, new Vector3(-0.95f, 3.5f, -0.55f), new Vector3(0.5f, 1.3f, 0.5f), mStone, default, true);
            Shape(shCube, "ChimneyCap", c, new Vector3(-0.95f, 4.18f, -0.55f), new Vector3(0.62f, 0.14f, 0.62f), mStone, default, true);
            var smoke = new GameObject("Smoke").AddComponent<SmokePuffs>();
            smoke.transform.SetParent(c, false);
            smoke.transform.localPosition = new Vector3(-0.95f, 4.3f, -0.55f);
            smoke.puffMesh = shBallLow;
            smoke.puffMaterial = mPuff;
            Shape(shCube, "Step", c, new Vector3(0.55f, 0.15f, 1.75f), new Vector3(1.0f, 0.3f, 0.6f), mStone, default, true);
            var box = c.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.6f, 0f);
            box.size = new Vector3(3.5f, 3.2f, 2.9f);
            lanterns.Add(LanternPost(c, new Vector3(-0.3f, 0.2f, 1.9f)));
        }

        static void BuildStall(Transform parent, Vector2 at, float yaw)
        {
            var s = new GameObject("MarketStall").transform;
            s.SetParent(parent, false);
            s.position = Ground(at);
            s.eulerAngles = new Vector3(0f, yaw, 0f);
            Shape(shCube, "Counter", s, new Vector3(0f, 0.55f, 0.5f), new Vector3(2.8f, 1.1f, 0.8f), mWood, default, true);
            Shape(shCube, "CounterTop", s, new Vector3(0f, 1.14f, 0.55f), new Vector3(3.0f, 0.1f, 1.0f), mWoodDark, default, true);
            foreach (float x in new[] { -1.4f, 1.4f })
            foreach (float z in new[] { -0.6f, 0.95f })
                Shape(shCyl, "Post", s, new Vector3(x, 1.3f, z), new Vector3(0.12f, 2.6f, 0.12f), mWoodDark, default, true);
            for (int i = 0; i < 6; i++)
                Shape(shCube, "Awning", s, new Vector3(-1.25f + i * 0.5f, 2.62f, 0.3f), new Vector3(0.5f, 0.08f, 2.1f), i % 2 == 0 ? mAwningA : mAwningB, new Vector3(-14f, 0f, 0f), true);
            // A few fish on display and a sign board (shops come later).
            Color[] fishCols = { Palette.FishPerch, Palette.FishCarp, Palette.FishTrout };
            for (int i = 0; i < 3; i++)
            {
                var f = Shape(shBall, "DisplayFish", s, new Vector3(-0.8f + i * 0.8f, 1.28f, 0.6f), new Vector3(0.22f, 0.16f, 0.42f), Toon("Fish" + i, fishCols[i], rim: 0.3f), new Vector3(0f, 90f, 0f), true);
                Detail(f);
            }
            Shape(shCube, "Sign", s, new Vector3(0f, 3.05f, 1.2f), new Vector3(1.6f, 0.55f, 0.08f), mCream, new Vector3(-10f, 0f, 0f), true);
            Shape(shBall, "SignFish", s, new Vector3(0f, 3.05f, 1.26f), new Vector3(0.6f, 0.3f, 0.05f), mCoral, new Vector3(-10f, 0f, 0f));
            var col = s.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.6f, 0.5f);
            col.size = new Vector3(3f, 1.2f, 1f);
            BuildMerchant(s);
            Reserve(at, 6f);
        }

        /// Barnaby, a chubby walrus fishmonger in a captain's cap, standing behind the counter.
        static void BuildMerchant(Transform stall)
        {
            var root = new GameObject("Merchant").transform;
            root.SetParent(stall, false);
            root.localPosition = new Vector3(0f, 0.38f, -0.35f);
            root.localScale = Vector3.one * 1.2f;
            // He stands on a fish crate to see over the counter.
            Shape(Msh("Crate", () => CozyMeshes.RoundedBox(new Vector3(0.62f, 0.56f, 0.62f), 0.08f)), "MerchantCrate", stall, new Vector3(0f, 0.19f, -0.35f), new Vector3(1.6f, 0.68f, 1.3f), mWoodDark, default, true);
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            var hide = Toon("Walrus", new Color(0.71f, 0.55f, 0.45f), rim: 0.3f, spec: 0.1f);
            var belly = Toon("WalrusBelly", new Color(0.95f, 0.85f, 0.77f), rim: 0.2f);
            var navy = Toon("Navy", new Color(0.24f, 0.36f, 0.6f), rim: 0.25f);
            var dark = Toon("WalrusNose", new Color(0.3f, 0.2f, 0.22f), spec: 0.4f);
            Shape(shBall, "Torso", body, new Vector3(0f, 0.62f, 0f), new Vector3(1.15f, 1.2f, 1.0f), hide, default, true);
            Shape(shBall, "Belly", body, new Vector3(0f, 0.55f, 0.3f), new Vector3(0.8f, 0.85f, 0.5f), belly);
            Shape(shBall, "Apron", body, new Vector3(0f, 0.42f, 0.36f), new Vector3(0.7f, 0.6f, 0.4f), mCoral, default, true);
            Shape(shBall, "Head", body, new Vector3(0f, 1.3f, 0.06f), new Vector3(0.86f, 0.74f, 0.8f), hide, default, true);
            foreach (float sx in new[] { -1f, 1f })
            {
                Shape(shBall, "Muzzle", body, new Vector3(0.13f * sx, 1.17f, 0.42f), new Vector3(0.32f, 0.26f, 0.28f), belly, default, true);
                Shape(shCyl, "Tusk", body, new Vector3(0.1f * sx, 0.98f, 0.5f), new Vector3(0.07f, 0.24f, 0.07f), mCream, new Vector3(-8f, 0f, 8f * sx), true);
                Shape(shBall, "Eye", body, new Vector3(0.18f * sx, 1.42f, 0.4f), Vector3.one * 0.13f, mEye);
                Shape(shBall, "Shine", body, new Vector3(0.2f * sx, 1.45f, 0.46f), Vector3.one * 0.045f, mWhite);
                Shape(shBall, "Blush", body, new Vector3(0.29f * sx, 1.25f, 0.36f), new Vector3(0.13f, 0.07f, 0.05f), Toon("Blush", Palette.Blush));
                Shape(shBall, "Flipper", body, new Vector3(0.58f * sx, 0.72f, 0.12f), new Vector3(0.2f, 0.46f, 0.3f), hide, new Vector3(0f, 0f, 32f * sx), true);
            }
            Shape(shBall, "Nose", body, new Vector3(0f, 1.27f, 0.52f), new Vector3(0.14f, 0.1f, 0.1f), dark);
            // Detail pass: heavy lids (he hasn't slept properly in twelve years), brows, bristles,
            // whisker pores, a knotted neckerchief, flipper digits, apron pocket and buttons.
            var hideDark = Toon("WalrusDark", new Color(0.55f, 0.41f, 0.34f), rim: 0.2f);
            var bristle = Toon("Bristle", new Color(0.93f, 0.88f, 0.78f), rim: 0.1f);
            foreach (float sx in new[] { -1f, 1f })
            {
                Shape(shBall, "Lid", body, new Vector3(0.18f * sx, 1.47f, 0.4f), new Vector3(0.155f, 0.08f, 0.13f), hide, new Vector3(-12f, 0f, -10f * sx));
                Shape(shBall, "Brow", body, new Vector3(0.19f * sx, 1.52f, 0.385f), new Vector3(0.17f, 0.045f, 0.06f), hideDark, new Vector3(0f, 0f, -14f * sx), true);
                for (int w = 0; w < 3; w++)
                {
                    float wy = 1.2f - w * 0.045f;
                    Shape(shBall, "Pore", body, new Vector3((0.1f + w * 0.035f) * sx, wy, 0.555f - w * 0.012f), Vector3.one * 0.022f, hideDark);
                    Shape(shCyl, "Bristle", body, new Vector3((0.27f + w * 0.01f) * sx, wy - 0.02f, 0.45f), new Vector3(0.012f, 0.13f, 0.012f), bristle, new Vector3(0f, -20f * sx, (70f + w * 12f) * sx));
                }
                for (int d = 0; d < 3; d++)
                    Shape(shBall, "Digit", body, new Vector3((0.66f + d * 0.035f) * sx, 0.42f + d * 0.015f, 0.2f + (d - 1) * 0.07f), new Vector3(0.075f, 0.06f, 0.075f), hideDark);
                Shape(shBall, "Button", body, new Vector3(0.17f * sx, 0.62f, 0.66f), Vector3.one * 0.055f, mCream);
            }
            Shape(shBall, "Chin", body, new Vector3(0f, 1.06f, 0.4f), new Vector3(0.3f, 0.14f, 0.22f), belly);
            Shape(Msh("Neckerchief", () => CozyMeshes.Torus(0.36f, 0.075f, 28, 10)), "Neckerchief", body, new Vector3(0f, 1.0f, 0.06f), new Vector3(1f, 1f, 0.95f), navy, new Vector3(-8f, 0f, 0f), true);
            Shape(shBall, "Knot", body, new Vector3(0.0f, 0.95f, 0.43f), new Vector3(0.14f, 0.11f, 0.1f), navy, default, true);
            Shape(shBall, "KnotTail", body, new Vector3(0.07f, 0.84f, 0.45f), new Vector3(0.08f, 0.16f, 0.05f), navy, new Vector3(0f, 0f, 20f), true);
            Shape(shCube, "Pocket", body, new Vector3(0.12f, 0.36f, 0.71f), new Vector3(0.26f, 0.18f, 0.05f), Toon("ApronDark", Color.Lerp(Palette.Roof, Palette.Ink, 0.2f)), default, true);
            Shape(shCyl, "Pencil", body, new Vector3(0.18f, 0.48f, 0.72f), new Vector3(0.025f, 0.12f, 0.025f), mYellow, new Vector3(0f, 0f, -12f));
            Shape(shCyl, "Brim", body, new Vector3(0f, 1.64f, 0.04f), new Vector3(0.66f, 0.07f, 0.66f), navy, new Vector3(-6f, 0f, 0f), true);
            Shape(shCyl, "Crown", body, new Vector3(0f, 1.76f, 0.02f), new Vector3(0.5f, 0.22f, 0.5f), navy, new Vector3(-6f, 0f, 0f), true);
            Shape(shCyl, "Band", body, new Vector3(0f, 1.69f, 0.03f), new Vector3(0.52f, 0.05f, 0.52f), mCream, new Vector3(-6f, 0f, 0f));
            Shape(shBall, "Badge", body, new Vector3(0f, 1.76f, 0.27f), new Vector3(0.12f, 0.1f, 0.04f), mLantern, new Vector3(-6f, 0f, 0f));
            var m = root.gameObject.AddComponent<Merchant>();
            m.body = body;
        }

        // ======================================================================= landmarks

        static void BuildLighthouse(Transform world, List<Light> lanterns)
        {
            var at = Island.Lighthouse;
            Reserve(at, 12f);
            var lh = new GameObject("Lighthouse").transform;
            lh.SetParent(world, false);
            lh.position = Ground(at) + Vector3.down * 0.2f;
            lh.localScale = Vector3.one * 1.6f;
            Shape(shTower, "Tower", lh, Vector3.zero, Vector3.one, mWhite, default, true);
            foreach (var y in new[] { 1.8f, 4.4f })
            {
                float r = Mathf.Lerp(1.45f, 1.05f, y / 7.5f) + 0.04f;
                Shape(shCyl, "Stripe", lh, new Vector3(0f, y, 0f), new Vector3(r * 2f, 0.7f, r * 2f), mCoral);
            }
            Shape(shCyl, "Gallery", lh, new Vector3(0f, 7.55f, 0f), new Vector3(2.8f, 0.2f, 2.8f), mWoodDark, default, true);
            Shape(Msh("GalleryRail", () => CozyMeshes.Torus(1.35f, 0.05f, 40, 8)), "Rail", lh, new Vector3(0f, 8.0f, 0f), Vector3.one, mWoodDark);
            Shape(shCyl, "LampRoom", lh, new Vector3(0f, 8.25f, 0f), new Vector3(1.5f, 1.2f, 1.5f), mWindow, default, true);
            Shape(shDome, "Dome", lh, new Vector3(0f, 8.8f, 0f), Vector3.one, mCoral, default, true);
            Shape(shBall, "Top", lh, new Vector3(0f, 9.75f, 0f), Vector3.one * 0.28f, mYellow, default, true);
            Shape(shCube, "Door", lh, new Vector3(0f, 0.7f, 1.42f), new Vector3(0.6f, 1.1f, 0.12f), mWoodDark, default, true);
            var col = lh.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 4.5f, 0f); col.radius = 1.5f; col.height = 9f;
            var lg = new GameObject("LighthouseLight");
            lg.transform.SetParent(lh, false);
            lg.transform.localPosition = new Vector3(0f, 8.25f, 0f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.Lantern;
            l.range = 30f;
            l.intensity = 0.2f;
            lanterns.Add(l);

            // Keeper's shed and a bench looking at the sea.
            var shedAt = at + new Vector2(8f, -7f);
            var shed = new GameObject("Shed").transform;
            shed.SetParent(world, false);
            shed.position = Ground(shedAt);
            shed.eulerAngles = new Vector3(0f, YawTo(shedAt, at) + 180f, 0f);
            Shape(shCube, "Walls", shed, new Vector3(0f, 0.7f, 0f), new Vector3(1.8f, 1.4f, 1.5f), mWall, default, true);
            for (int s = -1; s <= 1; s += 2)
                Shape(shCube, "Roof", shed, new Vector3(0f, 1.62f, 0.42f * s), new Vector3(2.1f, 0.18f, 1.2f), mRoof, new Vector3(40f * s, 0f, 0f), true);
            Shape(shCube, "Gable", shed, new Vector3(0f, 1.35f, 0f), new Vector3(1.75f, 0.75f, 0.75f), mWall, new Vector3(45f, 0f, 0f));
            var sc = shed.gameObject.AddComponent<BoxCollider>();
            sc.center = new Vector3(0f, 0.9f, 0f); sc.size = new Vector3(1.9f, 1.8f, 1.6f);
            Reserve(shedAt, 4f);
            lanterns.Add(LanternPost(world, Ground(at + new Vector2(-5f, -6f))));
        }

        static void BuildWindmill(Transform world, Vector2 at, float yaw)
        {
            Reserve(at, 9f);
            var wm = new GameObject("Windmill").transform;
            wm.SetParent(world, false);
            wm.position = Ground(at) + Vector3.down * 0.3f;
            wm.eulerAngles = new Vector3(0f, yaw, 0f);
            wm.localScale = Vector3.one * 1.5f;
            Shape(shMillTower, "Tower", wm, Vector3.zero, Vector3.one, mWall, default, true);
            Shape(shCube, "Door", wm, new Vector3(0f, 0.7f, 1.3f), new Vector3(0.7f, 1.2f, 0.2f), mWoodDark, new Vector3(-6f, 0, 0), true);
            Shape(shCube, "Window", wm, new Vector3(0f, 2.9f, 1.07f), new Vector3(0.45f, 0.45f, 0.12f), mWindow, new Vector3(-6f, 0, 0));
            Shape(shBall, "Cap", wm, new Vector3(0f, 5.05f, 0f), new Vector3(2.1f, 1.6f, 2.3f), mRoof, default, true);
            var hub = new GameObject("Hub").transform;
            hub.SetParent(wm, false);
            hub.localPosition = new Vector3(0f, 5f, 1.2f);
            var spin = hub.gameObject.AddComponent<Spinner>();
            spin.axis = Vector3.forward;
            spin.degreesPerSecond = 28f;
            Shape(shBall, "Axle", hub, Vector3.zero, Vector3.one * 0.4f, mWoodDark, default, true);
            for (int b = 0; b < 4; b++)
            {
                var arm = new GameObject("Blade").transform;
                arm.SetParent(hub, false);
                arm.localEulerAngles = new Vector3(0f, 0f, b * 90f + 15f);
                Shape(shCube, "Spar", arm, new Vector3(0f, 1.5f, 0.1f), new Vector3(0.14f, 3.0f, 0.1f), mWoodDark, default, true);
                Shape(shCube, "Sail", arm, new Vector3(0.3f, 1.75f, 0.14f), new Vector3(0.5f, 2.2f, 0.05f), mCream, default, true);
            }
            var col = wm.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 2.5f, 0f); col.radius = 1.4f; col.height = 5.5f;
        }

        /// A little arched wooden bridge over the Whispering River.
        static void BuildBridge(Transform world, List<Light> lanterns)
        {
            var c = Island.Bridge;
            Reserve(c, 14f);
            // span north-south until the banks are high enough
            float zs = c.y, ze = c.y;
            while (Island.Height(c.x, zs) < 1.3f && zs > c.y - 30f) zs -= 0.5f;
            while (Island.Height(c.x, ze) < 1.3f && ze < c.y + 30f) ze += 0.5f;
            zs -= 1f; ze += 1f;
            float len = ze - zs;
            float y0 = Island.Height(c.x, zs), y1 = Island.Height(c.x, ze);
            var br = new GameObject("Bridge").transform;
            br.SetParent(world, false);
            br.position = new Vector3(c.x, 0f, zs);
            float Deck(float t) => Mathf.Lerp(y0, y1, t) + 1.4f * Mathf.Sin(Mathf.PI * t) + 0.05f;
            int planks = Mathf.CeilToInt(len / 0.5f);
            for (int i = 0; i <= planks; i++)
            {
                float t = i / (float)planks;
                float tn = Mathf.Min(1f, t + 0.02f);
                float slope = Mathf.Atan2(Deck(tn) - Deck(t), (tn - t) * len) * Mathf.Rad2Deg;
                var p = Shape(shPlank, "Plank", br, new Vector3(R(-0.04f, 0.04f), Deck(t), t * len), new Vector3(0.95f, 1f, 1f), i % 3 == 0 ? mWoodAlt : mWood, new Vector3(-slope, 90f, 0f), true);
            }
            // railings
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                foreach (float x in new[] { -1.35f, 1.35f })
                    Shape(shCyl, "Rail", br, new Vector3(x, Deck(t) + 0.5f, t * len), new Vector3(0.1f, 1.0f, 0.1f), mWoodDark, default, true);
            }
            for (int i = 0; i < 8; i++)
            {
                float t0 = i / 8f, t1 = (i + 1) / 8f;
                Vector3 a = new Vector3(0f, Deck(t0) + 0.95f, t0 * len), b = new Vector3(0f, Deck(t1) + 0.95f, t1 * len);
                float ang = Mathf.Atan2(b.y - a.y, b.z - a.z) * Mathf.Rad2Deg;
                foreach (float x in new[] { -1.35f, 1.35f })
                    Shape(shCube, "Bar", br, new Vector3(x, (a.y + b.y) * 0.5f, (a.z + b.z) * 0.5f), new Vector3(0.08f, 0.08f, (b - a).magnitude + 0.1f), mCoral, new Vector3(-ang, 0f, 0f), true);
                // walkable collider segment
                var seg = new GameObject("DeckCollider");
                seg.transform.SetParent(br, false);
                Vector3 da = new Vector3(0f, Deck(t0), t0 * len), db = new Vector3(0f, Deck(t1), t1 * len);
                seg.transform.localPosition = (da + db) * 0.5f;
                seg.transform.localEulerAngles = new Vector3(-Mathf.Atan2(db.y - da.y, db.z - da.z) * Mathf.Rad2Deg, 0f, 0f);
                var bc = seg.AddComponent<BoxCollider>();
                bc.size = new Vector3(2.6f, 0.2f, (db - da).magnitude + 0.15f);
                // side rails block walking off
                foreach (float x in new[] { -1.35f, 1.35f })
                {
                    var rc = seg.AddComponent<BoxCollider>();
                    rc.center = new Vector3(x, 0.6f, 0f);
                    rc.size = new Vector3(0.15f, 1.0f, (db - da).magnitude + 0.15f);
                }
            }
            lanterns.Add(LanternPost(world, Ground(c.x + 2.2f, zs - 1.5f)));
            lanterns.Add(LanternPost(world, Ground(c.x - 2.2f, ze + 1.5f)));
        }

        /// Misty Falls: the crater lake spills east through a notch, arcs off the upper cliff into the
        /// plunge pool, runs as a stream along the spur and arcs off the lower cliff into the river pool.
        static void BuildWaterfall(Transform world)
        {
            var m = Island.Mountain;
            float z = m.y;
            for (float x = m.x + Island.LakeRadius; x < Island.River[0].x; x += 1.5f) Reserve(new Vector2(x, z), 7f);
            Reserve(Island.River[0], 15f);
            Reserve(Island.FallsPool, Island.FallsPoolRadius + 2f);

            var mStream = Mat("Stream", "LanternCove/CozyWaterfall");
            mStream.SetColor("_Color", Color.Lerp(Palette.WaterShallow, Palette.WaterDeep, 0.25f));
            mStream.SetColor("_StreakColor", Palette.WaterLight);
            mStream.SetColor("_FoamColor", Palette.Foam);
            mStream.SetFloat("_Speed", 0.7f);
            mStream.SetFloat("_Density", 0.9f);
            mStream.SetFloat("_EdgeFoam", 0.1f);
            mStream.SetColor("_DeepColor", Palette.WaterDeep);
            mStream.SetFloat("_Ink", 0f);

            // Upper: the notch stream, then the drop into the plunge pool.
            float lip1 = m.x + Island.Lip1 + 0.6f, lip2 = m.x + Island.Lip2 + 0.6f;
            var notch = new List<Vector3>();
            for (float x = m.x + Island.LakeRadius + 4.5f; x <= lip1 + 0.01f; x += 0.75f) notch.Add(new Vector3(x, Island.LakeLevel + 0.03f, z));
            Ribbon("NotchStream", world, notch, 4.2f, 4.2f, 0f, false, mStream);
            var land1 = Curtain("UpperFalls", world, new Vector3(lip1, Island.LakeLevel + 0.05f, z), 3.0f, Island.FallsPoolLevel, 4.2f, 5.6f);

            // The spur stream, from the pool outlet to the lower lip.
            var spur = new List<Vector3>();
            for (float x = m.x + Island.FallsPoolX + 4f; x <= lip2 + 0.01f; x += 0.75f)
                spur.Add(new Vector3(x, Island.FallsWater(x - m.x) + 0.06f, z));
            Ribbon("SpurStream", world, spur, 4.6f, 4.8f, 0f, false, mStream);
            var land2 = Curtain("LowerFalls", world, new Vector3(lip2, Island.FallsWater(Island.Lip2) + 0.06f, z), 2.4f, 0f, 4.8f, 6.4f);

            Splash("UpperSplash", world, land1, 1f);
            Splash("LowerSplash", world, land2, 1.25f);

            // Boulders: flanking each lip, and around both pools (leaving the falls and the outlets open).
            var rocks = new Mesh[3];
            for (int k = 0; k < 3; k++) rocks[k] = Msh("Rock" + k, () => MakeRock(400 + k));
            int ri = 0;
            void Boulder(Vector2 p, float s, float sink = 0.35f)
            {
                var b = Shape(rocks[ri++ % 3], "Boulder", world, Ground(p) + Vector3.down * s * sink, new Vector3(s, s * R(0.65f, 0.85f), s * R(0.9f, 1.15f)),
                      mVertex, new Vector3(R(-8f, 8f), R(0f, 360f), R(-8f, 8f)), true);
                var bc = b.AddComponent<MeshCollider>();
                bc.sharedMesh = Hull(b.GetComponent<MeshFilter>().sharedMesh);
                bc.convex = true;
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Boulder(new Vector2(lip1 - 1.6f, z + side * R(3.4f, 3.9f)), R(1.8f, 2.4f));
                Boulder(new Vector2(lip1 - 4.5f, z + side * R(3.6f, 4.4f)), R(1.1f, 1.5f));
                Boulder(new Vector2(lip2 - 1.4f, z + side * R(3.7f, 4.2f)), R(1.9f, 2.5f));
                Boulder(new Vector2(lip2 - 5f, z + side * R(3.8f, 4.6f)), R(1.0f, 1.4f));
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * 360f + R(-10f, 10f);
                if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 35f || Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 30f) continue;
                var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                Boulder(Island.FallsPool + d * R(7.6f, 8.6f), R(1.2f, 2.0f), 0.45f);
            }
            var outlet = (Island.River[1] - Island.River[0]).normalized;
            float outA = Mathf.Atan2(outlet.y, outlet.x) * Mathf.Rad2Deg;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * 360f + R(-8f, 8f);
                if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 28f || Mathf.Abs(Mathf.DeltaAngle(a, outA)) < 35f) continue;
                var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                Boulder(Island.River[0] + d * R(11.5f, 14f), R(1.4f, 2.6f), 0.4f);
            }
        }

        /// A falling sheet that leaves the lip with a forward speed and arcs clear of the cliff.
        /// Returns where it lands.
        static Vector3 Curtain(string name, Transform world, Vector3 lip, float speed, float landY, float w0, float w1)
        {
            var pts = new List<Vector3>();
            const float g = 9.81f;
            float drop = lip.y - landY, tEnd = Mathf.Sqrt(2f * drop / g);
            int n = Mathf.Max(12, Mathf.CeilToInt(drop * 1.4f));
            for (int i = 0; i <= n; i++)
            {
                float t = tEnd * i / n;
                pts.Add(new Vector3(lip.x + speed * t, lip.y - 0.5f * g * t * t, lip.z));
            }
            pts[pts.Count - 1] += Vector3.down * 0.4f;   // tuck under the pool surface
            Ribbon(name, world, pts, w0, w1, 0.55f, true, mFall);
            var end = pts[pts.Count - 1];
            return new Vector3(end.x, landY, end.z);
        }

        /// A strip of water along a centre line (running in +X); `bow` bulges its middle toward +X.
        /// Vertex alpha carries how far down a falling sheet the point is (0 = lip, 1 = landing).
        static void Ribbon(string name, Transform world, List<Vector3> pts, float w0, float w1, float bow, bool falling, Material mat)
        {
            const int cols = 7;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var cols4 = new List<Color>(); var tris = new List<int>();
            float total = 0f;
            for (int i = 1; i < pts.Count; i++) total += Vector3.Distance(pts[i], pts[i - 1]);
            float dist = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) dist += Vector3.Distance(pts[i], pts[i - 1]);
                float t = total > 0f ? dist / total : 0f;
                float w = Mathf.Lerp(w0, w1, t);
                for (int c = 0; c < cols; c++)
                {
                    float u = c / (cols - 1f);
                    float bulge = Mathf.Sin(u * Mathf.PI) * bow * (0.4f + 0.6f * t);
                    verts.Add(pts[i] + new Vector3(bulge, 0f, (u - 0.5f) * w));
                    uvs.Add(new Vector2(u, dist / 3f));
                    cols4.Add(new Color(1f, 1f, 1f, falling ? t : 0f));
                }
                if (i > 0)
                    for (int c = 0; c < cols - 1; c++)
                    {
                        int a = (i - 1) * cols + c, b = i * cols + c;
                        tris.Add(a); tris.Add(a + 1); tris.Add(b);
                        tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                    }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetColors(cols4); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mesh = CozyMeshes.Save(mesh, name);
            NoShadow(Shape(mesh, name, world, Vector3.zero, Vector3.one, mat));
        }

        /// Splash droplets, a slow rising mist and flat foam patches drifting out from where a fall lands.
        static void Splash(string name, Transform world, Vector3 at, float scale)
        {
            var dot = MatParticle("FxDot", MakeTexture("DotTex", false), true);
            var root = new GameObject(name);
            root.transform.SetParent(world, false);
            root.transform.position = at;

            ParticleSystem Make(string n, out ParticleSystemRenderer r)
            {
                var go = new GameObject(n);
                go.transform.SetParent(root.transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = dot;
                r.shadowCastingMode = ShadowCastingMode.Off;
                var mn = ps.main; mn.loop = true; mn.prewarm = true; mn.scalingMode = ParticleSystemScalingMode.Hierarchy;
                return ps;
            }
            Gradient Fade(float a0, float peakAt)
            {
                var gr = new Gradient();
                gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                           new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(a0, peakAt), new GradientAlphaKey(0f, 1f) });
                return gr;
            }

            // Droplets thrown up and out.
            var drops = Make("Droplets", out _);
            var m1 = drops.main;
            m1.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            m1.startSpeed = new ParticleSystem.MinMaxCurve(3f * scale, 6f * scale);
            m1.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            m1.gravityModifier = 1.1f; m1.maxParticles = 400;
            var e1 = drops.emission; e1.rateOverTime = 110f * scale;
            var s1 = drops.shape; s1.shapeType = ParticleSystemShapeType.Cone; s1.angle = 38f; s1.radius = 1.3f * scale; s1.rotation = new Vector3(-90f, 0f, 0f);
            var c1 = drops.colorOverLifetime; c1.enabled = true; c1.color = Fade(1f, 0.1f);

            // Mist: big, soft, slow, rising and drifting.
            var mist = Make("Mist", out _);
            var m2 = mist.main;
            m2.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            m2.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            m2.startSize = new ParticleSystem.MinMaxCurve(2.2f * scale, 4f * scale);
            m2.startColor = new Color(1f, 1f, 1f, 0.8f);
            m2.gravityModifier = -0.04f; m2.maxParticles = 120;
            var e2 = mist.emission; e2.rateOverTime = 34f * scale;
            var s2 = mist.shape; s2.shapeType = ParticleSystemShapeType.Hemisphere; s2.radius = 2.2f * scale;
            var c2 = mist.colorOverLifetime; c2.enabled = true; c2.color = Fade(0.75f, 0.2f);
            var z2 = mist.sizeOverLifetime; z2.enabled = true; z2.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.5f));

            // Foam: flat white patches spreading out over the pool.
            var foam = Make("Foam", out var fr);
            fr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            fr.sortingFudge = -10f;
            foam.transform.localPosition = Vector3.up * 0.08f;
            var m3 = foam.main;
            m3.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
            m3.startSpeed = new ParticleSystem.MinMaxCurve(0.6f * scale, 1.5f * scale);
            m3.startSize = new ParticleSystem.MinMaxCurve(0.9f * scale, 1.9f * scale);
            m3.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m3.maxParticles = 160;
            var e3 = foam.emission; e3.rateOverTime = 34f * scale;
            var s3 = foam.shape; s3.shapeType = ParticleSystemShapeType.Circle; s3.radius = 1.2f * scale; s3.rotation = new Vector3(90f, 0f, 0f);
            var c3 = foam.colorOverLifetime; c3.enabled = true; c3.color = Fade(0.95f, 0.1f);
            var z3 = foam.sizeOverLifetime; z3.enabled = true; z3.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));

            drops.Play(); mist.Play(); foam.Play();
        }

        /// A small fishing deck on the edge of Willow Pond.
        static void BuildPondDeck(Transform world, List<Light> lanterns)
        {
            var dir = new Vector2(0.6f, -0.8f).normalized;
            var start = Island.Pond + dir * (Island.PondRadius + 2.5f);
            var deck = new GameObject("PondDeck").transform;
            deck.SetParent(world, false);
            deck.position = new Vector3(start.x, Island.PondLevel, start.y);
            deck.rotation = Quaternion.LookRotation(new Vector3(-dir.x, 0f, -dir.y));
            for (int i = 0; i < 14; i++)
                Shape(shPlank, "Plank", deck, new Vector3(0f, 0.55f, i * 0.5f), new Vector3(0.6f, 1f, 1f), i % 3 == 0 ? mWoodAlt : mWood, new Vector3(0f, 0f, 0f), true);
            foreach (float x in new[] { -0.8f, 0.8f })
            foreach (float zz in new[] { 2f, 6.5f })
                Shape(Msh("DockPost", () => CozyMeshes.RoundedCylinder(0.14f, 1f, 0.05f, 14)), "Post", deck, new Vector3(x, -1.1f, zz), new Vector3(1f, 3.4f, 1f), mWoodDark, default, true);
            var bc = deck.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.5f, 3.25f);
            bc.size = new Vector3(1.9f, 0.3f, 7f);
            lanterns.Add(LanternPost(world, Ground(start + new Vector2(dir.y, -dir.x) * 1.8f)));
            Reserve(start, 6f);
        }

        // ======================================================================= vegetation

        static void BuildVegetation(Transform world)
        {
            var veg = new GameObject("Vegetation").transform;
            veg.SetParent(world, false);

            var trees = new Mesh[6];
            for (int k = 0; k < trees.Length; k++) trees[k] = Msh("Tree" + k, () => MakeTree(100 + k, k % 3));
            var pines = new Mesh[3];
            for (int k = 0; k < pines.Length; k++) pines[k] = Msh("Pine" + k, () => MakePine(500 + k));
            var palms = new Mesh[3];
            for (int k = 0; k < palms.Length; k++) palms[k] = Msh("Palm" + k, () => MakePalm(600 + k));
            var bushes = new Mesh[4];
            for (int k = 0; k < bushes.Length; k++) bushes[k] = Msh("Bush" + k, () => MakeBush(200 + k, k % 2 == 0));

            var grid = new Dictionary<Vector2Int, List<Vector2>>();
            bool Free(Vector2 p, float r)
            {
                var c = new Vector2Int(Mathf.FloorToInt(p.x / 8f), Mathf.FloorToInt(p.y / 8f));
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    if (grid.TryGetValue(new Vector2Int(c.x + dx, c.y + dz), out var l))
                        foreach (var q in l) if ((q - p).sqrMagnitude < r * r) return false;
                return true;
            }
            void Add(Vector2 p)
            {
                var c = new Vector2Int(Mathf.FloorToInt(p.x / 8f), Mathf.FloorToInt(p.y / 8f));
                if (!grid.TryGetValue(c, out var l)) grid[c] = l = new List<Vector2>();
                l.Add(p);
            }
            bool Open(Vector2 p, float pathClear)
            {
                if (Reserved(p)) return false;
                if (Island.PathDistance(p.x, p.y) < pathClear) return false;
                return true;
            }

            float E = Island.Extent - 20f;
            int treeCount = 0;
            for (int tries = 0; tries < 60000 && treeCount < 620; tries++)
            {
                var p = new Vector2(R(-E, E), R(-E, E));
                if (Island.Inland(p.x, p.y) < 10f) continue;
                float h = Island.Height(p.x, p.y);
                if (h < 1.2f) continue;
                float ny = Island.SlopeNormalY(p.x, p.y);
                if (Island.GroundAt(p.x, p.y, h, ny) != LanternCove.Ground.Grass || ny < 0.8f) continue;
                float forest = Island.Fbm(p.x * 0.009f + 7f, p.y * 0.009f - 3f);
                if (R() > Mathf.Lerp(0.03f, 0.95f, Mathf.InverseLerp(0.42f, 0.62f, forest))) continue;
                if (!Open(p, 4.4f) || !Free(p, 4.6f)) continue;
                Add(p);
                bool pine = h > 22f || (h > 12f && R() < 0.5f);
                var mesh = pine ? pines[rng.Next(pines.Length)] : trees[rng.Next(trees.Length)];
                float s = pine ? R(0.9f, 1.4f) : R(0.85f, 1.45f);
                var t = Shape(mesh, "Tree", veg, Ground(p) + Vector3.down * 0.1f, Vector3.one * s, mVertexWind, new Vector3(0f, R(0f, 360f), 0f), mOutlineFoliage);
                var cap = t.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 1.5f, 0f); cap.radius = 0.35f; cap.height = 3f;
                treeCount++;
            }

            // Palms on the lagoon islets and its sandy shore, and a few by the village beach.
            int palmsPlaced = 0;
            foreach (var isl in Island.LagoonIslets)
                for (int k = 0; k < 2; k++)
                {
                    var p = isl + Random2() * 2.5f;
                    PlacePalm(veg, palms, p);
                    Add(p);
                    palmsPlaced++;
                }
            for (int tries = 0; tries < 6000 && palmsPlaced < 26; tries++)
            {
                bool nearLagoon = R() < 0.7f;
                var center = nearLagoon ? Island.Lagoon : Island.Village;
                var p = center + Random2() * (nearLagoon ? Island.LagoonRadius + 30f : 70f);
                float h = Island.Height(p.x, p.y);
                if (h < 0.5f || h > 2.5f) continue;
                if (!Open(p, 3.6f) || !Free(p, 5f)) continue;
                Add(p);
                PlacePalm(veg, palms, p);
                palmsPlaced++;
            }

            int bushCount = 0;
            for (int tries = 0; tries < 40000 && bushCount < 420; tries++)
            {
                var p = new Vector2(R(-E, E), R(-E, E));
                if (Island.Inland(p.x, p.y) < 6f) continue;
                float h = Island.Height(p.x, p.y);
                if (h < 0.8f) continue;
                float ny = Island.SlopeNormalY(p.x, p.y);
                if (Island.GroundAt(p.x, p.y, h, ny) != LanternCove.Ground.Grass || ny < 0.78f) continue;
                if (!Open(p, 3f) || !Free(p, 2.4f)) continue;
                Add(p);
                var b = Shape(bushes[rng.Next(bushes.Length)], "Bush", veg, Ground(p) + Vector3.down * 0.05f, Vector3.one * R(0.8f, 1.5f), mVertexWind,
                    new Vector3(0f, R(0f, 360f), 0f), mOutlineFoliage);
                Detail(b);
                bushCount++;
            }

            // Flower patches near the village and the meadow (bigger, hand-placed clusters).
            foreach (var center in new[] { Island.Village + new Vector2(0f, 26f), Island.Windmill, Island.Pond + new Vector2(20f, 8f) })
                for (int patch = 0; patch < 8; patch++)
                {
                    var c = center + Random2() * 25f;
                    if (Island.Height(c.x, c.y) < 0.8f || Reserved(c) || Island.PathDistance(c.x, c.y) < 3f) continue;
                    var root = new GameObject("Flowers").transform;
                    root.SetParent(veg, false);
                    root.position = Ground(c);
                    for (int k = 0; k < 6; k++)
                    {
                        var o = Random2() * 1.8f;
                        FlowerCluster(root, new Vector3(o.x, Island.Height(c.x + o.x, c.y + o.y) - root.position.y + 0.1f, o.y), 3, 0.3f, 1.6f);
                    }
                    Detail(root.gameObject);
                }
        }

        static void PlacePalm(Transform veg, Mesh[] palms, Vector2 p)
        {
            var t = Shape(palms[rng.Next(palms.Length)], "Palm", veg, Ground(p) + Vector3.down * 0.1f, Vector3.one * R(0.9f, 1.25f), mVertexWind,
                new Vector3(0f, R(0f, 360f), 0f), mOutlineFoliage);
            var cap = t.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 1.5f, 0f); cap.radius = 0.3f; cap.height = 3f;
        }

        static Vector2 Random2()
        {
            float a = R(0f, Mathf.PI * 2f), r = Mathf.Sqrt(R());
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        static Mesh MakeTree(int seed, int style)
        {
            var r = new System.Random(seed);
            float Rr(float a, float b) => a + (b - a) * (float)r.NextDouble();
            var parts = new List<CozyMeshes.Part>();
            float trunkH = style == 1 ? 3.4f : style == 2 ? 1.6f : 2.4f;

            // Trunk: flared roots, a gentle taper and a slight lean.
            var trunk = CozyMeshes.Lathe(new[]
            {
                new Vector2(0.5f, -0.25f), new Vector2(0.4f, 0.02f), new Vector2(0.3f, 0.22f), new Vector2(0.25f, trunkH * 0.35f),
                new Vector2(0.21f, trunkH * 0.7f), new Vector2(0.17f, trunkH), new Vector2(0.0001f, trunkH + 0.15f),
            }, 10, true, false);
            var lean = Quaternion.Euler(Rr(-5, 5), 0, Rr(-5, 5));
            parts.Add(new CozyMeshes.Part { mesh = trunk, matrix = Matrix4x4.Rotate(lean), color = Palette.DockDark, windWeight = 0f });

            Vector3 center = lean * new Vector3(0f, trunkH + (style == 2 ? 0.7f : 1.1f), 0f);
            float rad = style == 1 ? 1.15f : style == 2 ? 1.25f : 1.45f;               // canopy radius
            Vector3 shape = style == 1 ? new Vector3(rad, rad * 1.35f, rad) : new Vector3(rad * 1.1f, rad * 0.85f, rad * 1.1f);

            // Branches reaching up into the canopy, so it doesn't sit on the trunk like a lollipop.
            var branch = CozyMeshes.Lathe(new[] { new Vector2(0.12f, 0f), new Vector2(0.09f, 0.6f), new Vector2(0.05f, 1.2f), new Vector2(0.0001f, 1.3f) }, 7, false, false);
            int nb = style == 1 ? 2 : 3;
            for (int i = 0; i < nb; i++)
            {
                float yaw = i * 360f / nb + Rr(-25f, 25f);
                var rot = lean * Quaternion.Euler(0f, yaw, Rr(35f, 55f));
                parts.Add(new CozyMeshes.Part { mesh = branch, matrix = Matrix4x4.TRS(lean * new Vector3(0f, trunkH * Rr(0.6f, 0.85f), 0f), rot, Vector3.one * Rr(0.9f, 1.15f)), color = Palette.DockDark, windWeight = 0.2f });
            }

            // Canopy: a dark core plus leaf clumps spread over its shell (golden-angle spiral).
            // Clumps high on the crown are lighter, low ones darker: reads as sunlit volume.
            var core = CozyMeshes.Blob(2, 0.2f, seed * 10);
            parts.Add(new CozyMeshes.Part { mesh = core, matrix = Matrix4x4.TRS(center, Quaternion.identity, shape * 1.7f), color = Color.Lerp(Palette.Foliage, Palette.GrassDark, 0.55f), windWeight = 1f });
            int clumps = style == 1 ? 10 : style == 2 ? 9 : 12;
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < clumps; i++)
            {
                float y = 1f - (i + 0.5f) / clumps * 1.55f;              // from the top down to a bit below the middle
                float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float a = i * golden + Rr(-0.3f, 0.3f);
                var dir = new Vector3(Mathf.Cos(a) * ring, y, Mathf.Sin(a) * ring);
                Vector3 pos = center + Vector3.Scale(dir, shape) * Rr(0.8f, 0.94f);
                float sz = Rr(0.85f, 1.15f) * (style == 1 ? 1.05f : 1f) * (0.8f + 0.3f * (1f - Mathf.Abs(y)));
                float light = Mathf.InverseLerp(-0.6f, 1f, y);
                Color col = Color.Lerp(Color.Lerp(Palette.Foliage, Palette.GrassDark, 0.35f), Palette.FoliageLight, light * 0.85f);
                col = Color.Lerp(col, Palette.Grass, Rr(0f, 0.18f));
                parts.Add(new CozyMeshes.Part
                {
                    mesh = CozyMeshes.Blob(1, 0.38f, seed * 31 + i),
                    matrix = Matrix4x4.TRS(pos, Quaternion.Euler(Rr(0, 360), Rr(0, 360), 0), new Vector3(sz, sz * 0.85f, sz)),
                    color = col,
                    windWeight = 1f,
                });
            }
            if (style == 2)
            {
                var fruit = CozyMeshes.Blob(1);
                for (int i = 0; i < 9; i++)
                {
                    var dir = new Vector3(Rr(-1f, 1f), Rr(-0.2f, 0.7f), Rr(-1f, 1f)).normalized;
                    parts.Add(new CozyMeshes.Part { mesh = fruit, matrix = Matrix4x4.TRS(center + Vector3.Scale(dir, shape) * 1.08f, Quaternion.identity, Vector3.one * 0.22f), color = Palette.Roof, windWeight = 1f });
                }
            }
            return CozyMeshes.Combine(parts);
        }

        /// Chubby stacked-cone pine for the mountain slopes.
        static Mesh MakePine(int seed)
        {
            var r = new System.Random(seed);
            float Rr(float a, float b) => a + (b - a) * (float)r.NextDouble();
            var parts = new List<CozyMeshes.Part>();
            var trunk = CozyMeshes.Lathe(new[] { new Vector2(0.3f, -0.2f), new Vector2(0.22f, 0.4f), new Vector2(0.16f, 1.6f), new Vector2(0.0001f, 1.7f) }, 8, true, false);
            parts.Add(new CozyMeshes.Part { mesh = trunk, matrix = Matrix4x4.identity, color = Palette.DockDark, windWeight = 0f });
            int tiers = 4 + r.Next(2);
            float y = 1.0f;
            for (int i = 0; i < tiers; i++)
            {
                float w = Mathf.Lerp(1.9f, 0.7f, i / (float)(tiers - 1)) * Rr(0.9f, 1.1f);
                float h = Mathf.Lerp(1.5f, 1.05f, i / (float)(tiers - 1));
                var cone = CozyMeshes.Lathe(new[]
                {
                    new Vector2(0.0001f, 0.12f), new Vector2(w * 0.82f, -0.12f), new Vector2(w, -0.08f), new Vector2(w * 0.97f, 0.12f),
                    new Vector2(w * 0.7f, h * 0.38f), new Vector2(w * 0.42f, h * 0.68f), new Vector2(0.16f, h * 0.94f), new Vector2(0.0001f, h),
                }, 12, false, false);
                float k = i / (float)(tiers - 1);
                Color col = Color.Lerp(Color.Lerp(Palette.Foliage, Palette.GrassDark, 0.7f), Color.Lerp(Palette.Foliage, Palette.FoliageLight, 0.3f), k);
                parts.Add(new CozyMeshes.Part { mesh = cone, matrix = Matrix4x4.TRS(new Vector3(0f, y, 0f), Quaternion.Euler(0f, Rr(0, 360), 0f), Vector3.one), color = col, windWeight = 0.6f + i * 0.15f });
                y += h * 0.55f;
            }
            return CozyMeshes.Combine(parts);
        }

        /// Bendy palm with a coconut cluster and droopy leaf blobs.
        static Mesh MakePalm(int seed)
        {
            var r = new System.Random(seed);
            float Rr(float a, float b) => a + (b - a) * (float)r.NextDouble();
            var parts = new List<CozyMeshes.Part>();
            var seg = CozyMeshes.Blob(1);
            float lean = Rr(0.15f, 0.35f);
            Vector3 top = Vector3.zero;
            int n = 9;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                Vector3 p = new Vector3(lean * 4f * t * t, t * 4.6f, 0f);
                float s = Mathf.Lerp(0.55f, 0.36f, t);
                parts.Add(new CozyMeshes.Part { mesh = seg, matrix = Matrix4x4.TRS(p, Quaternion.identity, new Vector3(s, 0.6f, s)), color = i % 2 == 0 ? Palette.Dock : Palette.DockDark, windWeight = t * 0.4f });
                top = p;
            }
            var leaf = CozyMeshes.Blob(2, 0.05f, seed);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * 360f + Rr(-10f, 10f);
                var rot = Quaternion.Euler(0f, a, 0f);
                Vector3 dir = rot * Vector3.forward;
                parts.Add(new CozyMeshes.Part
                {
                    mesh = leaf,
                    matrix = Matrix4x4.TRS(top + dir * 1.2f + Vector3.down * 0.25f, rot * Quaternion.Euler(28f, 0f, 0f), new Vector3(0.7f, 0.18f, 2.5f)),
                    color = i % 2 == 0 ? Palette.FoliageLight : Palette.Grass,
                    windWeight = 1f,
                });
            }
            for (int i = 0; i < 3; i++)
            {
                var d = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.22f;
                parts.Add(new CozyMeshes.Part { mesh = seg, matrix = Matrix4x4.TRS(top + d + Vector3.down * 0.35f, Quaternion.identity, Vector3.one * 0.3f), color = Palette.Cocoa, windWeight = 0.5f });
            }
            return CozyMeshes.Combine(parts);
        }

        static Mesh MakeBush(int seed, bool flowers)
        {
            var r = new System.Random(seed);
            float Rr(float a, float b) => a + (b - a) * (float)r.NextDouble();
            var parts = new List<CozyMeshes.Part>();
            int n = r.Next(3, 6);
            var centers = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                Vector3 c = new Vector3(Rr(-0.6f, 0.6f), Rr(0.3f, 0.6f), Rr(-0.6f, 0.6f));
                float s = Rr(0.8f, 1.3f);
                centers.Add(c);
                parts.Add(new CozyMeshes.Part
                {
                    mesh = CozyMeshes.Blob(2, 0.15f, seed * 7 + i),
                    matrix = Matrix4x4.TRS(c, Quaternion.identity, new Vector3(s, s * 0.8f, s)),
                    color = i % 2 == 0 ? Palette.Foliage : Palette.GrassDark,
                    windWeight = 0.4f,
                });
            }
            if (flowers)
            {
                Color pc = r.NextDouble() < 0.5 ? Palette.PetalPink : Palette.PetalWhite;
                var dot = CozyMeshes.Blob(1);
                for (int i = 0; i < 10; i++)
                {
                    var c = centers[r.Next(centers.Count)];
                    var dir = new Vector3(Rr(-1, 1), Rr(0.2f, 1), Rr(-1, 1)).normalized;
                    parts.Add(new CozyMeshes.Part { mesh = dot, matrix = Matrix4x4.TRS(c + dir * 0.42f, Quaternion.identity, Vector3.one * 0.15f), color = pc, windWeight = 0.4f });
                }
            }
            return CozyMeshes.Combine(parts);
        }

        static void FlowerCluster(Transform parent, Vector3 at, int count, float spread, float scale)
        {
            Color[] cols = { Palette.PetalPink, Palette.PetalYellow, Palette.PetalWhite, Palette.PetalLilac };
            for (int i = 0; i < count; i++)
            {
                var p = at + new Vector3(R(-spread, spread), R(0f, 0.08f), R(-spread * 0.3f, spread * 0.3f));
                Shape(shBallLow, "Leaf", parent, p + Vector3.down * 0.04f, new Vector3(0.16f, 0.1f, 0.16f) * scale, mLeaf);
                Shape(shBallLow, "Bloom", parent, p + Vector3.up * 0.05f, new Vector3(0.12f, 0.08f, 0.12f) * scale, Toon("Petal" + (i % 4), cols[i % 4]));
            }
        }

        static void BuildGrassField(Transform world)
        {
            var go = new GameObject("GrassField");
            go.transform.SetParent(world, false);
            if (detailLayer >= 0) go.layer = detailLayer;
            var gf = go.AddComponent<GrassField>();
            gf.material = mGrass;
            Mesh Tuft(string name, Color c, int seed)
            {
                return Msh(name, () => CozyMeshes.Combine(new List<CozyMeshes.Part>
                {
                    new CozyMeshes.Part { mesh = CozyMeshes.GrassTuft(7, seed), matrix = Matrix4x4.identity, color = c, windWeight = -1f, upNormals = true },
                }));
            }
            gf.grassDark = new[] { Tuft("TuftDark0", Palette.GrassDark * 1.05f, 300), Tuft("TuftDark1", Palette.GrassDark * 1.05f, 301) };
            gf.grassMid = new[] { Tuft("TuftMid0", Palette.Grass * 1.05f, 302), Tuft("TuftMid1", Palette.Grass * 1.05f, 303) };
            gf.grassLight = new[] { Tuft("TuftLight0", Palette.GrassLight, 304), Tuft("TuftLight1", Palette.GrassLight, 305) };
            Color[] petals = { Palette.PetalPink, Palette.PetalYellow, Palette.PetalWhite, Palette.PetalLilac };
            var flowers = new Mesh[petals.Length];
            for (int i = 0; i < petals.Length; i++)
            {
                Color pc = petals[i];
                flowers[i] = Msh("FlowerTuft" + i, () =>
                {
                    var blade = CozyMeshes.GrassTuft(1, 77);
                    var petal = CozyMeshes.Blob(1);
                    var parts = new List<CozyMeshes.Part>
                    {
                        new CozyMeshes.Part { mesh = CozyMeshes.GrassTuft(5, 310 + i), matrix = Matrix4x4.identity, color = Palette.Grass * 1.05f, windWeight = -1f, upNormals = true },
                    };
                    var lr = new System.Random(900 + i);
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * 2.1f + (float)lr.NextDouble();
                        var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.18f;
                        float hs = 1.1f + (float)lr.NextDouble() * 0.5f;
                        parts.Add(new CozyMeshes.Part { mesh = blade, matrix = Matrix4x4.TRS(o, Quaternion.identity, new Vector3(0.6f, hs, 0.6f)), color = Palette.GrassDark, windWeight = -1f, upNormals = true });
                        Vector3 head = o + Vector3.up * (0.3f * hs);
                        parts.Add(new CozyMeshes.Part { mesh = petal, matrix = Matrix4x4.TRS(head, Quaternion.identity, new Vector3(0.2f, 0.09f, 0.2f)), color = pc, windWeight = 1f });
                        parts.Add(new CozyMeshes.Part { mesh = petal, matrix = Matrix4x4.TRS(head + Vector3.up * 0.04f, Quaternion.identity, Vector3.one * 0.07f), color = pc == Palette.PetalYellow ? Palette.Roof : Palette.PetalYellow, windWeight = 1f });
                    }
                    return CozyMeshes.Combine(parts);
                });
            }
            gf.flowers = flowers;
        }

        // ======================================================================= rocks, lilies, floaters, clouds

        static void BuildRocks(Transform world)
        {
            var rocks = new GameObject("Rocks").transform;
            rocks.SetParent(world, false);
            var variants = new Mesh[4];
            for (int k = 0; k < variants.Length; k++) variants[k] = Msh("Rock" + k, () => MakeRock(400 + k));
            float E = Island.Extent - 20f;
            int coast = 0, hill = 0;
            for (int tries = 0; tries < 40000 && (coast < 170 || hill < 90); tries++)
            {
                var p = new Vector2(R(-E, E), R(-E, E));
                if (Reserved(p)) continue;
                float d = Island.Inland(p.x, p.y);
                float h = Island.Height(p.x, p.y);
                bool isCoast = coast < 170 && d > -4f && d < 4f && h > -1.5f && h < 1.2f;
                bool isHill = hill < 90 && h > 10f && Island.SlopeNormalY(p.x, p.y) < 0.86f;
                if (!isCoast && !isHill) continue;
                if (Island.PathDistance(p.x, p.y) < 3.4f) continue;
                float s = isHill ? R(1.2f, 3.4f) : R(0.6f, 2.2f);
                var rock = Shape(variants[rng.Next(variants.Length)], "Rock", rocks, Ground(p) + Vector3.down * (0.25f * s), new Vector3(s, s * R(0.6f, 1f), s),
                    mVertex, new Vector3(0f, R(0f, 360f), 0f), true);
                if (s > 1.1f)
                {
                    var mc = rock.AddComponent<MeshCollider>();
                    mc.sharedMesh = Hull(rock.GetComponent<MeshFilter>().sharedMesh);
                    mc.convex = true;
                }
                else Detail(rock);
                if (isCoast) coast++; else hill++;
            }
            // A little stack of boulders by the lighthouse cliffs.
            for (int k = 0; k < 10; k++)
            {
                var p = Island.Lighthouse + Random2() * 40f;
                if (Island.Height(p.x, p.y) > -0.5f) continue;
                float s = R(2f, 4f);
                Shape(variants[rng.Next(variants.Length)], "Rock", rocks, Ground(p) + Vector3.down * 0.4f, new Vector3(s, s * 1.2f, s), mVertex, new Vector3(0f, R(0f, 360f), 0f), true);
            }
        }

        static Mesh MakeRock(int seed)
        {
            var m = CozyMeshes.Blob(2, 0.55f, seed, 0.45f);
            var n = m.normals;
            var v = m.vertices;
            var c = new Color[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                float k = Mathf.PerlinNoise(v[i].x * 3f + seed, v[i].z * 3f);
                Color col = Color.Lerp(Palette.Rock, Palette.RockDark, k * 0.6f);
                col = Color.Lerp(col, Palette.Moss, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.85f, n[i].y)));
                col.a = 0f;
                c[i] = col;
            }
            m.colors = c;
            return m;
        }

        static void BuildLilyPads(Transform world)
        {
            var pads = new GameObject("LilyPads").transform;
            pads.SetParent(world, false);
            var pink = Toon("Petal0", Palette.PetalPink);
            void Pad(Vector3 at)
            {
                var pad = Shape(shLily, "LilyPad", pads, at, Vector3.one * R(0.8f, 1.5f), mLeaf, new Vector3(0f, R(0f, 360f), 0f), true);
                pad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var fl = pad.AddComponent<Floater>();
                fl.tilt = 0.9f; fl.spin = R(-3f, 3f); fl.drift = 0.4f;
                if (R() < 0.45f)
                {
                    Shape(shBallLow, "Bloom", pad.transform, new Vector3(0.12f, 0.08f, 0.05f), new Vector3(0.28f, 0.2f, 0.28f), pink);
                    Shape(shBallLow, "Heart", pad.transform, new Vector3(0.12f, 0.16f, 0.05f), Vector3.one * 0.09f, mYellow);
                }
                Detail(pad);
            }
            for (int i = 0; i < 22; i++)
            {
                var p = Island.Pond + Random2() * (Island.PondRadius - 3f);
                if ((p - Island.Pond).magnitude < 5f) continue;
                Pad(new Vector3(p.x, Island.PondLevel + 0.03f, p.y));
            }
            int river = 0;
            for (int tries = 0; tries < 3000 && river < 14; tries++)
            {
                var p = new Vector2(R(100f, 250f), R(70f, 130f));
                float d = Island.DistToPolyline(p, Island.River, out float along);
                float w = Mathf.Lerp(6.5f, 13f, along);
                if (d < w * 0.55f || d > w * 0.9f) continue;
                if (Island.Height(p.x, p.y) > -0.3f || Vector2.Distance(p, Island.Bridge) < 8f) continue;
                Pad(new Vector3(p.x, 0.03f, p.y));
                river++;
            }
        }

        static void BuildFloaters(Transform world)
        {
            var v = Island.Village;
            float shoreZ = v.y;
            while (Island.Height(v.x, shoreZ) > -0.6f && shoreZ > v.y - 80f) shoreZ -= 0.5f;
            var boat = new GameObject("Rowboat").transform;
            boat.SetParent(world, false);
            boat.position = new Vector3(v.x + 6f, 0.12f, shoreZ - 9f);
            boat.eulerAngles = new Vector3(0f, 32f, 0f);
            var b = boat.gameObject.AddComponent<Floater>();
            b.tilt = 0.7f; b.drift = 1.2f;
            Shape(shBall, "Hull", boat, new Vector3(0f, 0.02f, 0f), new Vector3(1.6f, 0.85f, 3.4f), mCream, default, true);
            Shape(shRope, "Rim", boat, new Vector3(0f, 0.36f, 0f), new Vector3(4.6f, 2.2f, 10.0f), mCoral, default, true);
            Shape(shBall, "Inside", boat, new Vector3(0f, 0.34f, 0f), new Vector3(1.38f, 0.12f, 3.05f), mWood);
            Shape(shCube, "Seat", boat, new Vector3(0f, 0.48f, -0.3f), new Vector3(1.3f, 0.08f, 0.36f), mWoodDark, default, true);
            Shape(shCube, "Oar", boat, new Vector3(0.85f, 0.5f, -0.2f), new Vector3(0.08f, 0.05f, 2.2f), mWoodDark, new Vector3(0, 18, -10), true);

            Buoy(world, new Vector3(v.x - 14f, 0f, shoreZ - 22f));
            Buoy(world, new Vector3(v.x + 18f, 0f, shoreZ - 34f));
            Buoy(world, new Vector3(v.x - 4f, 0f, shoreZ - 48f));
            var lh = Island.Lighthouse;
            Buoy(world, new Vector3(lh.x - 55f, 0f, lh.y + 40f));
            Buoy(world, new Vector3(lh.x - 30f, 0f, lh.y + 70f));
            Buoy(world, new Vector3(Island.Lagoon.x + 40f, 0f, Island.Lagoon.y - 40f));
        }

        static void Buoy(Transform parent, Vector3 pos)
        {
            if (Island.Height(pos.x, pos.z) > -0.8f) return;
            var buoy = new GameObject("Buoy").transform;
            buoy.SetParent(parent, false);
            buoy.localPosition = pos;
            var b = buoy.gameObject.AddComponent<Floater>();
            b.tilt = 1f; b.spin = 4f; b.drift = 0.6f;
            Shape(shBall, "Ball", buoy, new Vector3(0f, 0.15f, 0f), new Vector3(0.8f, 0.7f, 0.8f), mCoral, default, true);
            Shape(shRope, "Band", buoy, new Vector3(0f, 0.2f, 0f), Vector3.one * 2.5f, mWhite);
            Shape(shCyl, "Mast", buoy, new Vector3(0f, 0.7f, 0f), new Vector3(0.07f, 0.6f, 0.07f), mWhite, default, true);
            Shape(shBall, "Light", buoy, new Vector3(0f, 1.05f, 0f), Vector3.one * 0.18f, mLantern, default, true);
        }

        static Transform BuildClouds(Transform world)
        {
            var clouds = new GameObject("Clouds").transform;
            clouds.SetParent(world, false);
            var variants = new Mesh[3];
            var puff = CozyMeshes.Blob(2, 0f, 0, 0.7f);
            for (int k = 0; k < variants.Length; k++)
            {
                var parts = new List<CozyMeshes.Part>();
                int n = 5 + k * 2;
                for (int i = 0; i < n; i++)
                {
                    float x = (i - (n - 1) * 0.5f) * 0.55f + R(-0.15f, 0.15f);
                    float s = 1.2f - Mathf.Abs(x) * 0.35f + R(-0.15f, 0.15f);
                    parts.Add(new CozyMeshes.Part
                    {
                        mesh = puff,
                        matrix = Matrix4x4.TRS(new Vector3(x, R(0f, 0.25f) * s, R(-0.2f, 0.2f)), Quaternion.identity, Vector3.one * s),
                        color = Palette.White,
                        windWeight = 0f,
                    });
                }
                variants[k] = CozyMeshes.Save(CozyMeshes.Combine(parts), "Cloud" + k);
            }
            for (int i = 0; i < 40; i++)
            {
                var pos = new Vector3(R(-750f, 750f), R(85f, 150f), R(-750f, 750f));
                float s = R(16f, 32f);
                var cl = Shape(variants[rng.Next(variants.Length)], "Cloud", clouds, pos, new Vector3(s, s * 0.8f, s * 0.7f), mCloud);
                cl.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var drift = cl.AddComponent<CloudDrift>();
                drift.speed = R(0.8f, 1.8f);
                drift.minX = -800f; drift.maxX = 800f;
            }
            // shuffle so DayCycle's "show the first N" picks a spread
            return clouds;
        }

        static void BuildFarIslands(Transform world)
        {
            var far = new GameObject("FarIslands").transform;
            far.SetParent(world, false);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + R(-0.3f, 0.3f);
                var pos = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R(480f, 560f) + Vector3.down * 8f;
                var hill = Shape(shBallLow, "FarIsland", far, pos, new Vector3(R(60f, 120f), R(26f, 50f), R(40f, 70f)), mFar, new Vector3(0f, R(0, 360), 0f));
                hill.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ======================================================================= life

        static void BuildLife(Transform world)
        {
            var life = new GameObject("Life").transform;
            life.SetParent(world, false);

            Material[] wingMats = { mPetalPinkTS, mPetalYellowTS, mPetalLilacTS };
            var homes = new List<Vector2>();
            foreach (var c in new[] { Island.Village + new Vector2(0f, 25f), Island.Windmill, Island.Pond + new Vector2(16f, 6f), new Vector2(-36f, 24f) })
                for (int k = 0; k < 4; k++) homes.Add(c + Random2() * 15f);
            foreach (var h in homes)
            {
                if (Island.Height(h.x, h.y) < 0.8f) continue;
                var bf = new GameObject("Butterfly").transform;
                bf.SetParent(life, false);
                bf.position = Ground(h) + Vector3.up * 0.8f;
                Shape(shBall, "Body", bf, Vector3.zero, new Vector3(0.05f, 0.05f, 0.18f), mWoodDark);
                var mat = wingMats[rng.Next(wingMats.Length)];
                var wl = new GameObject("WingL").transform; wl.SetParent(bf, false);
                var wr = new GameObject("WingR").transform; wr.SetParent(bf, false);
                Shape(shQuad, "W", wl, new Vector3(-0.11f, 0f, 0.02f), new Vector3(0.2f, 0.18f, 1f), mat, new Vector3(90f, 0f, 0f));
                Shape(shQuad, "W", wr, new Vector3(0.11f, 0f, 0.02f), new Vector3(0.2f, 0.18f, 1f), mat, new Vector3(90f, 0f, 0f));
                var script = bf.gameObject.AddComponent<Butterfly>();
                script.wingL = wl; script.wingR = wr;
                script.range = 3.5f;
                Detail(bf.gameObject);
            }

            var gullSpots = new[] { (Island.Village + new Vector2(0f, -45f), 30f), (Island.Village + new Vector2(10f, -60f), 22f), (Island.Lighthouse + new Vector2(-30f, 10f), 28f), (Island.Lagoon, 35f), (Island.Lagoon + new Vector2(30f, -30f), 25f) };
            int gi = 0;
            foreach (var (c, rad) in gullSpots)
            {
                var gull = new GameObject("Gull").transform;
                gull.SetParent(life, false);
                gull.position = new Vector3(c.x, 18f, c.y);
                Shape(shBall, "Body", gull, Vector3.zero, new Vector3(0.22f, 0.2f, 0.55f), mWhite, default, true);
                Shape(shBall, "Head", gull, new Vector3(0f, 0.08f, 0.27f), Vector3.one * 0.18f, mWhite, default, true);
                Shape(shBall, "Beak", gull, new Vector3(0f, 0.06f, 0.39f), new Vector3(0.05f, 0.04f, 0.1f), mYellow);
                var wl = new GameObject("WingL").transform; wl.SetParent(gull, false); wl.localPosition = new Vector3(-0.08f, 0.05f, 0f);
                var wr = new GameObject("WingR").transform; wr.SetParent(gull, false); wr.localPosition = new Vector3(0.08f, 0.05f, 0f);
                Shape(shCube, "W", wl, new Vector3(-0.45f, 0f, 0f), new Vector3(0.9f, 0.04f, 0.28f), mWhite, default, true);
                Shape(shCube, "W", wr, new Vector3(0.45f, 0f, 0f), new Vector3(0.9f, 0.04f, 0.28f), mWhite, default, true);
                var g = gull.gameObject.AddComponent<Gull>();
                g.wingL = wl; g.wingR = wr;
                g.center = new Vector3(c.x, R(16f, 26f), c.y);
                g.radius = rad;
                g.angularSpeed = R(0.08f, 0.15f) * (gi++ % 2 == 0 ? 1f : -1f);
            }

            var jf = life.gameObject.AddComponent<JumpingFish>();
            jf.fishMaterial = mFish;
            jf.outlineMaterial = mOutline;
        }

        // ======================================================================= first-person viewmodel

        /// The rod held in a raincoat-sleeved paw, bottom-right of the screen.
        static Transform BuildViewmodel(Transform cam, out Transform rodTip, out Transform crank)
        {
            var rodPivot = new GameObject("RodPivot").transform;
            rodPivot.SetParent(cam, false);
            rodPivot.localPosition = new Vector3(0.33f, -0.36f, 0.55f);
            rodPivot.localEulerAngles = new Vector3(-24f, 0f, 0f);

            var parts = new List<GameObject>();
            parts.Add(Shape(Msh("RodHandle", () => CozyMeshes.RoundedCylinder(0.028f, 0.24f, 0.015f, 12)), "Handle", rodPivot, new Vector3(0f, 0f, 0.02f), Vector3.one, mWood, new Vector3(90f, 0f, 0f), true));
            parts.Add(Shape(shCyl, "Grip", rodPivot, new Vector3(0f, 0f, 0.1f), new Vector3(0.075f, 0.05f, 0.075f), mWoodDark, new Vector3(90f, 0f, 0f), true));
            var reel = Shape(shBall, "Reel", rodPivot, new Vector3(0f, -0.07f, 0.05f), new Vector3(0.06f, 0.09f, 0.09f), mCoral, default, true);
            parts.Add(reel);
            crank = new GameObject("Crank").transform;
            crank.SetParent(rodPivot, false);
            crank.localPosition = new Vector3(0.045f, -0.07f, 0.05f);
            parts.Add(Shape(shCube, "Arm", crank, new Vector3(0.01f, 0.03f, 0f), new Vector3(0.012f, 0.06f, 0.012f), mWoodDark));
            parts.Add(Shape(shBall, "Knob", crank, new Vector3(0.022f, 0.06f, 0f), Vector3.one * 0.022f, mYellow));
            parts.Add(Shape(shRodLathe, "Rod", rodPivot, new Vector3(0f, 0f, 0.15f), new Vector3(0.75f, 0.55f, 0.75f), mCoral, new Vector3(90f, 0f, 0f), true));
            float tipZ = 0.15f + 2.87f * 0.55f;
            for (int i = 1; i <= 3; i++)
                parts.Add(Shape(shRope, "Guide", rodPivot, new Vector3(0f, -0.02f, 0.15f + i * 0.38f), Vector3.one * 0.12f, mWoodDark, new Vector3(0f, 0f, 90f)));
            parts.Add(Shape(shBall, "TipBead", rodPivot, new Vector3(0f, 0f, tipZ), Vector3.one * 0.03f, mYellow));
            rodTip = new GameObject("RodTip").transform;
            rodTip.SetParent(rodPivot, false);
            rodTip.localPosition = new Vector3(0f, 0f, tipZ);

            // Paws and raincoat sleeves.
            parts.Add(Shape(shBall, "PawR", rodPivot, new Vector3(0.005f, -0.01f, 0.0f), new Vector3(0.1f, 0.095f, 0.12f), mFur, default, true));
            // Fingers curled round the handle, a thumb on top, and pads.
            for (int f = 0; f < 3; f++)
                parts.Add(Shape(shBall, "FingerR", rodPivot, new Vector3(-0.035f, -0.03f + f * 0.0f, -0.035f + f * 0.035f), new Vector3(0.045f, 0.05f, 0.04f), mFur, new Vector3(0f, 0f, 20f), true));
            parts.Add(Shape(shBall, "ThumbR", rodPivot, new Vector3(-0.015f, 0.045f, 0.035f), new Vector3(0.04f, 0.035f, 0.065f), mFur, new Vector3(-10f, 0f, 0f), true));
            parts.Add(Shape(shBall, "PadR", rodPivot, new Vector3(0.045f, -0.02f, 0.03f), new Vector3(0.03f, 0.03f, 0.03f), Toon("Pad", new Color(0.9f, 0.62f, 0.62f))));
            parts.Add(Shape(shBall, "SleeveR", rodPivot, new Vector3(0.05f, -0.09f, -0.17f), new Vector3(0.15f, 0.15f, 0.3f), mYellow, new Vector3(20f, -12f, 0f), true));
            parts.Add(Shape(shRope, "CuffR", rodPivot, new Vector3(0.03f, -0.05f, -0.06f), new Vector3(0.62f, 0.62f, 0.62f), mCream, new Vector3(-70f, -12f, 0f)));
            parts.Add(Shape(shBall, "PawL", rodPivot, new Vector3(-0.02f, -0.015f, 0.2f), new Vector3(0.085f, 0.08f, 0.1f), mFur, default, true));
            for (int f = 0; f < 3; f++)
                parts.Add(Shape(shBall, "FingerL", rodPivot, new Vector3(0.025f, -0.035f, 0.17f + f * 0.03f), new Vector3(0.038f, 0.042f, 0.034f), mFur, new Vector3(0f, 0f, -20f), true));
            parts.Add(Shape(shBall, "SleeveL", rodPivot, new Vector3(-0.14f, -0.11f, 0.06f), new Vector3(0.13f, 0.13f, 0.3f), mYellow, new Vector3(25f, 40f, 0f), true));
            foreach (var p in parts) NoShadow(p);
            return rodPivot;
        }

        // ======================================================================= assets

        static void MakeMaterials()
        {
            mTerrain = Toon("Terrain", Color.white, rim: 0.08f, vcol: 1f, ambient: 0.45f);
            mVertex = Toon("VertexToon", Color.white, rim: 0.15f, vcol: 1f);
            mVertexWind = Toon("Foliage", Color.white, rim: 0.3f, vcol: 1f, wind: 0.35f, ramp: 0.18f, rimColor: Palette.GrassLight);
            mGrass = Toon("Grass", Color.white, rim: 0.0f, vcol: 1f, wind: 0.9f, twoSided: true, ambient: 0.35f);
            mCloud = Toon("Cloud", Color.white, rim: 0.45f, vcol: 1f, ambient: 0.7f, shadowTint: Palette.CloudShadow, ramp: 0.2f);
            mPuff = Toon("SmokePuff", Palette.White, rim: 0.4f, ambient: 0.6f, shadowTint: Palette.CloudShadow);
            mFar = Toon("FarIsland", Color.Lerp(Palette.Foliage, Palette.SkyWarm, 0.45f), rim: 0f, ambient: 0.6f, shadowTint: new Color(0.85f, 0.85f, 0.95f));
            mWood = Toon("Wood", Palette.Dock, rim: 0.15f);
            mWoodAlt = Toon("WoodAlt", Color.Lerp(Palette.Dock, Palette.Sand, 0.25f), rim: 0.15f);
            mWoodDark = Toon("WoodDark", Palette.DockDark, rim: 0.12f);
            mRope = Toon("Rope", Palette.Sand, rim: 0.1f);
            mWall = Toon("Wall", Palette.Wall, rim: 0.15f);
            mWallBlue = Toon("WallBlue", Color.Lerp(Palette.Wall, Palette.WaterLight, 0.35f), rim: 0.15f);
            mWallMint = Toon("WallMint", Color.Lerp(Palette.Wall, Palette.GrassLight, 0.3f), rim: 0.15f);
            mRoof = Toon("Roof", Palette.Roof, rim: 0.2f, spec: 0.15f);
            mRoofBlue = Toon("RoofBlue", Color.Lerp(Palette.WaterDeep, Palette.PetalLilac, 0.3f), rim: 0.2f, spec: 0.15f);
            mRoofDark = Toon("RoofDark", Palette.RoofDark, rim: 0.2f);
            mStone = Toon("Stone", Palette.Rock, rim: 0.15f);
            mCream = Toon("Cream", Palette.Cream, rim: 0.15f);
            mCoral = Toon("Coral", Palette.Coat, rim: 0.2f, spec: 0.25f);
            mYellow = Toon("Raincoat", Palette.Raincoat, rim: 0.25f, spec: 0.18f);
            mAwningA = Toon("AwningA", Palette.Roof, rim: 0.2f);
            mAwningB = Toon("AwningB", Palette.Cream, rim: 0.2f);
            mFur = Toon("Fur", Palette.Fur, rim: 0.35f, rimColor: Palette.Muzzle);
            mEye = Toon("Eye", Palette.Eye, rim: 0f, spec: 0.8f, ambient: 0.2f);
            mWhite = Toon("White", Palette.White, rim: 0.15f);
            mLeaf = Toon("Leaf", Palette.Foliage, rim: 0.2f);
            mLantern = Toon("Lantern", Palette.Lantern, rim: 0.3f, emission: Palette.Lantern * 0.3f, ambient: 0.6f);
            mWindow = Toon("Window", Color.Lerp(Palette.Lantern, Palette.Cream, 0.4f), rim: 0.1f, emission: Palette.Lantern * 0.2f, spec: 0.6f);
            mFish = Toon("Fish", Color.white, rim: 0.3f, spec: 0.5f);
            mPetalPinkTS = Toon("WingPink", Palette.PetalPink, rim: 0f, twoSided: true, ambient: 0.6f);
            mPetalYellowTS = Toon("WingYellow", Palette.PetalYellow, rim: 0f, twoSided: true, ambient: 0.6f);
            mPetalLilacTS = Toon("WingLilac", Palette.PetalLilac, rim: 0f, twoSided: true, ambient: 0.6f);

            mOutline = Mat("Outline", "LanternCove/CozyOutline");
            mOutline.SetColor("_OutlineColor", OutlineInk);
            mOutline.SetFloat("_OutlineWidth", 4f);
            mOutline.SetFloat("_FarWidthScale", 0.4f);
            mOutline.SetFloat("_FarDistance", 70f);
            mOutline.SetFloat("_WindStrength", 0f);
            mOutlineFoliage = Mat("OutlineFoliage", "LanternCove/CozyOutline");
            mOutlineFoliage.SetColor("_OutlineColor", OutlineInk);
            mOutlineFoliage.SetFloat("_OutlineWidth", 3.5f);
            mOutlineFoliage.SetFloat("_FarWidthScale", 0.3f);
            mOutlineFoliage.SetFloat("_FarDistance", 60f);
            mOutlineFoliage.SetFloat("_VertexColorAmount", 1f);
            mOutlineFoliage.SetFloat("_WindStrength", 0.35f);
            mOutlineFoliage.SetFloat("_WindSpeed", 1.6f);

            mWater = Mat("Water", "LanternCove/CozyWater");
            mWater.SetColor("_ShallowColor", Palette.WaterShallow);
            mWater.SetColor("_DeepColor", Palette.WaterDeep);
            mWater.SetColor("_HorizonColor", Color.Lerp(Palette.SkyWarm, Palette.Horizon, 0.25f));
            mWater.SetColor("_FoamColor", Palette.Foam);
            mWater.SetFloat("_DepthRange", 3.2f);
            mWater.SetFloat("_FoamDistance", 0.5f);
            mWater.SetFloat("_WaveHeight", 0.22f);
            mWater.SetFloat("_RippleLines", 0.5f);
            mWater.SetFloat("_ShoreWaves", 0.8f);
            mWater.SetFloat("_Opacity", 0.88f);

            mFall = Mat("Waterfall", "LanternCove/CozyWaterfall");
            mFall.SetColor("_Color", Color.Lerp(Palette.WaterShallow, Palette.WaterLight, 0.4f));
            mFall.SetColor("_StreakColor", Palette.Foam);
            mFall.SetColor("_FoamColor", Color.white);
        }

        static Material Toon(string name, Color c, float rim = 0.2f, float spec = 0f, float vcol = 0f, float wind = 0f, bool twoSided = false,
            Color? emission = null, float ambient = 0.4f, Color? shadowTint = null, float ramp = 0.12f, Color? rimColor = null)
        {
            var m = Mat(name, "LanternCove/CozyToon");
            m.SetColor("_BaseColor", c);
            m.SetColor("_ShadowTint", shadowTint ?? ShadowTint);
            m.SetFloat("_RampSmooth", ramp);
            m.SetFloat("_RampThreshold", 0.05f);
            m.SetFloat("_AmbientStrength", ambient);
            m.SetColor("_RimColor", rimColor ?? new Color(1f, 0.96f, 0.88f));
            m.SetFloat("_RimStrength", rim);
            m.SetFloat("_RimPower", 3f);
            m.SetFloat("_SpecStrength", spec);
            m.SetFloat("_SpecSize", 0.965f);
            m.SetColor("_EmissionColor", emission ?? Color.black);
            m.SetFloat("_VertexColorAmount", vcol);
            m.SetFloat("_WindStrength", wind);
            m.SetFloat("_WindSpeed", 1.6f);
            m.SetFloat("_Cull", twoSided ? 0f : 2f);
            m.enableInstancing = true;
            return m;
        }

        static void MakeMeshes()
        {
            shBall = CozyMeshes.Save(CozyMeshes.Blob(3), "Ball");
            shBallLow = CozyMeshes.Save(CozyMeshes.Blob(2), "BallLow");
            shCube = CozyMeshes.Save(CozyMeshes.RoundedBox(Vector3.one, 0.14f), "SoftCube");
            shCyl = CozyMeshes.Save(CozyMeshes.RoundedCylinder(0.5f, 1f, 0.1f, 20), "SoftCylinder");
            shPlank = CozyMeshes.Save(CozyMeshes.RoundedBox(new Vector3(3.0f, 0.14f, 0.44f), 0.06f), "Plank");
            shPost = CozyMeshes.Save(CozyMeshes.RoundedCylinder(0.14f, 2.0f, 0.07f, 16, 0.01f), "Post");
            shRope = CozyMeshes.Save(CozyMeshes.Torus(0.16f, 0.035f, 24, 8), "RopeRing");
            shBarrel = CozyMeshes.Save(CozyMeshes.RoundedCylinder(0.3f, 0.8f, 0.06f, 20, 0.06f), "Barrel");
            shLily = CozyMeshes.Save(CozyMeshes.RoundedCylinder(0.45f, 0.05f, 0.02f, 18), "LilyPad");
            shRodLathe = CozyMeshes.Save(CozyMeshes.Lathe(new[]
            {
                new Vector2(0.032f, 0f), new Vector2(0.026f, 1f), new Vector2(0.018f, 2.2f), new Vector2(0.012f, 2.85f), new Vector2(0.0001f, 2.87f),
            }, 8, true, false), "RodShaft");
            shTower = CozyMeshes.Save(CozyMeshes.Lathe(new[]
            {
                new Vector2(1.6f, 0f), new Vector2(1.5f, 0.3f), new Vector2(1.45f, 0.6f), new Vector2(1.05f, 7.5f), new Vector2(0.0001f, 7.5f),
            }, 28, true, false), "LighthouseTower");
            var dome = new List<Vector2>();
            for (int i = 0; i <= 8; i++)
            {
                float a = i / 8f * Mathf.PI / 2f;
                dome.Add(new Vector2(Mathf.Max(0.0001f, Mathf.Cos(a) * 0.95f), Mathf.Sin(a) * 0.95f));
            }
            shDome = CozyMeshes.Save(CozyMeshes.Lathe(dome.ToArray(), 24, true, false), "Dome");
            shMillTower = CozyMeshes.Save(CozyMeshes.Lathe(new[]
            {
                new Vector2(1.45f, 0f), new Vector2(1.4f, 0.4f), new Vector2(1.0f, 4.6f), new Vector2(0.0001f, 4.6f),
            }, 24, true, false), "WindmillTower");
            shQuad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        }

        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();

        /// A coarse collision hull for a detailed blob. Icosphere subdivision keeps the coarser
        /// levels' vertices first, so the first 42 are the shape at subdivision 1: plenty for a
        /// convex collider and well under PhysX's 256-polygon hull limit.
        static Mesh Hull(Mesh detailed)
        {
            return Msh(detailed.name + "_Hull", () =>
            {
                var src = detailed.vertices;
                int n = Mathf.Min(42, src.Length);
                var v = new Vector3[n];
                System.Array.Copy(src, v, n);
                var t = new List<int>();
                for (int i = 1; i + 1 < n; i++) { t.Add(0); t.Add(i); t.Add(i + 1); }
                var m = new Mesh { vertices = v };
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            });
        }

        static Mesh Msh(string name, System.Func<Mesh> make)
        {
            if (meshCache.TryGetValue(name, out var m) && m != null) return m;
            m = CozyMeshes.Save(make(), name);
            meshCache[name] = m;
            return m;
        }

        static Material Mat(string name, string shader)
        {
            string path = $"{MatDir}/{name}.mat";
            var s = Shader.Find(shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != s) m.shader = s;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MatParticle(string name, Texture tex, bool transparent)
        {
            var m = Mat(name, "Universal Render Pipeline/Particles/Unlit");
            m.SetColor("_BaseColor", Color.white);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            return m;
        }

        static Texture2D MakeTexture(string name, bool ring)
        {
            string path = $"{MatDir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = ring ? Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.12f) : Mathf.Clamp01(1f - d);
                if (!ring) a = a * a * (3f - 2f * a);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        static VolumeProfile MakeProfile()
        {
            string path = $"{SettingsDir}/CovePost.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, path);

            var bloom = prof.Add<Bloom>(true);
            bloom.threshold.value = 1.0f;
            bloom.intensity.value = 0.45f;
            bloom.scatter.value = 0.65f;
            bloom.tint.value = Palette.Horizon;
            var tm = prof.Add<Tonemapping>(true);
            tm.mode.value = TonemappingMode.Neutral;
            var ca = prof.Add<ColorAdjustments>(true);
            // Graded for weight rather than candy: a touch more contrast, less saturation, cool
            // shadows and warm light (split toning), and a deeper ink vignette.
            ca.postExposure.value = 0.05f;
            ca.contrast.value = 14f;
            ca.saturation.value = 4f;
            ca.colorFilter.value = Color.white;
            ca.hueShift.overrideState = false;
            var wb = prof.Add<WhiteBalance>(true);
            wb.temperature.value = 6f;
            wb.tint.value = 2f;
            var st = prof.Add<SplitToning>(true);
            st.shadows.value = new Color(0.36f, 0.46f, 0.62f);
            st.highlights.value = new Color(0.98f, 0.82f, 0.62f);
            st.balance.value = -12f;
            var smh = prof.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.value = new Vector4(0.92f, 0.95f, 1.06f, -0.04f);
            smh.midtones.value = new Vector4(1f, 1f, 1f, 0f);
            smh.highlights.value = new Vector4(1.04f, 1.01f, 0.96f, 0.02f);
            var vg = prof.Add<Vignette>(true);
            vg.intensity.value = 0.27f;
            vg.smoothness.value = 0.42f;
            vg.color.value = new Color(0.1f, 0.06f, 0.12f);
            vg.center.overrideState = false;

            foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
            EditorUtility.SetDirty(prof);
            return prof;
        }

        static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0) return existing;
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return -1;
            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                var el = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(el.stringValue))
                {
                    el.stringValue = name;
                    so.ApplyModifiedProperties();
                    return i;
                }
            }
            return -1;
        }

        static GameObject Shape(Mesh mesh, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler, Material outlineMat)
        {
            var go = Shape(mesh, name, parent, pos, scale, mat, euler, false);
            go.GetComponent<MeshRenderer>().sharedMaterials = new[] { mat, outlineMat };
            return go;
        }

        static GameObject Shape(Mesh mesh, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default, bool outline = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = outline ? new[] { mat, mOutline } : new[] { mat };
            return go;
        }

        static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
