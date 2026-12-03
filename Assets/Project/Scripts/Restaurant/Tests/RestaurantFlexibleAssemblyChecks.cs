using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Checks every ingredient order through real counter transfers and verifies each visible partial result.
    public static class RestaurantFlexibleAssemblyChecks
    {
        public static IEnumerator Run(RestaurantCarrier actor, RestaurantCarrier other, RestaurantStation counter = null)
        {
            if (counter == null) counter = UnityEngine.Object.FindObjectsByType<RestaurantStation>().First(item => item.Kind == RestaurantStationKind.Counter
                && item.Item.IsEmpty && item.GetComponent<RestaurantAssemblyCounter>() != null);
            Place(actor, counter, -0.3f); Place(other, counter, 0.3f);
            int sample = 0; bool capturedMeat = false, capturedBurger = false;
            foreach (var order in new[] { new[] { 2, 4, 5 }, new[] { 2, 5, 4 }, new[] { 4, 2, 5 }, new[] { 4, 5, 2 }, new[] { 5, 2, 4 }, new[] { 5, 4, 2 } })
            {
                for (int orientation = 0; orientation < 4; orientation++)
                {
                    ulong seed = (ulong)(30000 + sample++ * 10);
                    var first = new RestaurantItem(seed + (ulong)order[0], actor.Catalog.Find(order[0]));
                    var second = new RestaurantItem(seed + (ulong)order[1], actor.Catalog.Find(order[1]));
                    var third = new RestaurantItem(seed + (ulong)order[2], actor.Catalog.Find(order[2]));
                    counter.SetItem((orientation & 1) != 0 ? second : first); counter.NotifyChanged();
                    actor.SetItem((orientation & 1) != 0 ? first : second); actor.NotifyChanged();
                    yield return null;
                    Require(RestaurantInteractionRules.TryInteract(actor, counter) && actor.Item.IsEmpty, "First ingredient pair failed in Play Mode.");
                    yield return null;
                    CheckVisual(counter);
                    if (counter.Item.Definition.Identifier == 8 && !capturedMeat)
                    { RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-AnyOrder-meat-plate.png"); capturedMeat = true; }
                    if (counter.Item.Definition.Identifier == 9 && !capturedBurger)
                    { RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-AnyOrder-unplated.png"); capturedBurger = true; }
                    if ((orientation & 2) != 0)
                    {
                        Require(RestaurantInteractionRules.TryInteract(actor, counter), "Could not pick up a partial combination.");
                        other.SetItem(third); other.NotifyChanged();
                        Require(RestaurantInteractionRules.TryInteract(other, counter) && other.Item.IsEmpty, "Second player could not place the final component.");
                    }
                    else { actor.SetItem(third); actor.NotifyChanged(); }
                    Require(RestaurantInteractionRules.TryInteract(actor, counter) && actor.Item.IsEmpty
                        && counter.Item.Definition.Identifier == 7 && counter.Item.Identifier == seed + 5, "Final combination lost the burger or original plate identity.");
                    yield return null;
                    CheckVisual(counter);
                    Require(RestaurantInteractionRules.TryInteract(actor, counter), "Could not carry the completed result.");
                    actor.SetItem(default); actor.NotifyChanged();
                }
            }
            foreach (int bad in new[] { 1, 3 })
                foreach (int kind in new[] { 2, 4, 6, 7, 8, 9, 10, 11 })
                {
                    counter.SetItem(new RestaurantItem(40000, actor.Catalog.Find(kind))); counter.NotifyChanged();
                    actor.SetItem(new RestaurantItem(40001, actor.Catalog.Find(bad))); actor.NotifyChanged();
                    uint revision = counter.Revision;
                    Require(!RestaurantInteractionRules.TryInteract(actor, counter) && actor.Item.Identifier == 40001 && counter.Item.Identifier == 40000
                        && counter.Revision == revision, "Raw/burnt rejection consumed or changed food.");
                }
            counter.SetItem(default); counter.NotifyChanged(); actor.SetItem(default); actor.NotifyChanged();
            yield return null;
            Require(capturedMeat && capturedBurger, "New intermediate models were not exercised.");
            Debug.Log("PASS: all 24 order/orientation paths through real counter transfers, partial pickup/placement, plate identity, intermediate visuals and rejected raw/burnt inputs.");
        }
        private static void CheckVisual(RestaurantStation station)
        {
            var visuals = station.transform.Cast<Transform>().Where(child => child.name == station.Item.Definition.VisualPrefab.name + "(Clone)").ToArray();
            Require(visuals.Length == 1 && visuals[0].GetComponentsInChildren<Collider>().Length == 0, "Partial result visual is missing, duplicated or collidable.");
        }
        private static void Place(RestaurantCarrier carrier, RestaurantStation station, float offset)
        {
            carrier.GetComponent<PlayerMovementResolver>().SimulationEnabled = false;
            var motor = carrier.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = station.transform.position + new Vector3(offset, 1.08f, -1.7f);
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            var rotation = carrier.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity;
            Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
