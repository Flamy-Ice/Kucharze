using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    public enum RestaurantServiceStatus { Open, Closing, Completed, Failed }
    public enum RestaurantServiceFailure { None, Queue, TakingOrder, Food }

    // Coordinates arrivals, the outside FIFO queue and the end of one service; the clock and tables own their own timing.
    [DisallowMultipleComponent]
    public sealed class RestaurantServiceShift : MonoBehaviour
    {
        [SerializeField] private CountdownTimer timer;
        [SerializeField] private RestaurantDiningDefinition dining;
        [SerializeField] private RestaurantServiceDefinition service;
        [SerializeField] private RestaurantLevelVariant defaultVariant;
        private RestaurantLevelVariant appliedVariant;
        public RestaurantLevelVariant Variant => appliedVariant != null ? appliedVariant : defaultVariant;
        private RestaurantDiningTable[] tables = Array.Empty<RestaurantDiningTable>();
        private readonly Queue<int> queue = new Queue<int>();
        private readonly List<RestaurantStation> stations = new List<RestaurantStation>();
        private float untilArrival;
        private bool started;
        private int replicaQueue;
        public bool HasAuthority { get; private set; } = true;
        public RestaurantServiceStatus Status { get; private set; }
        public RestaurantServiceFailure Failure { get; private set; }
        public int Arrived { get; private set; }
        public int Completed { get; private set; }
        public int QueueCount => HasAuthority ? queue.Count : replicaQueue;
        public float QueueSeconds { get; private set; }
        public float QueueProgress => service != null ? Mathf.Clamp01(QueueSeconds / service.QueuePatienceSeconds) : 0;
        public float RemainingSeconds => timer != null ? timer.RemainingSeconds : 0;
        public bool IsFinished => Status == RestaurantServiceStatus.Completed || Status == RestaurantServiceStatus.Failed;
        public event Action Changed;
        private void OnEnable()
        {
            foreach (var table in tables) if (table != null) table.GuestLost += Lost;
            foreach (var station in stations) if (station != null) station.SetServiceStopped(IsFinished);
            if (started && HasAuthority && !IsFinished && timer != null) timer.ResumeTimer();
        }
        private void OnDisable()
        {
            foreach (var table in tables) if (table != null) table.GuestLost -= Lost;
            foreach (var station in stations) if (station != null) station.SetServiceStopped(true);
            if (HasAuthority && timer != null) timer.PauseTimer();
        }
        private void Start() { if (HasAuthority) Begin(); }
        public void SetAuthority(bool value)
        {
            HasAuthority = value;
            if (timer != null) timer.CanControlTimer = value;
        }
        public void Begin()
        {
            if (started || !HasAuthority || timer == null || service == null || dining == null) return;
            if (Variant != null) ConfigureVariant(Variant);
            started = true; untilArrival = service.FirstArrivalSeconds; QueueSeconds = service.QueuePatienceSeconds;
            stations.Clear();
            foreach (var table in tables) if (table != null) table.GuestLost -= Lost;
            var sceneTables = new List<RestaurantDiningTable>();
            foreach (var station in RestaurantStation.Active)
                if (station.gameObject.scene == gameObject.scene)
                {
                    stations.Add(station); station.SetServiceStopped(false);
                    if (station.TryGetComponent(out RestaurantDiningTable table)) sceneTables.Add(table);
                }
            sceneTables.Sort((a, b) => a.transform.position.z.CompareTo(b.transform.position.z));
            tables = sceneTables.ToArray(); foreach (var table in tables) table.GuestLost += Lost;
            if (Variant != null) timer.RestartTimer(Variant.DurationSeconds); else timer.RestartTimer();
            Changed?.Invoke();
        }
        public bool ConfigureVariant(RestaurantLevelVariant variant)
        {
            if (started || variant == null || variant.Service == null) return false;
            appliedVariant = variant; service = variant.Service;
            foreach (var station in RestaurantStation.Active)
                if (station.gameObject.scene == gameObject.scene && station.TryGetComponent(out RestaurantDiningTable table))
                    table.ConfigureService(service);
            return true;
        }
        private void Update() => Advance(Time.deltaTime);
        internal void Advance(float seconds)
        {
            if (!started || !HasAuthority || IsFinished || !isActiveAndEnabled || !float.IsFinite(seconds) || seconds <= 0) return;
            if (Status == RestaurantServiceStatus.Open && timer.RemainingSeconds <= 0) Status = RestaurantServiceStatus.Closing;
            if (Status == RestaurantServiceStatus.Open)
            {
                untilArrival -= seconds;
                while (untilArrival <= 0) { queue.Enqueue(++Arrived); untilArrival += service.ArrivalSeconds; }
            }
            foreach (var table in tables)
            {
                if (queue.Count == 0) break;
                int guest = queue.Peek();
                if (table != null && table.TrySeat(dining.Dish(guest - 1), guest))
                {
                    queue.Dequeue();
                    QueueSeconds = Mathf.Min(service.QueuePatienceSeconds, QueueSeconds + service.QueueRecoverySeconds);
                }
            }
            if (queue.Count == 0) QueueSeconds = service.QueuePatienceSeconds;
            else
            {
                // A shared queue budget keeps pressure visible; seating guests restores a small capped amount.
                QueueSeconds = Mathf.Max(0, QueueSeconds - seconds * (1 + Mathf.Min(10, queue.Count - 1) * .1f));
                if (QueueSeconds <= 0) { End(RestaurantServiceFailure.Queue); return; }
            }
            Completed = 0; bool seated = false;
            foreach (var table in tables) if (table != null) { Completed += table.MealsFinished; seated |= table.HasGuest; }
            if (Status == RestaurantServiceStatus.Closing && queue.Count == 0 && !seated) End(RestaurantServiceFailure.None);
            Changed?.Invoke();
        }
        private void Lost(RestaurantDiningTable table) => End(table.LastFailurePhase == RestaurantDiningPhase.AwaitingOrder
            ? RestaurantServiceFailure.TakingOrder : RestaurantServiceFailure.Food);
        private void End(RestaurantServiceFailure failure)
        {
            if (!HasAuthority || IsFinished) return;
            Failure = failure; Status = failure == RestaurantServiceFailure.None ? RestaurantServiceStatus.Completed : RestaurantServiceStatus.Failed;
            if (failure == RestaurantServiceFailure.Queue && queue.Count > 0) queue.Dequeue();
            timer.PauseTimer();
            foreach (var station in stations) if (station != null) station.SetServiceStopped(true);
            Changed?.Invoke();
        }
        public void ApplyReplica(RestaurantServiceStatus status, RestaurantServiceFailure failure, int arrived, int completed, int queued, float patience, float remaining)
        {
            if (HasAuthority) return;
            Status = status; Failure = failure; Arrived = arrived; Completed = completed; replicaQueue = queued; QueueSeconds = patience;
            timer.ApplyReplicatedTime(remaining, status == RestaurantServiceStatus.Open);
            foreach (var station in RestaurantStation.Active)
                if (station.gameObject.scene == gameObject.scene) station.SetServiceStopped(IsFinished);
            Changed?.Invoke();
        }
    }
}
