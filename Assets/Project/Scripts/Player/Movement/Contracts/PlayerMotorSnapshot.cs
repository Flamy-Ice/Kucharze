using UnityEngine;

namespace ModularMovement
{
    // Records the motor state needed to resume a corrected movement step.
    public struct PlayerMotorSnapshot
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 RequestedHorizontalVelocity;
        public Vector3 ImpulseVelocity;
        public Vector3 AppliedImpulseVelocity;
        public float ImpulseRemaining, ImpulseDuration;
        public float VerticalVelocity;
        public bool Grounded;
        public string Source;
    }
}
