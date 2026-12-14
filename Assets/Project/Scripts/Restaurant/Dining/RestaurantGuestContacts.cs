using UnityEngine;

namespace ModularMovement
{
    // Turns a walking guest's nearby contacts into bounded pushes and room to pass.
    internal sealed class RestaurantGuestContacts
    {
        private const float ChefPushSpeed = 10f;
        private readonly Collider[] nearby = new Collider[24];

        public Vector3 Resolve(RestaurantGuestBody guest, Vector3 velocity)
        {
            if (velocity.sqrMagnitude < .04f) return Vector3.zero;
            Vector3 position = guest.Position;
            Vector3 forward = velocity.normalized;
            // Use the corridor axis while passing so steering cannot rotate the separation test.
            Vector3 axis = Mathf.Abs(forward.x) >= Mathf.Abs(forward.z)
                ? Vector3.right * Mathf.Sign(forward.x) : Vector3.forward * Mathf.Sign(forward.z);
            Vector3 right = Vector3.Cross(Vector3.up, axis);
            Vector3 center = position + Vector3.up * 1.15f + forward * .18f;
            int count = Physics.OverlapBoxNonAlloc(center, new Vector3(.69f, 1.05f, .69f), nearby,
                Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            Vector3 steer = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var hit = nearby[i];
                Vector3 separation = hit.transform.position - position;
                separation.y = 0;
                float ahead = Vector3.Dot(separation, forward);
                float lateral = Vector3.Dot(separation, right);

                if (hit is CharacterController && ahead > .12f && ahead < .98f && Mathf.Abs(lateral) < .64f
                    && hit.TryGetComponent(out PlayerMotor motor))
                {
                    Vector3 away = lateral > .04f ? right : -right;
                    Vector3 push = guest.CanStepSideways(forward * .36f + away * .52f)
                        ? (forward + away * .42f).normalized : forward;
                    motor.TryRefreshContactImpulse(push * ChefPushSpeed);
                }
                else if (hit.TryGetComponent(out RestaurantGuestBody other) && other != guest
                    && Vector3.Dot(separation, axis) > -.65f && Vector3.Dot(separation, axis) < .88f
                    && Mathf.Abs(lateral) < .83f
                    && (guest.IsDeparting || other.IsDeparting || Vector3.Dot(forward, other.TravelDirection) < -.2f))
                {
                    // Keep the side the guests are already on so they don't trade lanes in a pinch.
                    Vector3 awayFromGuest = lateral > .07f ? -right : right;
                    bool giveWay = !guest.IsDeparting && other.IsDeparting;
                    if (ahead > .12f || giveWay)
                    {
                        // At a wall, hold this lane while the other guest opens the gap.
                        float speed = guest.CanStepSideways(awayFromGuest * .16f) ? (giveWay ? 1.7f : 1.3f) : 0f;
                        steer = awayFromGuest * speed - Vector3.Project(velocity, right);
                        // Release the head-on pressure so friction between the two boxes cannot pin them.
                        if (Vector3.Dot(separation, axis) > 0 && Mathf.Abs(lateral) < .64f)
                            steer -= Vector3.Project(velocity, axis) * (giveWay ? 1.18f : .85f);
                    }

                    if (guest.IsDeparting && !other.IsDeparting)
                    {
                        Vector3 away = lateral < 0 ? -right : right;
                        if (other.CanStepSideways(away * .16f))
                            other.YieldSpace(away * 1.1f);
                    }
                }
            }
            return steer;
        }
    }
}
