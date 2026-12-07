using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

namespace ModularMovement
{
    // Checks hand assembly at supplies and surface assembly that stops stove heating.
    public static class RestaurantAssemblySurfaceChecks
    {
        public static IEnumerator Run(RestaurantCarrier actor)
        {
            var stations = UnityEngine.Object.FindObjectsByType<RestaurantStation>();
            var buns = Supply(stations, 4); var plates = Supply(stations, 5); var fridge = Supply(stations, 1);
            var stove = stations.Single(item => item.Kind == RestaurantStationKind.Stove);
            var counter = stations.First(item => item.Kind == RestaurantStationKind.Counter && item.Item.IsEmpty);
            var trash = stations.Single(item => item.Kind == RestaurantStationKind.Trash);
            Place(actor, stove); yield return null;
            for (int kind = 4; kind <= 11; kind++)
            {
                actor.SetItem(new RestaurantItem((ulong)(80000 + kind), actor.Catalog.Find(kind))); actor.NotifyChanged();
                Require(stove.GetComponent<RestaurantStove>().CanAccept(actor.Item) && !stove.GetComponent<RestaurantStove>().CanHeat(actor.Item), "Storage and heating eligibility were not separate.");
                Interact(actor, stove);
                yield return new WaitForSeconds(0.2f);
                Require(actor.Item.IsEmpty && stove.Item.Identifier == (ulong)(80000 + kind) && stove.Item.Definition.Identifier == kind
                    && stove.Item.HeatingSeconds == 0 && !stove.GetComponentsInChildren<Canvas>(true).Any(canvas => canvas.gameObject.activeInHierarchy),
                    "An ordinary stove item was rejected or heated.");
                Interact(actor, stove);
                Require(stove.Item.IsEmpty && actor.Item.Identifier == (ulong)(80000 + kind), "Could not take an ordinary item from stove.");
                actor.SetItem(default); actor.NotifyChanged();
            }
            Place(actor, plates); yield return null; Interact(actor, plates);
            ulong plateId = actor.Item.Identifier;
            Place(actor, buns); yield return null; yield return null;
            Require(UnityEngine.Object.FindObjectsByType<TMP_Text>().Any(text => text.text.Contains("in hands")), "Supply prompt did not describe hand assembly.");
            Interact(actor, buns); yield return null;
            Require(actor.Item.Identifier == plateId && actor.Item.Definition.Identifier == 6 && buns.Item.IsEmpty, "Bun supply did not keep the plated bun in hands.");
            Require(!RestaurantInteractionRules.TryInteract(actor, buns) && actor.Item.Definition.Identifier == 6, "A repeated supply action duplicated bun.");
            Place(actor, counter); yield return null; Interact(actor, counter); yield return null;
            Require(actor.Item.IsEmpty && counter.Item.Identifier == plateId, "Ordinary placement did not leave the held set on a counter.");
            Interact(actor, counter); Place(actor, trash); yield return null; Interact(actor, trash);
            IEnumerator cleanup = RestaurantPlateTestCleanup.ReturnHeld(actor);
            while (cleanup.MoveNext()) yield return cleanup.Current;
            foreach (int kind in new[] { 1, 3 })
            {
                actor.SetItem(new RestaurantItem((ulong)(50000 + kind), actor.Catalog.Find(kind))); actor.NotifyChanged();
                Place(actor, plates); yield return null; Interact(actor, plates);
                int expected = kind == 1 ? 10 : 11;
                Require(actor.Item.Definition.Identifier == expected && plates.Item.IsEmpty, "Plate supply did not accept raw/burnt meat.");
                Place(actor, buns); yield return null;
                Require(!RestaurantInteractionRules.TryInteract(actor, buns) && actor.Item.Definition.Identifier == expected, "Plated raw/burnt meat accepted bun.");
                Place(actor, trash); yield return null; Interact(actor, trash);
                cleanup = RestaurantPlateTestCleanup.ReturnHeld(actor);
                while (cleanup.MoveNext()) yield return cleanup.Current;
            }
            foreach (int heldKind in new[] { 5, 4 })
            {
                stove.SetItem(new RestaurantItem(51000, actor.Catalog.Find(2), 4.8f)); stove.NotifyChanged();
                actor.SetItem(new RestaurantItem(51001, actor.Catalog.Find(heldKind))); actor.NotifyChanged();
                Place(actor, stove);
                Require(RestaurantInteractionRules.TryInteract(actor, stove) && actor.Item.IsEmpty
                    && stove.Item.Definition.Identifier == (heldKind == 5 ? 8 : 9), "Stove combination was taken into hands instead of placed on stove.");
                ulong resultId = stove.Item.Identifier;
                yield return new WaitForSeconds(3.2f);
                Require(stove.Item.Identifier == resultId && stove.Item.Definition.Identifier == (heldKind == 5 ? 8 : 9) && stove.Item.HeatingSeconds == 0
                    && !stove.GetComponentsInChildren<Canvas>(true).Any(canvas => canvas.gameObject.activeInHierarchy), "An assembled stove item continued burning.");
                RestaurantLocalInteractionProbe.Capture(Camera.main, heldKind == 5 ? "Kucharze-Surface-plate.png" : "Kucharze-Surface-bun.png");
                Interact(actor, stove); Require(actor.Item.Identifier == resultId && stove.Item.IsEmpty, "Could not take combined food on the next action.");
                Place(actor, trash); yield return null; Interact(actor, trash);
            }
            Place(actor, fridge); yield return null; Interact(actor, fridge);
            Place(actor, stove); yield return null; Interact(actor, stove);
            yield return new WaitForSeconds(0.3f);
            actor.SetItem(new RestaurantItem(52000, actor.Catalog.Find(5))); actor.NotifyChanged();
            Interact(actor, stove);
            Require(actor.Item.IsEmpty && stove.Item.Definition.Identifier == 10 && stove.Item.Identifier == 52000, "Raw stove meat did not accept only the plate.");
            yield return new WaitForSeconds(2.2f);
            Require(stove.Item.Definition.Identifier == 10 && stove.Item.HeatingSeconds == 0, "Plating raw meat failed to stop cooking.");
            Interact(actor, stove); Place(actor, trash); yield return null; Interact(actor, trash);
            actor.SetItem(new RestaurantItem(53000, actor.Catalog.Find(5))); actor.NotifyChanged();
            counter.SetItem(new RestaurantItem(53001, actor.Catalog.Find(4))); counter.NotifyChanged();
            Place(actor, counter);
            Require(RestaurantInteractionRules.TryInteract(actor, counter) && actor.Item.IsEmpty && counter.Item.Identifier == 53000
                && counter.Item.Definition.Identifier == 6, "Held plate on an ordinary counter did not leave the combination on that counter.");
            Require(RestaurantInteractionRules.TryInteract(actor, counter), "Could not retrieve counter combination.");
            Place(actor, trash); yield return null; Interact(actor, trash);
            Debug.Log("PASS: supply assembly stays in hands; counter/stove assembly stays on surface; raw/burnt plate-only sets; stove heating stops and combined food can be picked up separately.");
        }
        private static RestaurantStation Supply(RestaurantStation[] stations, int id) => stations.Single(item => item.Kind == RestaurantStationKind.IngredientSupply && item.SuppliedIngredient != null && item.SuppliedIngredient.Identifier == id);
        private static void Interact(RestaurantCarrier actor, RestaurantStation station)
        {
            var controller = actor.GetComponent<RestaurantInteractionController>(); Require(controller.Target == station, "Incorrect assembly target."); controller.Interact();
        }
        private static void Place(RestaurantCarrier carrier, RestaurantStation station)
        {
            carrier.GetComponent<PlayerMovementResolver>().SimulationEnabled = false;
            var motor = carrier.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = station.transform.position + new Vector3(0, 1.08f, -1.7f);
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            var rotation = carrier.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity;
            Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
