using CardboardXR.Demos;
using CardboardXR.Demos.Flight;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ProjectBootstrap
{
    class FlightSetup : DemoSetup
    {
        public override string Name => "Flight";
        public override int Order => 18;

        public override DemoCatalog.Entry Entry => new()
        {
            Id = "flight",
            Title = "Flight Simulator",
            Description = "Fly a Cessna-like light aircraft with native six-degree-of-freedom aerodynamics, stalls, wind, takeoff and landing. Automatic flight works without a controller; a Bluetooth gamepad can take over.",
            Tagline = "A realistic cockpit flight from airport A to B",
            Icon = "flight",
            Tint = new Color(0.16f, 0.48f, 0.78f),
            Requirements = new DemoRequirements { SixDof = Need.Off, Passthrough = Need.Off, Hands = Need.Off },
        };

        public override void BuildScene(string folder)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = DemoAssets.Unlit;
            var grass = StereoBuilder.CreateMaterial("Terrain", lit, new Color(0.20f, 0.37f, 0.13f), null, 1f, folder);
            var runway = StereoBuilder.CreateMaterial("Runway", lit, new Color(0.16f, 0.17f, 0.18f), null, 1f, folder);
            var white = StereoBuilder.CreateMaterial("Runway Markings", unlit, new Color(0.94f, 0.94f, 0.88f), null, 1f, folder);
            var terminal = StereoBuilder.CreateMaterial("Terminal", lit, new Color(0.61f, 0.64f, 0.66f), null, 1f, folder);
            var glass = StereoBuilder.CreateMaterial("Cockpit Glass", lit, new Color(0.05f, 0.13f, 0.20f), null, 1f, folder);
            var cockpit = StereoBuilder.CreateMaterial("Cockpit", lit, new Color(0.055f, 0.065f, 0.075f), null, 1f, folder);
            var cream = StereoBuilder.CreateMaterial("Aircraft Cream", lit, new Color(0.82f, 0.83f, 0.79f), null, 1f, folder);
            var red = StereoBuilder.CreateMaterial("Aircraft Stripe", lit, new Color(0.65f, 0.055f, 0.035f), null, 1f, folder);
            var skyMaterial = StereoBuilder.CreateMaterial("Sky", unlit, new Color(0.26f, 0.54f, 0.84f), null, 1f, folder);
            skyMaterial.SetFloat("_Cull", 0f);

            var world = DemoAssets.Environment().transform;
            Box("Terrain", world, new Vector3(1250f, -0.15f, 4300f), new Vector3(18000f, 0.3f, 21000f), grass, false);
            BuildAirport(world, Vector3.zero, runway, white, terminal, "A");
            BuildAirport(world, new Vector3(2500f, 0f, 9500f), runway, white, terminal, "B");
            BuildLandscape(world, terminal);

            var sky = StereoBuilder.CreatePrimitive(PrimitiveType.Sphere, "Sky Dome", world, skyMaterial, keepCollider: false);
            sky.transform.localScale = Vector3.one * 28000f;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(world, false);
            sun.transform.localRotation = Quaternion.Euler(42f, -35f, 0f);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.91f, 0.76f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;

            var cockpitRoot = new GameObject("Aircraft Cockpit").transform;
            BuildCockpit(cockpitRoot, cockpit, glass, cream, red, out var propeller, out var hud);

            var demo = new GameObject("Flight Demo").AddComponent<FlightDemo>();
            var serialized = new SerializedObject(demo);
            serialized.FindProperty("m_World").objectReferenceValue = world;
            serialized.FindProperty("m_Cockpit").objectReferenceValue = cockpitRoot;
            serialized.FindProperty("m_Propeller").objectReferenceValue = propeller;
            serialized.FindProperty("m_Hud").objectReferenceValue = hud;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildAirport(Transform parent, Vector3 center, Material runway, Material white, Material terminal, string id)
        {
            Box($"Airport {id} Runway", parent, center + new Vector3(0f, 0.015f, 0f), new Vector3(45f, 0.03f, 2000f), runway, false);
            Box($"Airport {id} Apron", parent, center + new Vector3(-95f, 0.02f, 350f), new Vector3(145f, 0.04f, 105f), runway, false);
            Box($"Airport {id} Terminal", parent, center + new Vector3(-135f, 9f, 390f), new Vector3(56f, 18f, 28f), terminal, false);
            Box($"Airport {id} Tower", parent, center + new Vector3(-85f, 12f, 410f), new Vector3(7f, 24f, 7f), terminal, false);
            for (var z = -900; z <= 900; z += 120)
                Box($"Airport {id} Centerline {z}", parent, center + new Vector3(0f, 0.04f, z), new Vector3(0.6f, 0.02f, 28f), white, false);
            for (var side = -1; side <= 1; side += 2)
            {
                for (var z = -950; z <= 950; z += 50)
                {
                    var light = Box($"Airport {id} Light", parent, center + new Vector3(side * 23f, 0.18f, z),
                        new Vector3(0.18f, 0.25f, 0.18f), white, false);
                    light.GetComponent<Renderer>().sharedMaterial = white;
                }
            }
        }

        static void BuildLandscape(Transform parent, Material material)
        {
            var random = new System.Random(172);
            for (var i = 0; i < 90; i++)
            {
                var x = (float)(random.NextDouble() * 12000.0 - 4750.0);
                var z = (float)(random.NextDouble() * 12500.0 - 1500.0);
                if (Mathf.Abs(x) < 180f || Mathf.Abs(x - 2500f) < 180f)
                    continue;
                var width = (float)(35.0 + random.NextDouble() * 90.0);
                var height = (float)(8.0 + random.NextDouble() * 35.0);
                var depth = (float)(25.0 + random.NextDouble() * 85.0);
                Box($"Town Building {i:00}", parent, new Vector3(x, height * 0.5f, z),
                    new Vector3(width, height, depth), material, false);
            }
        }

        static void BuildCockpit(Transform parent, Material dark, Material glass, Material cream, Material red,
            out Transform propeller, out TextMeshPro hud)
        {
            Box("Instrument Panel", parent, new Vector3(0f, -0.42f, 0.72f), new Vector3(1.35f, 0.56f, 0.16f), dark, false);
            Box("Dashboard Top", parent, new Vector3(0f, -0.12f, 0.82f), new Vector3(1.45f, 0.06f, 0.42f), dark, false);
            Box("Left Windshield Post", parent, new Vector3(-0.69f, 0.24f, 0.78f), new Vector3(0.07f, 0.8f, 0.08f), cream, false);
            Box("Right Windshield Post", parent, new Vector3(0.69f, 0.24f, 0.78f), new Vector3(0.07f, 0.8f, 0.08f), cream, false);
            Box("Windshield Header", parent, new Vector3(0f, 0.64f, 0.78f), new Vector3(1.45f, 0.08f, 0.08f), cream, false);
            Box("Engine Cowling", parent, new Vector3(0f, -0.52f, 2.0f), new Vector3(1.15f, 0.56f, 2.4f), cream, false);
            Box("Cowling Stripe", parent, new Vector3(0f, -0.47f, 2.02f), new Vector3(1.17f, 0.08f, 2.43f), red, false);
            Box("Left Wing", parent, new Vector3(-3.0f, -0.73f, 0.15f), new Vector3(5.2f, 0.11f, 1.25f), cream, false);
            Box("Right Wing", parent, new Vector3(3.0f, -0.73f, 0.15f), new Vector3(5.2f, 0.11f, 1.25f), cream, false);

            propeller = new GameObject("Propeller").transform;
            propeller.SetParent(parent, false);
            propeller.localPosition = new Vector3(0f, -0.52f, 3.25f);
            Box("Propeller Blade", propeller, Vector3.zero, new Vector3(0.10f, 1.7f, 0.035f), dark, false);

            var hudObject = new GameObject("Primary Flight Display");
            hudObject.transform.SetParent(parent, false);
            hudObject.transform.localPosition = new Vector3(-0.43f, -0.37f, 0.625f);
            hudObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            hudObject.transform.localScale = Vector3.one * 0.1f;
            hud = hudObject.AddComponent<TextMeshPro>();
            hud.rectTransform.sizeDelta = new Vector2(8.2f, 4.7f);
            hud.fontSize = 0.72f;
            hud.alignment = TextAlignmentOptions.TopLeft;
            hud.textWrappingMode = TextWrappingModes.NoWrap;
            hud.color = new Color(0.35f, 1f, 0.62f);
            hud.text = "FLIGHT COMPUTER STARTING";
        }

        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            var box = StereoBuilder.CreatePrimitive(PrimitiveType.Cube, name, parent, material, keepCollider: collider);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            return box;
        }
    }
}
