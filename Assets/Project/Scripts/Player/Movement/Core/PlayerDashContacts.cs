using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    // Queues one bounded push per target during an authoritative dash, never moving another player directly.
    internal sealed class PlayerDashContacts
    {
        private readonly HashSet<PlayerMotor> pushed = new HashSet<PlayerMotor>();
        private readonly Queue<PlayerMotor> pendingImpacts = new Queue<PlayerMotor>();
        private uint burst;
        public void Clear() { pushed.Clear(); pendingImpacts.Clear(); burst = 0; }

        public void TryPush(PlayerDash dash, PlayerContext context, ControllerColliderHit hit)
        {
            if (!dash.isActiveAndEnabled || !dash.IsDashStep || context == null || context.Motor == null
                || !context.Motor.CanApplyExternalImpulses || context.Bus == null || context.Bus.SuppressEvents
                || context.States.ActiveMovementSource != dash.SourceId || dash.PushSpeed <= 0 || Mathf.Abs(hit.normal.y) > 0.5f) return;
            PlayerMotor target = hit.collider.GetComponentInParent<PlayerMotor>();
            if (target == null || target == context.Motor || hit.collider != target.GetComponent<CharacterController>()) return;
            if (Vector3.Dot(dash.ContactDirection, -hit.normal) < 0.2f) return;
            if (burst != dash.BurstId) { pushed.Clear(); burst = dash.BurstId; }
            if (pushed.Contains(target)) return;
            if (target.TryAddHorizontalImpulse(dash.ContactDirection * dash.PushSpeed, dash.PushDuration))
            {
                pushed.Add(target);
                pendingImpacts.Enqueue(target);
            }
        }

        // Wait for the motor to finish moving before listeners react to the accepted contact.
        public void PublishImpacts()
        {
            while (pendingImpacts.Count > 0)
            {
                var target = pendingImpacts.Dequeue();
                if (target != null && target.TryGetComponent(out PlayerBus bus)) bus.ReceiveDashImpact();
            }
        }
    }
}
