using CardboardXR.Demos;
using CardboardXR.Demos.LivingRoom;
using UnityEditor;
using UnityEngine;

namespace ProjectBootstrap
{
    class LivingRoomSetup : DemoSetup
    {
        const float FloorY = -DemoAssets.EyeHeight;
        const string ModelFolder = "Assets/_Project/Demos/LivingRoom/Models";

        public override string Name => "LivingRoom";
        public override int Order => 15;

        public override DemoCatalog.Entry Entry => new()
        {
            Id = "living-room",
            Title = "Living Room",
            Description = "Relax in a furnished living room. Play videos copied to the phone or paste a direct video or YouTube link.",
            Tagline = "A private cinema for your videos and YouTube",
            Icon = "living",
            Tint = new Color(0.34f, 0.48f, 0.62f),
            Requirements = new DemoRequirements { SixDof = Need.On, Passthrough = Need.Off, Hands = Need.On },
        };

        public override void BuildScene(string folder)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = DemoAssets.Unlit;
            var wall = StereoBuilder.CreateMaterial("Warm Walls", lit, new Color(0.73f, 0.69f, 0.61f), null, 1f, folder);
            var floor = StereoBuilder.CreateMaterial("Wood Floor", lit, new Color(0.30f, 0.18f, 0.10f), null, 1f, folder);
            var ceiling = StereoBuilder.CreateMaterial("Ceiling", lit, new Color(0.86f, 0.84f, 0.78f), null, 1f, folder);
            var frame = StereoBuilder.CreateMaterial("TV Frame", lit, new Color(0.025f, 0.03f, 0.04f), null, 1f, folder);
            var screenMaterial = StereoBuilder.CreateMaterial("TV Screen", unlit, new Color(0.015f, 0.02f, 0.03f), null, 1f, folder);

            var environment = DemoAssets.Environment().transform;
            Box("Floor", environment, new Vector3(0f, FloorY - 0.075f, 0f), new Vector3(6f, 0.15f, 5f), floor);
            Box("Ceiling", environment, new Vector3(0f, FloorY + 3.06f, 0f), new Vector3(6f, 0.12f, 5f), ceiling);
            Box("Media Wall", environment, new Vector3(0f, FloorY + 1.5f, 2.5f), new Vector3(6f, 3f, 0.15f), wall);
            Box("Left Wall", environment, new Vector3(-3f, FloorY + 1.5f, 0f), new Vector3(0.15f, 3f, 5f), wall);
            Box("Right Wall", environment, new Vector3(3f, FloorY + 1.5f, 0f), new Vector3(0.15f, 3f, 5f), wall);
            Box("Rear Left", environment, new Vector3(-2.1f, FloorY + 1.5f, -2.5f), new Vector3(1.8f, 3f, 0.15f), wall);
            Box("Rear Right", environment, new Vector3(2.1f, FloorY + 1.5f, -2.5f), new Vector3(1.8f, 3f, 0.15f), wall);
            // A visible destination through the 2.4 m arrival, rather than a false doorway.
            Box("Hall Floor", environment, new Vector3(0f, FloorY - 0.075f, -3.4f), new Vector3(2.4f, 0.15f, 1.8f), floor);
            Box("Hall Left", environment, new Vector3(-1.2f, FloorY + 1.2f, -3.4f), new Vector3(0.12f, 2.4f, 1.8f), wall);
            Box("Hall Right", environment, new Vector3(1.2f, FloorY + 1.2f, -3.4f), new Vector3(0.12f, 2.4f, 1.8f), wall);

            Place("loungedesignsofa", environment, new Vector3(0f, FloorY, -0.8f), 0f, 2.2f, Axis.X);
            Place("loungechairrelax", environment, new Vector3(-2f, FloorY, 0.15f), 35f, 1f, Axis.Y);
            Place("tablecoffee", environment, new Vector3(0f, FloorY, 0.45f), 0f, 1.25f, Axis.X);
            Place("rugrectangle", environment, new Vector3(0f, FloorY + 0.006f, 0.15f), 0f, 3.4f, Axis.X);
            Place("cabinettelevision", environment, new Vector3(0f, FloorY, 2.15f), 180f, 2f, Axis.X);
            Place("speaker", environment, new Vector3(-1.55f, FloorY, 2.13f), 180f, 1.1f, Axis.Y);
            Place("speaker", environment, new Vector3(1.55f, FloorY, 2.13f), 180f, 1.1f, Axis.Y);
            Place("lamproundfloor", environment, new Vector3(-2.55f, FloorY, 0.85f), 0f, 1.65f, Axis.Y);
            Place("pottedplant", environment, new Vector3(2.45f, FloorY, 1.65f), 0f, 1.1f, Axis.Y);
            Place("bookcaseopen", environment, new Vector3(2.55f, FloorY, 0.25f), -90f, 1.8f, Axis.Y);

            Box("TV Frame", environment, new Vector3(0f, FloorY + 1.55f, 2.39f), new Vector3(2.45f, 1.43f, 0.08f), frame);
            var screen = StereoBuilder.CreatePrimitive(PrimitiveType.Quad, "TV Media Screen", environment, screenMaterial, keepCollider: true);
            screen.transform.SetPositionAndRotation(new Vector3(0f, FloorY + 1.55f, 2.34f), Quaternion.Euler(0f, 180f, 0f));
            screen.transform.localScale = new Vector3(2.32f, 1.305f, 1f);
            var media = screen.AddComponent<MediaScreen>();
            var serializedMedia = new SerializedObject(media);
            serializedMedia.FindProperty("m_Renderer").objectReferenceValue = screen.GetComponent<MeshRenderer>();
            serializedMedia.ApplyModifiedPropertiesWithoutUndo();

            var demo = new GameObject("Living Room Demo").AddComponent<LivingRoomDemo>();
            var serializedDemo = new SerializedObject(demo);
            serializedDemo.FindProperty("m_Screen").objectReferenceValue = media;
            serializedDemo.ApplyModifiedPropertiesWithoutUndo();

            var key = new GameObject("Warm Ceiling Light").AddComponent<Light>();
            key.transform.SetParent(environment, false);
            key.transform.localPosition = new Vector3(0f, FloorY + 2.7f, 0.2f);
            key.type = LightType.Point;
            key.color = new Color(1f, 0.78f, 0.58f);
            key.intensity = 2.2f;
            key.range = 7f;
            key.shadows = LightShadows.Soft;
        }

        static void Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var box = StereoBuilder.CreatePrimitive(PrimitiveType.Cube, name, parent, material, keepCollider: true);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
        }

        enum Axis { X, Y, Z }

        static void Place(string model, Transform parent, Vector3 floorCenter, float yaw, float desired, Axis axis)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{model}.glb");
            if (source == null)
            {
                Debug.LogError($"[LivingRoom] Missing model {model}.glb");
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = ObjectNames.NicifyVariableName(model);
            instance.transform.SetParent(parent, true);
            instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var bounds = Bounds(instance);
            var measured = axis == Axis.X ? bounds.size.x : axis == Axis.Y ? bounds.size.y : bounds.size.z;
            if (measured > 0.001f)
                instance.transform.localScale *= desired / measured;
            bounds = Bounds(instance);
            instance.transform.position += floorCenter - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        static Bounds Bounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(root.transform.position, Vector3.one);
            for (var i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }
    }
}
