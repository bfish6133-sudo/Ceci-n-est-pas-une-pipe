using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Pipe.Prototype.Editor
{
    public static class PrototypeSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Prototype01.unity";
        private const string MaterialsPath = "Assets/Prototype/Materials";

        [MenuItem("Prototype/Create Prototype 0.1 Scene")]
        public static void CreateFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                CreateScene();
        }

        public static void CreateScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("Prototype01 already exists. Keep editing the saved scene in Unity.");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!AssetDatabase.IsValidFolder(MaterialsPath))
                AssetDatabase.CreateFolder("Assets/Prototype", "Materials");

            Material ground = Material("Ground", 0x687D83);
            Material stone = Material("Platforms", 0xA5B0AB);
            Material grip = Material("Grip surfaces", 0x579D8A);
            Material bridgeColor = Material("Bridge", 0x667F91);
            Material bark = Material("Trunk", 0x976F56);
            Material accent = Material("Landmarks", 0xB19D76);
            Material suit = Material("Human suit", 0xEAB261);
            Material head = Material("Human head", 0xF3DAA6);
            Material visor = Material("Visor", 0x34485B);
            Material snakeHead = Material("Snake head", 0xC9F5A2);
            Material snakeBody = Material("Snake body", 0x7DCE98);

            Transform layout = Group("Greybox");
            Box(layout, "Continuous ground", new Vector3(4f, -.55f, .5f),
                new Vector3(39f, 1.1f, 12f), ground);
            Boundaries(layout);

            Transform zoneA = Group("A · Movement", layout);
            ProBuilderMesh pad = Box(zoneA, "Short grip ramp", new Vector3(-11.3f, .36f, 0f),
                new Vector3(2.35f, .32f, 2f), grip);
            pad.transform.rotation = Quaternion.Euler(0f, 0f, 19f);
            GripSurface training = Track(zoneA, "Ramp grip window",
                pad.transform.TransformPoint(new Vector3(0f, .16f, 0f)),
                GripSurface.Profile.Pad, 1.93f, 0f, .72f);
            training.transform.rotation = pad.transform.rotation;
            Platform(zoneA, "Low platform", -8.55f, .78f, 0f, 1.65f, 2.55f, stone);
            Platform(zoneA, "Second step", -6.55f, 1.60f, 0f, 1.65f, 2.55f, stone);
            Platform(zoneA, "Third step", -4.65f, 2.42f, 0f, 1.55f, 2.65f, stone);
            Platform(zoneA, "West entrance", -3.02f, 3.26f, 0f, 1.7f, 2.8f, stone);

            Transform zoneB = Group("B · Bridge", layout);
            const float bridgeLength = 8f;
            const float bridgeRadius = .60f;
            Vector3 bridgeOrigin = new Vector3(0f, 3.34f, 0f);
            RoundedDeck(zoneB, bridgeOrigin, bridgeLength, bridgeRadius, 1.48f, bridgeColor);
            GripSurface bridge = Track(zoneB, "Bridge grip loop", bridgeOrigin,
                GripSurface.Profile.Bridge, bridgeLength, bridgeRadius, 1.18f);
            Platform(zoneB, "East entrance", 10.75f, 2.67f, 0f, 1.55f, 2.8f, stone);
            Platform(zoneB, "East steps", 13.25f, 1.32f, -.1f, 1.55f, 2.4f, stone);
            Platform(zoneB, "East lower step", 11.38f, 1.10f, -3.4f, 1.7f, 2.55f, stone);
            Platform(zoneB, "Safe landing deck", 4f, .37f, 0f, 9.2f, 3.05f, grip);

            Transform zoneC = Group("C · Tree", layout);
            Vector3 trunkOrigin = new Vector3(16.14f, 0f, 1.27f);
            const float trunkRadius = .86f;
            const float trunkHeight = 6.1f;
            Cylinder(zoneC, "Vertical trunk", trunkOrigin, trunkRadius, trunkHeight, bark);
            GripSurface trunk = Track(zoneC, "Full cylindrical grip surface", trunkOrigin,
                GripSurface.Profile.Trunk, trunkHeight, trunkRadius, 0f);
            Platform(zoneC, "West shelf", 13.95f, 1.35f, 1.36f, 1.27f, 1.7f, stone);
            Platform(zoneC, "South shelf", 17.1f, 2.30f, -1.1f, 1.8f, 1.45f, stone);
            Platform(zoneC, "East shelf", 18.65f, 3.35f, 1.44f, 1.95f, 1.55f, accent);
            Platform(zoneC, "North shelf", 15.6f, 4.32f, 3.55f, 2f, 1.48f, stone);
            Box(zoneC, "Low stump", new Vector3(20.25f, .29f, 2.84f),
                new Vector3(1.1f, .58f, .9f), bark);

            GameObject player = new GameObject("Player", typeof(CharacterController),
                typeof(HumanController), typeof(SnakeController), typeof(PrototypeGame));
            player.layer = LayerMask.NameToLayer("Ignore Raycast");
            player.transform.position = new Vector3(-13f, .79f, 0f);
            CharacterController capsule = player.GetComponent<CharacterController>();
            capsule.height = 1.48f;
            capsule.radius = .30f;
            capsule.skinWidth = .035f;
            capsule.stepOffset = .22f;
            capsule.minMoveDistance = 0f;

            Transform human = Group("Human greybox", player.transform);
            Visual(human, "Body", PrimitiveType.Capsule, new Vector3(0f, -.035f, 0f),
                new Vector3(.48f, .57f, .36f), suit);
            Visual(human, "Head", PrimitiveType.Sphere, new Vector3(0f, .50f, 0f),
                new Vector3(.38f, .38f, .38f), head);
            Visual(human, "Boots", PrimitiveType.Cube, new Vector3(0f, -.63f, 0f),
                new Vector3(.44f, .16f, .34f), visor);

            Transform snake = Group("Snake greybox", player.transform);
            Transform[] segments = new Transform[9];
            for (int index = 0; index < segments.Length; ++index)
            {
                float diameter = Mathf.Lerp(.30f, .095f, (float)index / (segments.Length - 1));
                Vector3 size = index == 0 ? new Vector3(.33f, .28f, .31f) : Vector3.one * diameter;
                segments[index] = Visual(snake, index == 0 ? "Head" : $"Segment {index}",
                    PrimitiveType.Sphere, Vector3.zero, size, index == 0 ? snakeHead : snakeBody);
            }
            snake.gameObject.SetActive(false);

            EmbodiedCamera view = MakeCamera(player.transform);
            SnakeController snakeController = player.GetComponent<SnakeController>();
            snakeController.Configure(new[] { training, bridge, trunk }, segments);
            player.GetComponent<PrototypeGame>().Configure(player.GetComponent<HumanController>(),
                snakeController, view, human.gameObject, snake.gameObject);

            MakeLighting();
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
                if (existing.path != ScenePath)
                    scenes.Add(new EditorBuildSettingsScene(existing.path, false));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"Prototype 0.1 scene saved to {ScenePath}");
        }

        private static Material Material(string name, uint rgb)
        {
            string path = $"{MaterialsPath}/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("The project's Universal Render Pipeline shader was not found.");
            var material = new Material(shader)
            {
                color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255)
            };
            material.SetFloat("_Smoothness", .13f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Transform Group(string name, Transform parent = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            return root.transform;
        }

        private static GripSurface Track(Transform parent, string name, Vector3 origin,
            GripSurface.Profile profile, float length, float radius, float width)
        {
            Transform track = Group(name, parent);
            track.position = origin;
            GripSurface result = track.gameObject.AddComponent<GripSurface>();
            result.Configure(profile, length, radius, width);
            return result;
        }

        private static void Platform(Transform parent, string name, float x, float top, float z,
            float width, float depth, Material material)
        {
            Box(parent, name, new Vector3(x, top - .16f, z), new Vector3(width, .32f, depth), material);
        }

        private static ProBuilderMesh Box(Transform parent, string name, Vector3 center,
            Vector3 size, Material material)
        {
            Vector3 half = size * .5f;
            var perimeter = new List<Vector2>
            {
                new Vector2(-half.x, -half.y), new Vector2(half.x, -half.y),
                new Vector2(half.x, half.y), new Vector2(-half.x, half.y)
            };
            ProBuilderMesh mesh = Prism(parent, name, center, perimeter, half.z, material);
            mesh.gameObject.AddComponent<BoxCollider>().size = size;
            return mesh;
        }

        private static void RoundedDeck(Transform parent, Vector3 center, float length, float radius,
            float halfDepth, Material material)
        {
            const int arcSegments = 16;
            var perimeter = new List<Vector2>(2 * (arcSegments + 1));
            for (int end = 0; end < 2; ++end)
            {
                for (int index = 0; index <= arcSegments; ++index)
                {
                    float angle = Mathf.PI * (end + (float)index / arcSegments);
                    float x = end == 0 ? length : 0f;
                    perimeter.Add(new Vector2(x + radius * Mathf.Sin(angle), radius * Mathf.Cos(angle)));
                }
            }
            ProBuilderMesh mesh = Prism(parent, "Rounded bridge deck", center, perimeter, halfDepth, material);
            mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.GetComponent<MeshFilter>().sharedMesh;
        }

        private static void Cylinder(Transform parent, string name, Vector3 bottom, float radius,
            float height, Material material)
        {
            const int sides = 28;
            var perimeter = new List<Vector2>(sides);
            for (int index = 0; index < sides; ++index)
            {
                float angle = 2f * Mathf.PI * index / sides;
                perimeter.Add(new Vector2(radius * Mathf.Cos(angle), radius * Mathf.Sin(angle)));
            }
            ProBuilderMesh mesh = Prism(parent, name, bottom + Vector3.up * (height * .5f),
                perimeter, height * .5f, material);
            mesh.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.GetComponent<MeshFilter>().sharedMesh;
        }

        private static ProBuilderMesh Prism(Transform parent, string name, Vector3 center,
            IReadOnlyList<Vector2> outline, float halfDepth, Material material)
        {
            var positions = new List<Vector3>();
            var faces = new List<Face>();
            var cap = new Vector3[outline.Count];
            Vector2 centroid = Vector2.zero;
            foreach (Vector2 point in outline)
                centroid += point;
            centroid /= outline.Count;
            Vector3 interior = new Vector3(centroid.x, centroid.y, 0f);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int index = 0; index < outline.Count; ++index)
                    cap[index] = AtDepth(outline[index], side * halfDepth);
                FacePolygon(cap, interior, positions, faces);
            }

            for (int index = 0; index < outline.Count; ++index)
            {
                Vector2 start = outline[index];
                Vector2 end = outline[(index + 1) % outline.Count];
                FacePolygon(new[] { AtDepth(start, -halfDepth), AtDepth(end, -halfDepth),
                    AtDepth(end, halfDepth), AtDepth(start, halfDepth) }, interior, positions, faces);
            }

            ProBuilderMesh mesh = ProBuilderMesh.Create(positions, faces);
            mesh.name = name;
            mesh.transform.SetParent(parent, false);
            mesh.transform.position = center;
            mesh.GetComponent<MeshRenderer>().sharedMaterial = material;
            mesh.ToMesh();
            mesh.Refresh();
            return mesh;
        }

        private static Vector3 AtDepth(Vector2 point, float depth) => new Vector3(point.x, point.y, depth);

        private static void FacePolygon(IReadOnlyList<Vector3> polygon, Vector3 interior,
            List<Vector3> positions, List<Face> faces)
        {
            int start = positions.Count;
            positions.AddRange(polygon);
            var triangles = new List<int>(3 * (polygon.Count - 2));
            for (int index = 1; index < polygon.Count - 1; ++index)
            {
                Vector3 a = polygon[0];
                Vector3 b = polygon[index];
                Vector3 c = polygon[index + 1];
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < .0000000001f)
                    continue;
                bool outward = Vector3.Dot(normal, a - interior) > 0f;
                triangles.Add(start);
                triangles.Add(start + (outward ? index : index + 1));
                triangles.Add(start + (outward ? index + 1 : index));
            }
            faces.Add(new Face(triangles));
        }

        private static void Boundaries(Transform parent)
        {
            Transform bounds = Group("Play area bounds", parent);
            Wall(bounds, new Vector3(-15.4f, 4f, .5f), new Vector3(.3f, 10f, 12f));
            Wall(bounds, new Vector3(23.4f, 4f, .5f), new Vector3(.3f, 10f, 12f));
            Wall(bounds, new Vector3(4f, 4f, -5.35f), new Vector3(39f, 10f, .3f));
            Wall(bounds, new Vector3(4f, 4f, 6.35f), new Vector3(39f, 10f, .3f));
        }

        private static void Wall(Transform parent, Vector3 center, Vector3 size)
        {
            Transform wall = Group("Boundary", parent);
            wall.position = center;
            wall.gameObject.AddComponent<BoxCollider>().size = size;
        }

        private static Transform Visual(Transform parent, string name, PrimitiveType primitive, Vector3 position,
            Vector3 size, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private static EmbodiedCamera MakeCamera(Transform player)
        {
            var cameraObject = new GameObject("Embodied orthographic camera", typeof(Camera),
                typeof(AudioListener), typeof(EmbodiedCamera));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4.2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(44, 59, 73, 255);
            camera.nearClipPlane = .2f;
            camera.farClipPlane = 75f;
            EmbodiedCamera rig = cameraObject.GetComponent<EmbodiedCamera>();
            rig.SetTarget(player);
            return rig;
        }

        private static void MakeLighting()
        {
            var sunObject = new GameObject("Directional light", typeof(Light));
            sunObject.transform.rotation = Quaternion.Euler(39f, -32f, 0f);
            Light sun = sunObject.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .95f, .85f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.62f, .67f, .74f);
        }
    }
}
