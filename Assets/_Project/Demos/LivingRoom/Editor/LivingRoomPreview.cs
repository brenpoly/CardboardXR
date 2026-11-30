using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectBootstrap
{
    static class LivingRoomPreview
    {
        const string ScenePath = "Assets/_Project/Demos/LivingRoom/LivingRoom.unity";
        const string OutputPath = "Design/LivingRoom/images/review/living-room-preview.png";

        [MenuItem("CardboardXR/Capture Living Room Review")]
        static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var cameraObject = new GameObject("Living Room Review Camera")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            var camera = cameraObject.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 0.05f, -2.1f);
            camera.transform.LookAt(new Vector3(0f, -0.25f, 1.65f));
            camera.fieldOfView = 68f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 50f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.allowHDR = true;

            var texture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            camera.targetTexture = texture;
            camera.Render();
            RenderTexture.active = texture;

            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();

            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var fullPath = Path.Combine(projectRoot, OutputPath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, image.EncodeToPNG());

            RenderTexture.active = previous;
            camera.targetTexture = null;
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(cameraObject);
            AssetDatabase.Refresh();
            Debug.Log($"[LivingRoom] Review image saved to {fullPath}");
        }
    }
}
