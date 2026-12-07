using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Returns a real test plate through washing instead of deleting it between older food checks.
    public static class RestaurantPlateTestCleanup
    {
        public static IEnumerator ReturnHeld(RestaurantCarrier actor)
        {
            var pool = RestaurantPlatePool.FindForScene(actor.gameObject.scene);
            if (pool == null || !pool.Owns(actor.Item)) yield break;
            var stations = UnityEngine.Object.FindObjectsByType<RestaurantStation>();
            if (actor.Item.Definition != pool.CleanPlate && actor.Item.Definition != pool.DirtyPlate)
            {
                var trash = stations.Single(station => station.Kind == RestaurantStationKind.Trash);
                Place(actor, trash); Require(RestaurantInteractionRules.TryInteract(actor, trash), "Could not clear food from test plate.");
            }
            if (actor.Item.Definition == pool.DirtyPlate)
            {
                var sink = UnityEngine.Object.FindObjectsByType<RestaurantPreparationStation>().Single(work => work.Preparation.Input == pool.DirtyPlate);
                Place(actor, sink.Station); Require(RestaurantInteractionRules.TryInteract(actor, sink.Station), "Could not place dirty test plate in sink.");
                var action = actor.GetComponent<RestaurantPreparationAction>(); float deadline = Time.time + sink.Preparation.Duration + 2;
                while (sink.Station.Item.Definition == pool.DirtyPlate)
                {
                    Require(Time.time < deadline && action.RefreshAuthoritative(sink.Station), "Test plate washing did not finish."); yield return null;
                }
                Require(RestaurantInteractionRules.TryInteract(actor, sink.Station), "Could not collect washed test plate.");
            }
            var rack = stations.Single(station => station.GetComponent<RestaurantPlateRack>() != null);
            Place(actor, rack); Require(RestaurantInteractionRules.TryInteract(actor, rack) && actor.Item.IsEmpty, "Could not return clean test plate.");
        }
        private static void Place(RestaurantCarrier actor, RestaurantStation station)
        {
            actor.GetComponent<PlayerMovementResolver>().SimulationEnabled = false;
            var motor = actor.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = station.transform.position + new Vector3(0, 1.08f, -1.7f);
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            var rotation = actor.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity; Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
