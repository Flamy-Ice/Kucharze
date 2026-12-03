using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Checks real heating, transfers and the visible progress display in the authored restaurant.
    public static class RestaurantCookingChecks
    {
        public static IEnumerator Run(RestaurantCarrier actor, RestaurantCarrier other)
        {
            var stove = UnityEngine.Object.FindObjectsByType<RestaurantStove>().Single();
            var station = stove.GetComponent<RestaurantStation>();
            var view = stove.GetComponent<RestaurantCookingView>();
            var supply = UnityEngine.Object.FindObjectsByType<RestaurantStation>().Single(item => item.Kind == RestaurantStationKind.IngredientSupply && item.SuppliedIngredient != null && item.SuppliedIngredient.Identifier == 1);
            var counter = UnityEngine.Object.FindObjectsByType<RestaurantStation>().First(item => item.Kind == RestaurantStationKind.Counter && item.Item.IsEmpty);
            Require(!actor.Item.IsEmpty && actor.Item.Definition == stove.Cooking.Raw, "Cooking test needs the previously carried raw meat.");
            ulong identity = actor.Item.Identifier;
            Place(actor, station);
            Require(RestaurantInteractionRules.TryInteract(actor, station), "Could not put meat on the stove.");
            uint revision = station.Revision;
            yield return new WaitForSeconds(0.65f);
            Require(station.Item.Definition == stove.Cooking.Raw && station.Item.HeatingSeconds > 0.3f && station.Item.HeatingSeconds < 2,
                "Real-time raw heating did not advance correctly.");
            Require(station.Revision == revision && view.Status.StartsWith("COOKING"), "Progress invalidated pickup revision or its display is missing.");
            Require(RestaurantInteractionRules.TryInteract(actor, station), "Could not take partially heated meat.");
            float partial = actor.Item.HeatingSeconds;
            Require(partial == 0 && actor.Item.Definition == stove.Cooking.Raw, "Taking raw meat did not reset its timer while preserving its stage.");
            yield return new WaitForSeconds(0.25f);
            Require(actor.Item.HeatingSeconds == partial && station.Item.IsEmpty, "Held meat continued cooking or remained duplicated on stove.");
            Place(actor, counter); Require(RestaurantInteractionRules.TryInteract(actor, counter), "Could not store partial meat on a counter.");
            yield return new WaitForSeconds(0.25f);
            Require(counter.Item.Identifier == identity && counter.Item.HeatingSeconds == partial, "Counter lost progress or advanced cooking.");
            Require(RestaurantInteractionRules.TryInteract(actor, counter), "Could not retrieve partial meat.");
            Place(actor, station); Require(RestaurantInteractionRules.TryInteract(actor, station), "Could not resume heating.");
            yield return new WaitForSeconds(stove.Cooking.CookSeconds - partial + 0.15f);
            Require(station.Item.Definition == stove.Cooking.Cooked && station.Item.Identifier == identity && view.Status.StartsWith("READY"),
                "Ready stage, identity or its display was missing.");
            Require(station.transform.Cast<Transform>().Count(child => child.name == stove.Cooking.Cooked.VisualPrefab.name + "(Clone)") == 1,
                "Ready meat visual was missing or duplicated.");
            RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Cooking-ready.png");
            station.SetAuthority(false);
            float confirmed = station.Item.HeatingSeconds;
            yield return new WaitForSeconds(0.25f);
            Require(station.Item.HeatingSeconds == confirmed, "A non-authoritative stove advanced cooking.");
            station.SetAuthority(true);
            Require(RestaurantInteractionRules.TryInteract(actor, station), "Could not pick up ready meat.");
            Require(actor.Item.HeatingSeconds == 0 && actor.Item.Definition == stove.Cooking.Cooked, "Taking ready meat did not reset its timer while preserving its stage.");
            Place(actor, supply);
            Require(!RestaurantInteractionRules.TryInteract(actor, supply) && actor.Item.Definition == stove.Cooking.Cooked, "Fridge accepted cooked meat as raw stock.");
            Place(actor, counter); Require(RestaurantInteractionRules.TryInteract(actor, counter), "Could not place ready meat on counter.");
            confirmed = counter.Item.HeatingSeconds;
            yield return new WaitForSeconds(0.3f);
            Require(counter.Item.HeatingSeconds == confirmed && counter.Item.Definition == stove.Cooking.Cooked, "Ready meat burned away from stove.");
            Require(RestaurantInteractionRules.TryInteract(actor, counter), "Could not pick up ready meat from counter.");
            Place(actor, station); Require(RestaurantInteractionRules.TryInteract(actor, station), "Could not reheat ready meat.");
            Place(other, supply);
            Require(RestaurantInteractionRules.TryInteract(other, supply), "Second player could not get independent raw meat.");
            Place(other, station);
            Require(!RestaurantInteractionRules.TryInteract(other, station) && station.Item.Identifier == identity && !other.Item.IsEmpty,
                "Occupied stove accepted another player's ingredient.");
            Place(other, supply); Require(RestaurantInteractionRules.TryInteract(other, supply), "Could not return second player's raw meat.");
            yield return new WaitForSeconds(1);
            Require(station.Item.Definition == stove.Cooking.Cooked, "Replaced cooked meat did not receive a fresh burn window.");
            yield return new WaitForSeconds(stove.Cooking.BurnSeconds - 1 + 0.15f);
            Require(station.Item.Definition == stove.Cooking.Burnt && station.Item.Identifier == identity && view.Status == "BURNT", "Meat did not burn after its remaining heating time.");
            Place(other, station);
            bool first = RestaurantInteractionRules.TryInteract(actor, station);
            bool second = RestaurantInteractionRules.TryInteract(other, station);
            Require(first != second && actor.Item.Identifier == identity && other.Item.IsEmpty && station.Item.IsEmpty,
                "Two-player pickup duplicated or lost the burnt item.");
            Require(actor.Item.HeatingSeconds == 0 && actor.Item.Definition == stove.Cooking.Burnt, "Taking burnt meat did not reset its timer while preserving its stage.");
            Place(actor, counter); Require(RestaurantInteractionRules.TryInteract(actor, counter), "Could not set burnt meat aside on a counter.");
            yield return null;
            Require(counter.Item.Definition == stove.Cooking.Burnt, "Burnt state was lost during transfer.");
            Debug.Log("PASS: real stove heating/resume, cooked/burnt visuals and progress, paused hands/counter, authority, occupied stove, fridge rejection and two-player pickup.");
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
