#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PenaltyShootout.EditorTools
{
    // One-click scaffolder: builds a fully wired, playable penalty-shootout scene
    // using placeholder geometry for every actor (no real character/stadium art
    // is available in this environment). Swap the placeholders for real models
    // later -- the Animator trigger names (Run/Kick/Celebrate/Disappointed on the
    // shooter; Ready/DiveLeft/DiveRight/DiveCenter/Recover on the goalkeeper) are
    // already referenced by the gameplay scripts, so a real Animator Controller
    // just needs matching states/triggers with those exact names.
    public static class SceneBuilder
    {
        private const float GoalHalfWidth = 3.66f;
        private const float GoalHeight = 2.44f;
        private const float GoalZ = 11f;

        private static Sprite _roundedSprite;
        private static Material _lineMarkingMaterial;

        [MenuItem("Fanora/Build Penalty Shootout Scene")]
        public static void BuildScene()
        {
            var existing = GameObject.Find("PenaltyShootout");
            if (existing != null)
            {
                bool proceed = EditorUtility.DisplayDialog(
                    "Rebuild Penalty Shootout Scene",
                    "A 'PenaltyShootout' hierarchy already exists in this scene. Rebuilding will delete it and generate a fresh one (any manual tweaks made directly on the generated objects will be lost; your scripts are untouched either way).",
                    "Rebuild", "Cancel");
                if (!proceed) return;
                Object.DestroyImmediate(existing);
            }

            EnsureTags();
            BuildAtmosphere();

            var root = new GameObject("PenaltyShootout");
            var environment = new GameObject("Environment").transform;
            environment.SetParent(root.transform);
            var characters = new GameObject("Characters").transform;
            characters.SetParent(root.transform);
            var camerasRoot = new GameObject("Cameras").transform;
            camerasRoot.SetParent(root.transform);

            BuildPitch(environment);
            var goalRefs = BuildGoal(environment);
            BuildFloodlights(environment);
            BuildStandsAndCrowd(environment);
            BuildPerimeterBoards(environment);

            var shooter = BuildShooter(characters);
            var goalkeeper = BuildGoalkeeper(characters, goalRefs);
            var ball = BuildBall(characters);

            var cameraController = BuildCameras(camerasRoot, shooter, goalRefs);

            var uiRefs = BuildUI(root.transform, goalRefs);

            BuildManagers(root.transform, shooter, goalkeeper, ball, cameraController, uiRefs, goalRefs);

            Selection.activeGameObject = root;
            Debug.Log("Fanora: penalty shootout scene built. Press Play to test the full 5-penalty loop.");
        }

        // ---------------------------------------------------------------
        // Tags
        // ---------------------------------------------------------------
        private static void EnsureTags()
        {
            EnsureTag("Goalkeeper");
            EnsureTag("Post");
            EnsureTag("GoalLine");
            EnsureTag("MissZone");
            EnsureTag("Ground");
        }

        private static void EnsureTag(string tag)
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (asset == null || asset.Length == 0) return;
            var tagManager = new SerializedObject(asset[0]);
            var tagsProp = tagManager.FindProperty("tags");
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return;
            }
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
            tagManager.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------
        // Lighting & atmosphere (global RenderSettings, no GameObject needed)
        // ---------------------------------------------------------------
        private static void BuildAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.fogColor = new Color(0.03f, 0.05f, 0.09f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.10f, 0.13f, 0.22f);
            RenderSettings.ambientEquatorColor = new Color(0.05f, 0.08f, 0.09f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.04f, 0.02f);
        }

        // ---------------------------------------------------------------
        // Materials / generated textures
        // ---------------------------------------------------------------
        private static Material CreateMaterial(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(string.IsNullOrEmpty(parent) ? "Assets" : parent, leaf);
        }

        private static Texture2D GenerateStripeTexture()
        {
            const string path = "Assets/Generated/Textures/PitchStripes.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            EnsureFolder("Assets/Generated/Textures");

            const int size = 256;
            const int bands = 10;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color a = new Color(0.12f, 0.38f, 0.09f);
            Color b = new Color(0.16f, 0.46f, 0.12f);
            int bandHeight = Mathf.Max(1, size / bands);
            for (int y = 0; y < size; y++)
            {
                Color c = (y / bandHeight) % 2 == 0 ? a : b;
                for (int x = 0; x < size; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Sprite GenerateRoundedSprite()
        {
            if (_roundedSprite != null) return _roundedSprite;

            const string path = "Assets/Generated/Textures/RoundedPanel.png";
            var existingSprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existingSprite != null) { _roundedSprite = existingSprite; return existingSprite; }

            EnsureFolder("Assets/Generated/Textures");

            const int size = 64;
            const int radius = 18;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int cx = Mathf.Clamp(x, radius, size - 1 - radius);
                    int cy = Mathf.Clamp(y, radius, size - 1 - radius);
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float alpha = dist <= radius ? 1f : Mathf.Clamp01(1f - (dist - radius));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.spriteBorder = new Vector4(radius, radius, radius, radius);
            importer.SaveAndReimport();

            _roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            return _roundedSprite;
        }

        // ---------------------------------------------------------------
        // Pitch (ground + markings)
        // ---------------------------------------------------------------
        private static void BuildPitch(Transform parent)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Pitch";
            ground.transform.SetParent(parent);
            ground.transform.position = new Vector3(0, 0, 4f);
            ground.transform.localScale = new Vector3(5f, 1f, 7f);
            ground.tag = "Ground";
            var pitchMat = CreateMaterial("Pitch", Color.white);
            var stripes = GenerateStripeTexture();
            if (pitchMat.HasProperty("_BaseMap")) pitchMat.SetTexture("_BaseMap", stripes);
            if (pitchMat.HasProperty("_MainTex")) pitchMat.SetTexture("_MainTex", stripes);
            pitchMat.SetTextureScale("_BaseMap", new Vector2(5f, 10f));
            pitchMat.SetTextureScale("_MainTex", new Vector2(5f, 10f));
            ground.GetComponent<MeshRenderer>().sharedMaterial = pitchMat;

            BuildPitchMarkings(parent);
        }

        private static void BuildPitchMarkings(Transform parent)
        {
            var markings = new GameObject("PitchMarkings");
            markings.transform.SetParent(parent);

            _lineMarkingMaterial = CreateMaterial("PitchLines", new Color(0.92f, 0.92f, 0.9f));

            const float boxHalfWidth = 20.15f; // 18-yard box, half of ~40.3m
            const float boxDepth = 16.5f;
            const float sixHalfWidth = 9.16f;  // 6-yard box, half of ~18.3m
            const float sixDepth = 5.5f;
            const float lineThickness = 0.15f;
            const float y = 0.012f;

            // Goal line.
            CreateLineMarking(markings.transform, "GoalLine_Mark", new Vector3(0, y, GoalZ), new Vector3(boxHalfWidth * 2f + 0.3f, 0.02f, lineThickness));

            // 18-yard box.
            float boxBackZ = GoalZ - boxDepth;
            float boxCenterZ = (GoalZ + boxBackZ) / 2f;
            CreateLineMarking(markings.transform, "Box18_Left", new Vector3(-boxHalfWidth, y, boxCenterZ), new Vector3(lineThickness, 0.02f, boxDepth));
            CreateLineMarking(markings.transform, "Box18_Right", new Vector3(boxHalfWidth, y, boxCenterZ), new Vector3(lineThickness, 0.02f, boxDepth));
            CreateLineMarking(markings.transform, "Box18_Back", new Vector3(0, y, boxBackZ), new Vector3(boxHalfWidth * 2f, 0.02f, lineThickness));

            // 6-yard box.
            float sixBackZ = GoalZ - sixDepth;
            float sixCenterZ = (GoalZ + sixBackZ) / 2f;
            CreateLineMarking(markings.transform, "Box6_Left", new Vector3(-sixHalfWidth, y, sixCenterZ), new Vector3(lineThickness, 0.02f, sixDepth));
            CreateLineMarking(markings.transform, "Box6_Right", new Vector3(sixHalfWidth, y, sixCenterZ), new Vector3(lineThickness, 0.02f, sixDepth));
            CreateLineMarking(markings.transform, "Box6_Back", new Vector3(0, y, sixBackZ), new Vector3(sixHalfWidth * 2f, 0.02f, lineThickness));

            // Penalty spot.
            var spot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spot.name = "PenaltySpot";
            spot.transform.SetParent(markings.transform);
            spot.transform.localPosition = new Vector3(0, y, 0);
            spot.transform.localScale = new Vector3(0.18f, 0.01f, 0.18f);
            Object.DestroyImmediate(spot.GetComponent<Collider>());
            spot.GetComponent<MeshRenderer>().sharedMaterial = _lineMarkingMaterial;
        }

        private static void CreateLineMarking(Transform parent, string name, Vector3 localPos, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = _lineMarkingMaterial;
        }

        private class GoalRefs
        {
            public Transform goalkeeperHome;
            public Transform center, left, right, highLeft, highRight;
            public Transform[] targetMarkers = new Transform[9];
        }

        private static GoalRefs BuildGoal(Transform parent)
        {
            var refs = new GoalRefs();
            var goal = new GameObject("Goal").transform;
            goal.SetParent(parent);
            goal.position = new Vector3(0, 0, GoalZ);

            var postMat = CreateMaterial("GoalFrame", Color.white);
            var bouncy = new PhysicsMaterial("PostBounce") { bounciness = 0.55f, frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Maximum };

            CreatePost(goal, "LeftPost", new Vector3(-GoalHalfWidth, GoalHeight / 2f, 0f), postMat, bouncy);
            CreatePost(goal, "RightPost", new Vector3(GoalHalfWidth, GoalHeight / 2f, 0f), postMat, bouncy);

            var crossbar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            crossbar.name = "Crossbar";
            crossbar.transform.SetParent(goal);
            crossbar.transform.localPosition = new Vector3(0, GoalHeight, 0);
            crossbar.transform.localRotation = Quaternion.Euler(0, 0, 90);
            crossbar.transform.localScale = new Vector3(0.06f, GoalHalfWidth, 0.06f);
            crossbar.tag = "Post";
            crossbar.GetComponent<MeshRenderer>().sharedMaterial = postMat;
            crossbar.GetComponent<Collider>().sharedMaterial = bouncy;

            // Goal line trigger: spans the mouth of the goal, just inside the posts.
            var goalLine = new GameObject("GoalLineTrigger");
            goalLine.transform.SetParent(goal);
            goalLine.transform.localPosition = new Vector3(0, GoalHeight / 2f, 0.15f);
            goalLine.tag = "GoalLine";
            var glCollider = goalLine.AddComponent<BoxCollider>();
            glCollider.isTrigger = true;
            glCollider.size = new Vector3(GoalHalfWidth * 2f - 0.1f, GoalHeight, 0.3f);

            // Net: solid wall behind the goal line that stops the ball once it scores.
            var net = GameObject.CreatePrimitive(PrimitiveType.Cube);
            net.name = "Net";
            net.transform.SetParent(goal);
            net.transform.localPosition = new Vector3(0, GoalHeight / 2f, 1.1f);
            net.transform.localScale = new Vector3(GoalHalfWidth * 2f, GoalHeight, 0.1f);
            var netMat = CreateMaterial("Net", new Color(1f, 1f, 1f, 0.25f));
            net.GetComponent<MeshRenderer>().sharedMaterial = netMat;

            // Simple net side panels for a less "single flat wall" look.
            var netMatSide = netMat;
            CreateNetSidePanel(goal, "NetLeft", new Vector3(-GoalHalfWidth, GoalHeight / 2f, 0.55f), new Vector3(0.1f, GoalHeight, 1.1f), netMatSide);
            CreateNetSidePanel(goal, "NetRight", new Vector3(GoalHalfWidth, GoalHeight / 2f, 0.55f), new Vector3(0.1f, GoalHeight, 1.1f), netMatSide);
            CreateNetSidePanel(goal, "NetTop", new Vector3(0, GoalHeight, 0.55f), new Vector3(GoalHalfWidth * 2f, 0.1f, 1.1f), netMatSide);

            // Miss zones: wide of either post, and above the crossbar.
            CreateMissZone(goal, "MissLeft", new Vector3(-GoalHalfWidth - 2.5f, 1.5f, 0f), new Vector3(5f, 4f, 1f));
            CreateMissZone(goal, "MissRight", new Vector3(GoalHalfWidth + 2.5f, 1.5f, 0f), new Vector3(5f, 4f, 1f));
            CreateMissZone(goal, "MissTop", new Vector3(0f, GoalHeight + 2f, 0f), new Vector3(GoalHalfWidth * 2f + 10f, 4f, 1f));

            // Goalkeeper dive anchors.
            refs.goalkeeperHome = CreateMarker(goal, "GK_Home", new Vector3(0, 0, -0.6f));
            refs.center = CreateMarker(goal, "GK_Center", new Vector3(0, 0.1f, -0.4f));
            refs.left = CreateMarker(goal, "GK_Left", new Vector3(-2.6f, 0.2f, -0.3f));
            refs.right = CreateMarker(goal, "GK_Right", new Vector3(2.6f, 0.2f, -0.3f));
            refs.highLeft = CreateMarker(goal, "GK_HighLeft", new Vector3(-2.3f, 1.8f, -0.3f));
            refs.highRight = CreateMarker(goal, "GK_HighRight", new Vector3(2.3f, 1.8f, -0.3f));

            // 3x3 target markers used by the touch target-selection UI.
            float[] xs = { -2.3f, 0f, 2.3f };
            float[] ys = { 2.0f, 1.2f, 0.4f };
            TargetArea[] order =
            {
                TargetArea.TopLeft, TargetArea.TopCenter, TargetArea.TopRight,
                TargetArea.MiddleLeft, TargetArea.MiddleCenter, TargetArea.MiddleRight,
                TargetArea.BottomLeft, TargetArea.BottomCenter, TargetArea.BottomRight
            };
            int idx = 0;
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    var marker = CreateMarker(goal, "Target_" + order[idx], new Vector3(xs[col], ys[row], -0.2f));
                    refs.targetMarkers[idx] = marker;
                    idx++;
                }
            }

            return refs;
        }

        private static void CreateNetSidePanel(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = name;
            panel.transform.SetParent(parent);
            panel.transform.localPosition = localPos;
            panel.transform.localScale = size;
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreatePost(Transform parent, string name, Vector3 localPos, Material mat, PhysicsMaterial bouncy)
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = name;
            post.transform.SetParent(parent);
            post.transform.localPosition = localPos;
            post.transform.localScale = new Vector3(0.06f, GoalHeight / 2f, 0.06f);
            post.tag = "Post";
            post.GetComponent<MeshRenderer>().sharedMaterial = mat;
            post.GetComponent<Collider>().sharedMaterial = bouncy;
        }

        private static void CreateMissZone(Transform parent, string name, Vector3 localPos, Vector3 size)
        {
            var zone = new GameObject(name);
            zone.transform.SetParent(parent);
            zone.transform.localPosition = localPos;
            zone.tag = "MissZone";
            var col = zone.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
        }

        private static Transform CreateMarker(Transform parent, string name, Vector3 localPos)
        {
            var marker = new GameObject(name);
            marker.transform.SetParent(parent);
            marker.transform.localPosition = localPos;
            return marker.transform;
        }

        // ---------------------------------------------------------------
        // Floodlights
        // ---------------------------------------------------------------
        private static void BuildFloodlights(Transform parent)
        {
            Vector3[] positions =
            {
                new Vector3(-13, 16, -6), new Vector3(13, 16, -6),
                new Vector3(-13, 16, 18), new Vector3(13, 16, 18),
                new Vector3(-13, 16, 6), new Vector3(13, 16, 6)
            };
            var rig = new GameObject("Floodlights").transform;
            rig.SetParent(parent);
            var poleMat = CreateMaterial("FloodlightPole", new Color(0.18f, 0.18f, 0.2f));

            foreach (var pos in positions)
            {
                var towerGo = new GameObject("FloodlightTower");
                towerGo.transform.SetParent(rig);
                towerGo.transform.position = new Vector3(pos.x, 0, pos.z);

                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "Pole";
                pole.transform.SetParent(towerGo.transform);
                pole.transform.localPosition = new Vector3(0, pos.y / 2f, 0);
                pole.transform.localScale = new Vector3(0.25f, pos.y / 2f, 0.25f);
                pole.GetComponent<MeshRenderer>().sharedMaterial = poleMat;

                var rig2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rig2.name = "LightRig";
                rig2.transform.SetParent(towerGo.transform);
                rig2.transform.localPosition = new Vector3(0, pos.y, 0);
                rig2.transform.localScale = new Vector3(2.2f, 1.4f, 0.3f);
                rig2.GetComponent<MeshRenderer>().sharedMaterial = poleMat;
                Object.DestroyImmediate(rig2.GetComponent<Collider>());

                var lightGo = new GameObject("Floodlight");
                lightGo.transform.SetParent(towerGo.transform);
                lightGo.transform.localPosition = new Vector3(0, pos.y, 0);
                lightGo.transform.LookAt(new Vector3(pos.x * -0.3f, 0, 6f));
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Spot;
                light.intensity = 6.5f;
                light.range = 55f;
                light.spotAngle = 65f;
                light.color = new Color(1f, 0.97f, 0.88f);
                light.shadows = LightShadows.Soft;
            }

            // Soft directional fill so placeholder characters aren't pitch black
            // in the gaps between spotlight cones.
            var sunGo = new GameObject("StadiumFillLight");
            sunGo.transform.SetParent(parent);
            sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.55f;
            sun.color = new Color(0.75f, 0.8f, 1f);
            sun.shadows = LightShadows.Soft;
        }

        // ---------------------------------------------------------------
        // Stands + crowd
        // ---------------------------------------------------------------
        private static Mesh BuildSpectatorMesh()
        {
            var torsoGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            var headGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            var combine = new CombineInstance[2];
            combine[0].mesh = torsoGo.GetComponent<MeshFilter>().sharedMesh;
            combine[0].transform = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.8f, 0.8f, 0.8f));
            combine[1].mesh = headGo.GetComponent<MeshFilter>().sharedMesh;
            combine[1].transform = Matrix4x4.TRS(new Vector3(0, 1.05f, 0), Quaternion.identity, Vector3.one * 0.55f);

            var mesh = new Mesh { name = "SpectatorMesh" };
            mesh.CombineMeshes(combine, true, true);

            Object.DestroyImmediate(torsoGo);
            Object.DestroyImmediate(headGo);
            return mesh;
        }

        private static GameObject BuildTieredStand(Transform parent, string name, Vector3 origin, int tiers, float tierWidth, float tierDepth, float tierHeight, Material material)
        {
            var stand = new GameObject(name);
            stand.transform.SetParent(parent);
            for (int i = 0; i < tiers; i++)
            {
                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = "Tier" + i;
                step.transform.SetParent(stand.transform);
                step.transform.position = origin + new Vector3(0, (i + 0.5f) * tierHeight, i * tierDepth);
                step.transform.localScale = new Vector3(tierWidth, tierHeight, tierDepth);
                step.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            return stand;
        }

        private static void BuildStandsAndCrowd(Transform parent)
        {
            var standsRoot = new GameObject("Stands").transform;
            standsRoot.SetParent(parent);
            var crowdRoot = new GameObject("Crowd").transform;
            crowdRoot.SetParent(parent);

            var concreteMat = CreateMaterial("StandConcrete", new Color(0.3f, 0.31f, 0.34f));
            var spectatorMesh = BuildSpectatorMesh();

            Color[] goalEndColors =
            {
                new Color(0.68f, 0.08f, 0.1f),
                new Color(0.06f, 0.12f, 0.45f),
                new Color(0.9f, 0.9f, 0.88f),
                new Color(0.85f, 0.65f, 0.1f),
                new Color(0.1f, 0.4f, 0.25f),
                new Color(0.32f, 0.1f, 0.48f)
            };

            // Behind-goal stand: 6 color-blocked sections tiled across the width, rising away from the pitch.
            BuildTieredStand(standsRoot, "Stand_BehindGoal", new Vector3(0, 0, GoalZ + 2.2f), 10, 44f, 0.9f, 0.45f, concreteMat);
            BuildCrowdBlocks(crowdRoot, spectatorMesh, goalEndColors, new Vector3(0, 1f, GoalZ + 3f), rows: 10, blockColumns: 13, blocks: 6, rowDepth: 0.85f);
            BuildStandRoof(standsRoot, "Roof_BehindGoal", new Vector3(0, 4.9f, 17.5f), 50f, 10f, -8f);

            // Behind-shooter stand: 2 color blocks, smaller.
            Color[] shooterEndColors = { new Color(0.06f, 0.12f, 0.45f), new Color(0.68f, 0.08f, 0.1f) };
            BuildTieredStand(standsRoot, "Stand_BehindShooter", new Vector3(0, 0, -7.5f), 7, 24f, -0.8f, 0.4f, concreteMat);
            BuildCrowdBlocks(crowdRoot, spectatorMesh, shooterEndColors, new Vector3(0, 1f, -8.2f), rows: 7, blockColumns: 20, blocks: 2, rowDepth: -0.75f);
            BuildStandRoof(standsRoot, "Roof_BehindShooter", new Vector3(0, 3.3f, -10.3f), 26f, 7f, 8f);
        }

        private static void BuildStandRoof(Transform parent, string name, Vector3 center, float width, float depth, float tiltDegrees)
        {
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = name;
            roof.transform.SetParent(parent);
            roof.transform.position = center;
            roof.transform.rotation = Quaternion.Euler(tiltDegrees, 0, 0);
            roof.transform.localScale = new Vector3(width, 0.25f, depth);
            Object.DestroyImmediate(roof.GetComponent<Collider>());
            roof.GetComponent<MeshRenderer>().sharedMaterial = CreateMaterial("RoofMetal_" + name, new Color(0.08f, 0.09f, 0.11f));
        }

        private static void BuildCrowdBlocks(Transform parent, Mesh mesh, Color[] colors, Vector3 originCenter, int rows, int blockColumns, int blocks, float rowDepth)
        {
            float blockWidth = blockColumns * 0.55f;
            float totalWidth = blockWidth * blocks;
            float startX = -totalWidth / 2f + blockWidth / 2f;

            for (int i = 0; i < blocks; i++)
            {
                var mat = CreateMaterial("Crowd_" + i, colors[i % colors.Length]);
                mat.enableInstancing = true;

                var blockGo = new GameObject("CrowdBlock_" + i);
                blockGo.transform.SetParent(parent);
                var cm = blockGo.AddComponent<CrowdManager>();
                cm.spectatorMesh = mesh;
                cm.spectatorMaterial = mat;
                cm.origin = originCenter + new Vector3(startX + i * blockWidth, 0, 0);
                cm.rows = rows;
                cm.columns = blockColumns;
                cm.rowDepth = rowDepth;
            }
        }

        // ---------------------------------------------------------------
        // Perimeter advertising boards / barriers
        // ---------------------------------------------------------------
        private static void BuildPerimeterBoards(Transform parent)
        {
            var boards = new GameObject("AdvertisingBoards").transform;
            boards.SetParent(parent);

            var green = CreateMaterial("Board_Green", new Color(0.05f, 0.55f, 0.25f));
            var gold = CreateMaterial("Board_Gold", new Color(0.75f, 0.58f, 0.08f));
            Material[] palette = { green, gold };

            BuildBoardStrip(boards, "Boards_Behind", new Vector3(0, 0.55f, GoalZ + 1.4f), Vector3.right, 44f, palette);
            BuildBoardStrip(boards, "Boards_Left", new Vector3(-24f, 0.55f, 5f), Vector3.forward, 26f, palette);
            BuildBoardStrip(boards, "Boards_Right", new Vector3(24f, 0.55f, 5f), Vector3.forward, 26f, palette);
            BuildBoardStrip(boards, "Boards_ShooterEnd", new Vector3(0, 0.55f, -6.5f), Vector3.right, 28f, palette);
        }

        private static void BuildBoardStrip(Transform parent, string name, Vector3 center, Vector3 axis, float totalLength, Material[] palette)
        {
            var strip = new GameObject(name);
            strip.transform.SetParent(parent);

            const float segmentLength = 3.2f;
            const float gap = 0.15f;
            int count = Mathf.Max(1, Mathf.FloorToInt(totalLength / (segmentLength + gap)));
            float usedLength = count * (segmentLength + gap) - gap;
            Vector3 start = center - axis * (usedLength / 2f) + axis * (segmentLength / 2f);

            bool alongX = Mathf.Abs(axis.x) > Mathf.Abs(axis.z);

            for (int i = 0; i < count; i++)
            {
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.name = "Board_" + i;
                board.transform.SetParent(strip.transform);
                board.transform.position = start + axis * (i * (segmentLength + gap));
                board.transform.localScale = alongX
                    ? new Vector3(segmentLength, 1.1f, 0.12f)
                    : new Vector3(0.12f, 1.1f, segmentLength);
                Object.DestroyImmediate(board.GetComponent<Collider>());
                board.GetComponent<MeshRenderer>().sharedMaterial = palette[i % palette.Length];
            }
        }

        // ---------------------------------------------------------------
        // Characters
        //
        // NOTE: these are still code-built placeholder "kit mannequins", not real
        // rigged 3D football players -- this environment cannot author actual
        // character models or motion-captured animation clips. Each character is
        // split into a logic root (gameplay script + collider + Rigidbody, moved
        // directly by ShooterController/GoalkeeperAI) and a child "Visual_*"
        // object holding the mesh + an Animator wired to a generated Animator
        // Controller whose states/triggers already match the exact names those
        // scripts call (Run/Kick/Celebrate/Disappointed, DiveLeft/DiveRight/
        // DiveCenter/Ready/Recover). To finish Priority 1 for real: import a
        // rigged Humanoid FBX + animation clips, delete the "Visual_*" child,
        // parent your model there instead, drop your clips onto the matching
        // states inside Assets/Generated/Animators/*.controller, and re-point
        // ShooterController.animator / GoalkeeperAI.animator at the new model's
        // Animator component.
        // ---------------------------------------------------------------
        private static AnimatorController GetOrCreateAnimatorController(string name, string defaultState, string[] triggerStates)
        {
            EnsureFolder("Assets/Generated/Animators");
            string path = $"Assets/Generated/Animators/{name}.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) return existing;

            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var stateMachine = controller.layers[0].stateMachine;
            var defState = stateMachine.AddState(defaultState);
            stateMachine.defaultState = defState;

            foreach (var stateName in triggerStates)
            {
                var state = stateMachine.AddState(stateName);
                controller.AddParameter(stateName, AnimatorControllerParameterType.Trigger);
                var transition = stateMachine.AddAnyStateTransition(state);
                transition.AddCondition(AnimatorConditionMode.If, 0, stateName);
                transition.hasExitTime = false;
                transition.duration = 0.1f;
            }
            return controller;
        }

        // Builds one combined mesh (5 submeshes: shirt, skin, shorts, socks, boots)
        // from primitives in roughly human proportions, feet at local y = 0.
        private static Mesh BuildKitMesh()
        {
            GameObject MakePart(PrimitiveType type, Vector3 pos, Vector3 scale)
            {
                var go = GameObject.CreatePrimitive(type);
                go.transform.position = pos;
                go.transform.localScale = scale;
                return go;
            }

            Mesh CombineGroup(params GameObject[] parts)
            {
                var combine = new CombineInstance[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                {
                    combine[i].mesh = parts[i].GetComponent<MeshFilter>().sharedMesh;
                    combine[i].transform = parts[i].transform.localToWorldMatrix;
                }
                var m = new Mesh();
                m.CombineMeshes(combine, true, true);
                foreach (var p in parts) Object.DestroyImmediate(p);
                return m;
            }

            var head = MakePart(PrimitiveType.Sphere, new Vector3(0, 1.72f, 0), Vector3.one * 0.26f);
            var torso = MakePart(PrimitiveType.Capsule, new Vector3(0, 1.38f, 0), new Vector3(0.42f, 0.28f, 0.3f));
            var armL = MakePart(PrimitiveType.Capsule, new Vector3(-0.32f, 1.35f, 0), new Vector3(0.14f, 0.22f, 0.14f));
            var armR = MakePart(PrimitiveType.Capsule, new Vector3(0.32f, 1.35f, 0), new Vector3(0.14f, 0.22f, 0.14f));
            var shortsBand = MakePart(PrimitiveType.Cube, new Vector3(0, 1.05f, 0), new Vector3(0.46f, 0.22f, 0.3f));
            var legL = MakePart(PrimitiveType.Cylinder, new Vector3(-0.14f, 0.55f, 0), new Vector3(0.14f, 0.42f, 0.14f));
            var legR = MakePart(PrimitiveType.Cylinder, new Vector3(0.14f, 0.55f, 0), new Vector3(0.14f, 0.42f, 0.14f));
            var bootL = MakePart(PrimitiveType.Cube, new Vector3(-0.14f, 0.07f, 0.05f), new Vector3(0.18f, 0.12f, 0.32f));
            var bootR = MakePart(PrimitiveType.Cube, new Vector3(0.14f, 0.07f, 0.05f), new Vector3(0.18f, 0.12f, 0.32f));

            Mesh shirtMesh = CombineGroup(torso, armL, armR);
            Mesh skinMesh = CombineGroup(head);
            Mesh shortsMesh = CombineGroup(shortsBand);
            Mesh socksMesh = CombineGroup(legL, legR);
            Mesh bootsMesh = CombineGroup(bootL, bootR);

            var final = new[]
            {
                new CombineInstance { mesh = shirtMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = skinMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = shortsMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = socksMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = bootsMesh, transform = Matrix4x4.identity }
            };
            var result = new Mesh { name = "KitMesh" };
            result.CombineMeshes(final, false, true);

            Object.DestroyImmediate(shirtMesh);
            Object.DestroyImmediate(skinMesh);
            Object.DestroyImmediate(shortsMesh);
            Object.DestroyImmediate(socksMesh);
            Object.DestroyImmediate(bootsMesh);
            return result;
        }

        private static Animator BuildCharacterVisual(Transform parent, string name, Color shirt, Color shorts, Color socks, Color boots, Color skin, AnimatorController animCtrl)
        {
            var mesh = BuildKitMesh();
            var go = new GameObject("Visual_" + name);
            go.transform.SetParent(parent);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[]
            {
                CreateMaterial(name + "_Shirt", shirt),
                CreateMaterial(name + "_Skin", skin),
                CreateMaterial(name + "_Shorts", shorts),
                CreateMaterial(name + "_Socks", socks),
                CreateMaterial(name + "_Boots", boots)
            };
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = animCtrl;
            // ShooterController/GoalkeeperAI move this character's logic root directly via
            // coroutine-lerped transforms; root motion from an imported clip would fight that
            // and desync the visual from gameplay position, so it stays off by default.
            animator.applyRootMotion = false;

            // Visible reminder in the Hierarchy that this is not a final asset.
            var note = new GameObject("PLACEHOLDER_ReplaceWithRealRiggedModel");
            note.transform.SetParent(go.transform);

            return animator;
        }

        private static ShooterController BuildShooter(Transform parent)
        {
            var shooterGo = new GameObject("Shooter");
            shooterGo.transform.SetParent(parent);
            shooterGo.transform.position = new Vector3(0, 0f, -3f);

            var col = shooterGo.AddComponent<CapsuleCollider>();
            col.height = 1.8f;
            col.radius = 0.3f;
            col.center = new Vector3(0, 0.9f, 0);

            var animCtrl = GetOrCreateAnimatorController("ShooterAnimator", "Idle", new[] { "Run", "Kick", "Celebrate", "Disappointed" });
            var animator = BuildCharacterVisual(shooterGo.transform, "Shooter",
                shirt: new Color(0.08f, 0.1f, 0.55f), shorts: Color.white, socks: new Color(0.08f, 0.1f, 0.55f),
                boots: new Color(0.05f, 0.05f, 0.05f), skin: new Color(0.75f, 0.55f, 0.4f), animCtrl: animCtrl);

            var idleStart = CreateMarker(shooterGo.transform.parent, "Shooter_IdleStart", new Vector3(0, 0f, -3f));
            var ballRest = CreateMarker(shooterGo.transform.parent, "Shooter_BallRest", new Vector3(0, 0f, -0.6f));

            var controller = shooterGo.AddComponent<ShooterController>();
            controller.idleStartPoint = idleStart;
            controller.ballRestPoint = ballRest;
            controller.animator = animator;
            return controller;
        }

        private static GoalkeeperAI BuildGoalkeeper(Transform parent, GoalRefs goalRefs)
        {
            var gkGo = new GameObject("Goalkeeper");
            gkGo.transform.SetParent(parent);
            gkGo.transform.position = new Vector3(0, 0f, GoalZ - 0.6f);
            gkGo.tag = "Goalkeeper";

            var col = gkGo.AddComponent<CapsuleCollider>();
            col.height = 1.8f;
            col.radius = 0.32f;
            col.center = new Vector3(0, 0.9f, 0);

            var rb = gkGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var animCtrl = GetOrCreateAnimatorController("GoalkeeperAnimator", "Ready", new[] { "DiveLeft", "DiveRight", "DiveCenter", "Recover" });
            var animator = BuildCharacterVisual(gkGo.transform, "Goalkeeper",
                shirt: new Color(0.85f, 0.75f, 0.05f), shorts: new Color(0.08f, 0.08f, 0.08f), socks: new Color(0.85f, 0.75f, 0.05f),
                boots: new Color(0.05f, 0.05f, 0.05f), skin: new Color(0.75f, 0.55f, 0.4f), animCtrl: animCtrl);

            var ai = gkGo.AddComponent<GoalkeeperAI>();
            ai.animator = animator;
            ai.centerPoint = OffsetMarker(gkGo.transform, goalRefs.center, "GK_Center_World");
            ai.leftPoint = OffsetMarker(gkGo.transform, goalRefs.left, "GK_Left_World");
            ai.rightPoint = OffsetMarker(gkGo.transform, goalRefs.right, "GK_Right_World");
            ai.highLeftPoint = OffsetMarker(gkGo.transform, goalRefs.highLeft, "GK_HighLeft_World");
            ai.highRightPoint = OffsetMarker(gkGo.transform, goalRefs.highRight, "GK_HighRight_World");

            return ai;
        }

        private static Transform OffsetMarker(Transform parentForNewMarker, Transform goalLocalMarker, string name)
        {
            var marker = new GameObject(name);
            marker.transform.position = goalLocalMarker.position;
            return marker.transform;
        }

        private static BallController BuildBall(Transform parent)
        {
            var ballGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballGo.name = "Ball";
            ballGo.transform.SetParent(parent);
            ballGo.transform.position = new Vector3(0, 0.11f, 0f);
            ballGo.transform.localScale = Vector3.one * 0.22f;
            ballGo.GetComponent<MeshRenderer>().sharedMaterial = CreateMaterial("Ball", Color.white);

            var ballPhysics = new PhysicsMaterial("BallPhysics") { bounciness = 0.35f, dynamicFriction = 0.4f, staticFriction = 0.4f };
            ballGo.GetComponent<Collider>().sharedMaterial = ballPhysics;

            var rb = ballGo.AddComponent<Rigidbody>();
            rb.mass = 0.43f;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.2f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            return ballGo.AddComponent<BallController>();
        }

        // ---------------------------------------------------------------
        // Cameras
        // ---------------------------------------------------------------
        private static CameraController BuildCameras(Transform parent, ShooterController shooter, GoalRefs goalRefs)
        {
            var camGo = new GameObject("Main Camera");
            camGo.transform.SetParent(parent);
            var cam = camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.03f, 0.07f);

            Transform MakeAnchor(string name, Vector3 pos, Vector3 lookAt)
            {
                var a = new GameObject(name);
                a.transform.SetParent(parent);
                a.transform.position = pos;
                a.transform.LookAt(lookAt);
                return a.transform;
            }

            var mainAnchor = MakeAnchor("Anchor_MainGameplay", new Vector3(0, 3.4f, -9f), new Vector3(0, 1.3f, GoalZ));
            var gkAnchor = MakeAnchor("Anchor_Goalkeeper", new Vector3(0, 2.4f, GoalZ + 1.5f), new Vector3(0, 1f, -3f));
            var goalReactionAnchor = MakeAnchor("Anchor_GoalReaction", new Vector3(2f, 1.3f, GoalZ - 3.5f), new Vector3(0, 1.2f, GoalZ));
            var replayBehindAnchor = MakeAnchor("Anchor_ReplayBehind", new Vector3(0, 1.4f, -5.5f), new Vector3(0, 1f, GoalZ));
            var replaySideAnchor = MakeAnchor("Anchor_ReplaySide", new Vector3(5f, 1.6f, 5f), new Vector3(0, 1f, GoalZ * 0.6f));
            var replayGkAnchor = MakeAnchor("Anchor_ReplayGoalkeeper", new Vector3(0, 2.2f, GoalZ + 2f), new Vector3(0, 1f, 0f));
            var menuOrbitPivot = MakeAnchor("Anchor_MenuOrbitPivot", new Vector3(0, 3.6f, 5f), new Vector3(0, 1.2f, GoalZ));

            var controller = camGo.AddComponent<CameraController>();
            controller.mainCamera = cam;
            controller.mainGameplayAnchor = mainAnchor;
            controller.goalkeeperAnchor = gkAnchor;
            controller.goalReactionAnchor = goalReactionAnchor;
            controller.replayBehindAnchor = replayBehindAnchor;
            controller.replaySideAnchor = replaySideAnchor;
            controller.replayGoalkeeperAnchor = replayGkAnchor;
            controller.menuOrbitPivot = menuOrbitPivot;
            controller.menuOrbitRadius = 20f;
            controller.menuOrbitHeight = 10f;
            controller.menuOrbitSpeed = 4f;

            cam.transform.position = mainAnchor.position;
            cam.transform.rotation = mainAnchor.rotation;

            return controller;
        }

        // ---------------------------------------------------------------
        // UI
        // ---------------------------------------------------------------
        private class UIRefs
        {
            public UIManager uiManager;
            public MenuController menuController;
            public SettingsController settingsController;
            public TargetSelection targetSelection;
            public PowerMeter powerMeter;
        }

        private static readonly Color PanelTint = new Color(0.04f, 0.06f, 0.1f, 0.62f);
        private static readonly Color ButtonTint = new Color(0.07f, 0.1f, 0.16f, 0.88f);
        private static readonly Color PrimaryButtonTint = new Color(0.1f, 0.82f, 0.4f, 0.96f);
        private static readonly Color AccentGreen = new Color(0.15f, 0.95f, 0.45f);
        private static readonly Color AccentGold = new Color(0.95f, 0.78f, 0.25f);

        private static UIRefs BuildUI(Transform parent, GoalRefs goalRefs)
        {
            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(parent);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.transform.SetParent(parent);
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();

            Transform canvasT = canvasGo.transform;

            // ---------------- Main Menu ----------------
            var mainMenu = CreatePanel(canvasT, "MainMenuPanel", PanelTint, new Vector2(640, 780));
            var title = CreateText(mainMenu, "Title", "FANORA", 72, new Vector2(0, 290), new Vector2(560, 100), TextAnchor.MiddleCenter, AccentGreen);
            title.fontStyle = FontStyle.Bold;
            var subtitle = CreateText(mainMenu, "Subtitle", "PENALTY SHOOTOUT", 30, new Vector2(0, 235), new Vector2(560, 50), TextAnchor.MiddleCenter, AccentGold);
            subtitle.fontStyle = FontStyle.Bold;
            var playBtn = CreateButton(mainMenu, "PlayButton", "PLAY", new Vector2(0, 70), new Vector2(380, 92), primary: true);
            var howToBtn = CreateButton(mainMenu, "HowToPlayButton", "HOW TO PLAY", new Vector2(0, -40), new Vector2(380, 80));
            var settingsBtn = CreateButton(mainMenu, "SettingsButton", "SETTINGS", new Vector2(0, -140), new Vector2(380, 80));
            var exitBtn = CreateButton(mainMenu, "ExitButton", "EXIT", new Vector2(0, -240), new Vector2(380, 80));

            // ---------------- How To Play ----------------
            var howToPlay = CreatePanel(canvasT, "HowToPlayPanel", PanelTint, new Vector2(1200, 580));
            howToPlay.SetActive(false);
            CreateText(howToPlay, "HowToTitle", "HOW TO PLAY", 40, new Vector2(0, 220), new Vector2(600, 70), TextAnchor.MiddleCenter, AccentGold);
            CreateText(howToPlay, "Instructions",
                "Tap a zone on the goal to aim.\nHold the power button and release to shoot.\nScore as many of 5 penalties as you can!",
                32, new Vector2(0, 40), new Vector2(1050, 300), TextAnchor.MiddleCenter, Color.white);
            var backFromHowTo = CreateButton(howToPlay, "BackButton", "BACK", new Vector2(0, -230), new Vector2(300, 80));

            // ---------------- Settings ----------------
            var settings = CreatePanel(canvasT, "SettingsPanel", PanelTint, new Vector2(760, 760));
            settings.SetActive(false);
            CreateText(settings, "SettingsTitle", "SETTINGS", 44, new Vector2(0, 310), new Vector2(600, 90), TextAnchor.MiddleCenter, AccentGold);
            CreateText(settings, "DifficultyLabel", "Difficulty", 26, new Vector2(-250, 170), new Vector2(260, 60), TextAnchor.MiddleLeft, Color.white);
            var difficultyDropdown = CreateDropdown(settings, "DifficultyDropdown", new Vector2(130, 170), new Vector2(300, 60),
                new[] { "Easy", "Medium", "Hard", "Professional" });
            CreateText(settings, "GraphicsLabel", "Graphics", 26, new Vector2(-250, 90), new Vector2(260, 60), TextAnchor.MiddleLeft, Color.white);
            var graphicsDropdown = CreateDropdown(settings, "GraphicsDropdown", new Vector2(130, 90), new Vector2(300, 60),
                new[] { "Low", "Medium", "High" });
            CreateText(settings, "MasterVolumeLabel", "Master Volume", 26, new Vector2(-250, 10), new Vector2(260, 60), TextAnchor.MiddleLeft, Color.white);
            var masterSlider = CreateSlider(settings, "MasterVolumeSlider", new Vector2(130, 10), new Vector2(300, 40));
            CreateText(settings, "SfxVolumeLabel", "SFX Volume", 26, new Vector2(-250, -70), new Vector2(260, 60), TextAnchor.MiddleLeft, Color.white);
            var sfxSlider = CreateSlider(settings, "SfxVolumeSlider", new Vector2(130, -70), new Vector2(300, 40));
            var backFromSettings = CreateButton(settings, "BackButton", "BACK", new Vector2(0, -320), new Vector2(300, 80));

            // ---------------- HUD ----------------
            var hud = CreatePanel(canvasT, "HUDPanel", new Color(0, 0, 0, 0), Vector2.zero);
            hud.SetActive(false);
            var penaltyCounterText = CreateText(hud, "PenaltyCounter", "Penalty 1/5", 36, new Vector2(-760, 480), new Vector2(400, 60), TextAnchor.UpperLeft, Color.white);
            var scoreText = CreateText(hud, "ScoreText", "Score 0", 36, new Vector2(760, 480), new Vector2(300, 60), TextAnchor.UpperRight, AccentGold);
            var targetText = CreateText(hud, "SelectedTargetText", "Target: -", 28, new Vector2(0, 430), new Vector2(500, 50), TextAnchor.MiddleCenter, Color.white);

            var pipsRow = new GameObject("PenaltyPips");
            pipsRow.transform.SetParent(hud.transform, false);
            var pipsRect = pipsRow.AddComponent<RectTransform>();
            pipsRect.anchoredPosition = new Vector2(0, 390);
            pipsRect.sizeDelta = new Vector2(300, 40);
            Image[] pips = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var pip = CreateImage(pipsRow.transform, "Pip" + i, new Vector2(-120 + i * 60, 0), new Vector2(30, 30), Color.gray);
                pips[i] = pip;
            }

            // Target selection grid (overlays the goal area).
            var targetGrid = new GameObject("TargetGrid");
            targetGrid.transform.SetParent(hud.transform, false);
            var gridRect = targetGrid.AddComponent<RectTransform>();
            gridRect.anchoredPosition = new Vector2(0, 100);
            gridRect.sizeDelta = new Vector2(480, 320);

            var zones = new TargetSelection.TargetZone[9];
            TargetArea[] order =
            {
                TargetArea.TopLeft, TargetArea.TopCenter, TargetArea.TopRight,
                TargetArea.MiddleLeft, TargetArea.MiddleCenter, TargetArea.MiddleRight,
                TargetArea.BottomLeft, TargetArea.BottomCenter, TargetArea.BottomRight
            };
            int zi = 0;
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    Vector2 pos = new Vector2(-160 + col * 160, 100 - row * 100);
                    var zoneBtn = CreateButton(targetGrid, "Zone_" + order[zi], "", pos, new Vector2(150, 90));
                    var zoneAccentBar = zoneBtn.transform.Find("AccentBar");
                    if (zoneAccentBar != null) zoneAccentBar.gameObject.SetActive(false);
                    var img = zoneBtn.GetComponent<Image>();
                    img.sprite = null;
                    img.type = Image.Type.Simple;
                    img.color = new Color(0.1f, 1f, 0.4f, 0.1f);
                    var highlight = CreateImage(zoneBtn.transform, "Highlight", Vector2.zero, new Vector2(150, 90), new Color(0.1f, 1f, 0.4f, 0.55f));
                    highlight.raycastTarget = false;
                    highlight.gameObject.SetActive(true);

                    zones[zi] = new TargetSelection.TargetZone
                    {
                        area = order[zi],
                        button = zoneBtn.GetComponent<Button>(),
                        highlight = highlight,
                        worldMarker = goalRefs.targetMarkers[zi]
                    };
                    zi++;
                }
            }
            var targetSelection = hud.AddComponent<TargetSelection>();
            targetSelection.zones = zones;

            // Power meter + shoot button.
            var powerBarBg = CreateImage(hud.transform, "PowerBarBackground", new Vector2(0, -330), new Vector2(500, 50), new Color(1, 1, 1, 0.15f));
            var powerFill = CreateImage(hud.transform, "PowerBarFill", new Vector2(0, -330), new Vector2(500, 50), AccentGreen);
            powerFill.type = Image.Type.Filled;
            powerFill.fillMethod = Image.FillMethod.Horizontal;
            powerFill.fillAmount = 0f;
            var powerSlider = powerBarBg.gameObject.AddComponent<Slider>();
            powerSlider.interactable = false;
            powerSlider.transition = Selectable.Transition.None;

            var shootBtnGo = CreateButton(hud, "ShootButton", "HOLD TO CHARGE, RELEASE TO SHOOT", new Vector2(0, -420), new Vector2(520, 100), primary: true);
            Object.DestroyImmediate(shootBtnGo.GetComponent<Button>());
            var powerMeter = shootBtnGo.AddComponent<PowerMeter>();
            powerMeter.fillImage = powerFill;

            var pauseBtn = CreateButton(hud, "PauseButton", "II", new Vector2(850, 480), new Vector2(80, 80));

            // ---------------- Result ----------------
            var result = CreatePanel(canvasT, "ResultPanel", PanelTint, new Vector2(760, 440));
            result.SetActive(false);
            var resultText = CreateText(result, "ResultText", "GOAL!", 90, new Vector2(0, 120), new Vector2(700, 150), TextAnchor.MiddleCenter, AccentGreen);
            var replayBtn = CreateButton(result, "ReplayButton", "REPLAY", new Vector2(-180, -130), new Vector2(300, 90));
            var continueBtn = CreateButton(result, "ContinueButton", "CONTINUE", new Vector2(180, -130), new Vector2(300, 90), primary: true);

            // ---------------- Final Results ----------------
            var finalResults = CreatePanel(canvasT, "FinalResultsPanel", PanelTint, new Vector2(780, 680));
            finalResults.SetActive(false);
            CreateText(finalResults, "FinalTitle", "MATCH RESULTS", 52, new Vector2(0, 280), new Vector2(700, 100), TextAnchor.MiddleCenter, AccentGold);
            var finalGoals = CreateText(finalResults, "FinalGoals", "Goals: 0", 34, new Vector2(0, 170), new Vector2(500, 60), TextAnchor.MiddleCenter, Color.white);
            var finalSaves = CreateText(finalResults, "FinalSaves", "Saved: 0", 34, new Vector2(0, 110), new Vector2(500, 60), TextAnchor.MiddleCenter, Color.white);
            var finalMisses = CreateText(finalResults, "FinalMisses", "Missed: 0", 34, new Vector2(0, 50), new Vector2(500, 60), TextAnchor.MiddleCenter, Color.white);
            var finalVerdict = CreateText(finalResults, "FinalVerdict", "", 42, new Vector2(0, -30), new Vector2(600, 70), TextAnchor.MiddleCenter, AccentGreen);
            var playAgainBtn = CreateButton(finalResults, "PlayAgainButton", "PLAY AGAIN", new Vector2(-180, -190), new Vector2(300, 90), primary: true);
            var mainMenuFromFinalBtn = CreateButton(finalResults, "MainMenuButton", "MAIN MENU", new Vector2(180, -190), new Vector2(300, 90));

            // ---------------- Pause ----------------
            var pause = CreatePanel(canvasT, "PausePanel", PanelTint, new Vector2(540, 540));
            pause.SetActive(false);
            CreateText(pause, "PauseTitle", "PAUSED", 52, new Vector2(0, 190), new Vector2(480, 90), TextAnchor.MiddleCenter, AccentGold);
            var resumeBtn = CreateButton(pause, "ResumeButton", "RESUME", new Vector2(0, 60), new Vector2(320, 80), primary: true);
            var restartBtn = CreateButton(pause, "RestartButton", "RESTART", new Vector2(0, -40), new Vector2(320, 80));
            var mainMenuFromPauseBtn = CreateButton(pause, "MainMenuButton", "MAIN MENU", new Vector2(0, -140), new Vector2(320, 80));

            // ---------------- Managers for UI ----------------
            var uiManagerGo = new GameObject("UIManager");
            uiManagerGo.transform.SetParent(parent);
            var uiManager = uiManagerGo.AddComponent<UIManager>();
            uiManager.mainMenuPanel = mainMenu;
            uiManager.howToPlayPanel = howToPlay;
            uiManager.settingsPanel = settings;
            uiManager.hudPanel = hud;
            uiManager.resultPanel = result;
            uiManager.finalResultsPanel = finalResults;
            uiManager.pausePanel = pause;
            uiManager.penaltyCounterText = penaltyCounterText;
            uiManager.scoreText = scoreText;
            uiManager.selectedTargetText = targetText;
            uiManager.penaltyPips = pips;
            uiManager.powerSlider = powerSlider;
            uiManager.resultText = resultText;
            uiManager.finalGoalsText = finalGoals;
            uiManager.finalSavesText = finalSaves;
            uiManager.finalMissesText = finalMisses;
            uiManager.finalVerdictText = finalVerdict;

            var menuController = uiManagerGo.AddComponent<MenuController>();
            menuController.playButton = playBtn.GetComponent<Button>();
            menuController.howToPlayButton = howToBtn.GetComponent<Button>();
            menuController.settingsButton = settingsBtn.GetComponent<Button>();
            menuController.exitButton = exitBtn.GetComponent<Button>();
            menuController.backFromHowToPlayButton = backFromHowTo.GetComponent<Button>();
            menuController.backFromSettingsButton = backFromSettings.GetComponent<Button>();
            menuController.pauseButton = pauseBtn.GetComponent<Button>();
            menuController.resumeButton = resumeBtn.GetComponent<Button>();
            menuController.restartButton = restartBtn.GetComponent<Button>();
            menuController.mainMenuFromPauseButton = mainMenuFromPauseBtn.GetComponent<Button>();
            menuController.replayButton = replayBtn.GetComponent<Button>();
            menuController.continueButton = continueBtn.GetComponent<Button>();
            menuController.playAgainButton = playAgainBtn.GetComponent<Button>();
            menuController.mainMenuFromFinalButton = mainMenuFromFinalBtn.GetComponent<Button>();

            var settingsController = uiManagerGo.AddComponent<SettingsController>();
            settingsController.difficultyDropdown = difficultyDropdown;
            settingsController.graphicsDropdown = graphicsDropdown;
            settingsController.masterVolumeSlider = masterSlider;
            settingsController.sfxVolumeSlider = sfxSlider;

            return new UIRefs
            {
                uiManager = uiManager,
                menuController = menuController,
                settingsController = settingsController,
                targetSelection = targetSelection,
                powerMeter = powerMeter
            };
        }

        private static GameObject CreatePanel(Transform parent, string name, Color bg, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();

            if (size == Vector2.zero)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                img.color = bg;
                img.raycastTarget = false;
            }
            else
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = size;
                img.sprite = GenerateRoundedSprite();
                img.type = Image.Type.Sliced;
                img.color = bg;
            }
            return go;
        }

        private static Text CreateText(GameObject parent, string name, string content, int fontSize, Vector2 pos, Vector2 size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var text = go.AddComponent<Text>();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = anchor;
            text.color = color;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            shadow.effectDistance = new Vector2(2f, -2f);

            return text;
        }

        private static GameObject CreateButton(GameObject parent, string name, string label, Vector2 pos, Vector2 size, bool primary = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = GenerateRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = primary ? PrimaryButtonTint : ButtonTint;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = primary ? new Color(0.2f, 0.95f, 0.5f) : new Color(0.16f, 0.2f, 0.28f);
            colors.pressedColor = primary ? new Color(0.08f, 0.6f, 0.3f) : new Color(0.03f, 0.04f, 0.07f);
            btn.colors = colors;
            go.AddComponent<ButtonHoverEffect>();

            if (!primary)
            {
                var accentBar = CreateImage(go.transform, "AccentBar", new Vector2(0, -size.y / 2f + 4f), new Vector2(size.x * 0.4f, 3f), AccentGreen);
                accentBar.raycastTarget = false;
            }

            if (!string.IsNullOrEmpty(label))
            {
                var labelText = CreateText(go, "Label", label, 26, Vector2.zero, size, TextAnchor.MiddleCenter, primary ? new Color(0.03f, 0.08f, 0.05f) : Color.white);
                labelText.fontStyle = FontStyle.Bold;
            }
            return go;
        }

        private static Image CreateImage(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static Slider CreateSlider(GameObject parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var slider = go.AddComponent<Slider>();

            var bg = CreateImage(go.transform, "Background", Vector2.zero, size, new Color(1, 1, 1, 0.15f));
            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(go.transform, false);
            var fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchoredPosition = Vector2.zero;
            fillAreaRect.sizeDelta = size;
            var fill = CreateImage(fillArea.transform, "Fill", Vector2.zero, size, AccentGreen);

            slider.fillRect = fill.rectTransform;
            slider.targetGraphic = fill;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static Dropdown CreateDropdown(GameObject parent, string name, Vector2 pos, Vector2 size, string[] options)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = GenerateRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = ButtonTint;
            var dropdown = go.AddComponent<Dropdown>();

            var label = CreateText(go, "Label", options.Length > 0 ? options[0] : "", 24, Vector2.zero, size, TextAnchor.MiddleLeft, Color.white);
            dropdown.captionText = label;

            var template = CreatePanel(go.transform, "Template", new Color(0.08f, 0.1f, 0.14f, 0.98f), size);
            template.transform.SetParent(go.transform, false);
            var templateRect = template.GetComponent<RectTransform>();
            templateRect.anchoredPosition = new Vector2(0, -size.y);
            templateRect.sizeDelta = new Vector2(size.x, 150);
            template.SetActive(false);

            var itemGo = new GameObject("Item");
            itemGo.transform.SetParent(template.transform, false);
            var itemRect = itemGo.AddComponent<RectTransform>();
            itemRect.sizeDelta = new Vector2(size.x, 30);
            var itemToggle = itemGo.AddComponent<Toggle>();
            var itemLabel = CreateText(itemGo, "Item Label", "Option", 22, Vector2.zero, new Vector2(size.x, 30), TextAnchor.MiddleLeft, Color.white);

            dropdown.template = templateRect;
            dropdown.itemText = itemLabel;

            dropdown.options.Clear();
            foreach (var option in options)
            {
                dropdown.options.Add(new Dropdown.OptionData(option));
            }
            dropdown.RefreshShownValue();

            return dropdown;
        }

        // ---------------------------------------------------------------
        // Managers
        // ---------------------------------------------------------------
        private static void BuildManagers(Transform parent, ShooterController shooter, GoalkeeperAI goalkeeper, BallController ball,
            CameraController cameraController, UIRefs uiRefs, GoalRefs goalRefs)
        {
            var managersGo = new GameObject("_Managers");
            managersGo.transform.SetParent(parent);

            var scoreManager = managersGo.AddComponent<ScoreManager>();
            var settingsManager = managersGo.AddComponent<SettingsManager>();

            var audioGo = new GameObject("AudioManager");
            audioGo.transform.SetParent(managersGo.transform);
            var audioManager = audioGo.AddComponent<AudioManager>();
            var ambienceSourceGo = new GameObject("AmbienceSource");
            ambienceSourceGo.transform.SetParent(audioGo.transform);
            audioManager.ambienceSource = ambienceSourceGo.AddComponent<AudioSource>();
            var sfxSourceGo = new GameObject("SfxSource");
            sfxSourceGo.transform.SetParent(audioGo.transform);
            audioManager.sfxSource = sfxSourceGo.AddComponent<AudioSource>();
            ball.audioManager = audioManager;

            var replayGo = new GameObject("ReplayManager");
            replayGo.transform.SetParent(managersGo.transform);
            var replayManager = replayGo.AddComponent<ReplayManager>();
            replayManager.ball = ball.transform;
            replayManager.shooter = shooter.transform;
            replayManager.goalkeeper = goalkeeper.transform;
            replayManager.cameraController = cameraController;

            var penaltyGo = new GameObject("PenaltyManager");
            penaltyGo.transform.SetParent(managersGo.transform);
            var penaltyManager = penaltyGo.AddComponent<PenaltyManager>();
            penaltyManager.scoreManager = scoreManager;
            penaltyManager.uiManager = uiRefs.uiManager;
            penaltyManager.audioManager = audioManager;
            penaltyManager.cameraController = cameraController;
            penaltyManager.replayManager = replayManager;
            penaltyManager.settingsManager = settingsManager;
            penaltyManager.shooter = shooter;
            penaltyManager.goalkeeper = goalkeeper;
            penaltyManager.ball = ball;
            penaltyManager.targetSelection = uiRefs.targetSelection;
            penaltyManager.powerMeter = uiRefs.powerMeter;

            var gameManagerGo = new GameObject("GameManager");
            gameManagerGo.transform.SetParent(managersGo.transform);
            var gameManager = gameManagerGo.AddComponent<GameManager>();
            gameManager.scoreManager = scoreManager;
            gameManager.penaltyManager = penaltyManager;
            gameManager.uiManager = uiRefs.uiManager;
            gameManager.audioManager = audioManager;
            gameManager.settingsManager = settingsManager;
            gameManager.replayManager = replayManager;
            gameManager.cameraController = cameraController;

            uiRefs.uiManager.gameManager = gameManager;
            uiRefs.uiManager.scoreManager = scoreManager;
            uiRefs.menuController.gameManager = gameManager;
            uiRefs.menuController.penaltyManager = penaltyManager;
            uiRefs.settingsController.settingsManager = settingsManager;

            penaltyManager.gameManager = gameManager;
        }
    }
}
#endif
