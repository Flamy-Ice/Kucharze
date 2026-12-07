using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

namespace ModularMovement
{
    // Exercises the complete plate/bun/cooked-meat workflow through the authored station controller.
    public static class RestaurantBurgerChecks
    {
        public static IEnumerator Run(RestaurantCarrier actor, RestaurantCarrier other)
        {
            var stations = UnityEngine.Object.FindObjectsByType<RestaurantStation>();
            var plates = Supply(stations, 5); var buns = Supply(stations, 4); var meat = Supply(stations, 1);
            var stove = stations.Single(item => item.Kind == RestaurantStationKind.Stove);
            var trash = stations.Single(item => item.Kind == RestaurantStationKind.Trash);
            var counter = stations.Where(item => item.Kind == RestaurantStationKind.Counter && item.Item.IsEmpty
                && item.GetComponent<RestaurantAssemblyCounter>() != null && Mathf.Abs(item.transform.position.z) < 0.1f).OrderBy(item => item.transform.position.x).First();
            Require(actor.Item.IsEmpty && other.Item.IsEmpty, "Burger checks need empty hands.");
            Place(actor, plates); yield return null;
            Interact(actor, plates); ulong plateId = actor.Item.Identifier;
            Require(actor.Item.Definition == actor.Catalog.Find(5), "Plate stack did not supply a clean plate.");
            Place(actor, counter); yield return null; Interact(actor, counter);
            Require(actor.Item.IsEmpty && counter.Item.Identifier == plateId && counter.Item.Definition == actor.Catalog.Find(5), "Could not put clean plate on counter.");
            Place(actor, buns); yield return null; Interact(actor, buns);
            Require(actor.Item.Definition == actor.Catalog.Find(4), "Bun supply did not provide a bun.");
            Place(actor, counter); yield return null; yield return null;
            Require(UnityEngine.Object.FindObjectsByType<TMP_Text>().Any(label => label.text.Contains("Assemble Bun on Plate")), "The assembly prompt did not describe adding bun.");
            Interact(actor, counter); yield return null;
            Require(actor.Item.IsEmpty && counter.Item.Identifier == plateId && counter.Item.Definition == actor.Catalog.Find(6), "Bun addition lost the plate or ingredient ownership.");
            CheckVisual(counter, counter.Item.Definition);
            var burntCounter = stations.First(item => item.Kind == RestaurantStationKind.Counter && !item.Item.IsEmpty && item.Item.Definition == actor.Catalog.Find(3));
            Place(other, burntCounter); Require(RestaurantInteractionRules.TryInteract(other, burntCounter), "Could not take previously burnt test meat.");
            Place(other, counter); uint revision = counter.Revision;
            Require(!RestaurantInteractionRules.TryInteract(other, counter) && other.Item.Definition == actor.Catalog.Find(3) && counter.Revision == revision,
                "Burnt meat was consumed or changed the plated bun.");
            Place(other, trash); Require(RestaurantInteractionRules.TryInteract(other, trash), "Could not discard rejected burnt meat.");
            Place(actor, meat); yield return null; Interact(actor, meat);
            Place(actor, counter); yield return null;
            Require(!RestaurantInteractionRules.TryInteract(actor, counter) && actor.Item.Definition == actor.Catalog.Find(1) && counter.Revision == revision,
                "Raw meat completed a burger.");
            Place(actor, stove); yield return null; Interact(actor, stove);
            yield return new WaitForSeconds(stove.GetComponent<RestaurantStove>().Cooking.CookSeconds + 0.15f);
            Interact(actor, stove);
            Require(actor.Item.Definition == actor.Catalog.Find(2) && actor.Item.HeatingSeconds == 0, "Could not take cooked meat with reset heating time.");
            Place(actor, counter); yield return null; Interact(actor, counter); yield return null;
            Require(actor.Item.IsEmpty && counter.Item.Identifier == plateId && counter.Item.Definition == actor.Catalog.Find(7), "Cooked meat did not complete the original plate.");
            CheckVisual(counter, counter.Item.Definition);
            RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Burger-preview.png");
            Interact(actor, counter); yield return new WaitForSeconds(0.2f);
            Require(actor.Item.Identifier == plateId && actor.Item.Definition == actor.Catalog.Find(7)
                && actor.GetComponent<RestaurantCarryAnimation>().IsHolding, "Finished burger could not be carried.");
            CheckVisual(actor, actor.Item.Definition);
            Place(actor, stove); yield return null;
            Require(RestaurantInteractionRules.TryInteract(actor, stove) && actor.Item.IsEmpty && stove.Item.Identifier == plateId, "Stove rejected a plated burger.");
            yield return new WaitForSeconds(0.25f);
            Require(stove.Item.Definition.Identifier == 7 && stove.Item.HeatingSeconds == 0, "Stove heated a plated burger.");
            Interact(actor, stove);
            var otherCounter = stations.First(item => item != counter && item.Kind == RestaurantStationKind.Counter && item.Item.IsEmpty);
            Place(actor, otherCounter); yield return null; Interact(actor, otherCounter); yield return null; Interact(actor, otherCounter);
            Require(actor.Item.Identifier == plateId && actor.Item.Definition == actor.Catalog.Find(7), "Ordinary transfer lost the burger.");
            Place(actor, trash); yield return null; Interact(actor, trash); yield return new WaitForSeconds(0.2f);
            IEnumerator plateCleanup = RestaurantPlateTestCleanup.ReturnHeld(actor);
            while (plateCleanup.MoveNext()) yield return plateCleanup.Current;
            yield return new WaitForSeconds(0.2f);
            Require(actor.Item.IsEmpty && !actor.GetComponent<RestaurantCarryAnimation>().IsHolding && trash.Item.IsEmpty, "Discard left assembled food behind.");
            Debug.Log("PASS: real plate/bun supplies, assembly prompts/stage visuals, raw/burnt rejection, cooking, complete burger identity, carrying/transfers, stove rejection and disposal.");
        }
        private static RestaurantStation Supply(RestaurantStation[] stations, int id) => stations.Single(item => item.Kind == RestaurantStationKind.IngredientSupply && item.SuppliedIngredient != null && item.SuppliedIngredient.Identifier == id);
        private static void CheckVisual(Component owner, RestaurantItemDefinition definition)
        {
            var visual = owner.transform.Cast<Transform>().Where(child => child.name == definition.VisualPrefab.name + "(Clone)").ToArray();
            Require(visual.Length == 1 && visual[0].GetComponentsInChildren<Collider>().Length == 0, "Assembled visual was missing, duplicated or collidable.");
        }
        private static void Interact(RestaurantCarrier carrier, RestaurantStation station)
        {
            var controller = carrier.GetComponent<RestaurantInteractionController>();
            Require(controller.Target == station, "Target selection did not choose " + station.name);
            controller.Interact();
        }
        private static void Place(RestaurantCarrier carrier, RestaurantStation station)
        {
            carrier.GetComponent<PlayerMovementResolver>().SimulationEnabled = false;
            var motor = carrier.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation();
            snapshot.Position = station.transform.position + new Vector3(0, 1.08f, -1.7f);
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            var rotation = carrier.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity;
            Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
