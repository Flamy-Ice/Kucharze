using System;
using System.Collections;
using UnityEngine;

namespace ModularMovement
{
    // Exercises real CharacterController contact callbacks between the two authoring players.
    public static class RestaurantDashContactChecks
    {
        public static IEnumerator Run(RestaurantCarrier attacker, RestaurantCarrier receiver)
        {
            Check(attacker, receiver, false, true, false, false);
            Check(attacker, receiver, false, false, false, false);
            Check(attacker, receiver, false, true, true, false);
            Check(attacker, receiver, false, true, false, true);
            Check(attacker, receiver, true, false, false, false);
            Check(attacker, receiver, true, true, true, false);
            Check(attacker, receiver, true, true, false, true);
            Check(attacker, receiver, true, true, false, false);
            yield return null;
            Debug.Log("PASS: strong dash and sustained walking pushes respect walls, authority and replay; dash hits once per burst and can hit again later.");
        }

        private static void Check(RestaurantCarrier attacker, RestaurantCarrier receiver, bool dashPressed, bool authority, bool replay, bool barrier)
        {
            PlayerMotor source = attacker.GetComponent<PlayerMotor>(), target = receiver.GetComponent<PlayerMotor>();
            var sourceResolver = attacker.GetComponent<PlayerMovementResolver>(); var targetResolver = receiver.GetComponent<PlayerMovementResolver>();
            var dash = attacker.GetComponent<PlayerDash>();
            float previousPushSpeed = source.ContactPushSpeed;
            if (dashPressed) source.ContactPushSpeed = 0;
            Place(source, new Vector3(-3, 1.08f, -4)); Place(target, new Vector3(-0.5f, 1.08f, -4));
            sourceResolver.ManualSimulation = targetResolver.ManualSimulation = true;
            sourceResolver.SimulationEnabled = targetResolver.SimulationEnabled = true;
            dash.enabled = false; dash.enabled = true;
            source.CanApplyExternalImpulses = authority; target.CanApplyExternalImpulses = true;
            PlayerBus bus = attacker.GetComponent<PlayerBus>(); bus.SuppressEvents = replay;
            GameObject wall = null;
            if (barrier)
            {
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Explicit dash push barrier";
                wall.transform.position = new Vector3(0.15f, 1, -4); wall.transform.localScale = new Vector3(0.2f, 2, 3);
            }
            Physics.SyncTransforms();
            float start = receiver.transform.position.x;
            try
            {
                for (int step = 0; step < 90; step++)
                {
                    sourceResolver.Simulate(1f / 60, new PlayerInputSnapshot { Move = Vector2.right, DashAvailable = dashPressed, DashPressCount = dashPressed ? 1u : 0u });
                    targetResolver.Simulate(1f / 60, default);
                    if (receiver.GetComponent<PlayerStates>().IsMoving)
                    {
                        var animation = receiver.GetComponent<PlayerAnimation>();
                        typeof(PlayerAnimation).GetMethod("SynchronizeAnimation", System.Reflection.BindingFlags.NonPublic
                            | System.Reflection.BindingFlags.Instance).Invoke(animation, null);
                        Require(animation.CurrentState == PlayerAnimation.IdleState
                            && animation.ResolvedAnimator.GetInteger(PlayerAnimation.StateParameterName) == PlayerAnimation.IdleState,
                            "A passively pushed player entered locomotion animation.");
                    }
                }
                float moved = receiver.transform.position.x - start;
                Require(attacker.transform.position.x < receiver.transform.position.x, "The dash passed through the receiving player.");
                if (!authority || replay) Require(Mathf.Abs(moved) < 0.04f, "A non-authoritative/replayed contact pushed a player.");
                else if (barrier) Require(receiver.transform.position.x < -0.4f, "The push moved its receiver through a wall.");
                else if (!dashPressed) Require(moved > 0.5f && moved < 3f, "Walking contact did not push steadily: " + moved);
                else
                {
                    Require(moved > 1.4f && moved < 1.8f, "The dash push was missing or renewed on every contact: " + moved);
                    for (int step = 0; step < 100; step++) { sourceResolver.Simulate(1f / 60, default); targetResolver.Simulate(1f / 60, default); }
                    float secondStart = receiver.transform.position.x;
                    for (int step = 0; step < 60; step++)
                    {
                        sourceResolver.Simulate(1f / 60, new PlayerInputSnapshot { Move = Vector2.right, DashAvailable = true, DashPressCount = 2 });
                        targetResolver.Simulate(1f / 60, default);
                    }
                    float secondMoved = receiver.transform.position.x - secondStart;
                    Require(secondMoved > 1.4f && secondMoved < 1.8f, "A later dash could not push the same player once again: " + secondMoved);
                }
            }
            finally
            {
                bus.SuppressEvents = false; source.CanApplyExternalImpulses = true;
                source.ContactPushSpeed = previousPushSpeed;
                if (wall != null) { UnityEngine.Object.Destroy(wall); wall.SetActive(false); }
            }
        }
        private static void Place(PlayerMotor motor, Vector3 position)
        {
            var snapshot = motor.CaptureSimulation(); snapshot.Position = position; snapshot.Velocity = snapshot.RequestedHorizontalVelocity = Vector3.zero;
            snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero; snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0;
            motor.RestoreSimulation(snapshot);
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
