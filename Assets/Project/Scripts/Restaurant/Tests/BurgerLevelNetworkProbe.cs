#if KUCHARZE_ONLINE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ModularMovement
{
    // Explicit development test: two real peers enter burger1, exchange food, take an order and return to the lobby.
    public sealed class BurgerLevelNetworkProbe : MonoBehaviour
    {
        private sealed class IdleInput : IPlayerInputSource { public PlayerInputSnapshot ReadInput() => default; }
        private NetworkManager manager;
        private LobbySession session;
        private IEnumerator scenario;
        private string report;
        private string peerReport;
        private float started;
        private bool exited;
        private const string Level = "Assets/Project/Scenes/Levels/burgerlevels.unity";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            string[] args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-burger1-online-probe");
            if (index < 0 || args.Length <= index + 2) return;
            var probe = new GameObject("Explicit burger1 online probe").AddComponent<BurgerLevelNetworkProbe>();
            DontDestroyOnLoad(probe.gameObject); probe.report = args[index + 2]; probe.started = Time.realtimeSinceStartup;
            if (args.Length > index + 3 && !args[index + 3].StartsWith("-", StringComparison.Ordinal)) probe.peerReport = args[index + 3];
            probe.scenario = probe.Run(args[index + 1] == "host"); Application.runInBackground = true;
        }
        private void Update()
        {
            if (exited) return;
            try
            {
                if (Time.realtimeSinceStartup - started > 110) throw new InvalidOperationException("Online level test timed out.");
                if (scenario != null && !scenario.MoveNext()) Finish("PASS burger1 online: shared load, distinct spawns, authority, food transfer, order, clock and lobby return.", 0);
            }
            catch (Exception exception) { Finish("FAILED burger1 online: " + exception, 1); }
        }
        private IEnumerator Run(bool host)
        {
            while ((manager = FindAnyObjectByType<NetworkManager>()) == null) yield return null;
            manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 17843);
            Require(host ? manager.StartHost() : manager.StartClient(), "Network startup failed.");
            while ((session = FindAnyObjectByType<LobbySession>()) == null || !session.IsSpawned || manager.LocalClient?.PlayerObject == null) yield return null;
            manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            if (host)
            {
                while (manager.ConnectedClients.Count != 2 || manager.ConnectedClientsList.Any(c => c.PlayerObject == null)) yield return null;
                Require(session.LevelSelection.IsLevelAvailable(0), "First ready level is unavailable.");
                var zones = FindAnyObjectByType<LobbyLevelZones>(); Require(zones.TryGetCenter(0, out Vector3 pad), "Missing level pad.");
                Place(manager.ConnectedClients[0].PlayerObject, pad);
                while (session.LevelSelection.SelectedIndex != 0) yield return null;
                var layout = FindAnyObjectByType<LobbyLayout>(); Require(layout.TryGetStartCenter(out Vector3 ready), "Missing start area.");
                int i = 0;
                foreach (var client in manager.ConnectedClientsList) Place(client.PlayerObject, ready + Vector3.right * (i++ == 0 ? -.7f : .7f));
            }
            while (SceneManager.GetActiveScene().path != Level || session.IsLoading) yield return null;
            float until = Time.realtimeSinceStartup + 1;
            while (Time.realtimeSinceStartup < until) yield return null;
            var actors = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(a => a.IsSpawned).OrderBy(a => a.OwnerClientId).ToArray();
            Require(actors.Length == 2 && FindObjectsByType<PlayerContext>().Length == 2, "Unexpected test/local player in level.");
            var spawns = FindAnyObjectByType<LobbyLayout>();
            for (int i = 0; i < 2; i++)
            {
                Require(spawns.TryGetSpawn(i, out Vector3 position), "Missing assigned spawn.");
                Require(Vector3.Distance(actors[i].transform.position, position) < .25f,
                    "Player " + i + " missed assigned spawn: " + actors[i].transform.position + " expected " + position);
                Require(actors[i].gameObject.scene == SceneManager.GetActiveScene(), "Player did not migrate into restaurant scene.");
                Require(actors[i].GetComponent<RestaurantCarrier>().HasAuthority == host, "Incorrect carrier authority.");
            }
            var shift = FindAnyObjectByType<RestaurantServiceShift>();
            Require(shift.HasAuthority == host && shift.RemainingSeconds > 150 && shift.RemainingSeconds < 180, "Clock/authority did not start.");
            Require(FindAnyObjectByType<RestaurantPlatePool>().AvailableCount == 10, "Initial plate stock.");
            foreach (var station in FindObjectsByType<RestaurantStation>()) Require(station.GetComponent<RestaurantStationNetwork>().IsSpawned, "Equipment is not spawned.");
            File.WriteAllText(report, "SPAWNS_OK");
            File.WriteAllText(report + ".spawned", "");
            // Both processes must inspect the initial positions before the server moves a test actor to a station.
            if (host && peerReport != null)
                while (!File.Exists(peerReport + ".spawned")) yield return null;
            var fridge = FindObjectsByType<RestaurantStation>().Single(s => s.SuppliedIngredient != null && s.SuppliedIngredient.Identifier == 1);
            var counter = FindObjectsByType<RestaurantStation>().Single(s => s.Kind == RestaurantStationKind.Counter && s.transform.position.sqrMagnitude < .01f);
            var own = manager.LocalClient.PlayerObject.GetComponent<RestaurantPlayerInteractionNetwork>();
            var guest = actors[1]; var hostActor = actors[0];
            if (Environment.GetCommandLineArgs().Contains("-burger1-plate-probe"))
            {
                var rack = FindObjectsByType<RestaurantPlateRack>().Single();
                var pool = FindAnyObjectByType<RestaurantPlatePool>();
                Require(pool.HasStockState && pool.AvailableCount == 10, "Spawn did not initialize ten plates.");
                Require(rack.GetComponentsInChildren<TMP_Text>().Single().text == "10/10", "Rack label contains instructions or wrong stock.");
                if (host)
                {
                    Approach(guest, rack.GetComponent<RestaurantStation>());
                    while (guest.GetComponent<RestaurantCarrier>().Item.IsEmpty) yield return null;
                    Require(guest.GetComponent<RestaurantCarrier>().Item.Definition == pool.CleanPlate && pool.AvailableCount == 9, "Plate checkout failed.");
                    while (!File.Exists(peerReport + ".plateTaken")) yield return null;
                    File.WriteAllText(report + ".plateReturn", "");
                    while (!guest.GetComponent<RestaurantCarrier>().Item.IsEmpty || pool.AvailableCount != 10) yield return null;
                    while (!File.Exists(peerReport + ".platesChecked")) yield return null;
                }
                else
                {
                    float next = 0;
                    while (own.GetComponent<RestaurantCarrier>().Item.IsEmpty)
                    {
                        if (Time.realtimeSinceStartup >= next && Vector3.Distance(own.transform.position, rack.transform.position + Vector3.up * 1.08f) < 2.2f)
                        { own.RequestInteraction(rack.GetComponent<RestaurantStation>()); next = Time.realtimeSinceStartup + .5f; }
                        yield return null;
                    }
                    while (pool.AvailableCount != 9) yield return null;
                    yield return null;
                    Require(rack.GetComponentsInChildren<TMP_Text>().Single().text == "9/10", "Client rack did not update after checkout.");
                    File.WriteAllText(report + ".plateTaken", "");
                    while (!File.Exists(peerReport + ".plateReturn")) yield return null;
                    while (!own.GetComponent<RestaurantCarrier>().Item.IsEmpty || pool.AvailableCount != 10)
                    {
                        if (!own.GetComponent<RestaurantCarrier>().Item.IsEmpty && Time.realtimeSinceStartup >= next)
                        { own.RequestInteraction(rack.GetComponent<RestaurantStation>()); next = Time.realtimeSinceStartup + .5f; }
                        yield return null;
                    }
                    yield return null;
                    Require(rack.GetComponentsInChildren<TMP_Text>().Single().text == "10/10", "Client rack did not update after return.");
                    File.WriteAllText(report + ".platesChecked", "");
                }
                Debug.Log("PASS plate initialization and real client checkout/return: 10/10 -> 9/10 -> 10/10.");
            }
            if (host)
            {
                Approach(guest, fridge);
                while (guest.GetComponent<RestaurantCarrier>().Item.IsEmpty) yield return null;
                Require(guest.GetComponent<RestaurantCarrier>().Item.Definition.Identifier == 1, "Guest did not collect raw meat.");
                ulong item = guest.GetComponent<RestaurantCarrier>().Item.Identifier;
                Approach(guest, counter);
                while (counter.Item.IsEmpty) yield return null;
                Require(guest.GetComponent<RestaurantCarrier>().Item.IsEmpty && counter.Item.Identifier == item, "Drop duplicated/lost food.");
                Approach(hostActor, counter); hostActor.RequestInteraction(counter);
                while (hostActor.GetComponent<RestaurantCarrier>().Item.IsEmpty) yield return null;
                Require(counter.Item.IsEmpty && hostActor.GetComponent<RestaurantCarrier>().Item.Identifier == item, "Shared pickup changed identity.");
                var table = FindObjectsByType<RestaurantDiningTable>().First();
                while (!table.CanTakeOrder) yield return null;
                Approach(hostActor, table.Station); hostActor.RequestPreparation(table.Station, true);
                while (table.Phase != RestaurantDiningPhase.Waiting) yield return null;
                until = Time.realtimeSinceStartup + 2; while (Time.realtimeSinceStartup < until) yield return null;
                session.ReturnToLobby();
            }
            else
            {
                float nextRequest = 0; bool received = false, delivered = false, remoteReceived = false;
                while (SceneManager.GetActiveScene().path == Level)
                {
                    var held = own.GetComponent<RestaurantCarrier>().Item;
                    if (!held.IsEmpty) received = true;
                    if (received && held.IsEmpty) delivered = true;
                    if (!hostActor.GetComponent<RestaurantCarrier>().Item.IsEmpty) remoteReceived = true;
                    if (Time.realtimeSinceStartup >= nextRequest)
                    {
                        RestaurantStation target = !received ? fridge : !delivered && !held.IsEmpty ? counter : null;
                        if (target != null && Vector3.Distance(own.transform.position, target.transform.position + Vector3.up * 1.08f) < 2.2f)
                        { own.RequestInteraction(target); nextRequest = Time.realtimeSinceStartup + .5f; }
                    }
                    if (delivered && remoteReceived && FindObjectsByType<RestaurantDiningTable>().Any(t => t.Phase == RestaurantDiningPhase.Waiting)) break;
                    yield return null;
                }
                Require(received && delivered && remoteReceived, "Client missed shared item transfer.");
                Require(FindObjectsByType<RestaurantDiningTable>().Any(t => t.Phase == RestaurantDiningPhase.Waiting), "Client did not receive confirmed order.");
            }
            while (!session.IsLobby || session.IsLoading) yield return null;
            until = Time.realtimeSinceStartup + 1; while (Time.realtimeSinceStartup < until) yield return null;
            Require(SceneManager.GetActiveScene().name == "Lobby", "Lobby did not reload.");
            Require(manager.LocalClient.PlayerObject.GetComponent<RestaurantCarrier>().Item.IsEmpty, "Food leaked into lobby.");
            Require(FindObjectsByType<PlayerContext>().Length == 2, "Lobby return duplicated players.");
            File.WriteAllText(report, "READY");
            File.WriteAllText(report + ".returned", "");
            if (host && peerReport != null) while (!File.Exists(peerReport + ".returned")) yield return null;
            until = Time.realtimeSinceStartup + 2; while (Time.realtimeSinceStartup < until) yield return null;
        }
        internal static void Approach(RestaurantPlayerInteractionNetwork actor, RestaurantStation station)
        {
            var body = actor.GetComponent<CharacterController>();
            foreach (Vector3 offset in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                Vector3 position = station.transform.position + Vector3.up * 1.08f + offset * 1.7f;
                Vector3 center = position + body.center; float half = Mathf.Max(0, body.height / 2 - body.radius);
                if (Physics.OverlapCapsule(center + Vector3.up * half, center - Vector3.up * half, body.radius * .95f, ~0, QueryTriggerInteraction.Ignore)
                    .Any(hit => hit.GetComponentInParent<RestaurantCarrier>() == null)) continue;
                Place(actor.NetworkObject, position);
                actor.GetComponent<PlayerRotation>().ResolvedModel.rotation = Quaternion.LookRotation(-offset);
                Physics.SyncTransforms();
                if (RestaurantInteractionRules.CanReach(actor.GetComponent<RestaurantCarrier>(), station)) return;
            }
            throw new InvalidOperationException("No clear approach to " + station.name);
        }
        internal static void Place(NetworkObject player, Vector3 position)
        {
            // Explicit test setup/scene placement; ordinary locomotion still runs through PlayerMotor.
            var controller = player.GetComponent<CharacterController>(); controller.enabled = false;
            player.GetComponent<NetworkTransform>().Teleport(position, player.transform.rotation, player.transform.localScale);
            controller.enabled = true;
        }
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
