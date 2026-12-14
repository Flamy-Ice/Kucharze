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
        [SerializeField] private RestaurantGuestEntrance guestEntrance;
        private RestaurantLevelVariant appliedVariant;
#if UNITY_EDITOR
        [SerializeField, Tooltip("Enables scheduled arrivals. Turn off in Play Mode to test only manually requested guests.")]
        private bool automaticGuestArrivals = true;
#endif
        internal RestaurantGuestEntrance Entrance => guestEntrance;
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
        public bool QueuePatienceActive { get; private set; }
        public float QueueSeconds { get; private set; }
        public float QueueProgress => service != null ? Mathf.Clamp01(QueueSeconds / service.QueuePatienceSeconds) : 0;
        public float RemainingSeconds => timer != null ? timer.RemainingSeconds : 0;
        public bool IsFinished => Status == RestaurantServiceStatus.Completed || Status == RestaurantServiceStatus.Failed;
        public event Action Changed;
        internal event Action QueuePatienceChanged;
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
            if (guestEntrance != null) guestEntrance.FindRoute();
            sceneTables.Sort((a, b) => guestEntrance != null && guestEntrance.IsConfigured
                ? guestEntrance.DistanceTo(a).CompareTo(guestEntrance.DistanceTo(b))
                : a.transform.position.z.CompareTo(b.transform.position.z));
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
            if (Status == RestaurantServiceStatus.Open
#if UNITY_EDITOR
                && automaticGuestArrivals
#endif
                )
            {
                untilArrival -= seconds;
                while (untilArrival <= 0) { EnqueueGuest(); untilArrival += service.ArrivalSeconds; }
            }
            var entrance = guestEntrance;
            if (entrance != null && entrance.IsConfigured) entrance.UpdateDoorTraffic();
            int admitted = 0;
            bool availableTable = false;
            foreach (var table in tables)
            {
                if (queue.Count == 0) break;
                if (table == null || !table.CanSeat) continue;
                availableTable = true;
                if (entrance != null && (!entrance.IsConfigured || !entrance.HeadIsReady)) break;
                int guest = queue.Peek();
                if (table.TrySeat(dining.RandomDish(), guest, entrance))
                {
                    queue.Dequeue();
                    admitted++;
                }
            }
            int outside = entrance != null ? entrance.PhysicalWaitingCount : queue.Count;
            bool waitingAtDoor = admitted == 0 && outside > 0
                && (entrance == null || entrance.HeadAtEntrance && (!availableTable || entrance.HeadIsReady));
            // Keep an established queue visible as the next guest advances into the doorway.
            bool wasActive = QueuePatienceActive;
            QueuePatienceActive = outside > 0 && (wasActive || waitingAtDoor);
            if (queue.Count == 0) QueueSeconds = service.QueuePatienceSeconds;
            else if (admitted > 0)
                QueueSeconds = Mathf.Min(service.QueuePatienceSeconds, QueueSeconds + admitted * service.QueueRecoverySeconds);
            else if (waitingAtDoor)
            {
                float drain = seconds * (1f + Mathf.Min(10, outside - 1) * .1f);
                QueueSeconds = Mathf.Max(0, QueueSeconds - drain);
                if (QueueSeconds <= 0) { End(RestaurantServiceFailure.Queue); return; }
            }

            if (entrance != null && entrance.IsConfigured) entrance.SpawnWaitingGuest(queue);
            if (wasActive != QueuePatienceActive || admitted > 0) QueuePatienceChanged?.Invoke();

            Completed = 0; bool seated = false;
            foreach (var table in tables) if (table != null) { Completed += table.MealsFinished; seated |= table.HasGuest || table.Phase == RestaurantDiningPhase.Approaching; }
            if (Status == RestaurantServiceStatus.Closing && QueueCount == 0 && !seated && (entrance == null || !entrance.HasDepartures)) End(RestaurantServiceFailure.None);
            Changed?.Invoke();
        }
        private void EnqueueGuest() => queue.Enqueue(++Arrived);

#if UNITY_EDITOR
        [ContextMenu("Spawn Test Guest")]
        private void SpawnTestGuest()
        {
            if (Application.isPlaying && started && HasAuthority && isActiveAndEnabled && Status == RestaurantServiceStatus.Open)
                EnqueueGuest();
        }
#endif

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
        public void ApplyReplica(RestaurantServiceStatus status, RestaurantServiceFailure failure, int arrived, int completed, int queued, float patience, float remaining, bool patienceActive = false)
        {
            if (HasAuthority) return;
            Status = status; Failure = failure; Arrived = arrived; Completed = completed; replicaQueue = queued; QueueSeconds = patience;
            QueuePatienceActive = patienceActive;
            timer.ApplyReplicatedTime(remaining, status == RestaurantServiceStatus.Open);
            foreach (var station in RestaurantStation.Active)
                if (station.gameObject.scene == gameObject.scene) station.SetServiceStopped(IsFinished);
            Changed?.Invoke();
        }
    }
}
