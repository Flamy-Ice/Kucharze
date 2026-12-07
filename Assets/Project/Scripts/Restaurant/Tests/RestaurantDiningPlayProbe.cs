using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Plays two real orders from plate checkout through cooking, eating, washing and return.
    public sealed class RestaurantDiningPlayProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if ((!Application.isEditor && !Debug.isDebugBuild) || !Environment.GetCommandLineArgs().Contains("-kucharze-dining-local")) return;
            new GameObject("Explicit Dining Play Probe").AddComponent<RestaurantDiningPlayProbe>();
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
            Finish("PASS: real normal/magic orders, finite stock, actual cooking/assembly, serving, eating, dirty plates, wash interruption, return and guest progression.", 0);
        }
        private IEnumerator Run()
        {
            var actors = RestaurantProbePlayers.EnsurePair();
            foreach (var candidate in actors) candidate.GetComponent<RestaurantInteractionInput>().enabled = false;
            var actor = actors[0]; var other = actors[1]; var controller = actor.GetComponent<RestaurantInteractionController>();
            var pool = FindObjectsByType<RestaurantPlatePool>().Single();
            var table = FindObjectsByType<RestaurantDiningTable>().Single();
            var sink = FindObjectsByType<RestaurantPreparationStation>().Single(work => work.Preparation.Input.Identifier == 14);
            var matcha = FindObjectsByType<RestaurantPreparationStation>().Single(work => work.Preparation.Input.Identifier == 7);
            var stations = FindObjectsByType<RestaurantStation>();
            var rack = stations.Single(station => station.GetComponent<RestaurantPlateRack>() != null);
            var buns = stations.Single(station => station.SuppliedIngredient != null && station.SuppliedIngredient.Identifier == 4);
            var meat = stations.Single(station => station.SuppliedIngredient != null && station.SuppliedIngredient.Identifier == 1);
            var stove = stations.Single(station => station.Kind == RestaurantStationKind.Stove);
            var counter = stations.First(station => station.Kind == RestaurantStationKind.Counter);
            yield return null;
            Require(pool.AvailableCount == 10, "Initial stock is not ten.");
            Place(actor, sink.Station); yield return null; controller.Interact();
            for (int kind = 1; kind <= 13; kind++)
            {
                actor.SetItem(new RestaurantItem((ulong)(97000 + kind), actor.Catalog.Find(kind))); actor.NotifyChanged();
                controller.Interact(); controller.SetInteractionHeld(true); yield return new WaitForSeconds(0.25f); controller.SetInteractionHeld(false);
                Require(!sink.IsWorking && sink.Seconds == 0 && sink.Station.Item.Definition.Identifier == kind,
                    "Holding interaction washed an ordinary stored item.");
                controller.Interact();
                Require(actor.Item.Identifier == (ulong)(97000 + kind) && sink.Station.Item.IsEmpty, "Sink storage pickup changed an item.");
            }
            actor.SetItem(default); actor.NotifyChanged();
            Place(other, meat, 0.6f);
            for (int meal = 0; meal < 2; meal++)
            {
                float deadline = Time.time + 8;
                while (table.Phase != RestaurantDiningPhase.Waiting) { Require(Time.time < deadline, "No new guest order."); yield return null; }
                Require(table.RequestedDish.Identifier == (meal == 0 ? 7 : 12), "Guest did not alternate normal and magic burger orders.");
                Place(actor, rack); Require(RestaurantInteractionRules.TryInteract(actor, rack), "Could not take a clean plate."); ulong plateId = actor.Item.Identifier;
                Require(pool.AvailableCount == 9, "Plate checkout did not reduce stock.");
                Place(actor, buns); Require(RestaurantInteractionRules.TryInteract(actor, buns), "Could not add bun from supply.");
                Place(actor, counter); Require(RestaurantInteractionRules.TryInteract(actor, counter), "Could not store plated bun.");
                Place(actor, meat); Require(RestaurantInteractionRules.TryInteract(actor, meat), "Could not take raw meat.");
                Place(actor, stove); Require(RestaurantInteractionRules.TryInteract(actor, stove), "Could not place meat on stove.");
                yield return new WaitForSeconds(2.15f);
                Require(RestaurantInteractionRules.TryInteract(actor, stove) && actor.Item.Definition.Identifier == 2, "Meat did not cook.");
                Place(actor, counter); Require(RestaurantInteractionRules.TryInteract(actor, counter) && RestaurantInteractionRules.TryInteract(actor, counter), "Burger did not assemble and collect.");
                if (meal == 1)
                {
                    Place(actor, matcha.Station); yield return null; controller.Interact();
                    controller.SetInteractionHeld(true); yield return new WaitForSeconds(2.4f); controller.SetInteractionHeld(false);
                    Require(matcha.Station.Item.Definition.Identifier == 12, "Magic burger did not prepare.");
                    controller.Interact();
                }
                Place(other, meat, 0.6f); Require(RestaurantInteractionRules.TryInteract(other, meat), "Could not obtain wrong food for order check.");
                Place(other, table.Station, 0.6f);
                ulong wrongId = other.Item.Identifier;
                Require(RestaurantInteractionRules.TryInteract(other, table.Station) && other.Item.IsEmpty && table.Phase == RestaurantDiningPhase.Waiting, "Wrong food could not be stored.");
                yield return new WaitForSeconds(0.3f);
                Require(table.Phase == RestaurantDiningPhase.Waiting && table.Station.Item.Identifier == wrongId
                    && RestaurantInteractionRules.TryInteract(other, table.Station) && other.Item.Identifier == wrongId, "Wrong food was eaten or could not be recovered.");
                Place(other, meat, 0.6f); Require(RestaurantInteractionRules.TryInteract(other, meat), "Could not return wrong test ingredient.");
                Place(actor, table.Station); yield return null;
                RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Dining-order.png");
                Require(RestaurantInteractionRules.TryInteract(actor, table.Station) && actor.Item.IsEmpty && table.Station.Item.Identifier == plateId, "Correct dish was not served.");
                Require(!RestaurantInteractionRules.TryInteract(actor, table.Station), "A meal could be taken while the guest was eating.");
                yield return new WaitForSeconds(0.5f);
                RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Dining-eating.png");
                deadline = Time.time + 8;
                while (table.Phase != RestaurantDiningPhase.Dirty) { Require(Time.time < deadline, "Guest did not finish eating."); yield return null; }
                Require(table.Station.Item.Identifier == plateId && table.Station.Item.Definition.Identifier == 14, "Guest did not leave the same dirty plate.");
                yield return new WaitForSeconds(0.4f);
                Require(table.Phase == RestaurantDiningPhase.Dirty && !table.HasGuest, "Guest stayed seated or another guest took a dirty table.");
                RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Dining-dirty.png");
                Require(RestaurantInteractionRules.TryInteract(actor, table.Station), "Could not collect dirty plate.");
                Place(actor, rack); Require(!RestaurantInteractionRules.TryInteract(actor, rack), "Unwashed plate returned to clean stock.");
                Place(actor, sink.Station); yield return null; controller.Interact();
                controller.SetInteractionHeld(true); yield return new WaitForSeconds(0.6f);
                Require(sink.IsWorking, "Washing did not start while holding interaction.");
                controller.SetInteractionHeld(false);
                Require(sink.Seconds == 0 && sink.Station.Item.Definition.Identifier == 14, "Interrupted washing cleaned the plate.");
                controller.SetInteractionHeld(true);
                yield return new WaitForSeconds(1);
                RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Dining-washing.png");
                yield return new WaitForSeconds(2.4f); controller.SetInteractionHeld(false);
                Require(sink.Station.Item.Identifier == plateId && sink.Station.Item.Definition.Identifier == 5 && pool.AvailableCount == 9, "Sink did not clean the plate or returned it automatically.");
                controller.Interact();
                Place(actor, rack); Require(RestaurantInteractionRules.TryInteract(actor, rack) && actor.Item.IsEmpty && pool.AvailableCount == 10, "Washed plate did not return to rack.");
            }
            Require(table.MealsFinished == 2 && pool.AvailableCount == pool.Capacity, "Two meals changed the total plate budget.");
        }
        private static void Place(RestaurantCarrier carrier, RestaurantStation station, float x = 0)
        {
            carrier.GetComponent<PlayerMovementResolver>().SimulationEnabled = false;
            var motor = carrier.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = station.transform.position + new Vector3(x, 1.08f, -1.7f);
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            var rotation = carrier.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity; Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static void Finish(string message, int code)
        {
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Dining-local.result"), message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
