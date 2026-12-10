#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularMovement
{
    // Explicit Play Mode check: every restaurant wall must block walking and dashing from both sides.
    public sealed class RestaurantWallCollisionProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Environment.GetCommandLineArgs().Contains("-restaurant-wall-probe"))
                new GameObject("Explicit wall collision probe").AddComponent<RestaurantWallCollisionProbe>();
        }
        private IEnumerator Start()
        {
            yield return null;
            try { CheckWalls(); Finish("PASS restaurant walls: four wall types, two orientations and both sides block walking/dash through PlayerMotor (16 cases).", 0); }
            catch (Exception exception) { Finish("FAILED restaurant walls: " + exception, 1); }
        }
        private static void CheckWalls()
        {
            var actor = FindObjectsByType<RestaurantCarrier>().Single();
            actor.GetComponent<RestaurantInteractionInput>().enabled = false;
            var resolver = actor.GetComponent<PlayerMovementResolver>(); resolver.ManualSimulation = true; resolver.SimulationEnabled = true;
            actor.GetComponent<PlayerInputActions>().enabled = true;
            var motor = actor.GetComponent<PlayerMotor>(); int dashEvents = 0, cases = 0;
            var dash = actor.GetComponent<PlayerDash>();
            actor.GetComponent<PlayerBus>().DashStarted += () => dashEvents++;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(100, -.1f, 100); floor.transform.localScale = new Vector3(20, .2f, 20);
            foreach (string guid in AssetDatabase.FindAssets("t:RestaurantWallDefinition", new[] { "Assets/Project/Gameplay" }))
            {
                var definition = AssetDatabase.LoadAssetAtPath<RestaurantWallDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var wall = Instantiate(definition.Prefab); wall.transform.position = new Vector3(100, 0, 100);
                foreach (int angle in new[] { 0, 90 })
                foreach (int sign in new[] { -1, 1 })
                {
                    wall.transform.rotation = Quaternion.Euler(0, angle, 0);
                    // Each case starts with a fresh ability so no previous cooldown can skip its burst.
                    dash.enabled = false; dash.enabled = true;
                    Vector3 normal = wall.transform.forward;
                    var state = motor.CaptureSimulation(); state.Position = wall.transform.position + normal * (sign * 1.8f) + Vector3.up * 1.08f;
                    state.Velocity = state.RequestedHorizontalVelocity = state.ImpulseVelocity = state.AppliedImpulseVelocity = Vector3.zero;
                    state.ImpulseRemaining = state.ImpulseDuration = 0; motor.RestoreSimulation(state); Physics.SyncTransforms();
                    Vector3 toward = -normal * sign; int previousDashEvents = dashEvents;
                    for (int step = 0; step < 150; step++)
                        resolver.Simulate(1f / 60, new PlayerInputSnapshot { Move = new Vector2(toward.x, toward.z),
                            DashAvailable = true, DashPressCount = (uint)(cases + 1) });
                    Require(dashEvents > previousDashEvents, "Dash was not exercised for " + definition.name + " case " + cases
                        + "; registered providers: " + resolver.Providers.Count);
                    Require(Vector3.Dot(actor.transform.position - wall.transform.position, normal) * sign > .25f,
                        "Crossed " + definition.name + " from side " + sign + " at angle " + angle);
                    Require(actor.transform.position.y < 1.4f, "Climbed over " + definition.name);
                    cases++;
                }
                DestroyImmediate(wall);
            }
            Require(cases == 16, "Expected all four wall definitions.");
            DestroyImmediate(floor);
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static void Finish(string message, int code)
        {
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "PlatesWalls-play.result"), message);
            EditorApplication.Exit(code);
        }
    }
}
#endif
