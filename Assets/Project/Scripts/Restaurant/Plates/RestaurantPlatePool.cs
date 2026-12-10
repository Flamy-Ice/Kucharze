using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ModularMovement
{
    // Keeps a fixed set of plate identities, even while their food or cleanliness changes.
    [DisallowMultipleComponent, AddComponentMenu("Kucharze/Restaurant/Plate Pool")]
    public sealed class RestaurantPlatePool : MonoBehaviour
    {
        [SerializeField, Min(1)] private int capacity = 10;
        [SerializeField] private RestaurantItemDefinition cleanPlate;
        [SerializeField] private RestaurantItemDefinition dirtyPlate;
        private readonly Stack<RestaurantItem> clean = new Stack<RestaurantItem>();
        private readonly Stack<RestaurantItem> recovery = new Stack<RestaurantItem>();
        private readonly HashSet<ulong> owned = new HashSet<ulong>();
        private readonly HashSet<ulong> stored = new HashSet<ulong>();
        private static readonly HashSet<RestaurantPlatePool> activePools = new HashSet<RestaurantPlatePool>();
        private bool initialized;
        private int replicaClean, replicaDirty;
        private bool hasReplicaState;
        public int Capacity => Mathf.Max(1, capacity);
        public int AvailableCount => HasAuthority ? clean.Count : replicaClean;
        public int RecoveryCount => HasAuthority ? recovery.Count : replicaDirty;
        public RestaurantItemDefinition CleanPlate => cleanPlate;
        public RestaurantItemDefinition DirtyPlate => dirtyPlate;
        public bool HasAuthority { get; private set; } = true;
        public bool HasStockState => HasAuthority ? initialized : hasReplicaState;
        public event Action Changed;
        public static RestaurantPlatePool FindForScene(Scene scene)
        {
#if UNITY_EDITOR
            // Edit-mode fixtures do not receive runtime enable callbacks.
            if (!Application.isPlaying)
            {
                foreach (var pool in FindObjectsByType<RestaurantPlatePool>())
                    if (pool.gameObject.scene == scene && pool.isActiveAndEnabled) return pool;
                return null;
            }
#endif
            foreach (var pool in activePools)
                if (pool.gameObject.scene == scene && pool.isActiveAndEnabled) return pool;
            return null;
        }
        private void OnEnable() => activePools.Add(this);
        private void OnDisable() => activePools.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => activePools.Clear();
        private void Start() => Initialize();
        public void SetAuthority(bool value)
        {
            HasAuthority = value;
            if (value) Initialize();
        }
        public void Initialize()
        {
            if (!HasAuthority || initialized || cleanPlate == null || dirtyPlate == null) return;
            initialized = true;
            for (int index = 0; index < Capacity; index++)
            {
                var item = RestaurantInteractionRules.CreateItem(cleanPlate);
                clean.Push(item); owned.Add(item.Identifier); stored.Add(item.Identifier);
            }
            NotifyChanged();
        }
        public bool Owns(RestaurantItem item) => !item.IsEmpty && item.Definition.PlateState != RestaurantPlateState.None && owned.Contains(item.Identifier);
        internal bool TryTake(out RestaurantItem item)
        {
            item = default;
            Initialize();
            if (!HasAuthority || !isActiveAndEnabled || recovery.Count == 0 && clean.Count == 0) return false;
            item = recovery.Count > 0 ? recovery.Pop() : clean.Pop();
            stored.Remove(item.Identifier);
            return true;
        }
        // Replicas preview a clean return from confirmed slot data; ownership stays server-validated.
        public bool CanReturn(RestaurantItem item) => isActiveAndEnabled && !item.IsEmpty && item.Definition == cleanPlate
            && (!HasAuthority || Owns(item) && !stored.Contains(item.Identifier));
        internal bool TryReturn(RestaurantItem item)
        {
            if (!HasAuthority || !CanReturn(item)) return false;
            clean.Push(new RestaurantItem(item.Identifier, cleanPlate)); stored.Add(item.Identifier);
            return true;
        }
        public void RecoverAbandoned(RestaurantItem item)
        {
            if (!HasAuthority || !isActiveAndEnabled || !Owns(item) || stored.Contains(item.Identifier)) return;
            recovery.Push(new RestaurantItem(item.Identifier, dirtyPlate)); stored.Add(item.Identifier);
            NotifyChanged();
        }
        internal void NotifyChanged() => Changed?.Invoke();
        public void ApplyReplica(int available, int returnedDirty)
        {
            if (HasAuthority) return;
            hasReplicaState = true;
            replicaClean = Mathf.Clamp(available, 0, Capacity);
            replicaDirty = Mathf.Clamp(returnedDirty, 0, Capacity - replicaClean);
            NotifyChanged();
        }
    }
}
