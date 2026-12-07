#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ModularMovement
{
    // Runs only with an explicit test argument to check the example in Play Mode.
    [AddComponentMenu("")]
    public sealed class RestaurantLevelSmokeProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Environment.GetCommandLineArgs().Contains("-kucharze-level-probe"))
                new GameObject("Explicit Level Building Probe").AddComponent<RestaurantLevelSmokeProbe>();
        }

        private IEnumerator Start()
        {
            IEnumerator checks = Check();
            while (true)
            {
                object current;
                try { if (!checks.MoveNext()) break; current = checks.Current; }
                catch (Exception exception) { Finish("FAILED: " + exception, 1); yield break; }
                yield return current;
            }
            Finish("PASS: Play Mode, independent movement/collisions, camera following, 4:3/16:9/20:9 framing, automatic room growth/shrink detection and stable saved scenery.", 0);
        }

        private IEnumerator Check()
        {
            var grid = FindAnyObjectByType<RestaurantGrid>();
            Require(grid != null, "Gameplay grid is missing.");
            int count = grid.GetComponentsInChildren<Transform>().Length;
            RestaurantProbePlayers.EnsureContextPair();
            var players = FindObjectsByType<PlayerContext>().OrderBy(player => player.name).ToArray();
            Require(players.Length == 2, "Expected two development players.");
            foreach (PlayerContext player in players) { Require(player.ValidateDependencies(), "Player foundation is incomplete."); player.Resolver.ManualSimulation = true; }
            for (int step = 0; step < 60; step++)
                foreach (PlayerContext player in players) player.Resolver.Simulate(1f / 60, default);
            Require(players.All(player => player.States.IsGrounded), "A player fell through the saved floor.");
            Vector3 firstStart = players[0].transform.position;
            Vector3 secondStart = players[1].transform.position;
            var rig = FindAnyObjectByType<RestaurantCameraRig>();
            var camera = Camera.main;
            Vector3 cameraStart = rig.transform.position;
            for (int frame = 0; frame < 45; frame++)
            {
                players[0].Resolver.Simulate(1f / 60, new PlayerInputSnapshot { Move = Vector2.left });
                players[1].Resolver.Simulate(1f / 60, new PlayerInputSnapshot { Move = Vector2.up });
                yield return null;
            }
            Require(players[0].transform.position.x < firstStart.x - 1, "First player's movement did not work.");
            Require(players[1].transform.position.z > secondStart.z + 0.5f, "Second player's independent movement did not work.");
            Require(players[1].transform.position.z < -1.35f, "Equipment did not block the second player.");
            Require(Vector3.Distance(cameraStart, rig.transform.position) > 0.001f, "The camera never reacted to player movement.");
            Vector3 previous = rig.transform.position;
            yield return null;
            Require(Vector3.Distance(previous, rig.transform.position) < 0.2f, "The camera made a sudden movement.");
            foreach (float aspect in new[] { 4f / 3, 16f / 9, 20f / 9 })
            {
                camera.aspect = aspect;
                rig.FrameNow();
                yield return null;
                Require(Mathf.Abs(camera.fieldOfView - 25) < 0.01f && !camera.orthographic, "Camera no longer matches the lobby lens.");
                CheckFrame(camera, grid.GetWorldBounds());
            }
            foreach (PlayerContext player in players) player.GetComponent<RestaurantCameraTarget>().enabled = false;
            for (int frame = 0; frame < 5; frame++) yield return null;
            CheckFrame(camera, grid.GetWorldBounds());
            Require(grid.GetComponentsInChildren<Transform>().Length == count, "Play Mode rebuilt the saved scenery.");
            Vector3 originalCameraPosition = rig.transform.position;
            var extension = new GameObject("Explicit runtime room extension").AddComponent<RestaurantTile>();
            extension.transform.SetParent(grid.transform, false);
            extension.transform.localPosition = grid.CellToLocal(new Vector2Int(20, 15));
            extension.CommitCell(new Vector2Int(20, 15));
            yield return new WaitForSecondsRealtime(0.35f);
            rig.FrameNow();
            yield return null;
            Require(Vector3.Distance(originalCameraPosition, rig.transform.position) > 10, "Runtime room growth required a manual bounds refresh.");
            CheckFrame(camera, grid.GetWorldBounds());
            Destroy(extension.gameObject);
            yield return new WaitForSecondsRealtime(2.5f);
            rig.FrameNow();
            yield return null;
            CheckFrame(camera, grid.GetWorldBounds());
            Require(grid.GetComponentsInChildren<Transform>().Length == count, "Runtime bounds checks created scenery.");
            camera.aspect = 16f / 9;
            rig.FrameNow();
            yield return null;
            Capture(camera);
        }

        private static void CheckFrame(Camera camera, Bounds bounds)
        {
            for (int index = 0; index < 8; index++)
            {
                Vector3 point = bounds.center + Vector3.Scale(bounds.extents, new Vector3(
                    (index & 1) == 0 ? -1 : 1, (index & 2) == 0 ? -1 : 1, (index & 4) == 0 ? -1 : 1));
                Vector3 viewport = camera.WorldToViewportPoint(point);
                Require(viewport.z > 0 && viewport.x >= 0 && viewport.x <= 1 && viewport.y >= 0 && viewport.y <= 1,
                    "The camera cut off part of the room.");
            }
        }

        private static void Capture(Camera camera)
        {
            var target = new RenderTexture(1280, 720, 24);
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "Kucharze-LevelBuilding-preview.png"), texture.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; Destroy(target); Destroy(texture); }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void Finish(string result, int code)
        {
            Debug.Log(result);
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-LevelBuilding-play.result"), result);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
#endif
