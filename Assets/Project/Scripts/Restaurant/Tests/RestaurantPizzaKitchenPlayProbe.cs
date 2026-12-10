using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Plays both pizza orders from raw ingredients through baking, eating and plate return.
    public sealed class RestaurantPizzaKitchenPlayProbe : MonoBehaviour
    {
        private RestaurantCarrier actor;
        private RestaurantStation[] stations;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if ((!Application.isEditor && !Debug.isDebugBuild) || !Environment.GetCommandLineArgs().Contains("-kucharze-pizza-kitchen")) return;
            new GameObject("Explicit Pizza Kitchen Probe").AddComponent<RestaurantPizzaKitchenPlayProbe>();
        }
        private IEnumerator Start()
        {
            var stack = new Stack<IEnumerator>(); stack.Push(Run());
            while (stack.Count > 0)
            {
                object step;
                try
                {
                    var current = stack.Peek();
                    if (!current.MoveNext()) { stack.Pop(); continue; }
                    step = current.Current;
                    if (step is IEnumerator nested) { stack.Push(nested); continue; }
                }
                catch (Exception exception) { Finish("FAILED: " + exception, 1); yield break; }
                yield return step;
            }
            Finish("PASS: both pizza orders, raw sources, sauce before cheese, early-cheese rejection without item loss, timed spreading, built-in chocolate finishing, oven ready/burnt, eating, washing and finite stock return.", 0);
        }
        private IEnumerator Run()
        {
            var actors = RestaurantProbePlayers.EnsurePair();
            Require(actors.Length == 2, "Expected two development players.");
            foreach (var candidate in actors) { candidate.GetComponent<RestaurantInteractionInput>().enabled = false; candidate.GetComponent<PlayerMovementResolver>().SimulationEnabled = false; }
            actor = actors[0]; stations = FindObjectsByType<RestaurantStation>();
            var counter = stations.First(station => station.Kind == RestaurantStationKind.Counter);
            var oven = stations.Single(station => station.Kind == RestaurantStationKind.Stove);
            var rack = stations.Single(station => station.GetComponent<RestaurantPlateRack>() != null);
            var pool = FindObjectsByType<RestaurantPlatePool>().Single();
            var table = FindObjectsByType<RestaurantDiningTable>().Single();
            yield return null;
            Require(pool.Capacity == 10 && pool.AvailableCount == 10, "Pizza plate budget is not ten.");
            var toilet=Supply(30);
            Require(toilet.Kind==RestaurantStationKind.IngredientSupply && toilet.GetComponent<RestaurantPreparationStation>()==null
                && toilet.transform.Find("Cabinet")==null && toilet.transform.Find("Worktop")==null,"Toilet retained its old station/counter.");
            Transfer(toilet); ulong portion=actor.Item.Identifier;
            Place(actors[1],toilet); Require(RestaurantInteractionRules.TryInteract(actors[1],toilet)
                && actors[1].Item.Identifier!=portion,"Two players received the same chocolate item.");
            Require(RestaurantInteractionRules.TryInteract(actors[1],toilet) && actors[1].Item.IsEmpty,"Could not return the peer's chocolate.");
            Transfer(toilet); Require(actor.Item.IsEmpty,"Could not return raw chocolate to its source.");
            // The second actor stays clear of every test interaction.
            Place(actors[1], stations.Single(station => station.Kind == RestaurantStationKind.Trash), 0.6f);
            foreach (var surface in stations.Where(station => station.Kind != RestaurantStationKind.IngredientSupply && station.Kind != RestaurantStationKind.Trash))
                foreach (int kind in new[] {21})
                {
                    actor.SetItem(new RestaurantItem((ulong)(95000 + kind), actor.Catalog.Find(kind))); actor.NotifyChanged();
                    Transfer(surface); yield return null;
                    var controller = actor.GetComponent<RestaurantInteractionController>();
                    Require(controller.Target == surface, "Spreading surface is not targetable.");
                    controller.SetInteractionHeld(true); yield return new WaitForSeconds(0.9f); controller.SetInteractionHeld(false);
                    Require(surface.Item.Definition.Identifier == (kind == 21 ? 22 : 25), "Spreading failed on " + surface.name);
                    Transfer(surface); actor.SetItem(default); actor.NotifyChanged();
                }
            for (int meal = 0; meal < 2; meal++)
            {
                float deadline = Time.time + 8;
                while (table.Phase != RestaurantDiningPhase.Waiting) { Require(Time.time < deadline, "No pizza guest."); yield return null; }
                Require(table.RequestedDish.Identifier == (meal == 0 ? 28 : 34), "Wrong pizza order.");
                Take(17); Transfer(table.Station);
                yield return new WaitForSeconds(0.2f);
                Require(table.Phase == RestaurantDiningPhase.Waiting && table.Station.Item.Definition.Identifier == 17, "Guest ate a tomato.");
                Transfer(table.Station); Transfer(Supply(17));
                Take(15); yield return Work(15, 16); Transfer(counter);
                var spare = stations.First(station => station.Kind == RestaurantStationKind.Counter && station != counter);
                Take(19); yield return Work(19, 20);
                Reject(counter); Transfer(spare); Transfer(counter); Reject(spare); Transfer(counter);
                Take(17); yield return Work(17, 18); Transfer(counter);
                Transfer(spare); Reject(counter); Transfer(spare); Transfer(counter);
                yield return Work(21, 22); Transfer(counter);
                Transfer(spare); Transfer(counter); Transfer(counter);
                Require(actor.Item.Definition.Identifier == 25, "Cheese could not join fully spread sauce.");
                Transfer(oven); ulong pizzaId = oven.Item.Identifier;
                yield return new WaitForSeconds(4.15f);
                Require(oven.Item.Definition.Identifier == 26 && oven.Item.Identifier == pizzaId, "Pizza did not bake in four seconds.");
                Transfer(oven); Transfer(rack);
                Require(actor.Item.Definition.Identifier == 28 && pool.AvailableCount == 9 && pool.Owns(actor.Item), "Plating lost a real plate.");
                ulong plateId = actor.Item.Identifier;
                if (meal == 1)
                {
                    Transfer(counter); Take(30);
                    Reject(counter);
                    Transfer(spare);
                    yield return Complete(spare.GetComponent<RestaurantPreparationStation>(), 31); Transfer(spare);
                    Transfer(counter);
                    yield return Complete(counter.GetComponent<RestaurantPreparationStation>(), 34); Transfer(counter);
                    Require(actor.Item.Identifier == plateId, "Chocolate work lost the plate.");
                }
                yield return null;
                RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Pizza-carry.png");
                Transfer(table.Station);
                Require(table.Phase == RestaurantDiningPhase.Eating && table.Station.Item.Identifier == plateId, "Correct pizza was not served.");
                RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Pizza-kitchen.png");
                deadline = Time.time + 8;
                while (table.Phase != RestaurantDiningPhase.Dirty) { Require(Time.time < deadline, "Guest did not finish pizza."); yield return null; }
                Require(table.Station.Item.Definition.Identifier == 14 && table.Station.Item.Identifier == plateId, "Dirty plate identity changed.");
                Transfer(table.Station); Place(actor, rack);
                Require(!RestaurantInteractionRules.TryInteract(actor, rack), "Dirty plate returned to clean stock.");
                yield return Work(14, 5); Transfer(rack);
                Require(actor.Item.IsEmpty && pool.AvailableCount == 10, "Washed plate did not return to stock.");
            }
            actor.SetItem(new RestaurantItem(99001, actor.Catalog.Find(25))); actor.NotifyChanged(); Transfer(oven);
            yield return new WaitForSeconds(5.65f);
            Require(oven.Item.Definition.Identifier == 27, "Pizza did not burn after extra 1.5 seconds.");
            Transfer(oven); Transfer(rack);
            Require(actor.Item.Definition.Identifier == 29, "Burnt pizza could not be plated.");
            Transfer(table.Station); yield return new WaitForSeconds(0.2f);
            Require(table.Phase != RestaurantDiningPhase.Eating, "Guest ate burnt pizza."); Transfer(table.Station);
            Transfer(stations.Single(station => station.Kind == RestaurantStationKind.Trash));
            Require(actor.Item.Definition.Identifier == 14, "Trash destroyed a pizza plate.");
            yield return Work(14, 5); Transfer(rack);
            Take(19); Transfer(oven); yield return new WaitForSeconds(0.2f);
            Require(oven.Item.Definition.Identifier == 19 && oven.Item.HeatingSeconds == 0, "Oven heated cheese alone."); Transfer(oven); Transfer(Supply(19));
            Require(table.MealsFinished == 2 && pool.AvailableCount == 10, "Pizza service lost dishes.");
        }
        private RestaurantStation Supply(int id) => stations.Single(station => station.SuppliedIngredient != null && station.SuppliedIngredient.Identifier == id);
        private RestaurantPreparationStation WorkStation(int input) => input == 21 ? stations.First(station => station.Kind == RestaurantStationKind.Counter).GetComponent<RestaurantPreparationStation>()
            : FindObjectsByType<RestaurantPreparationStation>().Single(work => work.GetPreparation(new RestaurantItem(99999, actor.Catalog.Find(input))) != null);
        private void Take(int id) { Transfer(Supply(id)); Require(!actor.Item.IsEmpty && actor.Item.Definition.Identifier == id, "Source failed: " + id); }
        private IEnumerator Work(int input, int output)
        {
            var work = WorkStation(input); Transfer(work.Station); yield return Complete(work, output); Transfer(work.Station);
        }
        private IEnumerator Complete(RestaurantPreparationStation work, int output)
        {
            Place(actor, work.Station); ulong id = work.Station.Item.Identifier;
            var action = actor.GetComponent<RestaurantPreparationAction>(); float deadline = Time.time + work.Preparation.Duration + 2;
            while (work.Station.Item.Definition.Identifier != output)
            {
                Require(Time.time < deadline && action.RefreshAuthoritative(work.Station), "Work did not advance: " + work.name);
                yield return null;
            }
            Require(work.Station.Item.Identifier == id && !work.IsWorking, "Work changed item identity or stayed active.");
        }
        private void Transfer(RestaurantStation station) { Place(actor, station); Require(RestaurantInteractionRules.TryInteract(actor, station), "Transfer failed at " + station.name + " held=" + (actor.Item.IsEmpty ? 0 : actor.Item.Definition.Identifier)); }
        private void Reject(RestaurantStation station)
        {
            var held = actor.Item; var stored = station.Item; Place(actor, station);
            Require(!RestaurantInteractionRules.TryInteract(actor, station) && actor.Item.Identifier == held.Identifier
                && actor.Item.Definition == held.Definition && station.Item.Identifier == stored.Identifier
                && station.Item.Definition == stored.Definition, "Early cheese changed or consumed an ingredient.");
        }
        private static void Place(RestaurantCarrier carrier, RestaurantStation station, float x = 0)
        {
            var motor = carrier.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = station.transform.position + new Vector3(x, 1.08f, -1.7f);
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            var rotation = carrier.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity; Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static void Finish(string message, int code)
        {
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Pizza-kitchen.result"), message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
