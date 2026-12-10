#if UNITY_EDITOR && KUCHARZE_ONLINE
using System.IO;
using ModularMovement;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Renders the saved restaurant layouts for visual validation without saving camera preview adjustments.
public static class RestaurantLevelPreviews
{
    public static void RenderBatch()
    {
        foreach (string path in RestaurantLevelsSetup.Scenes)
        {
            EditorSceneManager.OpenScene(path);
            var camera = Camera.main; camera.aspect = 16f / 9;
            var rig = Object.FindAnyObjectByType<RestaurantCameraRig>(); rig.RefreshRoomBounds(); rig.FrameNow();
            camera.transform.SetPositionAndRotation(rig.transform.position, rig.transform.rotation);
            camera.orthographic = false; camera.fieldOfView = rig.GetComponent<CinemachineCamera>().Lens.FieldOfView;
            camera.farClipPlane = 200;
            var target = new RenderTexture(1280, 720, 24);
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target; texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
                File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "RestaurantVariants-" + Path.GetFileNameWithoutExtension(path) + ".png"), texture.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(texture); }
        }
        EditorSceneManager.OpenScene(RestaurantLevelsSetup.Scenes[0]);
        Debug.Log("PASS rendered three saved restaurant previews.");
    }
}
#endif
