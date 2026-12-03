using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Checks unrestricted disposal and the holding layer against real rendered player models.
    public static class RestaurantDisposalChecks
    {
        public static IEnumerator Run(RestaurantCarrier actor, RestaurantCarrier other)
        {
            var trash = UnityEngine.Object.FindObjectsByType<RestaurantStation>().Single(item => item.Kind == RestaurantStationKind.Trash);
            Place(actor, trash, -0.3f); Place(other, trash, -3f);
            Require(!RestaurantInteractionRules.TryInteract(actor, trash), "Empty hands took food from trash.");
            var animator = actor.GetComponent<PlayerAnimation>().ResolvedAnimator;
            int layer = animator.GetLayerIndex(RestaurantCarryAnimation.LayerName);
            Require(layer >= 0, "The carry layer is missing.");
            var bone = animator.GetComponentsInChildren<Transform>().First(item => item.name == "arm.l");
            yield return new WaitForSeconds(0.2f);
            Quaternion idleArm = bone.localRotation;
            foreach (int kind in new[] { 1, 2, 3 })
            {
                actor.SetItem(new RestaurantItem((ulong)(9000 + kind), actor.Catalog.Find(kind), 0)); actor.NotifyChanged();
                yield return new WaitForSeconds(0.2f);
                Require(animator.GetLayerWeight(layer) > 0.99f && actor.GetComponent<RestaurantCarryAnimation>().IsHolding,
                    "Holding food did not enable the carry layer.");
                Require(Quaternion.Angle(idleArm, bone.localRotation) > 2, "The carry layer did not change the actual arm pose.");
                Require(actor.GetComponent<PlayerAnimation>().CurrentState == PlayerAnimation.IdleState, "Holding food started leg locomotion.");
                var leftHand = animator.GetComponentsInChildren<Transform>().First(item => item.name == "hand.l");
                var rightHand = animator.GetComponentsInChildren<Transform>().First(item => item.name == "hand.r");
                Vector3 left = leftHand.position - actor.transform.position;
                Vector3 right = rightHand.position - actor.transform.position;
                Require(left.y < 0.05f && right.y < 0.05f && Mathf.Abs(left.y - right.y) < 0.1f
                    && Vector3.Dot(left, actor.Facing) > 0.2f && Vector3.Dot(right, actor.Facing) > 0.2f,
                    "Both hands must stay low and in front while carrying.");
                if (kind == 1)
                {
                    Require(actor.CarryPoint != null && Vector3.Distance(actor.ItemPosition, actor.CarryPoint.position) < 0.001f,
                        "Food did not follow its saved carry point.");
                    Vector3 carried = actor.ItemPosition - actor.transform.position;
                    Require(carried.y < 0 && Vector3.Dot(carried, actor.Facing) > 0.6f, "Food was not held low in front of the torso.");
                    var resolver = actor.GetComponent<PlayerMovementResolver>(); resolver.SimulationEnabled = true; resolver.ManualSimulation = true;
                    Vector3 start = actor.transform.position;
                    var foot = animator.GetComponentsInChildren<Transform>().First(item => item.name == "foot.l");
                    Quaternion initialFoot = foot.localRotation; bool footAnimated = false;
                    for (int step = 0; step < 15; step++)
                    {
                        resolver.Simulate(1f / 60, new PlayerInputSnapshot { Move = Vector2.left });
                        yield return null;
                        footAnimated |= Quaternion.Angle(initialFoot, foot.localRotation) > 2;
                    }
                    Require(actor.GetComponent<PlayerAnimation>().CurrentState == PlayerAnimation.RunState
                        && animator.GetLayerWeight(layer) > 0.99f && footAnimated && Vector3.Distance(start, actor.transform.position) > 0.1f,
                        "Holding food blocked walking or its leg animation.");
                    Place(actor, trash, -0.3f);
                    yield return new WaitForSeconds(0.15f);
                    var model = actor.GetComponent<PlayerRotation>().ResolvedModel;
                    model.rotation = Quaternion.Euler(0, 180, 0);
                    yield return null;
                    CapturePose(actor);
                    model.rotation = Quaternion.identity;
                    yield return null;
                }
                Require(RestaurantInteractionRules.TryInteract(actor, trash) && actor.Item.IsEmpty && trash.Item.IsEmpty,
                    "Trash rejected a food stage or retained a retrievable copy.");
                Require(!RestaurantInteractionRules.TryInteract(actor, trash), "Repeated disposal produced food.");
                yield return new WaitForSeconds(0.2f);
                Require(animator.GetLayerWeight(layer) < 0.01f, "Empty hands left the carry pose active.");
            }
            var custom = ScriptableObject.CreateInstance<RestaurantItemDefinition>();
            Place(other, trash, 0.3f);
            actor.SetItem(new RestaurantItem(9100, custom)); actor.NotifyChanged();
            other.SetItem(new RestaurantItem(9101, other.Catalog.Find(1))); other.NotifyChanged();
            Require(RestaurantInteractionRules.TryInteract(actor, trash) && RestaurantInteractionRules.TryInteract(other, trash)
                && actor.Item.IsEmpty && other.Item.IsEmpty && trash.Item.IsEmpty, "Trash filtered unknown food or blocked independent players.");
            UnityEngine.Object.Destroy(custom);
            actor.SetItem(new RestaurantItem(9200, actor.Catalog.Find(1))); actor.NotifyChanged();
            trash.SetAuthority(false);
            Require(!RestaurantInteractionRules.TryInteract(actor, trash) && !actor.Item.IsEmpty, "A non-authoritative trash station deleted food.");
            trash.SetAuthority(true);
            Require(RestaurantInteractionRules.TryInteract(actor, trash), "Could not discard after authority was restored.");
            Debug.Log("PASS: trash accepts raw/cooked/burnt/unknown food, no retrieval/duplication, independent players, authority and actual carrying arm pose with idle legs.");
        }
        private static void CapturePose(RestaurantCarrier carrier)
        {
            Camera camera = Camera.main;
            Vector3 position = camera.transform.position; Quaternion rotation = camera.transform.rotation; float field = camera.fieldOfView;
            try
            {
                Vector3 eye = carrier.transform.position + new Vector3(0, 1.8f, -4);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(carrier.transform.position + Vector3.up * 0.3f - eye));
                camera.fieldOfView = 35;
                RestaurantLocalInteractionProbe.Capture(camera, "Kucharze-Carry-preview.png");
            }
            finally { camera.transform.SetPositionAndRotation(position, rotation); camera.fieldOfView = field; }
        }
        private static void Place(RestaurantCarrier carrier, RestaurantStation station, float offset)
        {
            carrier.GetComponent<PlayerMovementResolver>().SimulationEnabled = false;
            var motor = carrier.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation();
            snapshot.Position = station.transform.position + new Vector3(offset, 1.08f, -1.7f);
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            var rotation = carrier.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity;
            Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
