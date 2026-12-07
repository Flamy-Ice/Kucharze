using System;
using UnityEngine;

namespace ModularMovement
{
    // Owns one worker and changes the stored dish only after uninterrupted work.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantStation))]
    [AddComponentMenu("Kucharze/Restaurant/Preparation Station")]
    public sealed class RestaurantPreparationStation : MonoBehaviour
    {
        [SerializeField] private RestaurantPreparationDefinition preparation;
        [SerializeField] private RestaurantPreparationDefinition[] additionalPreparations = Array.Empty<RestaurantPreparationDefinition>();
        [SerializeField] private string stationLabel = "Matcha station";
        [SerializeField] private bool restrictStorageToRecipe;
        private RestaurantStation station;
        private RestaurantPreparationAction worker;
        private ulong itemIdentifier;
        private uint itemRevision;
        private ulong heldIdentifier;
        private RestaurantItemDefinition heldDefinition;
        public RestaurantStation Station => station != null ? station : station = GetComponent<RestaurantStation>();
        public RestaurantPreparationDefinition Preparation => GetPreparation(Station.Item) ?? preparation;
        // All peers choose the same profile from the stored item, so each recipe keeps its own timing.
        public RestaurantPreparationDefinition GetPreparation(RestaurantItem item)
        {
            if (preparation != null && preparation.Supports(item, Station.Catalog)) return preparation;
            if (additionalPreparations != null)
                foreach (var profile in additionalPreparations)
                    if (profile != null && profile.Supports(item, Station.Catalog)) return profile;
            return null;
        }
        public string StationLabel => string.IsNullOrWhiteSpace(stationLabel) ? "Preparation station" : stationLabel;
        public float Seconds { get; private set; }
        public bool IsWorking { get; private set; }
        public bool IsWorkedBy(RestaurantCarrier carrier) => worker != null && worker.Carrier == carrier;
        public float Progress => Preparation != null ? Mathf.Clamp01(Seconds / Preparation.Duration) : 0;
        public event Action ProgressChanged;
        public bool CanPrepare => isActiveAndEnabled && Station.isActiveAndEnabled
            && Station.Kind != RestaurantStationKind.IngredientSupply && Station.Kind != RestaurantStationKind.Trash
            && GetPreparation(Station.Item) != null;
        public bool CanWorkWith(RestaurantCarrier carrier) => carrier != null && (carrier.Item.IsEmpty
            || Station.TryGetComponent(out RestaurantPreparationSupply supply) && supply.CanReceive(carrier));
        public bool CanAccept(RestaurantItem item)
        {
            if (!isActiveAndEnabled || item.IsEmpty) return false;
            if (!restrictStorageToRecipe || GetPreparation(item) != null || preparation != null && item.Definition == preparation.Result) return true;
            if (additionalPreparations != null)
                foreach (var profile in additionalPreparations)
                    if (profile != null && item.Definition == profile.Result) return true;
            return false;
        }
        internal bool TryAssign(RestaurantPreparationAction candidate)
        {
            if (!Station.HasAuthority || !CanPrepare || candidate == null || !candidate.Carrier.HasAuthority
                || !CanWorkWith(candidate.Carrier) || !RestaurantInteractionRules.CanReach(candidate.Carrier, Station)
                || worker != null && worker != candidate) return false;
            if (worker == null)
            {
                worker = candidate;
                itemIdentifier = Station.Item.Identifier;
                itemRevision = Station.Revision;
                heldIdentifier = candidate.Carrier.Item.Identifier;
                heldDefinition = candidate.Carrier.Item.Definition;
                Seconds = 0;
                IsWorking = true;
                ProgressChanged?.Invoke();
            }
            return true;
        }
        private void Update() => Advance(Time.deltaTime);
        internal void Advance(float deltaTime)
        {
            if (!Station.HasAuthority || !IsWorking) return;
            if (worker == null || !CanPrepare || Station.Item.Identifier != itemIdentifier || Station.Revision != itemRevision || !worker.CanContinue(this)
                || worker.Carrier.Item.Identifier != heldIdentifier || worker.Carrier.Item.Definition != heldDefinition)
            { ResetWork(); return; }
            if (!float.IsFinite(deltaTime) || deltaTime <= 0) return;
            var profile = GetPreparation(Station.Item);
            Seconds = Mathf.Min(profile.Duration, Seconds + deltaTime);
            if (Seconds >= profile.Duration)
            {
                // Preserve the dish's identity, including whether it already has a plate.
                if (!profile.TryGetResult(Station.Item, Station.Catalog, out var result)) { ResetWork(); return; }
                var carrier = worker.Carrier;
                bool direct = Station.TryGetComponent(out RestaurantPreparationSupply supply) && supply.isActiveAndEnabled;
                var portion = new RestaurantItem(itemIdentifier, result);
                if (direct)
                {
                    if (!supply.TryDeliver(carrier, portion)) { ResetWork(); return; }
                }
                else Station.SetItem(portion);
                ResetWork();
                if (direct) carrier.NotifyChanged();
                Station.NotifyChanged();
                return;
            }
            ProgressChanged?.Invoke();
        }
        internal void Release(RestaurantPreparationAction candidate) { if (worker == candidate) ResetWork(); }
        private void ResetWork()
        {
            var previous = worker;
            worker = null;
            Seconds = 0;
            IsWorking = false;
            if (previous != null) previous.Complete(this);
            ProgressChanged?.Invoke();
        }
        public void ApplyReplica(float seconds, bool working)
        {
            if (Station.HasAuthority) return;
            Seconds = float.IsFinite(seconds) ? Mathf.Max(0, seconds) : 0;
            IsWorking = working;
            ProgressChanged?.Invoke();
        }
        private void OnDisable() { if (Station.HasAuthority) ResetWork(); }
    }
}
