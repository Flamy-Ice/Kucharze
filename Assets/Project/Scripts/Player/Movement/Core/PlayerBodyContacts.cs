using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    // Refreshes a small contact push when normal locomotion meets a pushable body.
    internal sealed class PlayerBodyContacts
    {
        private readonly HashSet<PlayerMotor> touched = new HashSet<PlayerMotor>();
        private readonly HashSet<Collider> touchedBodies = new HashSet<Collider>();
        private Vector3 movement;
        public void BeginStep(Vector3 velocity) { touched.Clear(); touchedBodies.Clear(); movement = velocity; }
        public void EndStep() { movement = Vector3.zero; }

        public void TryPush(PlayerContext context, ControllerColliderHit hit, float speed)
        {
            if (context == null || context.Motor == null || !context.Motor.CanApplyExternalImpulses
                || context.Bus == null || context.Bus.SuppressEvents || speed <= 0 || Mathf.Abs(hit.normal.y) > 0.5f
                || Vector3.Dot(movement, -hit.normal) <= 0.001f) return;
            Vector3 direction = context.States.RequestedHorizontalVelocity;
            direction.y = 0;
            if (direction.sqrMagnitude < 0.0001f || Vector3.Dot(direction.normalized, -hit.normal) < 0.2f) return;
            Vector3 push = direction.normalized * Mathf.Min(speed, direction.magnitude);
            if (hit.collider.TryGetComponent<IPlayerContactBody>(out var contactBody))
            {
                if (touchedBodies.Add(hit.collider)) contactBody.ReceiveWalkingContact(push);
                return;
            }

            PlayerMotor target = hit.collider.GetComponentInParent<PlayerMotor>();
            if (target == null || target == context.Motor || hit.collider != target.GetComponent<CharacterController>() || !touched.Add(target)) return;
            target.TryRefreshContactImpulse(push);
        }
    }
}
