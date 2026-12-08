using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Checks service transitions and failure paths in fresh scene copies only with an explicit test argument.
    public sealed class RestaurantServicePlayProbe : MonoBehaviour
    {
        private RestaurantServiceShift shift;
        private RestaurantCarrier actor;
        private CountdownTimer timer;
        private RestaurantDiningTable[] tables;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isEditor && Environment.GetCommandLineArgs().Contains("-burger-service-probe"))
            { var root = new GameObject("Explicit service probe"); DontDestroyOnLoad(root); root.AddComponent<RestaurantServicePlayProbe>(); }
        }
        private IEnumerator Start()
        {
            var run = Run();
            while (true)
            {
                object step;
                try { if (!run.MoveNext()) break; step = run.Current; }
                catch (Exception exception) { Finish("FAILED: " + exception, 1); yield break; }
                yield return step;
            }
            Finish("PASS service: 180-second clock, no top debug, seven customers, real work input, independent actors, FIFO, all patience failures, closing/completion, plate conservation, authority, optional disabling and replicas.", 0);
        }
        private void Bind()
        {
            shift = FindObjectsByType<RestaurantServiceShift>().Single(); timer = FindObjectsByType<CountdownTimer>().Single();
            actor = FindObjectsByType<RestaurantCarrier>().Single(); actor.GetComponent<RestaurantInteractionInput>().enabled = false;
            tables = FindObjectsByType<RestaurantDiningTable>().OrderBy(t => t.transform.position.z).ToArray();
        }
        private IEnumerator Run()
        {
            yield return null; Bind();
            Require(timer.RemainingSeconds > 178 && timer.RemainingSeconds <= 180, "Clock does not start at three minutes.");
            var hud = FindAnyObjectByType<RestaurantInteractionHud>();
            Require(!hud.transform.Find("Safe Area/Interaction Hint").gameObject.activeSelf, "Top debug remains visible.");
            shift.enabled = false; Require(!timer.IsRunning, "Disabling service did not stop its clock.");
            shift.enabled = true; Require(timer.IsRunning, "Reenabling service did not resume its clock.");
            for (int i = 0; i < 7; i++)
            {
                shift.Advance(10);
                var table = tables.Single(t => t.HasGuest);
                Require(table.GuestNumber == i + 1 && table.Phase == RestaurantDiningPhase.Thinking, "Arrival skipped FIFO/thinking.");
                Require(!table.TryTakeOrder(actor), "Order was taken before thinking finished.");
                Serve(table); shift.Advance(.001f);
            }
            Require(shift.Arrived == 7 && shift.Completed == 7, "The old six-customer limit remains.");
            var pool = FindAnyObjectByType<RestaurantPlatePool>(); Require(pool.AvailableCount == 10, "Seven meals lost plate stock.");
            Close(); Require(shift.Status == RestaurantServiceStatus.Completed, "An empty closing shift did not finish.");
            Require(!RestaurantInteractionRules.CanReach(actor, tables[0].Station), "Terminal service still accepts food actions.");
            Reload(); yield return null; Bind();
            shift.Advance(32);
            Require(shift.Arrived == 4 && shift.QueueCount == 1 && tables.Select(t => t.GuestNumber).OrderBy(n => n).SequenceEqual(new[] { 1, 2, 3 }), "Queue or seats lost an arrival.");
            yield return new WaitForSeconds(.4f);
            RestaurantLocalInteractionProbe.Capture(Camera.main, "BurgerService-queue.png");
            CaptureHud("BurgerService-hud.png");
            yield return new WaitForSeconds(.3f);
            Serve(tables[0]); shift.Advance(.01f);
            Require(tables[0].GuestNumber == 4 && shift.QueueCount == 0, "First queued guest did not get the free table.");
            shift.Advance(30);
            Require(shift.QueueCount > 0, "Full restaurant did not build a queue.");
            shift.Advance(50); Require(shift.Status == RestaurantServiceStatus.Failed && shift.Failure == RestaurantServiceFailure.Queue, "Queue expiry did not cause game over.");
            Reload(); yield return null; Bind(); shift.Advance(2.1f);
            var first = tables.Single(t => t.HasGuest); first.Advance(3.1f); first.Advance(35.1f);
            Require(shift.Failure == RestaurantServiceFailure.TakingOrder && !first.HasGuest, "Uncollected order did not lose the guest.");
            Reload(); yield return null; Bind(); shift.Advance(2.1f); first = tables.Single(t => t.HasGuest);
            first.Advance(3.1f); BurgerRestaurantPlayProbe.Approach(actor, first.Station); yield return null;
            var controller = actor.GetComponent<RestaurantInteractionController>();
            Require(controller.Target == first.Station, "Test did not select the guest table.");
            controller.SetInteractionHeld(true); controller.SetInteractionHeld(false);
            Require(first.Phase == RestaurantDiningPhase.Waiting, "Work input did not collect the order.");
            var pair = RestaurantProbePlayers.EnsurePair(); var peer = pair.Single(p => p != actor);
            BurgerRestaurantPlayProbe.Approach(peer, first.Station);
            Require(!first.TryTakeOrder(peer) && peer.Item.IsEmpty, "Second player duplicated the same order.");
            first.Station.SetAuthority(false); float before = first.StageSeconds; first.Advance(100);
            Require(first.StageSeconds == before, "Replica table advanced patience."); first.Station.SetAuthority(true);
            first.Advance(50.1f);
            Require(shift.Failure == RestaurantServiceFailure.Food && !timer.IsRunning, "Missing food did not stop the shift.");
            yield return new WaitForSeconds(.4f);
            CaptureHud("BurgerService-failed.png");
            yield return new WaitForSeconds(.3f);
            Reload(); yield return null; Bind(); shift.Advance(2.1f); first = tables.Single(t => t.HasGuest);
            Close(); Require(shift.Status == RestaurantServiceStatus.Closing, "Closing ignored remaining guests.");
            int arrivals = shift.Arrived; Serve(first); shift.Advance(10);
            Require(shift.Arrived == arrivals && shift.Status == RestaurantServiceStatus.Completed, "Closing created arrivals or did not finish the final guest.");
            shift.SetAuthority(false); shift.ApplyReplica(RestaurantServiceStatus.Closing, RestaurantServiceFailure.None, 20, 12, 4, 17, 0);
            Require(shift.QueueCount == 4 && shift.Completed == 12 && shift.QueueSeconds == 17, "Replica did not receive queue/clock state.");
            float patience = shift.QueueSeconds; shift.Advance(100); Require(shift.QueueSeconds == patience, "Replica generated its own queue simulation.");
        }
        private void Serve(RestaurantDiningTable table)
        {
            table.Advance(3.1f); BurgerRestaurantPlayProbe.Approach(actor, table.Station);
            Require(table.TryTakeOrder(actor), "Could not collect fixture order.");
            var stations = FindObjectsByType<RestaurantStation>(); var rack = stations.Single(s => s.GetComponent<RestaurantPlateRack>() != null);
            BurgerRestaurantPlayProbe.Take(actor, rack); ulong plate = actor.Item.Identifier;
            // Fixture dishes retain a real checked-out plate; cooking itself is covered by the separate kitchen probe.
            actor.SetItem(new RestaurantItem(plate, table.RequestedDish)); actor.NotifyChanged(); BurgerRestaurantPlayProbe.Take(actor, table.Station);
            Require(table.Phase == RestaurantDiningPhase.Eating, "Correct plated food was not eaten."); table.Advance(8.1f);
            BurgerRestaurantPlayProbe.Take(actor, table.Station);
            var sink = FindObjectsByType<RestaurantPreparationStation>().Single(s => s.Preparation.Input.Identifier == 14);
            BurgerRestaurantPlayProbe.Take(actor, sink.Station); BurgerRestaurantPlayProbe.Approach(actor, sink.Station);
            var action = actor.GetComponent<RestaurantPreparationAction>(); Require(action.RefreshAuthoritative(sink.Station), "Could not wash fixture plate.");
            sink.Advance(3.1f); action.CancelAuthoritative(); BurgerRestaurantPlayProbe.Take(actor, sink.Station); BurgerRestaurantPlayProbe.Take(actor, rack);
        }
        private void Close() { timer.CanControlTimer = false; timer.ApplyReplicatedTime(0, false); shift.Advance(.001f); }
        private static void CaptureHud(string name)
        {
            // Overlay canvases are absent from camera render requests, so switch only for the test capture.
            var canvases = FindObjectsByType<Canvas>().Where(c => c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            try
            {
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = Camera.main; canvas.planeDistance = 1; }
                Canvas.ForceUpdateCanvases(); RestaurantLocalInteractionProbe.Capture(Camera.main, name);
            }
            finally { foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; } }
        }
        private static void Reload()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/Project/Placeholders/Scenes/Restaurant/BurgerRestaurant.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static void Finish(string message, int code)
        {
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "BurgerService-play.result"), message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#endif
        }
    }
}
