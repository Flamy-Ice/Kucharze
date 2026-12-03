using UnityEngine;

namespace ModularMovement
{
    // Commits both slots before notifying views, so two players cannot take the same item.
    public static class RestaurantInteractionRules
    {
        private static ulong nextItemIdentifier = 1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetIdentifiers() => nextItemIdentifier = 1;

        public static bool CanReach(RestaurantCarrier carrier, RestaurantStation station)
        {
            if (carrier == null || station == null || !carrier.isActiveAndEnabled || !station.isActiveAndEnabled
                || carrier.gameObject.scene != station.gameObject.scene) return false;
            Vector3 delta = station.InteractionPoint - carrier.transform.position;
            Vector3 horizontal = Vector3.ProjectOnPlane(delta, Vector3.up);
            if (Mathf.Abs(delta.y) > 2 || horizontal.sqrMagnitude > carrier.InteractionRange * carrier.InteractionRange
                || horizontal.sqrMagnitude > 0.01f && Vector3.Dot(horizontal.normalized, carrier.Facing) < 0.1f) return false;
            foreach (RaycastHit hit in Physics.RaycastAll(carrier.transform.position, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<RestaurantCarrier>() != null || hit.transform.IsChildOf(station.transform)) continue;
                return false;
            }
            return true;
        }

        public static bool TryInteract(RestaurantCarrier carrier, RestaurantStation station)
        {
            if (!CanReach(carrier, station) || !carrier.HasAuthority || !station.HasAuthority) return false;
            if (station.TryGetComponent(out RestaurantPreparationStation preparation) && preparation.IsWorking) return false;
            RestaurantItem held = carrier.Item;
            if (station.Kind == RestaurantStationKind.Trash)
            {
                if (held.IsEmpty) return false;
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
