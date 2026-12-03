using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ModularMovement
{
    // Exercises held interaction and the visible matcha work in the saved Gameplay scene.
    public sealed class RestaurantMatchaPlayProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if ((!Application.isEditor && !Debug.isDebugBuild) || !Environment.GetCommandLineArgs().Contains("-kucharze-matcha-local")) return;
            new GameObject("Explicit Matcha Play Probe").AddComponent<RestaurantMatchaPlayProbe>();
        }
        private IEnumerator Start()
        {
            IEnumerator checks = Check();
            while (true)
            {
                object step;
                try { if (!checks.MoveNext()) break; step = checks.Current; }
                catch (Exception exception) { Finish("FAILED: " + exception, 1); yield break; }
                yield return step;
            }
            Finish("PASS: matcha real held interaction, tap pickup, release/heartbeat/range/disable cancellation, both players, full rig_interact, progress/stream, preserved plate and finished food transfer/stove/trash.", 0);
        }
        private IEnumerator Check()
        {
            Require(GameObject.Find("Animation Preview - rig_interact") == null, "The demonstration actor was not removed.");
            var actors = FindObjectsByType<RestaurantCarrier>().OrderBy(actor => actor.name).ToArray();
            Require(actors.Length == 2, "Expected two playable test characters.");
            var first = actors[0]; var second = actors[1];
            foreach (var actor in actors) actor.GetComponent<RestaurantInteractionInput>().enabled = false;
            var work = FindObjectsByType<RestaurantPreparationStation>().Single();
            var station = work.Station;
            var input = first.GetComponent<RestaurantInteractionController>();
            var secondInput = second.GetComponent<RestaurantInteractionController>();
            var action = first.GetComponent<RestaurantPreparationAction>();
            var secondAction = second.GetComponent<RestaurantPreparationAction>();
            IEnumerator combinations = RestaurantFlexibleAssemblyChecks.Run(first, second, station);
            while (combinations.MoveNext()) yield return combinations.Current;
            Place(first, station, -0.3f); Place(second, station, 0.6f);
            yield return null; yield return null;
            Require(input.Target == station && secondInput.Target == station, "The matcha station cannot be selected by both players.");
            foreach (var actor in actors)
            {
                Require(actor.CarryPoint != null && actor.CarryPoint != (actor == first ? second : first).CarryPoint,
                    "Players do not have independent carry points.");
                var model = actor.GetComponent<PlayerRotation>().ResolvedModel;
                Vector3 original = actor.ItemPosition;
                model.rotation = Quaternion.Euler(0, 90, 0);
                Vector3 heldOffset = actor.ItemPosition - actor.transform.position;
                Require(Vector3.Dot(heldOffset, actor.Facing) > 0.6f && heldOffset.y < 0, "Turning did not keep food low in front.");
                model.rotation = Quaternion.identity;
                Require(Vector3.Distance(actor.ItemPosition, original) < 0.001f, "Carry point did not rotate with the visual model.");
            }
            foreach (int kind in new[] { 1, 2, 3, 4, 5, 6, 8, 10, 11, 12, 13 })
            {
                first.SetItem(new RestaurantItem((ulong)(60000 + kind), first.Catalog.Find(kind))); first.NotifyChanged();
                input.SetInteractionHeld(true);
                yield return new WaitForSeconds(0.25f);
                Require(first.Item.IsEmpty && !work.IsWorking && work.Seconds == 0 && station.Item.Definition.Identifier == kind,
                    "Stored non-burger began preparation or could not be placed.");
                input.SetInteractionHeld(false);
                input.SetInteractionHeld(true); input.SetInteractionHeld(false);
                Require(first.Item.Identifier == (ulong)(60000 + kind) && station.Item.IsEmpty, "Stored non-burger pickup changed its identity.");
            }
            first.SetItem(default); first.NotifyChanged();
            first.SetItem(new RestaurantItem(61000, first.Catalog.Find(7))); first.NotifyChanged();
            input.SetInteractionHeld(true);
            Require(first.Item.IsEmpty && station.Item.Identifier == 61000, "Held placement failed.");
            yield return new WaitForSeconds(0.65f);
            Require(work.IsWorking && action.IsWorking && work.Seconds > 0.2f && station.Item.Definition.Identifier == 7, "Holding did not begin timed preparation.");
            var animator = first.GetComponent<PlayerAnimation>().ResolvedAnimator;
            int layer = animator.GetLayerIndex(RestaurantPreparationAnimation.LayerName);
            Require(layer >= 0 && animator.GetLayerWeight(layer) > 0.95f && animator.GetCurrentAnimatorStateInfo(layer).IsName("Interact"), "The full interaction animation is not active.");
            Require(!secondAction.RefreshAuthoritative(station), "Second player took over active work.");
            Require(station.GetComponentsInChildren<Transform>().Any(child => child.name == "Matcha Stream" && child.gameObject.activeInHierarchy), "The pouring stream is hidden.");
            RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Matcha-working.png");
            input.SetInteractionHeld(false);
            yield return new WaitForSeconds(0.15f);
            Require(!work.IsWorking && work.Seconds == 0 && !action.IsWorking && animator.GetLayerWeight(layer) < 0.01f, "Release did not clear work and animation.");
            input.SetInteractionHeld(true); yield return new WaitForSeconds(0.05f); input.SetInteractionHeld(false);
            Require(first.Item.Identifier == 61000 && station.Item.IsEmpty, "A short click did not recover the ordinary burger.");
            input.Interact();
            Require(action.RefreshAuthoritative(station), "Could not begin the heartbeat check.");
            yield return new WaitForSeconds(0.6f);
            Require(!action.IsWorking && !work.IsWorking && work.Seconds == 0, "Lost heartbeat did not release the station.");
            secondInput.SetInteractionHeld(true);
            yield return new WaitForSeconds(0.5f);
            Require(work.IsWorking && secondAction.IsWorking, "The second player's held interaction failed.");
            Place(second, station, 0.6f, -8);
            yield return new WaitForSeconds(0.2f);
            secondInput.CancelInteraction();
            Require(!work.IsWorking && work.Seconds == 0 && station.Item.Definition.Identifier == 7, "Leaving did not reset the recipe.");
            input.SetInteractionHeld(true);
            yield return new WaitForSeconds(0.45f);
            Require(work.IsWorking, "Work did not resume after cancellation.");
            work.enabled = false;
            Require(!work.IsWorking && !action.IsWorking && work.Seconds == 0, "Disabling the station did not immediately cancel work.");
            input.CancelInteraction(); work.enabled = true;
            // Touch uses the same held-button path as keyboard and gamepad.
            var button = new GameObject("Temporary matcha touch check").AddComponent<RestaurantInteractionTouchButton>();
            button.Bind(input);
            var pointer = new PointerEventData(EventSystem.current) { pointerId = 0, button = PointerEventData.InputButton.Left };
            button.OnPointerDown(pointer);
            yield return new WaitForSeconds(0.55f);
            Require(work.IsWorking, "Touch hold did not begin work.");
            button.OnPointerExit(pointer);
            Require(!work.IsWorking && work.Seconds == 0, "Dragging off the touch button did not cancel work.");
            Destroy(button.gameObject);
            Place(second, station, 0.6f); yield return null;
            secondInput.SetInteractionHeld(true);
            yield return new WaitForSeconds(1.9f);
            Require(station.Item.Definition.Identifier == 7, "Preparation finished before two seconds of work.");
            yield return new WaitForSeconds(0.5f);
            Require(station.Item.Identifier == 61000 && station.Item.Definition.Identifier == 12 && !work.IsWorking
                && first.Item.IsEmpty && second.Item.IsEmpty, "The finished dish was wrong, duplicated or picked up automatically.");
            RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Matcha-finished.png");
            secondInput.SetInteractionHeld(false);
            secondInput.SetInteractionHeld(true); secondInput.SetInteractionHeld(false);
            Require(second.Item.Identifier == 61000 && station.Item.IsEmpty && second.Item.Definition.Identifier == 12, "Heisenburger pickup lost identity.");
            var counter = FindObjectsByType<RestaurantStation>().First(item => item.Kind == RestaurantStationKind.Counter);
            Place(second, counter); yield return null;
            Require(RestaurantInteractionRules.TryInteract(second, counter) && RestaurantInteractionRules.TryInteract(second, counter), "Heisenburger counter transfer failed.");
            var stove = FindObjectsByType<RestaurantStove>().Single();
            Place(second, stove.GetComponent<RestaurantStation>()); yield return null;
            Require(RestaurantInteractionRules.TryInteract(second, stove.GetComponent<RestaurantStation>()), "Heisenburger cannot be stored on the stove.");
            yield return new WaitForSeconds(0.25f);
            Require(!stove.CanHeat(stove.GetComponent<RestaurantStation>().Item) && RestaurantInteractionRules.TryInteract(second, stove.GetComponent<RestaurantStation>()), "The stove heated or lost the finished dish.");
            var trash = FindObjectsByType<RestaurantStation>().Single(item => item.Kind == RestaurantStationKind.Trash);
            Place(second, trash); yield return null;
            Require(RestaurantInteractionRules.TryInteract(second, trash) && second.Item.IsEmpty, "Heisenburger disposal failed.");
            Place(first, station); yield return null;
            first.SetItem(new RestaurantItem(62000, first.Catalog.Find(9))); first.NotifyChanged();
            input.SetInteractionHeld(true);
            yield return new WaitForSeconds(2.4f);
            Require(station.Item.Identifier == 62000 && station.Item.Definition.Identifier == 13 && !work.IsWorking,
                "Unplated burger was not seasoned while keeping its identity and lack of plate.");
            input.SetInteractionHeld(false); input.SetInteractionHeld(true); input.SetInteractionHeld(false);
            Require(first.Item.Definition.Identifier == 13, "Unplated magic burger could not be collected.");
            Place(first, counter); yield return null;
            counter.SetItem(new RestaurantItem(62001, first.Catalog.Find(5))); counter.NotifyChanged();
            Require(RestaurantInteractionRules.TryInteract(first, counter) && counter.Item.Definition.Identifier == 12 && counter.Item.Identifier == 62001,
                "Adding a plate after seasoning failed.");
            Require(RestaurantInteractionRules.TryInteract(first, counter), "Could not collect the newly plated magic burger.");
            RestaurantLocalInteractionProbe.Capture(Camera.main, "Kucharze-Matcha-carry-front.png");
        }
        private static void Place(RestaurantCarrier carrier, RestaurantStation station, float x = 0, float z = -1.7f)
        {
            carrier.GetComponent<PlayerMovementResolver>().SimulationEnabled = false;
            var motor = carrier.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation();
            snapshot.Position = station.transform.position + new Vector3(x, 1.08f, z);
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            var rotation = carrier.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity;
            Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static void Finish(string result, int code)
        {
            Debug.Log(result); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Matcha-local.result"), result);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
