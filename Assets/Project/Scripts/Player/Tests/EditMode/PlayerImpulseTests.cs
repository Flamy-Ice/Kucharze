using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ModularMovement.Tests
{
    // Checks that a small contact impulse stays inside the normal motor and checkpoint pipeline.
    public sealed class PlayerImpulseTests
    {
        private GameObject player, floor, wall;
        private PlayerMotor motor;
        private PlayerMovementResolver resolver;
        private const float Step = 1f / 60;
        [SetUp]
        public void Setup()
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(4000, -0.5f, 0); floor.transform.localScale = new Vector3(60, 1, 60);
            player = new GameObject("Impulse Receiver"); player.transform.position = new Vector3(4000, 1.08f, 0);
            var walk = player.AddComponent<PlayerWalk>();
            typeof(PlayerWalk).GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(walk, null);
            resolver = player.GetComponent<PlayerMovementResolver>(); resolver.ManualSimulation = true;
            motor = player.GetComponent<PlayerMotor>(); Physics.SyncTransforms();
            for (int index = 0; index < 60; index++) resolver.Simulate(Step, default);
        }
        [TearDown]
        public void Cleanup() { Object.DestroyImmediate(player); Object.DestroyImmediate(floor); if (wall != null) Object.DestroyImmediate(wall); }

        [TestCase(30, 2f, 0.18f)]
        [TestCase(60, 2f, 0.18f)]
        [TestCase(120, 2f, 0.18f)]
        [TestCase(30, 5f, 0.3f)]
        [TestCase(60, 5f, 0.3f)]
        [TestCase(120, 5f, 0.3f)]
        [TestCase(30, 8f, 0.4f)]
        [TestCase(60, 8f, 0.4f)]
        [TestCase(120, 8f, 0.4f)]
        public void ImpulseIsQueuedAndFadesOverTheSameDistance(int rate, float speed, float duration)
        {
            Vector3 start = player.transform.position;
            Assert.That(motor.TryAddHorizontalImpulse(Vector3.forward * speed, duration), Is.True);
            Assert.That(player.transform.position, Is.EqualTo(start));
            for (int step = 0; step < rate; step++) resolver.Simulate(1f / rate, default);
            Assert.That(player.transform.position.z - start.z, Is.EqualTo(speed * duration * 0.5f).Within(0.005f));
            Assert.That(motor.CaptureSimulation().ImpulseRemaining, Is.Zero);
        }

        [Test]
        public void ImpulseDoesNotFeedBackIntoWalkingAcceleration()
        {
            for (int step = 0; step < 60; step++) resolver.Simulate(Step, new PlayerInputSnapshot { Move = Vector2.up });
            Vector3 start = player.transform.position;
            motor.TryAddHorizontalImpulse(Vector3.forward * 2, 0.18f);
            for (int step = 0; step < 60; step++) resolver.Simulate(Step, new PlayerInputSnapshot { Move = Vector2.up });
            Assert.That(player.transform.position.z - start.z - player.GetComponent<PlayerWalk>().WalkSpeed,
                Is.EqualTo(0.18f).Within(0.01f));
        }

        [Test]
        public void WallStopsTheImpulseAndRemovingItDoesNotReleaseStoredMotion()
        {
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(4000, 1, 0.7f); wall.transform.localScale = new Vector3(4, 2, 0.2f);
            Physics.SyncTransforms(); motor.TryAddHorizontalImpulse(Vector3.forward * 2, 0.18f);
            for (int step = 0; step < 60; step++) resolver.Simulate(Step, default);
            Assert.That(player.transform.position.z, Is.LessThan(0.13f));
            Vector3 stopped = player.transform.position; Object.DestroyImmediate(wall); Physics.SyncTransforms();
            for (int step = 0; step < 30; step++) resolver.Simulate(Step, default);
            Assert.That(Vector3.Distance(player.transform.position, stopped), Is.LessThan(0.005f));
        }

        [Test]
        public void CheckpointReplaysAnExistingServerImpulseWithoutGrantingClientImpactAuthority()
        {
            motor.TryAddHorizontalImpulse(Vector3.forward * 2, 0.18f);
            for (int step = 0; step < 3; step++) resolver.Simulate(Step, default);
            PlayerMotorSnapshot checkpoint = motor.CaptureSimulation();
            for (int step = 0; step < 30; step++) resolver.Simulate(Step, default);
            Vector3 expected = player.transform.position;
            motor.CanApplyExternalImpulses = false; motor.RestoreSimulation(checkpoint);
            Assert.That(motor.TryAddHorizontalImpulse(Vector3.right, 0.2f), Is.False);
            for (int step = 0; step < 30; step++) resolver.Simulate(Step, default);
            Assert.That(Vector3.Distance(expected, player.transform.position), Is.LessThan(0.002f));
        }

        [Test]
        public void MissingAuthorityAndUnsafeNumbersAreRejectedButWalkIsOptional()
        {
            motor.CanApplyExternalImpulses = false;
            Assert.That(motor.TryAddHorizontalImpulse(Vector3.right, 0.18f), Is.False);
            motor.CanApplyExternalImpulses = true;
            Assert.That(motor.TryAddHorizontalImpulse(new Vector3(float.NaN, 0, 0), 0.18f), Is.False);
            Assert.That(motor.TryAddHorizontalImpulse(Vector3.up, 0.18f), Is.False);
            player.GetComponent<PlayerWalk>().enabled = false;
            Assert.That(motor.TryAddHorizontalImpulse(Vector3.forward * 2, 0.18f), Is.True);
            for (int step = 0; step < 60; step++) resolver.Simulate(Step, default);
            Assert.That(player.transform.position.z, Is.EqualTo(0.18f).Within(0.005f));
        }
    }
}
