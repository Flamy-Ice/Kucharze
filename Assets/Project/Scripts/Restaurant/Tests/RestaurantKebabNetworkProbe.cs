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
    // Checks timed spit collection, sauce, wrapping and heating through actual owner RPCs.
    public sealed class RestaurantKebabNetworkProbe : MonoBehaviour
    {
        private sealed class IdleInput:IPlayerInputSource { public PlayerInputSnapshot ReadInput()=>default; }
        private NetworkManager manager;
        private RestaurantStation spit, sauce, warmer;
        private string role;
        private int phase;
        private float started,nextRequest,finishedAt=-1;
        private bool placed;
        private ulong portionId;
        private ulong sourceId;
        private bool tortilla;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(!Application.isEditor && !Debug.isDebugBuild) return;
            var args=Environment.GetCommandLineArgs(); string role=args.Contains("-kucharze-kebab-host")?"host":args.Contains("-kucharze-kebab-client")?"client":null;
            if(role==null) return;
            var probe=new GameObject("Explicit Kebab Network Probe").AddComponent<RestaurantKebabNetworkProbe>(); probe.role=role; probe.started=Time.realtimeSinceStartup; Application.runInBackground=true;
            probe.tortilla=args.Contains("-kucharze-kebab-tortilla");
        }
        private void Update() { try { Check(); } catch(Exception exception) { Finish("FAILED: " + role + " phase " + phase + ": " + exception,1); } }
        private void Check()
        {
            if(finishedAt>=0 && Time.realtimeSinceStartup-finishedAt>0.6f) { Finish("PASS: " + role + " timed spit collection/restocking, sauce and wrapping, heating, identity and confirmed pickup via owner RPCs.",0); return; }
            if(Time.realtimeSinceStartup-started>60) throw new InvalidOperationException("Kebab network timeout.");
            if(manager==null)
            {
                manager=FindAnyObjectByType<NetworkManager>(); if(manager==null) return;
                manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1",7802); if(role=="host") manager.StartHost(); else manager.StartClient();
            }
            var players=FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(item=>item.IsSpawned).OrderBy(item=>item.OwnerClientId).ToArray();
            if(players.Length!=2 || manager.LocalClient?.PlayerObject==null) return;
            manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            if(spit==null)
            {
                spit=FindObjectsByType<RestaurantStation>().Single(item=>item.GetComponent<RestaurantPreparationSupply>()!=null);
                sauce=FindObjectsByType<RestaurantPreparationStation>().Single(item=>item.Preparation.Input.Identifier==42 && item.Preparation.Result.Identifier==43).Station;
                warmer=FindObjectsByType<RestaurantStove>().Single(item=>item.Cooking.Raw.Identifier==45).GetComponent<RestaurantStation>();
            }
            if(role=="host") Server(players[0],players[1]); else Client(players[1]);
        }
        private void Server(RestaurantPlayerInteractionNetwork host,RestaurantPlayerInteractionNetwork player)
        {
            var carrier=player.GetComponent<RestaurantCarrier>(); int held=carrier.Item.IsEmpty?0:carrier.Item.Definition.Identifier;
            if(!placed)
            {
                Place(host,new Vector3(3,1.08f,-4)); Place(player,spit.transform.position+new Vector3(0,1.08f,-1.7f));
                sourceId=spit.Item.Identifier;
                if(tortilla) { carrier.SetItem(new RestaurantItem(64000,carrier.Catalog.Find(41))); carrier.NotifyChanged(); }
                placed=true;
            }
            switch(phase)
            {
                case 0:
                    if(held==(tortilla?42:37))
                    {
                        portionId=carrier.Item.Identifier;
                        if(tortilla) Require(portionId==64000,"Direct delivery replaced the held tortilla.");
                        // Local Play covers filling from sources; this fixture isolates network work and heating.
                        carrier.SetItem(new RestaurantItem(portionId,carrier.Catalog.Find(42))); carrier.NotifyChanged();
                        Place(player,sauce.transform.position+new Vector3(0,1.08f,-1.7f)); phase=1;
                    }
                    break;
                case 1:
                    if(held==45)
                    {
                        Require(carrier.Item.Identifier==portionId && sauce.Item.IsEmpty,"Wrapping duplicated the portion.");
                        Place(player,warmer.transform.position+new Vector3(0,1.08f,-1.7f)); phase=2;
                    }
                    break;
                case 2:
                    if(held==46)
                    {
                        Require(carrier.Item.Identifier==portionId && warmer.Item.IsEmpty && spit.Item.Definition.Identifier==36 && spit.Item.Identifier!=sourceId,"Heating/pickup or restocking lost identity.");
                        if(finishedAt<0) finishedAt=Time.realtimeSinceStartup;
                    }
                    break;
            }
        }
        private void Client(RestaurantPlayerInteractionNetwork player)
        {
            var carrier=player.GetComponent<RestaurantCarrier>(); int held=carrier.Item.IsEmpty?0:carrier.Item.Definition.Identifier;
            switch(phase)
            {
                case 0:
                    if(held==37 || held==42) { portionId=carrier.Item.Identifier; player.RequestPreparation(spit,false); phase=1; }
                    else Hold(player,spit);
                    break;
                case 1:
                    if(held==0 && !sauce.Item.IsEmpty) phase=2;
                    else if(held==42) Interact(player,sauce);
                    break;
                case 2:
                    if(!sauce.Item.IsEmpty && sauce.Item.Definition.Identifier==45) { player.RequestPreparation(sauce,false); phase=3; }
                    else Hold(player,sauce);
                    break;
                case 3:
                    if(held==45) phase=4; else Interact(player,sauce);
                    break;
                case 4:
                    if(held==0 && !warmer.Item.IsEmpty) phase=5; else if(held==45) Interact(player,warmer);
                    break;
                case 5:
                    if(held==46)
                    { Require(carrier.Item.Identifier==portionId && warmer.Item.IsEmpty,"Client pickup duplicated food."); if(finishedAt<0) finishedAt=Time.realtimeSinceStartup; }
                    else if(!warmer.Item.IsEmpty && warmer.Item.Definition.Identifier==46) Interact(player,warmer);
                    break;
            }
        }
        private void Hold(RestaurantPlayerInteractionNetwork player,RestaurantStation station)
        {
            if(Time.realtimeSinceStartup<nextRequest || !RestaurantInteractionRules.CanReach(player.GetComponent<RestaurantCarrier>(),station)) return;
            nextRequest=Time.realtimeSinceStartup+0.1f; player.RequestPreparation(station,true);
        }
        private void Interact(RestaurantPlayerInteractionNetwork player,RestaurantStation station)
        {
            if(Time.realtimeSinceStartup<nextRequest || !RestaurantInteractionRules.CanReach(player.GetComponent<RestaurantCarrier>(),station)) return;
            nextRequest=Time.realtimeSinceStartup+0.2f; player.RequestInteraction(station);
        }
        private static void Place(RestaurantPlayerInteractionNetwork player,Vector3 position)
        {
            var motor=player.GetComponent<PlayerMotor>(); var snapshot=motor.CaptureSimulation(); snapshot.Position=position;
            snapshot.Velocity=snapshot.RequestedHorizontalVelocity=snapshot.ImpulseVelocity=snapshot.AppliedImpulseVelocity=Vector3.zero; snapshot.ImpulseRemaining=snapshot.ImpulseDuration=0; motor.RestoreSimulation(snapshot);
            player.GetComponent<NetworkTransform>().Teleport(position,player.transform.rotation,player.transform.localScale);
            var rotation=player.GetComponent<PlayerRotation>(); rotation.enabled=false; rotation.ResolvedModel.rotation=Quaternion.identity; Physics.SyncTransforms();
        }
        private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
        private void Finish(string message,int code) { Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(),"Kucharze-Kebab-" + role + (tortilla?"-tortilla":"") + ".result"),message); Application.Quit(code); }
    }
}
#endif
