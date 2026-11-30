using NUnit.Framework;
using UnityEngine;

namespace ModularMovement.Tests
{
    // Checks facing at a wall without changing actual movement or the player's collision root.
    public sealed class PlayerBlockedFacingTests
    {
        private GameObject player, floor, wall, model;
        private PlayerMovementResolver resolver;
        private PlayerRotation rotation;
        private const float Step = 1f / 60;

        [SetUp]
        public void Setup()
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(2000, -0.5f, 0); floor.transform.localScale = new Vector3(20, 1, 20);
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(2000, 1, 2); wall.transform.localScale = new Vector3(10, 2, 0.2f);
            player = new GameObject("Facing Test Player"); player.transform.position = new Vector3(2000, 1.08f, 0);
            var walk = player.AddComponent<PlayerWalk>();
            typeof(PlayerWalk).GetMethod("OnEnable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(walk, null);
            resolver = player.GetComponent<PlayerMovementResolver>(); resolver.ManualSimulation = true;
            model = new GameObject("PlayerModel"); model.transform.SetParent(player.transform, false);
            rotation = player.AddComponent<PlayerRotation>(); rotation.ModelTransform = model.transform;
            rotation.RotationSpeed = 0;
            Physics.SyncTransforms();
            for (int index = 0; index < 120; index++) resolver.Simulate(Step, new PlayerInputSnapshot { Move = Vector2.up });
        }
        [TearDown]
        public void Cleanup() { Object.DestroyImmediate(player); Object.DestroyImmediate(wall); Object.DestroyImmediate(floor); }
        private void Turn() => typeof(PlayerRotation).GetMethod("StepRotation", System.Reflection.BindingFlags.NonPublic
            | System.Reflection.BindingFlags.Instance).Invoke(rotation, new object[] { Step });

        [Test]
        public void BlockedAttemptTurnsOnlyTheVisualModel()
        {
            var states = player.GetComponent<PlayerStates>();
            Assert.That(states.IsMoving, Is.False);
            Vector3 position = player.transform.position;
            model.transform.rotation = Quaternion.Euler(0, 90, 0);
            int starts = 0; player.GetComponent<PlayerBus>().MovementStarted += (_, __) => starts++;
            resolver.Simulate(Step, new PlayerInputSnapshot { Move = Vector2.up }); Turn();
            Assert.That(Vector3.Dot(model.transform.forward, Vector3.forward), Is.GreaterThan(0.999f));
            Assert.That(Vector3.Distance(position, player.transform.position), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(player.transform.rotation, Quaternion.identity), Is.LessThan(0.001f));
            Assert.That(states.IsMoving, Is.False); Assert.That(starts, Is.Zero);
            Assert.That(states.RequestedHorizontalVelocity.z, Is.GreaterThan(0));
        }

        [Test]
        public void CheckpointRestoresBlockedFacingAndReleaseDoesNotInventMovement()
        {
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            PlayerMotorSnapshot checkpoint = motor.CaptureSimulation();
            resolver.Simulate(Step, new PlayerInputSnapshot { Move = Vector2.left });
            motor.RestoreSimulation(checkpoint); model.transform.rotation = Quaternion.Euler(0, -90, 0); Turn();
            Assert.That(player.GetComponent<PlayerStates>().RequestedHorizontalVelocity, Is.EqualTo(checkpoint.RequestedHorizontalVelocity));
            Assert.That(Vector3.Dot(model.transform.forward, Vector3.forward), Is.GreaterThan(0.999f));
            resolver.Simulate(Step, default);
            model.transform.rotation = Quaternion.Euler(0, 45, 0); Turn();
            Assert.That(player.GetComponent<PlayerStates>().RequestedHorizontalVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(model.transform.eulerAngles.y, 45)), Is.LessThan(0.001f));
        }

        [Test]
        public void DiagonalSlideKeepsTheChosenDirectionAndDisablingWalkClearsTheRequest()
        {
            resolver.Simulate(Step, new PlayerInputSnapshot { Move = new Vector2(-1, 1) }); Turn();
            Vector3 actual = player.GetComponent<PlayerStates>().ActualVelocity; actual.y = 0;
            Assert.That(actual.magnitude, Is.GreaterThan(0.1f));
            Assert.That(rotation.RotationSpeed, Is.Zero);
            Assert.That(Vector3.Dot(model.transform.forward, new Vector3(-1, 0, 1).normalized), Is.GreaterThan(0.999f));
            player.GetComponent<PlayerWalk>().enabled = false;
            resolver.Simulate(Step, new PlayerInputSnapshot { Move = Vector2.up });
            Assert.That(player.GetComponent<PlayerStates>().RequestedHorizontalVelocity, Is.EqualTo(Vector3.zero));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BlockingPropsAndPlayersDoNotSlowLocomotionPresentation(bool otherPlayer)
        {
            Object.DestroyImmediate(wall);
            if (otherPlayer)
            {
                wall = new GameObject("Blocking Player"); wall.transform.position = new Vector3(2000, 1, 2);
                wall.AddComponent<CharacterController>();
            }
            else
            {
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position = new Vector3(2000, 1, 2); wall.transform.localScale = new Vector3(10, 2, 1);
            }
            var motor = player.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation();
            snapshot.Position = new Vector3(2000, 1.08f, 0); snapshot.Velocity = Vector3.zero; snapshot.RequestedHorizontalVelocity = Vector3.zero;
            motor.RestoreSimulation(snapshot); Physics.SyncTransforms();
            var animation = player.AddComponent<PlayerAnimation>();
            for (int index = 0; index < 120; index++) resolver.Simulate(Step, new PlayerInputSnapshot { Move = Vector2.up });
            Assert.That(player.GetComponent<PlayerStates>().IsMoving, Is.False);
            Synchronize(animation);
            Assert.That(animation.CurrentState, Is.EqualTo(PlayerAnimation.RunState));
            Assert.That(Playback(animation), Is.EqualTo(1f).Within(0.001f));
            Vector3 position = player.transform.position;
            for (int index = 0; index < 6; index++) resolver.Simulate(Step, new PlayerInputSnapshot { Move = Vector2.up });
            Assert.That(Vector3.Distance(position, player.transform.position), Is.LessThan(0.001f));
            resolver.Simulate(Step, new PlayerInputSnapshot { Move = new Vector2(-1, 1) }); Turn(); Synchronize(animation);
            Assert.That(Vector3.Dot(model.transform.forward, new Vector3(-1, 0, 1).normalized), Is.GreaterThan(0.999f));
            Assert.That(Playback(animation), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void RemoteBlockedRequestPlaysNormallyWithoutReportingActualMovement()
        {
            resolver.SimulationEnabled = false;
            var states = player.GetComponent<PlayerStates>();
            states.ApplyReplica(Vector3.zero, false, true, "Walk", 0, new Vector3(-1, 0, 1).normalized * 5);
            var animation = player.AddComponent<PlayerAnimation>(); Synchronize(animation);
            Assert.That(states.IsMoving, Is.False);
            Assert.That(animation.CurrentState, Is.EqualTo(PlayerAnimation.RunState));
            Assert.That(Playback(animation), Is.EqualTo(1f).Within(0.001f));
            states.ApplyReplica(Vector3.zero, false, true, "Walk", 0, Vector3.zero); Synchronize(animation);
            Assert.That(animation.CurrentState, Is.EqualTo(PlayerAnimation.IdleState));
        }

        private static void Synchronize(PlayerAnimation animation) => typeof(PlayerAnimation).GetMethod("SynchronizeAnimation",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(animation, null);

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void PassiveDisplacementDoesNotAnimateButRequestedWalkingDoes(bool replica, bool walking)
        {
            var states = player.GetComponent<PlayerStates>();
            Vector3 requested = walking ? Vector3.forward * 4 : Vector3.zero;
            if (replica)
            {
                resolver.SimulationEnabled = false;
                states.ApplyReplica(Vector3.right * 5, true, true, "Walk", 0, requested);
            }
            else
            {
                var motor = player.GetComponent<PlayerMotor>();
                var snapshot = motor.CaptureSimulation();
                snapshot.Velocity = Vector3.right * 5;
                snapshot.RequestedHorizontalVelocity = requested;
                snapshot.Source = "Walk";
                motor.RestoreSimulation(snapshot);
            }
            Assert.That(states.IsMoving, Is.True);
            var animation = player.AddComponent<PlayerAnimation>();
            Synchronize(animation);
            Assert.That(animation.CurrentState, Is.EqualTo(walking ? PlayerAnimation.RunState : PlayerAnimation.IdleState));
        }
        private static float Playback(PlayerAnimation animation) => (float)typeof(PlayerAnimation).GetMethod("GetRunPlaybackRate",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(animation, null);

        [Test]
        public void ReleasingADiagonalSlideKeepsItsLastChosenFacing()
        {
            resolver.Simulate(Step, new PlayerInputSnapshot { Move = new Vector2(-1, 1) }); Turn();
            Quaternion chosenFacing = model.transform.rotation;
            resolver.Simulate(Step, default); Turn();
            Assert.That(Quaternion.Angle(model.transform.rotation, chosenFacing), Is.LessThan(0.001f));
        }

        [Test]
        public void FastTurningHasAnIntermediatePoseAndReachesTheRequestedDirection()
        {
            rotation.RotationSpeed = 1080;
            model.transform.rotation = Quaternion.Euler(0, 90, 0);
            resolver.Simulate(Step, new PlayerInputSnapshot { Move = Vector2.up }); Turn();
            float remaining = Quaternion.Angle(model.transform.rotation, Quaternion.identity);
            Assert.That(remaining, Is.GreaterThan(0)); Assert.That(remaining, Is.LessThan(90));
            for (int step = 0; step < 6; step++) Turn();
            Assert.That(Quaternion.Angle(model.transform.rotation, Quaternion.identity), Is.LessThan(0.001f));
        }
    }
}
