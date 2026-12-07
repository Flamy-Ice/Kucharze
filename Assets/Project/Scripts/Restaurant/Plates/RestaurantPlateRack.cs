using UnityEngine;

namespace ModularMovement
{
    // Transfers real plates between the shared pool and one player's hands.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantStation))]
    public sealed class RestaurantPlateRack : MonoBehaviour
    {
        private RestaurantPlatePool pool;
        public RestaurantPlatePool Pool => pool != null ? pool : pool = RestaurantPlatePool.FindForScene(gameObject.scene);
        internal bool TryInteract(RestaurantCarrier carrier)
        {
            var station = GetComponent<RestaurantStation>();
            if (!isActiveAndEnabled || !station.HasAuthority || !carrier.HasAuthority || Pool == null || !Pool.HasAuthority
                || !RestaurantInteractionRules.CanReach(carrier, station)) return false;
            var held = carrier.Item;
            if (!held.IsEmpty && held.Definition == Pool.CleanPlate)
            {
                if (!Pool.TryReturn(held)) return false;
                carrier.SetItem(default); carrier.NotifyChanged(); Pool.NotifyChanged(); return true;
            }
            RestaurantAssemblyCounter assembly = null;
            if (!held.IsEmpty && (Pool.RecoveryCount > 0 || !station.TryGetComponent(out assembly) || !assembly.TryGetSupplyPreview(held, out _))) return false;
            if (!Pool.TryTake(out var plate)) return false;
            if (!held.IsEmpty)
            {
                // Preview already checked this pair before taking a finite plate.
                if (!assembly.TryGetResult(plate, held, out var result))
                { Pool.TryReturn(plate); Pool.NotifyChanged(); return false; }
                plate = result;
            }
            carrier.SetItem(plate); carrier.NotifyChanged(); Pool.NotifyChanged(); return true;
        }
    }
}
