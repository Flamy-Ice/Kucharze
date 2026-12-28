using UnityEngine;

namespace ModularMovement
{
    // Commits both slots before notifying views, so two players cannot take the same item.
    public static class RestaurantInteractionRules
    {
        private static ulong nextItemIdentifier = 1;
        private static readonly RaycastHit[] reachHits = new RaycastHit[32];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetIdentifiers() => nextItemIdentifier = 1;
        internal static RestaurantItem CreateItem(RestaurantItemDefinition definition) => definition != null
            ? new RestaurantItem(nextItemIdentifier++, definition) : default;

        public static bool CanReach(RestaurantCarrier carrier, RestaurantStation station) =>
            CanReach(carrier, station, false, out _);

        internal static bool CanReachForInteraction(RestaurantCarrier carrier, RestaurantStation station, out bool canReachForWork)
        {
            bool pickingUpFromCounter = carrier != null && station != null && carrier.Item.IsEmpty && !station.Item.IsEmpty
                && (station.Kind == RestaurantStationKind.Counter || station.Kind == RestaurantStationKind.Preparation);
            return CanReach(carrier, station, pickingUpFromCounter, out canReachForWork);
        }

        private static bool CanReach(RestaurantCarrier carrier, RestaurantStation station, bool pickingUpFromCounter, out bool canReachForWork)
        {
            canReachForWork = false;
            if (carrier == null || station == null || station.ServiceStopped || !carrier.isActiveAndEnabled || !station.isActiveAndEnabled
                || carrier.gameObject.scene != station.gameObject.scene) return false;
            Vector3 delta = station.InteractionPoint - carrier.transform.position;
            Vector3 horizontal = Vector3.ProjectOnPlane(delta, Vector3.up);
            if (Mathf.Abs(delta.y) > 2 || horizontal.sqrMagnitude > carrier.InteractionRange * carrier.InteractionRange
                || horizontal.sqrMagnitude > 0.01f && Vector3.Dot(horizontal.normalized, carrier.Facing) < 0.1f) return false;
            int count = Physics.RaycastNonAlloc(carrier.transform.position, delta.normalized, reachHits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
            // A full buffer may omit a wall, so crowded rays keep the complete query as a safe fallback.
            RaycastHit[] hits = count == reachHits.Length
                ? Physics.RaycastAll(carrier.transform.position, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore) : reachHits;
            if (hits != reachHits) count = hits.Length;
            bool reachedOverLowWall = false;
            for (int index = 0; index < count; index++)
            {
                RaycastHit hit = hits[index];
                if (hit.collider.GetComponentInParent<RestaurantCarrier>() != null
                    || hit.collider.TryGetComponent<RestaurantGuestBody>(out _)
                    || hit.transform.IsChildOf(station.transform)) continue;
                if (pickingUpFromCounter && hit.collider.GetComponentInParent<RestaurantLowWall>() is { isActiveAndEnabled: true })
                {
                    reachedOverLowWall = true;
                    continue;
                }
                return false;
            }
            canReachForWork = !reachedOverLowWall;
            return true;
        }

        // Read-only availability for HUDs, including replicas; the server still validates every commit.
        public static bool CanInteract(RestaurantCarrier carrier, RestaurantStation station)
        {
            if (!CanReachForInteraction(carrier, station, out _)) return false;
            var held = carrier.Item;
            if (station.TryGetComponent(out RestaurantPreparationStation preparation) && preparation.IsWorking
                && !preparation.IsWorkedBy(carrier)
                && (carrier.HasAuthority || !carrier.TryGetComponent(out RestaurantPreparationAction action) || !action.IsWorking)) return false;
            if (station.TryGetComponent(out RestaurantPreparationSupply supply) && supply.isActiveAndEnabled
                && (!held.IsEmpty || !supply.CanCollect)) return false;
            if (station.TryGetComponent(out RestaurantPlateRack rack) && rack.isActiveAndEnabled)
            {
                var pool = rack.Pool;
                if (pool == null || !pool.isActiveAndEnabled) return false;
                if (!held.IsEmpty && held.Definition == pool.CleanPlate) return pool.CanReturn(held);
                if (pool.AvailableCount + pool.RecoveryCount == 0) return false;
                return held.IsEmpty || pool.RecoveryCount == 0
                    && station.TryGetComponent(out RestaurantAssemblyCounter plateAssembly) && plateAssembly.TryGetSupplyPreview(held, out _);
            }
            if (station.Kind == RestaurantStationKind.DiningTable)
                return station.TryGetComponent(out RestaurantDiningTable table) && table.isActiveAndEnabled
                    && table.Phase != RestaurantDiningPhase.Eating && held.IsEmpty != station.Item.IsEmpty;
            if (station.Kind == RestaurantStationKind.Trash)
            {
                if (held.IsEmpty) return false;
                var pool = RestaurantPlatePool.FindForScene(carrier.gameObject.scene);
                return pool == null || held.Definition != pool.CleanPlate && held.Definition != pool.DirtyPlate;
            }
            if (station.Kind == RestaurantStationKind.IngredientSupply)
            {
                if (station.SuppliedIngredient == null || carrier.Catalog == null
                    || carrier.Catalog.Find(station.SuppliedIngredient.Identifier) != station.SuppliedIngredient) return false;
                return held.IsEmpty || held.Definition == station.SuppliedIngredient
                    || station.TryGetComponent(out RestaurantAssemblyCounter supplyPreview) && supplyPreview.TryGetSupplyPreview(held, out _);
            }
            if (!held.IsEmpty && !station.Item.IsEmpty)
                return (station.Kind == RestaurantStationKind.Counter || station.Kind == RestaurantStationKind.Stove || station.Kind == RestaurantStationKind.Preparation)
                    && station.TryGetComponent(out RestaurantAssemblyCounter assembly) && assembly.TryGetResult(station.Item, held, out _);
            if (held.IsEmpty == station.Item.IsEmpty) return false;
            if (!held.IsEmpty && station.Kind == RestaurantStationKind.Preparation && (preparation == null || !preparation.CanAccept(held))) return false;
            if (!held.IsEmpty && station.Kind == RestaurantStationKind.Stove && (!station.TryGetComponent(out RestaurantStove stove) || !stove.CanAccept(held))) return false;
            return true;
        }

        public static bool TryInteract(RestaurantCarrier carrier, RestaurantStation station)
        {
            if (!CanReachForInteraction(carrier, station, out _) || !carrier.HasAuthority || !station.HasAuthority) return false;
            if (station.TryGetComponent(out RestaurantPreparationStation preparation) && preparation.IsWorking) return false;
            RestaurantItem held = carrier.Item;
            uint revision = station.Revision;
            if (!CommitInteraction(carrier, station, preparation, held)) return false;
            if (station.Kind == RestaurantStationKind.Trash) station.NotifyInteraction(RestaurantStationInteraction.DiscardedItem);
            else if (station.Kind == RestaurantStationKind.IngredientSupply) station.NotifyInteraction(RestaurantStationInteraction.UsedSupply);
            else if (!held.IsEmpty && !station.Item.IsEmpty && station.Revision != revision)
                station.NotifyInteraction(RestaurantStationInteraction.PlacedItem);
            return true;
        }

        private static bool CommitInteraction(RestaurantCarrier carrier, RestaurantStation station,
            RestaurantPreparationStation preparation, RestaurantItem held)
        {
            if (station.TryGetComponent(out RestaurantPreparationSupply supply) && supply.isActiveAndEnabled
                && (!held.IsEmpty || !supply.CanCollect)) return false;
            if (station.TryGetComponent(out RestaurantPlateRack rack) && rack.isActiveAndEnabled)
                return rack.TryInteract(carrier);
            if (station.Kind == RestaurantStationKind.DiningTable)
                return station.TryGetComponent(out RestaurantDiningTable table) && table.TryInteract(carrier);
            if (station.Kind == RestaurantStationKind.Trash)
            {
                if (held.IsEmpty) return false;
                var pool = RestaurantPlatePool.FindForScene(carrier.gameObject.scene);
                if (pool != null && pool.Owns(held))
                {
                    if (held.Definition == pool.CleanPlate || held.Definition == pool.DirtyPlate) return false;
                    carrier.SetItem(new RestaurantItem(held.Identifier, pool.DirtyPlate));
                    carrier.NotifyChanged();
                    return true;
                }
                carrier.SetItem(default);
                carrier.NotifyChanged();
                return true;
            }
            if (station.Kind == RestaurantStationKind.IngredientSupply)
            {
                if (station.SuppliedIngredient == null || carrier.Catalog == null
                    || carrier.Catalog.Find(station.SuppliedIngredient.Identifier) != station.SuppliedIngredient) return false;
                if (!held.IsEmpty)
                {
                    if (held.Definition != station.SuppliedIngredient)
                    {
                        if (!station.TryGetComponent(out RestaurantAssemblyCounter supplyAssembly)
                            || !supplyAssembly.TryGetResult(new RestaurantItem(nextItemIdentifier, station.SuppliedIngredient), held, out var suppliedResult)) return false;
                        nextItemIdentifier++;
                        carrier.SetItem(suppliedResult);
                        carrier.NotifyChanged();
                        return true;
                    }
                    // Returning an ingredient puts it back into the unlimited stock, freeing the hands.
                    carrier.SetItem(default);
                    carrier.NotifyChanged();
                    return true;
                }
                carrier.SetItem(new RestaurantItem(nextItemIdentifier++, station.SuppliedIngredient));
                carrier.NotifyChanged();
                return true;
            }
            RestaurantItem stored = station.Item;
            if (!held.IsEmpty && !stored.IsEmpty && (station.Kind == RestaurantStationKind.Counter || station.Kind == RestaurantStationKind.Stove
                    || station.Kind == RestaurantStationKind.Preparation)
                && station.TryGetComponent(out RestaurantAssemblyCounter assembly) && assembly.TryGetResult(stored, held, out var assembled))
            {
                // Commit both slots before either view sees the combined result.
                carrier.SetItem(default);
                station.SetItem(assembled);
                carrier.NotifyChanged();
                station.NotifyChanged();
                return true;
            }
            if (held.IsEmpty == stored.IsEmpty) return false;
            if (!held.IsEmpty && station.Kind == RestaurantStationKind.Preparation
                && (preparation == null || !preparation.CanAccept(held))) return false;
            if (!held.IsEmpty && station.Kind == RestaurantStationKind.Stove
                && (!station.TryGetComponent(out RestaurantStove stove) || !stove.CanAccept(held))) return false;
            // Removing food clears heating time, while keeping its identity and preparation stage.
            carrier.SetItem(station.Kind == RestaurantStationKind.Stove && !stored.IsEmpty
                ? new RestaurantItem(stored.Identifier, stored.Definition) : stored);
            station.SetItem(held);
            carrier.NotifyChanged();
            station.NotifyChanged();
            return true;
        }
    }
}

