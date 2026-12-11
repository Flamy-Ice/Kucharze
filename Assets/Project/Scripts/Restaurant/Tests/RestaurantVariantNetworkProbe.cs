#if KUCHARZE_ONLINE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ModularMovement
{
    // Explicit two-process test of all lobby variants; completed meals are server-seeded to isolate service from recipe tests.
    public sealed class RestaurantVariantNetworkProbe : MonoBehaviour
    {
        private sealed class IdleInput : IPlayerInputSource { public PlayerInputSnapshot ReadInput() => default; }
        private NetworkManager manager;
        private LobbySession session;
        private IEnumerator scenario;
        private string report, peer;
        private float started, nextRequest;
        private bool exited;
        private int currentSlot = -1;
        private bool checkLoadingScreen, sawLoading, sawWaiting;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            string[] args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-restaurant-variants-probe");
            if (index < 0 || args.Length <= index + 3) return;
            var probe = new GameObject("Explicit restaurant variants probe").AddComponent<RestaurantVariantNetworkProbe>();
            DontDestroyOnLoad(probe.gameObject); probe.report = args[index + 2]; probe.peer = args[index + 3];
            probe.started = Time.realtimeSinceStartup; probe.scenario = probe.Run(args[index + 1] == "host"); Application.runInBackground = true;
            probe.checkLoadingScreen = args.Contains("-loading-screen-probe");
        }
        private void Update()
        {
            if (exited) return;
            try
            {
                if (checkLoadingScreen) ObserveLoadingScreen();
                if (Time.realtimeSinceStartup - started > 360) throw new InvalidOperationException("Variant probe timed out at slot " + currentSlot);
                if (!scenario.MoveNext())
                {
                    Require(!checkLoadingScreen || sawLoading, "Loading overlay was never visible.");
                    Finish("PASS all nine restaurant variants: shared scenes, durations, spawns, stock, station reach, service, outcomes and lobby returns."
                        + (checkLoadingScreen ? " Loading overlay observed; waiting state observed: " + sawWaiting : ""), 0);
                }
            }
            catch (Exception exception) { Finish("FAILED slot " + currentSlot + ": " + exception, 1); }
        }
        private IEnumerator Run(bool host)
        {
            while ((manager = FindAnyObjectByType<NetworkManager>()) == null) yield return null;
            manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 17847);
            Require(host ? manager.StartHost() : manager.StartClient(), "Network startup failed.");
            while ((session = FindAnyObjectByType<LobbySession>()) == null || !session.IsSpawned || manager.LocalClient?.PlayerObject == null) yield return null;
            manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            for (currentSlot = 0; currentSlot < 9; currentSlot++)
            {
                if (host)
                {
                    while (manager.ConnectedClients.Count != 2 || manager.ConnectedClientsList.Any(c => c.PlayerObject == null)) yield return null;
                    var zones = FindAnyObjectByType<LobbyLevelZones>(); Require(zones.TryGetCenter(currentSlot, out Vector3 pad), "Missing pad.");
                    BurgerLevelNetworkProbe.Place(manager.ConnectedClients[0].PlayerObject, pad);
                    while (session.LevelSelection.SelectedIndex != currentSlot) yield return null;
                    Require(FindAnyObjectByType<LobbyLayout>().TryGetStartCenter(out Vector3 ready), "Missing ready zone."); int slot = 0;
                    foreach (var client in manager.ConnectedClientsList) BurgerLevelNetworkProbe.Place(client.PlayerObject, ready + Vector3.right * (slot++ == 0 ? -.7f : .7f));
                }
                string path = session.LevelSelection.GetScenePath(currentSlot);
                while (SceneManager.GetActiveScene().path != path || session.IsLoading || session.IsLobby) yield return null;
                float until = Time.realtimeSinceStartup + .6f; while (Time.realtimeSinceStartup < until) yield return null;
                if (checkLoadingScreen)
                {
                    var screens = FindObjectsByType<HudLoadingScreen>();
                    Require(screens.Length == 1 && !screens[0].IsVisible, "Loading overlay missing, duplicated or still covering gameplay.");
                    Require(!manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().ControlsBlocked, "Loading retained the local input lock.");
                }
                var shift = FindAnyObjectByType<RestaurantServiceShift>(); var variant = session.LevelSelection.GetVariant(currentSlot);
                Require(variant != null && shift.Variant == variant, "Wrong selected profile applied.");
                Require(shift.RemainingSeconds <= variant.DurationSeconds && shift.RemainingSeconds > variant.DurationSeconds - 5, "Wrong timer duration.");
                Require(shift.HasAuthority == host, "Incorrect service authority.");
                var actors = FindObjectsByType<RestaurantPlayerInteractionNetwork>().OrderBy(a => a.OwnerClientId).ToArray();
                Require(actors.Length == 2 && FindObjectsByType<PlayerContext>().Length == 2, "Duplicate or missing players.");
                var layout = FindAnyObjectByType<LobbyLayout>();
                for (int i = 0; i < 2; i++)
                { Require(layout.TryGetSpawn(i, out Vector3 position) && Vector3.Distance(position, actors[i].transform.position) < .3f, "Incorrect chef spawn."); }
                var pool = FindAnyObjectByType<RestaurantPlatePool>(); Require(pool.HasStockState && pool.AvailableCount == 10, "Fresh scene did not reset stock.");
                Mark("spawned"); if (host) while (!PeerHas("spawned")) yield return null;
                if (host)
                {
                    foreach (var station in FindObjectsByType<RestaurantStation>())
                    {
                        Require(station.GetComponent<RestaurantStationNetwork>().IsSpawned, "Station not spawned.");
                        BurgerLevelNetworkProbe.Approach(actors[0], station);
                    }
                }
                if (currentSlot % 3 == 0)
                {
                    IEnumerator meal = host ? HostMeal(actors[1]) : ClientMeal(actors[1]);
                    while (meal.MoveNext()) yield return null;
                    Mark("meal"); if (host) while (!PeerHas("meal")) yield return null;
                }
                if (host)
                {
                    if (currentSlot == 0 && Environment.GetCommandLineArgs().Contains("-result-actions-probe"))
                    {
                        var wallet = FindAnyObjectByType<CoinWallet>();
                        Require(wallet != null && wallet.TryAddCoins(7), "Could not seed server earnings for the result display.");
                    }
                    if (currentSlot % 3 == 2)
                    {
                        shift.Advance(2.1f);
                        var table = FindObjectsByType<RestaurantDiningTable>().First(t => t.HasGuest);
                        table.Advance(variant.Service.ThinkingSeconds + .1f);
                        table.Advance(variant.Service.OrderPatienceSeconds + .1f);
                        Require(shift.Status == RestaurantServiceStatus.Failed, "Patience did not fail service.");
                    }
                    else
                    {
                        FindAnyObjectByType<CountdownTimer>().RestartTimer(0); shift.Advance(.001f);
                        Require(shift.Status == RestaurantServiceStatus.Completed, "Closing did not complete service.");
                    }
                }
                while (!shift.IsFinished) yield return null;
                if (Environment.GetCommandLineArgs().Contains("-result-actions-probe"))
                {
                    var results = session.GetComponent<LobbyResultActions>();
                    while (!results.ResultsAvailable || FindAnyObjectByType<HudServiceResultScreen>() == null) yield return null;
                    Require(FindObjectsByType<HudServiceResultScreen>().Length == 1, "Duplicated result UI.");
                    Require(manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().ControlsBlocked, "Results did not block local gameplay input.");
                    if (currentSlot == 0) Require(results.EarnedCoins == 7, "Server earnings did not replicate.");
                }
                Require(FindObjectsByType<RestaurantStation>().All(s => s.ServiceStopped), "Finished service left stations enabled.");
                Mark("outcome"); if (host) while (!PeerHas("outcome")) yield return null;
                Debug.Log("PASS variant " + currentSlot + ": " + path + ", duration " + variant.DurationSeconds + ", outcome " + shift.Status);
                if (Environment.GetCommandLineArgs().Contains("-result-actions-probe") && currentSlot == 2)
                {
                    var retry = CheckRetry(host);
                    while (retry.MoveNext()) yield return null;
                }
                if (Environment.GetCommandLineArgs().Contains("-result-actions-probe") && currentSlot == 8)
                {
                    var leave = CheckLeave(host);
                    while (leave.MoveNext()) yield return null;
                    yield break;
                }
                if (host) session.ReturnToLobby();
                while (!session.IsLobby || session.IsLoading || SceneManager.GetActiveScene().name != "Lobby") yield return null;
                until = Time.realtimeSinceStartup + .4f; while (Time.realtimeSinceStartup < until) yield return null;
                if (checkLoadingScreen)
                    Require(!FindAnyObjectByType<HudLoadingScreen>().IsVisible, "Loading overlay still covers the lobby.");
                Require(manager.LocalClient.PlayerObject.GetComponent<RestaurantCarrier>().Item.IsEmpty, "Food leaked into lobby.");
                Mark("lobby"); if (host) while (!PeerHas("lobby")) yield return null;
            }
            float finishAt = Time.realtimeSinceStartup + 1; while (Time.realtimeSinceStartup < finishAt) yield return null;
        }
        private IEnumerator CheckRetry(bool host)
        {
            var actions = session.GetComponent<LobbyResultActions>();
            var previousScene = SceneManager.GetActiveScene().handle;
            int selected = session.LevelSelection.SelectedIndex;
            if (!host) ResultButton("Try Again").onClick.Invoke();
            while (actions.RetryCount != 1) yield return null;
            float until = Time.realtimeSinceStartup + .7f;
            while (Time.realtimeSinceStartup < until) yield return null;
            Require(SceneManager.GetActiveScene().handle == previousScene && !session.IsLoading, "One retry vote restarted the level.");
            Mark("single-vote");
            if (host)
            {
                while (!PeerHas("single-vote")) yield return null;
                ResultButton("Try Again").onClick.Invoke();
                ResultButton("Try Again").onClick.Invoke();
            }
            while (SceneManager.GetActiveScene().handle == previousScene || session.IsLoading) yield return null;
            until = Time.realtimeSinceStartup + .6f; while (Time.realtimeSinceStartup < until) yield return null;
            var fresh = FindAnyObjectByType<RestaurantServiceShift>();
            Require(fresh != null && !fresh.IsFinished && session.LevelSelection.SelectedIndex == selected, "Retry lost the selected variant or retained the failed state.");
            Require(actions.RetryCount == 0 && !actions.ResultsAvailable, "Retry retained old result votes.");
            Require(FindAnyObjectByType<RestaurantPlatePool>().AvailableCount == 10, "Retry did not reset plates.");
            Require(FindAnyObjectByType<HudServiceResultScreen>() == null
                && !manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().ControlsBlocked, "Retry retained the result overlay/input lock.");
            Mark("retried");
            if (host)
            {
                while (!PeerHas("retried")) yield return null;
                fresh.Advance(2.1f);
                var table = FindObjectsByType<RestaurantDiningTable>().First(t => t.HasGuest);
                table.Advance(fresh.Variant.Service.ThinkingSeconds + .1f);
                table.Advance(fresh.Variant.Service.OrderPatienceSeconds + .1f);
            }
            while (!actions.ResultsAvailable || FindAnyObjectByType<HudServiceResultScreen>() == null) yield return null;
            if (!host) ResultButton("Back To Lobby").onClick.Invoke();
            while (!session.IsLobby || session.IsLoading) yield return null;
            Debug.Log("PASS unanimous retry, vote reset and one-client lobby return.");
        }

        private IEnumerator CheckLeave(bool host)
        {
            if (!host) ResultButton("Leave Party").onClick.Invoke();
            if (host)
            {
                while (manager.ConnectedClients.Count != 1 || !session.IsLobby || session.IsLoading) yield return null;
                Require(FindAnyObjectByType<HudServiceResultScreen>() == null, "Leave left the host result overlay alive.");
            }
            else while (manager.IsListening || manager.ShutdownInProgress) yield return null;
            Debug.Log("PASS client Leave Party and lone-host lobby return.");
        }

        private static UnityEngine.UI.Button ResultButton(string name)
            => FindAnyObjectByType<HudServiceResultScreen>().GetComponentsInChildren<UnityEngine.UI.Button>().Single(button => button.name == name);

        private IEnumerator HostMeal(RestaurantPlayerInteractionNetwork player)
        {
            if (currentSlot == 6 && Environment.GetCommandLineArgs().Contains("-restaurant-counter-wrap"))
            { var wrapping = HostCounterWrap(player); while (wrapping.MoveNext()) yield return null; }
            var rack = FindAnyObjectByType<RestaurantPlateRack>().GetComponent<RestaurantStation>();
            var pool = FindAnyObjectByType<RestaurantPlatePool>(); var carrier = player.GetComponent<RestaurantCarrier>();
            var table = FindObjectsByType<RestaurantDiningTable>().OrderBy(t => t.transform.position.z).First();
            var sink = FindObjectsByType<RestaurantPreparationStation>().Single(s => s.Preparation.Input.Identifier == 14);
            BurgerLevelNetworkProbe.Approach(player, rack);
            while (carrier.Item.IsEmpty) yield return null;
            Require(carrier.Item.Definition.Identifier == 5 && pool.AvailableCount == 9, "Plate checkout failed.");
            ulong plate = carrier.Item.Identifier;
            while (!table.CanTakeOrder) yield return null;
            // This test seeds only the finished dish; the plate still comes from real owner RPC checkout.
            carrier.SetItem(new RestaurantItem(plate, table.RequestedDish)); carrier.NotifyChanged();
            BurgerLevelNetworkProbe.Approach(player, table.Station);
            while (table.Phase != RestaurantDiningPhase.Eating) yield return null;
            table.Advance(9);
            while (carrier.Item.IsEmpty || carrier.Item.Definition.Identifier != 14) yield return null;
            Require(carrier.Item.Identifier == plate, "Dining changed plate identity.");
            BurgerLevelNetworkProbe.Approach(player, sink.Station);
            while (sink.Station.Item.IsEmpty || sink.Station.Item.Definition.Identifier != 5) yield return null;
            while (carrier.Item.IsEmpty) yield return null;
            BurgerLevelNetworkProbe.Approach(player, rack);
            while (!carrier.Item.IsEmpty || pool.AvailableCount != 10) yield return null;
        }
        private IEnumerator ClientMeal(RestaurantPlayerInteractionNetwork player)
        {
            if (currentSlot == 6 && Environment.GetCommandLineArgs().Contains("-restaurant-counter-wrap"))
            { var wrapping = ClientCounterWrap(player); while (wrapping.MoveNext()) yield return null; }
            var carrier = player.GetComponent<RestaurantCarrier>();
            var rack = FindAnyObjectByType<RestaurantPlateRack>().GetComponent<RestaurantStation>();
            var table = FindObjectsByType<RestaurantDiningTable>().OrderBy(t => t.transform.position.z).First();
            var sink = FindObjectsByType<RestaurantPreparationStation>().Single(s => s.Preparation.Input.Identifier == 14);
            while (carrier.Item.IsEmpty) { Interact(player, rack); yield return null; }
            while (carrier.Item.Definition.Identifier == 5) yield return null;
            while (table.Phase == RestaurantDiningPhase.Thinking || table.Phase == RestaurantDiningPhase.AwaitingOrder)
            { if (Near(player, table.Station)) player.RequestPreparation(table.Station, true); yield return null; }
            while (!carrier.Item.IsEmpty) { Interact(player, table.Station); yield return null; }
            while (table.Phase != RestaurantDiningPhase.Dirty) yield return null;
            while (carrier.Item.IsEmpty) { Interact(player, table.Station); yield return null; }
            while (!carrier.Item.IsEmpty) { Interact(player, sink.Station); yield return null; }
            while (sink.Station.Item.IsEmpty || sink.Station.Item.Definition.Identifier == 14)
            {
                if (Near(player, sink.Station) && Time.realtimeSinceStartup >= nextRequest)
                { player.RequestPreparation(sink.Station, true); nextRequest = Time.realtimeSinceStartup + .1f; }
                yield return null;
            }
            player.RequestPreparation(sink.Station, false);
            while (carrier.Item.IsEmpty) { Interact(player, sink.Station); yield return null; }
            while (!carrier.Item.IsEmpty) { Interact(player, rack); yield return null; }
            while (FindAnyObjectByType<RestaurantPlatePool>().AvailableCount != 10) yield return null;
        }
        private void Interact(RestaurantPlayerInteractionNetwork player, RestaurantStation station)
        {
            if (Time.realtimeSinceStartup < nextRequest || !Near(player, station)) return;
            nextRequest = Time.realtimeSinceStartup + .2f; player.RequestInteraction(station);
        }
        private IEnumerator HostCounterWrap(RestaurantPlayerInteractionNetwork player)
        {
            var counters = FindObjectsByType<RestaurantStation>().Where(s => s.Kind == RestaurantStationKind.Counter)
                .OrderBy(s => s.transform.position.z).ThenBy(s => s.transform.position.x).Take(2).ToArray();
            var carrier = player.GetComponent<RestaurantCarrier>();
            for (int i = 0; i < 2; i++)
            {
                int source = i == 0 ? 43 : 44, result = i == 0 ? 45 : 48;
                var item = RestaurantInteractionRules.CreateItem(carrier.Catalog.Find(source));
                carrier.SetItem(item); carrier.NotifyChanged(); BurgerLevelNetworkProbe.Approach(player, counters[i]);
                while (carrier.Item.IsEmpty || carrier.Item.Definition.Identifier != result) yield return null;
                Require(carrier.Item.Identifier == item.Identifier && counters[i].Item.IsEmpty, "Wrapping changed food identity or left a duplicate.");
                while (!PeerHas("wrapped-" + i)) yield return null;
                carrier.SetItem(default); carrier.NotifyChanged();
            }
            while (!PeerHas("wrap-finished")) yield return null;
            Debug.Log("PASS client RPC wrapping: spicy and magic tortillas on two ordinary counters.");
        }
        private IEnumerator ClientCounterWrap(RestaurantPlayerInteractionNetwork player)
        {
            var counters = FindObjectsByType<RestaurantStation>().Where(s => s.Kind == RestaurantStationKind.Counter)
                .OrderBy(s => s.transform.position.z).ThenBy(s => s.transform.position.x).Take(2).ToArray();
            var carrier = player.GetComponent<RestaurantCarrier>();
            for (int i = 0; i < 2; i++)
            {
                int source = i == 0 ? 43 : 44, result = i == 0 ? 45 : 48;
                while (carrier.Item.IsEmpty || carrier.Item.Definition.Identifier != source) yield return null;
                ulong identity = carrier.Item.Identifier;
                while (!carrier.Item.IsEmpty) { Interact(player, counters[i]); yield return null; }
                while (counters[i].Item.IsEmpty || counters[i].Item.Definition.Identifier != result)
                {
                    if (Near(player, counters[i]) && Time.realtimeSinceStartup >= nextRequest)
                    { player.RequestPreparation(counters[i], true); nextRequest = Time.realtimeSinceStartup + .1f; }
                    yield return null;
                }
                player.RequestPreparation(counters[i], false);
                while (carrier.Item.IsEmpty) { Interact(player, counters[i]); yield return null; }
                Require(carrier.Item.Identifier == identity && carrier.Item.Definition.Identifier == result, "Client received incorrect wrapped food.");
                Mark("wrapped-" + i);
            }
            while (!carrier.Item.IsEmpty) yield return null;
            Mark("wrap-finished");
        }
        private static bool Near(RestaurantPlayerInteractionNetwork player, RestaurantStation station)
            => Vector3.ProjectOnPlane(player.transform.position - station.transform.position, Vector3.up).magnitude < 2.3f;
        private void ObserveLoadingScreen()
        {
            var screen = FindAnyObjectByType<HudLoadingScreen>();
            if (screen == null || !screen.IsVisible) return;
            sawLoading = true;
            if (screen.IsWaiting && !sawWaiting)
            {
                sawWaiting = true;
                // Overlay canvases are absent from camera render requests in batch mode.
                var canvas = screen.GetComponent<Canvas>();
                var camera = Camera.main;
                if (camera == null) return;
                try
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1;
                    Canvas.ForceUpdateCanvases();
                    RestaurantLocalInteractionProbe.Capture(camera, report + ".loading.png");
                }
                finally
                {
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.worldCamera = null;
                }
            }
        }
        private void Mark(string stage) => File.WriteAllText(report + "." + currentSlot + "." + stage, "");
        private bool PeerHas(string stage) => File.Exists(peer + "." + currentSlot + "." + stage);
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private void Finish(string message, int code)
        {
            exited = true; Debug.Log(message); File.WriteAllText(report, message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
#endif
