using System;
using UnityEngine;

namespace ModularMovement
{
    // Checks timed work, cancellation and ownership without relying on presentation.
    public static class RestaurantMatchaChecks
    {
        public static void Run(RestaurantCarrier first, RestaurantCarrier second, RestaurantPreparationStation work)
        {
            var station = work.Station;
            var catalog = station.Catalog;
            var action = first.GetComponent<RestaurantPreparationAction>();
            var other = second.GetComponent<RestaurantPreparationAction>();
            for (int id = 1; id <= 13; id++)
            {
                first.SetItem(new RestaurantItem((ulong)(100 + id), catalog.Find(id)));
                Require(RestaurantInteractionRules.TryInteract(first, station), "Matcha station refused storage: " + id);
                Require(work.CanPrepare == (id == 7 || id == 9), "Wrong matcha processing eligibility: " + id);
                Require(action.RefreshAuthoritative(station) == (id == 7 || id == 9), "Wrong matcha work acceptance: " + id);
                action.CancelAuthoritative();
                Require(RestaurantInteractionRules.TryInteract(first, station) && first.Item.Identifier == (ulong)(100 + id)
                    && first.Item.Definition == catalog.Find(id), "Stored item could not be recovered unchanged.");
                Require(station.Item.IsEmpty, "Pickup left a duplicate at matcha station.");
            }
            first.SetItem(new RestaurantItem(200, catalog.Find(7)));
            second.SetItem(default);
            Require(RestaurantInteractionRules.TryInteract(first, station), "Could not place complete burger.");
            Require(action.RefreshAuthoritative(station), "Could not start pouring matcha.");
            Require(!other.RefreshAuthoritative(station) && !RestaurantInteractionRules.TryInteract(second, station), "Another player took over a busy dish.");
            work.Advance(0.75f);
            Require(work.Seconds == 0.75f && station.Item.Definition == catalog.Find(7), "Dish changed before the timer ended.");
            action.CancelAuthoritative();
            Require(work.Seconds == 0 && !work.IsWorking && !action.IsWorking && station.Item.Definition == catalog.Find(7), "Release did not reset work.");
            Require(other.RefreshAuthoritative(station), "A released station did not accept the second player.");
            work.Advance(1.99f);
            Require(station.Item.Definition == catalog.Find(7), "Burger became magical before two seconds.");
            other.RefreshAuthoritative(station);
            work.Advance(0.02f);
            Require(station.Item.Definition == catalog.Find(12) && station.Item.Identifier == 200 && station.Item.HeatingSeconds == 0,
                "Finished work changed the plate identity or produced the wrong dish.");
            Require(!work.IsWorking && !other.IsWorking && first.Item.IsEmpty && second.Item.IsEmpty, "Completion left a worker or put food directly in hands.");
            Require(!other.RefreshAuthoritative(station), "A completed burger could be processed again.");
            Require(RestaurantInteractionRules.TryInteract(second, station) && second.Item.Identifier == 200, "Magic burger could not be collected.");
            second.SetItem(default);
            first.SetItem(new RestaurantItem(201, catalog.Find(7)));
            Require(RestaurantInteractionRules.TryInteract(first, station) && action.RefreshAuthoritative(station), "Could not restart after pickup.");
            work.Advance(0.5f);
            var position = first.transform.position;
            first.transform.position += Vector3.back * 10;
            work.Advance(0.1f);
            Require(work.Seconds == 0 && !action.IsWorking && station.Item.Definition == catalog.Find(7), "Leaving range did not cancel pouring.");
            first.transform.position = position;
            Require(action.RefreshAuthoritative(station), "Could not restart after range cancellation.");
            station.SetItem(new RestaurantItem(202, catalog.Find(7)));
            work.Advance(0.1f);
            Require(!work.IsWorking && station.Item.Identifier == 202, "A changed input inherited earlier work.");
            station.SetAuthority(false);
            Require(!action.RefreshAuthoritative(station), "A replica station accepted authoritative work.");
            station.SetAuthority(true);
            first.SetAuthority(false);
            Require(!action.RefreshAuthoritative(station), "A replica player accepted authoritative work.");
            first.SetAuthority(true);
            Require(action.RefreshAuthoritative(station), "Could not restart after authority checks.");
            work.enabled = false;
            work.Advance(0.1f);
            Require(!action.IsWorking && !work.IsWorking && work.Seconds == 0, "Disabling the station left work active.");
            work.enabled = true;
            Require(action.RefreshAuthoritative(station), "Could not restart after enabling station.");
            action.enabled = false;
            work.Advance(0.1f);
            Require(!work.IsWorking && work.Seconds == 0, "Disabling the player left the station reserved.");
            action.enabled = true;
            station.SetItem(default);
            first.SetItem(new RestaurantItem(300, catalog.Find(9)));
            Require(RestaurantInteractionRules.TryInteract(first, station) && action.RefreshAuthoritative(station), "Unplated burger could not be prepared.");
            work.Advance(2f);
            Require(station.Item.Identifier == 300 && station.Item.Definition == catalog.Find(13), "Unplated preparation added a plate or changed identity.");
            Require(RestaurantInteractionRules.TryInteract(first, station), "Unplated magic burger could not be picked up.");
            Require(!work.CanAccept(default), "Empty food was accepted.");
            first.SetItem(default);
            Debug.Log("PASS: matcha input restrictions, two-second boundary, plate identity, exclusive worker, release/range/changed-item/disable cancellation and authority.");
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
