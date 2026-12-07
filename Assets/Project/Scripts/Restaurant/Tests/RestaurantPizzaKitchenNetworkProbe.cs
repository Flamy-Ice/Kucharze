#if KUCHARZE_ONLINE
using System;
using System.IO;
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace ModularMovement
{
    // Checks oven replication and chocolate work with a built-in supply through the real owner RPCs.
    public sealed class RestaurantPizzaKitchenNetworkProbe : MonoBehaviour
    {
        private sealed class IdleInput : IPlayerInputSource { public PlayerInputSnapshot ReadInput() => default; }
        private NetworkManager manager;
        private RestaurantStation oven;
        private RestaurantPreparationStation chocolate;
        private string role;
        private int phase;
        private float started, nextRequest, finishedAt = -1;
        private bool placed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            var args = Environment.GetCommandLineArgs();
            string role = args.Contains("-kucharze-pizza-kitchen-host") ? "host" : args.Contains("-kucharze-pizza-kitchen-client") ? "client" : null;
            if (role == null) return;
            var probe = new GameObject("Explicit Pizza Kitchen Network Probe").AddComponent<RestaurantPizzaKitchenNetworkProbe>();
            probe.role = role; probe.started = Time.realtimeSinceStartup; Application.runInBackground = true;
        }
        private void Update() { try { Check(); } catch (Exception exception) { Finish("FAILED: " + role + " phase " + phase + ": " + exception, 1); } }
        private void Check()
        {
            if (finishedAt >= 0 && Time.realtimeSinceStartup - finishedAt > 0.6f)
            { Finish("PASS: " + role + " replicated pizza oven, ready pickup, built-in chocolate supply, held timed finishing, identity and confirmed pickup.", 0); return; }
            if (Time.realtimeSinceStartup - started > 45) throw new InvalidOperationException("Pizza kitchen network timeout.");
            if (manager == null)
            {
                manager = FindAnyObjectByType<NetworkManager>(); if (manager == null) return;
                manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 7801);
                if (role == "host") manager.StartHost(); else manager.StartClient();
            }
            var players = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(player => player.IsSpawned).OrderBy(player => player.OwnerClientId).ToArray();
            if (players.Length != 2 || manager.LocalClient?.PlayerObject == null) return;
            manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            if (oven == null)
            {
                oven = FindObjectsByType<RestaurantStation>().Single(station => station.Kind == RestaurantStationKind.Stove);
                chocolate = FindObjectsByType<RestaurantPreparationStation>().Single(work => work.Preparation.Input.Identifier == 26);
            }
            if (role == "host") Server(players[0], players[1]); else Client(players[1]);
        }
        private void Server(RestaurantPlayerInteractionNetwork host, RestaurantPlayerInteractionNetwork player)
        {
            var carrier = player.GetComponent<RestaurantCarrier>(); int held = carrier.Item.IsEmpty ? 0 : carrier.Item.Definition.Identifier;
            if (!placed)
            {
                Place(host, new Vector3(3, 1.08f, -4)); Place(player, oven.transform.position + new Vector3(0,1.08f,-1.7f));
                oven.SetItem(new RestaurantItem(64000, oven.Catalog.Find(25))); oven.NotifyChanged(); placed = true;
            }
            switch (phase)
            {
                case 0:
                    if (held == 26)
                    {
                        Require(carrier.Item.Identifier == 64000 && oven.Item.IsEmpty, "Baked pizza identity lost.");
                        Place(player, chocolate.Station.transform.position + new Vector3(0,1.08f,-1.7f)); phase = 1;
                    }
                    break;
                case 1:
                    if (!chocolate.Station.Item.IsEmpty && chocolate.Station.Item.Definition.Identifier == 26 && held == 0)
                    { phase = 2; }
                    break;
                case 2:
                    if (held == 33)
                    {
                        Require(carrier.Item.Identifier == 64000 && chocolate.Station.Item.IsEmpty && !chocolate.IsWorking, "Pour/pickup duplicated the pizza.");
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                    }
                    break;
            }
        }
        private void Client(RestaurantPlayerInteractionNetwork player)
        {
            var carrier = player.GetComponent<RestaurantCarrier>(); int held = carrier.Item.IsEmpty ? 0 : carrier.Item.Definition.Identifier;
            switch (phase)
            {
                case 0:
                    if (held == 26) phase = 1;
                    else if (!oven.Item.IsEmpty && oven.Item.Definition.Identifier == 26) Interact(player, oven);
                    break;
                case 1:
                    if (held == 0 && !chocolate.Station.Item.IsEmpty) phase = 3;
                    else if (held == 26) Interact(player, chocolate.Station);
                    break;
                case 3:
                    if (!chocolate.Station.Item.IsEmpty && chocolate.Station.Item.Definition.Identifier == 33)
                    { Require(chocolate.Station.Item.Identifier == 64000, "Pour changed pizza identity."); player.RequestPreparation(chocolate.Station, false); phase = 4; }
                    else if (Time.realtimeSinceStartup >= nextRequest)
                    { nextRequest = Time.realtimeSinceStartup + 0.1f; player.RequestPreparation(chocolate.Station, true); }
                    break;
                case 4:
                    if (held == 33)
                    { Require(carrier.Item.Identifier == 64000 && chocolate.Station.Item.IsEmpty, "Client received duplicate food."); if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup; }
                    else Interact(player, chocolate.Station);
                    break;
            }
        }
        private void Interact(RestaurantPlayerInteractionNetwork player, RestaurantStation station)
        {
            if (Time.realtimeSinceStartup < nextRequest || !RestaurantInteractionRules.CanReach(player.GetComponent<RestaurantCarrier>(), station)) return;
            nextRequest = Time.realtimeSinceStartup + 0.2f; player.RequestInteraction(station);
        }
        private static void Place(RestaurantPlayerInteractionNetwork player, Vector3 position)
        {
            var motor = player.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = position;
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            player.GetComponent<NetworkTransform>().Teleport(position, player.transform.rotation, player.transform.localScale);
            var rotation = player.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity; Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private void Finish(string message, int code)
        { Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Pizza-kitchen-" + role + ".result"), message); Application.Quit(code); }
    }
}
#endif
