using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    // Walks through waypoints and uses a strong return velocity when pushed away from the destination.
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class RestaurantGuestBody : MonoBehaviour, IPlayerContactBody
    {
        private const float WalkSpeed = 2.4f;
        private readonly RestaurantGuestContacts contacts = new();
        private Vector3 guestPressure;
        private float guestPressureUntil;
        private Vector3? queueYieldPosition;
        internal bool IsDeparting { get; set; }
        internal Vector3 TravelDirection { get; private set; }
        private const float ArrivalRadius = .13f;
        private Rigidbody body;
        private BoxCollider colliderBody;
        private Transform visual;
        private RestaurantGuestPathfinder pathfinder;
        private Vector3[] checkpoints;
        private readonly List<Vector3> route = new();
        private HashSet<Collider> ignored = new();
        private int checkpoint;
        private Vector3 routeStart;
        private Vector3 lastProgress;
        private float retryPathAt;
        private Vector3 arrivalFacing;
        private Vector3 contactVelocity;
        private float contactUntil;
        private int waypoint;
        private bool authoritative;
        private Vector3 replicaPosition;
        private Quaternion replicaRotation;
        public bool ClearedFirstPoint => checkpoints != null && (body.position - routeStart).sqrMagnitude > .81f;
        public bool AtDestination => checkpoints != null && checkpoint == checkpoints.Length && At(checkpoints[^1], ArrivalRadius);
        public bool Walking { get; private set; }
        public bool Seated { get; private set; }
        public bool Eating { get; private set; }
        public Vector3 Position => body.position;
        public Quaternion Rotation => visual.rotation;

        internal void Initialize(bool simulate, Transform model, Quaternion rotation)
        {
            authoritative = simulate;
            visual = model;
            visual.rotation = rotation;
            body = GetComponent<Rigidbody>();
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            body.isKinematic = !simulate;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.mass = 12f;
            body.collisionDetectionMode = simulate ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.ContinuousSpeculative;
            colliderBody = GetComponent<BoxCollider>();
            // Flat, tall sides prevent the chef's step offset from climbing a rounded guest capsule.
            colliderBody.center = Vector3.up * 1.21f;
            colliderBody.size = new Vector3(.56f, 2.4f, .56f);
            replicaPosition = transform.position;
            replicaRotation = rotation;
        }

        internal void SetRoute(RestaurantGuestPathfinder planner, Vector3[] points, Vector3 facing)
        {
            queueYieldPosition = null;
            pathfinder = planner;
            checkpoints = points;
            checkpoint = 0;
            routeStart = body.position;
            arrivalFacing = facing;
            PlanLeg();
        }

        internal void SetQueueYield(Vector3? position) => queueYieldPosition = position;

        internal void IgnoreChair(Collider chair)
        {
            ignored.Add(chair);
            Physics.IgnoreCollision(colliderBody, chair);
        }

        private void PlanLeg()
        {
            route.Clear();
            waypoint = 0;
            lastProgress = body.position;
            retryPathAt = Time.time + .75f;
            if (checkpoint < checkpoints.Length)
                pathfinder.Find(body.position, checkpoints[checkpoint], ignored, route);
        }

        internal void SetDiningPose(bool seated, bool eating)
        {
            Seated = seated && AtDestination;
            Eating = eating && Seated;
        }

        internal void ApplyReplica(Vector3 position, Quaternion rotation, bool walking, bool seated, bool eating)
        {
            replicaPosition = position;
            replicaRotation = rotation;
            Walking = walking;
            Seated = seated;
            Eating = eating;
        }

        private bool At(Vector3 point, float radius)
        {
            Vector3 offset = point - body.position;
            offset.y = 0;
            return offset.sqrMagnitude <= radius * radius;
        }

        public void ReceiveWalkingContact(Vector3 velocity)
        {
            if (!authoritative) return;
            contactVelocity = Vector3.ClampMagnitude(velocity * .135f, .27f);
            contactUntil = Time.time + .085f;
        }

        internal bool CanStepSideways(Vector3 delta) =>
            authoritative && pathfinder != null && pathfinder.Clear(body.position, body.position + delta, ignored);

        internal void YieldSpace(Vector3 velocity)
        {
            if (!authoritative || Seated) return;
            guestPressure = velocity;
            guestPressureUntil = Time.time + .085f;
        }

        private void FixedUpdate()
        {
            if (!authoritative)
            {
                body.MovePosition(Vector3.MoveTowards(body.position, replicaPosition, 5f * Time.fixedDeltaTime));
                visual.rotation = Quaternion.RotateTowards(visual.rotation, replicaRotation, 900f * Time.fixedDeltaTime);
                return;
            }

            if (checkpoints == null) return;
            if (checkpoint < checkpoints.Length)
            {
                if (waypoint < route.Count && At(route[waypoint],
                    waypoint == route.Count - 1 && checkpoint == checkpoints.Length - 1 ? ArrivalRadius : .045f))
                {
                    waypoint++;
                    if (waypoint == route.Count)
                    {
                        checkpoint++;
                        PlanLeg();
                    }
                }
                else if (Time.time >= retryPathAt)
                {
                    if (route.Count == 0 || (body.position - lastProgress).sqrMagnitude < .04f) PlanLeg();
                    else
                    {
                        lastProgress = body.position;
                        retryPathAt = Time.time + .75f;
                    }
                }
            }
            bool yieldingInQueue = queueYieldPosition.HasValue && checkpoint == checkpoints.Length;
            Vector3 offset = waypoint < route.Count ? route[waypoint] - body.position
                : checkpoint == checkpoints.Length ? (queueYieldPosition ?? checkpoints[^1]) - body.position : Vector3.zero;
            offset.y = 0;
            Walking = (yieldingInQueue ? offset.sqrMagnitude > .01f : !AtDestination) && offset.sqrMagnitude > .0001f;
            Vector3 desired = Walking ? Vector3.ClampMagnitude(offset * 12f, WalkSpeed) : Vector3.zero;
            Vector3 push = Time.time < contactUntil ? contactVelocity : Vector3.zero;
            TravelDirection = desired.normalized;
            Vector3 yielding = Time.time < guestPressureUntil ? guestPressure : Vector3.zero;
            body.linearVelocity = desired + push + yielding + contacts.Resolve(this, desired);

            Vector3 facing = Walking ? offset : arrivalFacing;
            facing.y = 0;
            if (facing.sqrMagnitude > .001f)
                visual.rotation = Quaternion.RotateTowards(visual.rotation, Quaternion.LookRotation(facing), 720f * Time.fixedDeltaTime);
        }
    }
}
