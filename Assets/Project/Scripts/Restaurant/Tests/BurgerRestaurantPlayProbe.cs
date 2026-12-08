using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Exercises the saved restaurant only when explicitly requested by a batch validation command.
    public sealed class BurgerRestaurantPlayProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isEditor && Environment.GetCommandLineArgs().Contains("-burger-restaurant-probe"))
                new GameObject("Explicit restaurant layout probe").AddComponent<BurgerRestaurantPlayProbe>();
        }
        private IEnumerator Start()
        {
            var run = Run();
            while (true)
            {
                object step;
                try { if (!run.MoveNext()) break; step = run.Current; }
                catch (Exception exception) { Finish("FAILED: " + exception, 1); yield break; }
                yield return step;
            }
            Finish("PASS: exactly one collision-tested doorway, blocked wall/pass crossings, reachable stations, regular/magic burgers, pass transfer, guest orders, washing and ten-plate conservation.", 0);
        }
        private IEnumerator Run()
        {
            yield return null;
            var actor = FindObjectsByType<RestaurantCarrier>().Single();
            actor.GetComponent<RestaurantInteractionInput>().enabled = false;
            var controller = actor.GetComponent<RestaurantInteractionController>(); controller.enabled = false;
            var resolver = actor.GetComponent<PlayerMovementResolver>(); resolver.ManualSimulation = true;
            for (int z = -3; z <= 4; z++)
            {
                Place(actor, new Vector3(-2.7f, 1.08f, z * 2)); resolver.SimulationEnabled = true;
                for (int step = 0; step < 75; step++) resolver.Simulate(1f / 60, new PlayerInputSnapshot { Move = Vector2.right });
                Require(z == -1 ? actor.transform.position.x > 1 : actor.transform.position.x < -.5f,
                    "Unexpected wall/door crossing at row " + z);
            }
            Place(actor, new Vector3(2, 1.08f, -2)); resolver.SimulationEnabled = true;
            for (int step = 0; step < 75; step++) resolver.Simulate(1f / 60, new PlayerInputSnapshot { Move = Vector2.left });
            Require(actor.transform.position.x < -2, "Door is not traversable from the kitchen.");
            var stations = FindObjectsByType<RestaurantStation>();
            foreach (var station in stations)
            {
                Approach(actor, station);
                Require(RestaurantInteractionRules.CanReach(actor, station), "Cannot reach " + station.name + " at " + station.transform.position);
            }
            var pool = FindObjectsByType<RestaurantPlatePool>().Single();
            var rack = stations.Single(s => s.GetComponent<RestaurantPlateRack>() != null);
            var bun = stations.Single(s => s.SuppliedIngredient != null && s.SuppliedIngredient.Identifier == 4);
            var meat = stations.Single(s => s.SuppliedIngredient != null && s.SuppliedIngredient.Identifier == 1);
            var stove = stations.First(s => s.Kind == RestaurantStationKind.Stove);
            var pass = stations.Single(s => s.Kind == RestaurantStationKind.Counter && Mathf.Abs(s.transform.position.z) < .1f && Mathf.Abs(s.transform.position.x) < .1f);
            var sink = FindObjectsByType<RestaurantPreparationStation>().Single(s => s.Preparation.Input.Identifier == 14);
            var matcha = FindObjectsByType<RestaurantPreparationStation>().Single(s => s.Preparation.Input.Identifier == 7);
            Require(pool.AvailableCount == 10, "Initial plate stock.");
            for (int meal = 0; meal < 2; meal++)
            {
                int dish = meal == 0 ? 7 : 12;
                float deadline = Time.time + 10;
                RestaurantDiningTable table;
                while ((table = FindObjectsByType<RestaurantDiningTable>().FirstOrDefault(t => t.HasGuest && t.RequestedDish.Identifier == dish)) == null)
                { Require(Time.time < deadline, "Guest order missing."); yield return null; }
                if (table.Phase == RestaurantDiningPhase.Thinking) table.Advance(3.1f);
                if (table.Phase == RestaurantDiningPhase.AwaitingOrder)
                {
                    Approach(actor, table.Station); controller.enabled = true; yield return null;
                    controller.SetInteractionHeld(true); controller.SetInteractionHeld(false); controller.enabled = false;
                    Require(table.Phase == RestaurantDiningPhase.Waiting, "Work input did not take the order.");
                }
                Take(actor, rack); ulong plate = actor.Item.Identifier;
                Take(actor, bun); Take(actor, pass); Take(actor, meat); Take(actor, stove);
                yield return new WaitForSeconds(2.15f);
                Take(actor, stove); Require(actor.Item.Definition.Identifier == 2, "Meat did not cook.");
                Take(actor, pass); Take(actor, pass);
                if (meal == 1)
                {
                    Take(actor, matcha.Station); Approach(actor, matcha.Station);
                    yield return Work(actor, matcha, 2.2f); Take(actor, matcha.Station);
                }
                Require(actor.Item.Definition.Identifier == dish, "Assembled wrong burger.");
                Take(actor, pass);
                // Collect from the guest side of the connecting counter, using its real reach ray.
                Place(actor, pass.transform.position + new Vector3(-1.7f, 1.08f, 0));
                actor.GetComponent<PlayerRotation>().ResolvedModel.rotation = Quaternion.LookRotation(Vector3.right);
                Require(RestaurantInteractionRules.TryInteract(actor, pass), "Guest side of service counter is inaccessible.");
                Take(actor, table.Station);
                yield return new WaitForSeconds(8.2f);
                Require(table.Phase == RestaurantDiningPhase.Dirty && table.Station.Item.Identifier == plate, "Guest did not leave the original dirty plate.");
                Take(actor, table.Station); Take(actor, sink.Station);
                yield return Work(actor, sink, 3.3f); Take(actor, sink.Station); Take(actor, rack);
                Require(actor.Item.IsEmpty && pool.AvailableCount == 10, "Plate did not return to stock.");
            }
            Place(actor, new Vector3(4, 1.08f, 0));
            yield return new WaitForSeconds(1);
            RestaurantLocalInteractionProbe.Capture(Camera.main, "BurgerRestaurant-preview.png");
        }
        private static IEnumerator Work(RestaurantCarrier actor, RestaurantPreparationStation station, float seconds)
        {
            var action = actor.GetComponent<RestaurantPreparationAction>(); float end = Time.time + seconds;
            while (Time.time < end) { action.RefreshAuthoritative(station.Station); yield return null; }
            action.CancelAuthoritative();
        }
        internal static void Take(RestaurantCarrier actor, RestaurantStation station)
        { Approach(actor, station); Require(RestaurantInteractionRules.TryInteract(actor, station), "Interaction failed: " + station.name); }
        internal static void Approach(RestaurantCarrier actor, RestaurantStation station)
        {
            var body = actor.GetComponent<CharacterController>();
            foreach (Vector3 offset in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                Vector3 position = station.transform.position + Vector3.up * 1.08f + offset * 1.7f;
                Vector3 center = position + body.center;
                float half = Mathf.Max(0, body.height / 2 - body.radius);
                bool blocked = Physics.OverlapCapsule(center + Vector3.up * half, center - Vector3.up * half,
                    body.radius * .95f, ~0, QueryTriggerInteraction.Ignore).Any(hit => hit.GetComponentInParent<RestaurantCarrier>() == null);
                if (blocked) continue;
                Place(actor, position);
                actor.GetComponent<PlayerRotation>().ResolvedModel.rotation = Quaternion.LookRotation(-offset);
                if (RestaurantInteractionRules.CanReach(actor, station)) return;
            }
            throw new InvalidOperationException("No collision-free approach to " + station.name + " at " + station.transform.position);
        }
        private static void Place(RestaurantCarrier actor, Vector3 position)
        {
            actor.GetComponent<PlayerMovementResolver>().SimulationEnabled = false;
            var motor = actor.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = position;
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            var rotation = actor.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity;
            Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static void Finish(string message, int code)
        {
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "BurgerRestaurant-play.result"), message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#endif
        }
    }
}
