using UnityEngine;

namespace ModularMovement
{
    // Performs the player's movement and reports what actually happened after collisions.
    // Other abilities request a direction and speed; only this component moves the player.
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    [RequireComponent(typeof(CharacterController), typeof(PlayerStates), typeof(PlayerGravity))]
    [RequireComponent(typeof(PlayerContext), typeof(PlayerBus))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [Tooltip("Counts horizontal speed above this value as moving. Does not change walking speed.")]
        [SerializeField, Min(0f)] private float movingSpeedThreshold = 0.05f;
        [Tooltip("Sustained player-contact speed during normal locomotion. Zero disables this push; walls still block it.")]
        [SerializeField, Range(0f, 4f)] private float contactPushSpeed = 2f;
        private readonly PlayerBodyContacts bodyContacts = new PlayerBodyContacts();
        public float ContactPushSpeed { get => contactPushSpeed; set => contactPushSpeed = IsFinite(value) ? Mathf.Clamp(value, 0, 4) : 2; }
        private void OnControllerColliderHit(ControllerColliderHit hit) => bodyContacts.TryPush(context, hit, ContactPushSpeed);
        private PlayerContext context;
        private Vector3 impulseVelocity;
        private Vector3 appliedImpulseVelocity;
        private float impulseRemaining, impulseDuration;
        // Networking grants this only to the server; standalone players keep the safe default.
        public bool CanApplyExternalImpulses { get; set; } = true;

        public bool TryAddHorizontalImpulse(Vector3 velocity, float duration)
        {
            if (!CanApplyExternalImpulses || !CanMove() || context.Resolver == null || !context.Resolver.SimulationEnabled
                || !IsFinite(velocity.x) || !IsFinite(velocity.z) || !IsFinite(duration) || duration <= 0) return false;
            velocity.y = 0;
            if (velocity.sqrMagnitude < 0.000001f) return false;
            Vector3 current = impulseDuration > 0 ? impulseVelocity * (impulseRemaining / impulseDuration) : Vector3.zero;
            // Contact pushes stay small, including simultaneous hits from several players.
            impulseVelocity = Vector3.ClampMagnitude(current + velocity, 10f);
            impulseRemaining = impulseDuration = Mathf.Clamp(duration, 0.01f, 0.5f);
            return true;
        }

        internal bool TryRefreshContactImpulse(Vector3 velocity)
        {
            Vector3 current = impulseDuration > 0 ? impulseVelocity * (impulseRemaining / impulseDuration) : Vector3.zero;
            // Sustained contact refreshes its speed rather than stacking a new burst every frame.
            if (current.sqrMagnitude > velocity.sqrMagnitude) return false;
            return TryAddHorizontalImpulse(velocity - current, 0.12f);
        }

        private Vector3 ConsumeImpulse(float deltaTime)
        {
            if (impulseRemaining <= 0 || impulseDuration <= 0) return Vector3.zero;
            float used = Mathf.Min(deltaTime, impulseRemaining);
            float start = impulseRemaining / impulseDuration;
            impulseRemaining = Mathf.Max(0, impulseRemaining - used);
            float end = impulseRemaining / impulseDuration;
            // Integrate the fading velocity so different step lengths give the same impulse distance.
            Vector3 average = impulseVelocity * ((start + end) * 0.5f * used / deltaTime);
            if (impulseRemaining <= 0) { impulseVelocity = Vector3.zero; impulseDuration = 0; }
            return average;
        }

        private void OnDisable() { impulseVelocity = appliedImpulseVelocity = Vector3.zero; impulseRemaining = impulseDuration = 0; }

        internal Vector3 GetLocomotionVelocity(Vector3 actual)
        {
            // Do not feed an additive push back into walking acceleration on the following step.
            return new Vector3(RemoveImpulse(actual.x, appliedImpulseVelocity.x), 0, RemoveImpulse(actual.z, appliedImpulseVelocity.z));
        }
        private static float RemoveImpulse(float actual, float impulse) => actual
            - Mathf.Clamp(actual, Mathf.Min(0, impulse), Mathf.Max(0, impulse));

        // Keep the smallest speed counted as movement at zero or above.
        public float MovingSpeedThreshold
        {
            get => movingSpeedThreshold;
            set => movingSpeedThreshold = IsFinite(value) ? Mathf.Max(0f, value) : 0.05f;
        }

        // The last move's distance, speed and contact with the ground.
        public MotorResult LastResult { get; private set; }

        public PlayerMotorSnapshot CaptureSimulation()
        {
            var local = GetComponent<PlayerContext>();
            return new PlayerMotorSnapshot
            {
                Position = transform.position, Velocity = local.States.ActualVelocity,
                RequestedHorizontalVelocity = local.States.RequestedHorizontalVelocity,
                ImpulseVelocity = impulseVelocity, ImpulseRemaining = impulseRemaining, ImpulseDuration = impulseDuration,
                AppliedImpulseVelocity = appliedImpulseVelocity,
                VerticalVelocity = local.Gravity.VerticalVelocity, Grounded = local.States.IsGrounded,
                Source = local.States.ActiveMovementSource
            };
        }

        // A network correction restores a checkpoint; normal locomotion still uses Move below.
        public void RestoreSimulation(PlayerMotorSnapshot snapshot)
        {
            var local = GetComponent<PlayerContext>();
            bool active = local.CharacterController.enabled;
            local.CharacterController.enabled = false;
            transform.position = snapshot.Position;
            local.CharacterController.enabled = active;
            local.Gravity.RestoreSimulation(snapshot.VerticalVelocity, snapshot.Grounded);
            impulseVelocity = snapshot.ImpulseVelocity;
            impulseRemaining = snapshot.ImpulseRemaining;
            impulseDuration = snapshot.ImpulseDuration;
            appliedImpulseVelocity = snapshot.AppliedImpulseVelocity;
            local.States.SetActiveMovementSource(local.Resolver, snapshot.Source, snapshot.RequestedHorizontalVelocity);
            LastResult = new MotorResult(Vector3.zero, snapshot.Velocity, snapshot.Grounded, CollisionFlags.None);
            MotorResult result = LastResult;
            local.States.ApplyMotorResult(this, in result, movingSpeedThreshold);
        }

        // The resolver checks that required components are available before requesting a move.
        internal bool CanMove()
        {
            if (context == null)
                context = GetComponent<PlayerContext>();

            // The controller, motor and gravity must be enabled to perform a complete movement step.
            return isActiveAndEnabled && context != null &&
                context.CharacterController != null && context.CharacterController.enabled &&
                context.States != null && context.Bus != null &&
                context.Gravity != null && context.Gravity.isActiveAndEnabled;

        }

        // Use the chosen movement speed and the time available for this move.
        internal void Move(Vector3 planarVelocity, float deltaTime, string previousSource, bool allowContactPush)
        {
            bodyContacts.BeginStep(allowContactPush ? planarVelocity : Vector3.zero);
            PlayerStates states = context.States;
            PlayerGravity gravity = context.Gravity;
            CharacterController controller = context.CharacterController;
            // Remember the old state so notifications are sent only when something changes.
            bool wasMoving = states.IsMoving;
            bool wasGrounded = states.IsGrounded;
            Vector3 previousVelocity = states.ActualVelocity;
            // Gravity supplies vertical speed. Combine it with the selected horizontal movement.
            float verticalVelocity = gravity.CalculateVelocity(deltaTime);
            appliedImpulseVelocity = ConsumeImpulse(deltaTime);
            Vector3 horizontal = planarVelocity + appliedImpulseVelocity;
            Vector3 velocity = new Vector3(horizontal.x, verticalVelocity, horizontal.z);
            Vector3 startPosition = transform.position;

            // The controller needs a distance, so convert meters per second using the step's time.
            // One move combines walking and gravity, so the player is not moved twice.
            CollisionFlags flags = controller.Move(velocity * deltaTime);
            bodyContacts.EndStep();
            // Measure the result after collisions instead of assuming the requested move succeeded.
            Vector3 displacement = transform.position - startPosition;
            bool grounded = (flags & CollisionFlags.Below) != 0 || controller.isGrounded;
            LastResult = new MotorResult(displacement, displacement / deltaTime, grounded, flags);
            // Prepare gravity for the next step, then update state before notifying other scripts.
            gravity.ApplyCollision(grounded, flags);
            MotorResult result = LastResult;
            states.ApplyMotorResult(this, in result, movingSpeedThreshold);

            // Starting and stopping refer to actual horizontal movement, not pressed keys.
            if (wasMoving != states.IsMoving)
            {
                if (states.IsMoving)
                    context.Bus.PublishMovementStarted(states.ActiveMovementSource, states.ActualVelocity);
                else
                    context.Bus.PublishMovementStopped(previousSource, previousVelocity);
            }

            // Report ground contact only when it is gained or lost.
            if (wasGrounded != grounded)
                context.Bus.PublishGroundedChanged(grounded);

        }


        private void OnValidate()
        {
            // Unity calls this when Inspector values change. Keep the threshold safe.
            MovingSpeedThreshold = movingSpeedThreshold;
            ContactPushSpeed = contactPushSpeed;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}


