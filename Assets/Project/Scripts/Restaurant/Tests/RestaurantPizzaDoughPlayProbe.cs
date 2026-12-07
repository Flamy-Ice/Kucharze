using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Checks both players using the real dough source, interrupted rolling and the flattened result.
    public sealed class RestaurantPizzaDoughPlayProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if ((!Application.isEditor && !Debug.isDebugBuild) || !Environment.GetCommandLineArgs().Contains("-kucharze-pizza-local")) return;
            new GameObject("Explicit Pizza Dough Probe").AddComponent<RestaurantPizzaDoughPlayProbe>();
        }
        private IEnumerator Start()
        {
            IEnumerator checks = Run();
            while (true)
            {
                object step;
                try { if (!checks.MoveNext()) break; step = checks.Current; }
                catch (Exception exception) { Finish("FAILED: " + exception, 1); yield break; }
                yield return step;
            }
            Finish("PASS: separate pizza room, two players, dough source/return, one-second rolling, interruption/reset, exclusive worker, flat model, identity and counter/trash transfers.", 0);
        }
        private IEnumerator Run()
        {
            Require(gameObject.scene.name == "Pizza", "The probe did not open Pizza.");
            Require(FindObjectsByType<RestaurantDiningTable>().Length == 1 && FindObjectsByType<RestaurantPlatePool>().Length == 1, "Pizza dining is missing.");
            var actors = RestaurantProbePlayers.EnsurePair();
            Require(actors.Length == 2, "Pizza needs both local test players.");
            foreach (var actor in actors) actor.GetComponent<RestaurantInteractionInput>().enabled = false;
            var stations = FindObjectsByType<RestaurantStation>();
            var supply = stations.Single(station => station.Kind == RestaurantStationKind.IngredientSupply && station.SuppliedIngredient.Identifier == 15);
            var rolling = FindObjectsByType<RestaurantPreparationStation>().Single(work => work.Preparation.Input.Identifier == 15);
            var counter = stations.First(station => station.Kind == RestaurantStationKind.Counter);
            var trash = stations.Single(station => station.Kind == RestaurantStationKind.Trash);
            for (int player = 0; player < actors.Length; player++)
            {
                var actor = actors[player]; var other = actors[1 - player];
                Place(actor, supply); Place(other, counter, 0.6f); yield return null;
                Require(RestaurantInteractionRules.TryInteract(actor, supply), "Dough source did not provide a ball.");
                ulong retired = actor.Item.Identifier;
                Require(RestaurantInteractionRules.TryInteract(actor, supply) && actor.Item.IsEmpty, "Dough could not be returned.");
                Require(RestaurantInteractionRules.TryInteract(actor, supply) && actor.Item.Identifier != retired, "Source reused a retired portion identity.");
                ulong id = actor.Item.Identifier;
                Place(actor, counter); Require(RestaurantInteractionRules.TryInteract(actor, counter) && RestaurantInteractionRules.TryInteract(actor, counter), "Dough counter transfer failed.");
                Place(actor, rolling.Station, -0.3f); Place(other, rolling.Station, 0.6f); yield return null;
                var input = actor.GetComponent<RestaurantInteractionController>();
                Require(input.Target == rolling.Station, "Rolling counter is not targetable.");
                input.Interact(); input.SetInteractionHeld(true); yield return new WaitForSeconds(0.55f);
                Require(rolling.IsWorking && rolling.Seconds > 0.1f && rolling.Seconds < 1 && rolling.Station.Item.Definition.Identifier == 15,
                    "Rolling did not start or finished too early.");
                Require(!other.GetComponent<RestaurantPreparationAction>().RefreshAuthoritative(rolling.Station)
                    && !RestaurantInteractionRules.TryInteract(other, rolling.Station), "A second player took over the rolling dough.");
                RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Pizza-rolling.png");
                input.SetInteractionHeld(false);
                Require(!rolling.IsWorking && rolling.Seconds == 0 && rolling.Station.Item.Definition.Identifier == 15, "Release did not reset rolling.");
                input.Interact();
                Require(actor.Item.Identifier == id && rolling.Station.Item.IsEmpty, "Tap did not recover unrolled dough.");
                input.Interact(); input.SetInteractionHeld(true); yield return new WaitForSeconds(1.45f); input.SetInteractionHeld(false);
                Require(rolling.Station.Item.Identifier == id && rolling.Station.Item.Definition.Identifier == 16 && !rolling.CanPrepare,
                    "Rolling did not preserve the portion or repeated on flat dough.");
                input.Interact(); yield return null;
                Require(actor.Item.Identifier == id && actor.Item.Definition.Identifier == 16 && actor.CarryPoint != null, "Flat dough could not be carried.");
                var visual = actor.transform.Cast<Transform>().Single(child => child.name == actor.Item.Definition.VisualPrefab.name + "(Clone)");
                Require(visual.GetComponentsInChildren<Collider>().Length == 0 && visual.GetComponentsInChildren<Renderer>().Single().bounds.size.y < 0.15f,
                    "Rolled dough is not flat or has ingredient colliders.");
                RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Pizza-flat.png");
                Place(actor, supply); Require(!RestaurantInteractionRules.TryInteract(actor, supply) && actor.Item.Identifier == id, "Flat dough reverted at the supply.");
                Place(actor, trash); Require(RestaurantInteractionRules.TryInteract(actor, trash) && actor.Item.IsEmpty, "Dough could not be discarded.");
            }
        }
        private static void Place(RestaurantCarrier actor, RestaurantStation station, float x = 0)
        {
            actor.GetComponent<PlayerMovementResolver>().SimulationEnabled = false;
            var motor = actor.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = station.transform.position + new Vector3(x, 1.08f, -1.7f);
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            var rotation = actor.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity; Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static void Finish(string message, int code)
        {
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Pizza-local.result"), message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
