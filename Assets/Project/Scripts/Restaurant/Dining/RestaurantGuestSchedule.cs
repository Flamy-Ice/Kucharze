using System;
using UnityEngine;

namespace ModularMovement
{
    // Assigns a shared total of guests to free tables; dirty tables must be cleared first.
    [DisallowMultipleComponent]
    public sealed class RestaurantGuestSchedule : MonoBehaviour
    {
        [SerializeField] private RestaurantDiningDefinition dining;
        private float nextArrival;
        public bool HasAuthority { get; private set; } = true;
        public int Arrived { get; private set; }
        public int Completed { get; private set; }
        public int Total => dining != null ? dining.CustomerCount : 0;
        public event Action Changed;
        private void Start() => nextArrival = Time.time + (dining != null ? dining.ArrivalSeconds : 2);
        public void SetAuthority(bool value) => HasAuthority = value;
        private void Update()
        {
            if (!HasAuthority || dining == null) return;
            int completed = 0;
            foreach (var station in RestaurantStation.Active)
            {
                if (station.gameObject.scene != gameObject.scene || !station.TryGetComponent(out RestaurantDiningTable table)) continue;
                completed += table.MealsFinished;
                if (Arrived >= Total || Time.time < nextArrival || !table.TrySeat(dining.Dish(Arrived), Arrived + 1)) continue;
                Arrived++; nextArrival = Time.time + dining.ArrivalSeconds; Changed?.Invoke();
            }
            if (completed != Completed) { Completed = completed; Changed?.Invoke(); }
        }
        public void ApplyReplica(int arrived, int completed)
        { if (HasAuthority) return; Arrived = arrived; Completed = completed; Changed?.Invoke(); }
    }
}
