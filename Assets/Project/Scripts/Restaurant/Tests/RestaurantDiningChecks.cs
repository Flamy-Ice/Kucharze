using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    // Checks that serving, washing and recovery conserve the original ten plate identities.
    public static class RestaurantDiningChecks
    {
        public static void Run(RestaurantCarrier actor, RestaurantPlatePool pool, RestaurantStation rack, RestaurantDiningTable table,
            RestaurantPreparationStation sink, RestaurantStation trash, RestaurantItemDefinition burger, RestaurantItemDefinition wrongDish)
        {
            pool.Initialize(); Require(pool.AvailableCount == 10, "Expected exactly ten plates.");
            for (int kind = 1; kind <= 14; kind++)
            {
                var stored = new RestaurantItem((ulong)(99000 + kind), rack.Catalog.Find(kind));
                foreach (var target in new[] { table.Station, sink.Station })
                {
                    Place(actor, target); actor.SetItem(stored);
                    Require(RestaurantInteractionRules.TryInteract(actor, target) && actor.Item.IsEmpty, "Storage refused item " + kind);
                    Require(target.Item.Identifier == stored.Identifier && target.Item.Definition == stored.Definition, "Storage changed an item.");
                    if (target == sink.Station && kind != 14)
                        Require(!actor.GetComponent<RestaurantPreparationAction>().RefreshAuthoritative(target) && !sink.IsWorking,
                            "A non-dirty item started washing.");
                    Require(RestaurantInteractionRules.TryInteract(actor, target) && actor.Item.Identifier == stored.Identifier, "Stored item could not be collected.");
                }
                actor.SetItem(default);
            }
            var plates = new List<RestaurantItem>(); var identifiers = new HashSet<ulong>();
            Place(actor, rack);
            for (int index = 0; index < 10; index++)
            {
                Require(RestaurantInteractionRules.TryInteract(actor, rack), "Could not take plate " + index);
                Require(identifiers.Add(actor.Item.Identifier), "A plate identity was reused."); plates.Add(actor.Item); actor.SetItem(default);
            }
            Require(pool.AvailableCount == 0 && !RestaurantInteractionRules.CanInteract(actor, rack)
                && !RestaurantInteractionRules.TryInteract(actor, rack), "An empty rack advertised or created an eleventh plate.");
            foreach (var plate in plates) { actor.SetItem(plate); Require(RestaurantInteractionRules.TryInteract(actor, rack), "Returning a clean plate failed."); }
            actor.SetItem(plates[0]); Require(!RestaurantInteractionRules.TryInteract(actor, rack) && pool.AvailableCount == 10, "Duplicate return increased the stock.");
            actor.SetItem(default); Require(RestaurantInteractionRules.TryInteract(actor, rack), "Could not obtain a real plate.");
            ulong id = actor.Item.Identifier;
            Place(actor, table.Station); actor.SetItem(new RestaurantItem(id, wrongDish));
            Require(RestaurantInteractionRules.TryInteract(actor, table.Station) && table.Phase == RestaurantDiningPhase.Available, "Empty table did not store food.");
            Require(table.TrySeat(burger, 1) && table.Phase == RestaurantDiningPhase.Waiting, "Guest could not sit at a table holding the wrong dish.");
            Require(RestaurantInteractionRules.TryInteract(actor, table.Station), "Preloaded wrong dish could not be collected.");
            Require(RestaurantInteractionRules.TryInteract(actor, table.Station) && actor.Item.IsEmpty && table.Phase == RestaurantDiningPhase.Waiting,
                "Wrong dish could not be stored without starting a meal.");
            table.Advance(100);
            Require(table.Phase == RestaurantDiningPhase.Waiting && table.Station.Item.Definition == wrongDish, "Guest ate a wrong dish.");
            Require(RestaurantInteractionRules.TryInteract(actor, table.Station) && actor.Item.Identifier == id, "Wrong dish could not be recovered.");
            actor.SetItem(new RestaurantItem(id, burger)); Require(RestaurantInteractionRules.TryInteract(actor, table.Station), "Correct dish was refused.");
            Require(!RestaurantInteractionRules.CanInteract(actor, table.Station)
                && !RestaurantInteractionRules.TryInteract(actor, table.Station), "An eating guest advertised pickup or lost their meal.");
            table.Advance(100);
            Require(table.Phase == RestaurantDiningPhase.Dirty && table.Station.Item.Definition == pool.DirtyPlate
                && table.Station.Item.Identifier == id, "Eating did not leave the same dirty plate.");
            Require(!table.TrySeat(burger, 2), "A new guest sat at a dirty table.");
            Require(RestaurantInteractionRules.TryInteract(actor, table.Station), "Dirty plate could not be collected.");
            Place(actor, rack); Require(!RestaurantInteractionRules.TryInteract(actor, rack), "Rack accepted an unwashed plate.");
            Wash(actor, sink, pool, true);
            Place(actor, rack); Require(RestaurantInteractionRules.TryInteract(actor, rack) && pool.AvailableCount == 10, "Washing did not restore the stock.");
            Require(RestaurantInteractionRules.TryInteract(actor, rack), "Could not obtain a plate for waste test."); id = actor.Item.Identifier;
            actor.SetItem(new RestaurantItem(id, burger)); Place(actor, trash);
            Require(RestaurantInteractionRules.TryInteract(actor, trash) && actor.Item.Identifier == id && actor.Item.Definition == pool.DirtyPlate,
                "Discarding food destroyed its finite plate.");
            Require(!RestaurantInteractionRules.TryInteract(actor, trash), "Trash destroyed a dirty plate.");
            Wash(actor, sink, pool, false); Place(actor, rack); Require(RestaurantInteractionRules.TryInteract(actor, rack), "Could not return waste plate.");
            Require(RestaurantInteractionRules.TryInteract(actor, rack), "Could not obtain a recovery plate.");
            var abandoned = actor.Item; actor.SetItem(default); pool.RecoverAbandoned(abandoned); pool.RecoverAbandoned(abandoned);
            Require(pool.AvailableCount == 9 && pool.RecoveryCount == 1, "Abandoned recovery duplicated or cleaned a plate.");
            Require(RestaurantInteractionRules.TryInteract(actor, rack) && actor.Item.Identifier == abandoned.Identifier && actor.Item.Definition == pool.DirtyPlate,
                "Abandoned plate could not be recovered for washing.");
            Wash(actor, sink, pool, false); Place(actor, rack); Require(RestaurantInteractionRules.TryInteract(actor, rack) && pool.AvailableCount == 10,
                "Recovery did not conserve all ten plates.");
            pool.SetAuthority(false); Require(!RestaurantInteractionRules.TryInteract(actor, rack), "A replica changed plate stock."); pool.SetAuthority(true);
            Require(RestaurantInteractionRules.TryInteract(actor, rack), "Could not take a plate for a preloaded meal.");
            actor.SetItem(new RestaurantItem(actor.Item.Identifier, burger)); Place(actor, table.Station);
            Require(RestaurantInteractionRules.TryInteract(actor, table.Station) && table.Phase == RestaurantDiningPhase.Available, "Preloaded meal was consumed without a guest.");
            Require(table.TrySeat(burger, 2) && table.Phase == RestaurantDiningPhase.Eating, "Guest did not begin their preloaded matching meal.");
            table.Advance(100); Require(RestaurantInteractionRules.TryInteract(actor, table.Station), "Preloaded meal lost its dirty plate.");
            Wash(actor, sink, pool, false); Place(actor, rack);
            Require(RestaurantInteractionRules.TryInteract(actor, rack) && pool.AvailableCount == 10, "Preloaded meal changed the plate budget.");
            Debug.Log("PASS: ten unique plates, exhaustion, duplicate return rejection, correct/wrong orders, dirty table lock, washing/reset, waste preservation, abandoned recovery and authority.");
        }
        private static void Wash(RestaurantCarrier actor, RestaurantPreparationStation sink, RestaurantPlatePool pool, bool interrupt)
        {
            ulong id = actor.Item.Identifier; Place(actor, sink.Station);
            Require(RestaurantInteractionRules.TryInteract(actor, sink.Station), "Sink refused a dirty plate.");
            var work = actor.GetComponent<RestaurantPreparationAction>(); Require(work.RefreshAuthoritative(sink.Station), "Washing could not begin.");
            if (interrupt)
            {
                sink.Advance(sink.Preparation.Duration * 0.5f); work.CancelAuthoritative();
                Require(sink.Seconds == 0 && sink.Station.Item.Definition == pool.DirtyPlate, "Interrupted washing cleaned the plate.");
                Require(work.RefreshAuthoritative(sink.Station), "Washing could not restart.");
            }
            sink.Advance(sink.Preparation.Duration);
            Require(sink.Station.Item.Identifier == id && sink.Station.Item.Definition == pool.CleanPlate, "Washing changed identity or failed.");
            Require(RestaurantInteractionRules.TryInteract(actor, sink.Station), "Washed plate could not be collected.");
        }
        private static void Place(RestaurantCarrier actor, RestaurantStation target) => actor.transform.SetPositionAndRotation(
            target.transform.position + new Vector3(0, 1.08f, -1.7f), Quaternion.identity);
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
