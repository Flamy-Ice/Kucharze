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
        private RestaurantStation station;
        private RestaurantPreparationAction worker;
        private ulong itemIdentifier;
        private uint itemRevision;
        public RestaurantStation Station => station != null ? station : station = GetComponent<RestaurantStation>();
        public RestaurantPreparationDefinition Preparation => preparation;
        public float Seconds { get; private set; }
        public bool IsWorking { get; private set; }
        public float Progress => preparation != null ? Mathf.Clamp01(Seconds / preparation.Duration) : 0;
        public event Action ProgressChanged;
        public bool CanPrepare => isActiveAndEnabled && Station.isActiveAndEnabled
            && Station.Kind == RestaurantStationKind.Preparation && preparation != null && preparation.Supports(Station.Item, Station.Catalog);
        public bool CanAccept(RestaurantItem item) => isActiveAndEnabled && !item.IsEmpty;
        internal bool TryAssign(RestaurantPreparationAction candidate)
        {
            if (!Station.HasAuthority || !CanPrepare || candidate == null || !candidate.Carrier.HasAuthority
                || !candidate.Carrier.Item.IsEmpty || !RestaurantInteractionRules.CanReach(candidate.Carrier, Station)
                || worker != null && worker != candidate) return false;
            if (worker == null)
            {
                worker = candidate;
                itemIdentifier = Station.Item.Identifier;
                itemRevision = Station.Revision;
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
            if (worker == null || !CanPrepare || Station.Item.Identifier != itemIdentifier || Station.Revision != itemRevision || !worker.CanContinue(this))
            { ResetWork(); return; }
            if (!float.IsFinite(deltaTime) || deltaTime <= 0) return;
            Seconds = Mathf.Min(preparation.Duration, Seconds + deltaTime);
            if (Seconds >= preparation.Duration)
            {
                // Preserve the dish's identity, including whether it already has a plate.
                if (!preparation.TryGetResult(Station.Item, Station.Catalog, out var result)) { ResetWork(); return; }
                Station.SetItem(new RestaurantItem(itemIdentifier, result));
                ResetWork();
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
