using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Plays both kebab orders from real sources through work, heating, eating and washing.
    public sealed class RestaurantKebabPlayProbe : MonoBehaviour
    {
        private RestaurantCarrier actor;
        private RestaurantStation[] stations;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if((!Application.isEditor && !Debug.isDebugBuild) || !Environment.GetCommandLineArgs().Contains("-kucharze-kebab-local")) return;
            new GameObject("Explicit Kebab Play Probe").AddComponent<RestaurantKebabPlayProbe>();
        }
        private IEnumerator Start()
        {
            var stack=new Stack<IEnumerator>(); stack.Push(Run());
            while(stack.Count>0)
            {
                object step;
                try { var current=stack.Peek(); if(!current.MoveNext()) { stack.Pop(); continue; } step=current.Current; if(step is IEnumerator nested) { stack.Push(nested); continue; } }
                catch(Exception exception) { Finish("FAILED: " + exception,1); yield break; }
                yield return step;
            }
            Finish("PASS: both kebab recipes, timed source/reset/exclusive work/restocking, both filling orders, sauce/wrapping, correct/wrong heaters, failed states, guests and ten-plate wash/return cycle.",0);
        }
        private IEnumerator Run()
        {
            Require(gameObject.scene.name=="Kebab","Wrong scene.");
            var actors=RestaurantProbePlayers.EnsurePair(); Require(actors.Length==2,"Expected two development players.");
            foreach(var item in actors) { item.GetComponent<RestaurantInteractionInput>().enabled=false; item.GetComponent<PlayerMovementResolver>().SimulationEnabled=false; }
            actor=actors[0]; var other=actors[1]; stations=FindObjectsByType<RestaurantStation>();
            var spit=stations.Single(item=>item.GetComponent<RestaurantPreparationSupply>()!=null); var collection=spit.GetComponent<RestaurantPreparationStation>();
            var rack=stations.Single(item=>item.GetComponent<RestaurantPlateRack>()!=null); var counter=stations.First(item=>item.Kind==RestaurantStationKind.Counter);
            var table=FindObjectsByType<RestaurantDiningTable>().Single(); var pool=FindObjectsByType<RestaurantPlatePool>().Single();
            var trash=stations.Single(item=>item.Kind==RestaurantStationKind.Trash); yield return null;
            Require(pool.AvailableCount==10 && spit.Item.Definition.Identifier==36,"Stock did not initialize.");
            Place(actor,spit,-0.3f); Place(other,spit,0.6f); yield return null;
            Require(!RestaurantInteractionRules.TryInteract(actor,spit),"Meat collected without timed work.");
            var controller=actor.GetComponent<RestaurantInteractionController>(); controller.SetInteractionHeld(true); yield return new WaitForSeconds(0.55f);
            Require(collection.IsWorking && collection.Seconds>0,"Spit work did not start.");
            Require(!other.GetComponent<RestaurantPreparationAction>().RefreshAuthoritative(spit) && !RestaurantInteractionRules.TryInteract(other,spit),"Other player stole active meat.");
            controller.SetInteractionHeld(false); Require(collection.Seconds==0 && spit.Item.Definition.Identifier==36,"Interrupted meat collection completed.");
            Place(other,trash,0.6f);
            Transfer(Supply(38)); Place(actor,spit); yield return null;
            controller.SetInteractionHeld(true); yield return new WaitForSeconds(0.55f);
            Require(collection.IsWorking,"Collection with a held tortilla did not start.");
            actor.SetItem(new RestaurantItem(98000,actor.Item.Definition)); actor.NotifyChanged();
            collection.Advance(0.01f);
            Require(!collection.IsWorking && collection.Seconds==0 && actor.Item.Identifier==98000 && actor.Item.Definition.Identifier==38,
                "Changing held identity preserved progress or received meat.");
            controller.SetInteractionHeld(false); Transfer(trash);
            Transfer(Supply(39)); Place(actor,spit);
            var incompatible = actor.Item;
            Require(!actor.GetComponent<RestaurantPreparationAction>().RefreshAuthoritative(spit) && actor.Item.Identifier==incompatible.Identifier,
                "An incompatible held item started collection."); Transfer(Supply(39));
            Transfer(Supply(38)); ulong plainTortillaId=actor.Item.Identifier;
            yield return Collect(spit,40);
            Require(actor.Item.Identifier==plainTortillaId,"Direct meat assembly replaced the tortilla identity.");
            Place(actor,spit); Require(!actor.GetComponent<RestaurantPreparationAction>().RefreshAuthoritative(spit),"Meat could be added twice."); Transfer(trash);
            for(int meal=0;meal<2;meal++)
            {
                float deadline=Time.time+8; while(table.Phase!=RestaurantDiningPhase.Waiting) { Require(Time.time<deadline,"No kebab guest."); yield return null; }
                Require(table.RequestedDish.Identifier==(meal==0?51:53),"Wrong kebab order.");
                Transfer(Supply(38)); Transfer(counter); ulong baseId=counter.Item.Identifier;
                if(meal==1) { Transfer(Supply(39)); Transfer(counter); Require(counter.Item.Definition.Identifier==41,"Salad-first filling failed."); Transfer(counter); }
                yield return Collect(spit,meal==0?37:42);
                Transfer(counter);
                if(meal==0) { Require(counter.Item.Definition.Identifier==40,"Meat-first filling failed."); Transfer(Supply(39)); Transfer(counter); }
                Require(counter.Item.Definition.Identifier==42 && counter.Item.Identifier==baseId,"Filling lost its tortilla identity."); Transfer(counter);
                RestaurantPreparationStation sauce;
                if(meal==0)
                {
                    sauce=FindObjectsByType<RestaurantPreparationStation>().Single(work=>work.Preparation!=null && work.Preparation.Input.Identifier==42 && work.Preparation.Result.Identifier==43);
                    Transfer(sauce.Station); yield return Complete(sauce,43);
                }
                else
                {
                    Transfer(counter); Transfer(Supply(30));
                    Place(actor,counter); Require(!RestaurantInteractionRules.TryInteract(actor,counter),"Unprepared chocolate was accepted.");
                    var spare=stations.First(station=>station.Kind==RestaurantStationKind.Counter && station!=counter);
                    Transfer(spare); yield return Complete(spare.GetComponent<RestaurantPreparationStation>(),31); Transfer(spare);
                    Transfer(counter); sauce=counter.GetComponent<RestaurantPreparationStation>();
                    Require(counter.Item.Definition.Identifier==55 && counter.Item.Identifier==baseId,"Chocolate combination lost tortilla identity.");
                    yield return Complete(sauce,44);
                }
                Require(sauce.CanPrepare,"Sauced tortilla cannot be rolled on the sauce counter.");
                yield return Complete(sauce,meal==0?45:48); Transfer(sauce.Station);
                var heater=FindObjectsByType<RestaurantStove>().Single(item=>item.Cooking.Raw.Identifier==(meal==0?45:48));
                var wrong=FindObjectsByType<RestaurantStove>().Single(item=>item!=heater); Transfer(wrong.GetComponent<RestaurantStation>());
                yield return new WaitForSeconds(0.2f); Require(wrong.GetComponent<RestaurantStation>().Item.HeatingSeconds==0,"Wrong heater cooked this kebab."); Transfer(wrong.GetComponent<RestaurantStation>());
                var heatStation=heater.GetComponent<RestaurantStation>(); Transfer(heatStation); yield return new WaitForSeconds(heater.Cooking.CookSeconds+0.15f);
                Require(heatStation.Item.Definition==heater.Cooking.Cooked,"Kebab did not finish heating."); Transfer(heatStation); Transfer(rack);
                ulong plateId=actor.Item.Identifier; Require(pool.Owns(actor.Item) && pool.AvailableCount==9 && actor.Item.Definition.Identifier==(meal==0?51:53),"Plating failed.");
                // Wrong food can rest on the guest table without being eaten.
                actor.SetItem(new RestaurantItem(plateId,actor.Catalog.Find(meal==0?53:51))); actor.NotifyChanged(); Transfer(table.Station);
                yield return new WaitForSeconds(0.2f); Require(table.Phase==RestaurantDiningPhase.Waiting,"Guest ate a wrong kebab."); Transfer(table.Station);
                actor.SetItem(new RestaurantItem(plateId,table.RequestedDish)); actor.NotifyChanged(); Transfer(table.Station);
                Require(table.Phase==RestaurantDiningPhase.Eating,"Correct kebab was not served.");
                yield return null; RestaurantLocalInteractionProbe.Capture(Camera.main,"Kucharze-Kebab-room.png");
                deadline=Time.time+8; while(table.Phase!=RestaurantDiningPhase.Dirty) { Require(Time.time<deadline,"Guest did not finish eating."); yield return null; }
                Require(table.Station.Item.Identifier==plateId && table.Station.Item.Definition.Identifier==14,"Dirty plate identity lost."); Transfer(table.Station);
                var sink=FindObjectsByType<RestaurantPreparationStation>().Single(work=>work.Preparation.Input.Identifier==14); Transfer(sink.Station);
                yield return Complete(sink,5); Transfer(sink.Station); Transfer(rack); Require(pool.AvailableCount==10,"Plate did not return to stock.");
            }
            foreach(var heater in FindObjectsByType<RestaurantStove>())
            {
                var station=heater.GetComponent<RestaurantStation>(); actor.SetItem(new RestaurantItem((ulong)(99000+heater.Cooking.Raw.Identifier),heater.Cooking.Raw)); actor.NotifyChanged(); Transfer(station);
                yield return new WaitForSeconds(5.2f); Require(station.Item.Definition==heater.Cooking.Burnt,"Kebab did not reach burnt/overenchanted state.");
                Transfer(station); Transfer(trash); Require(actor.Item.IsEmpty,"Failed kebab could not be discarded.");
            }
            Require(table.MealsFinished==2 && pool.AvailableCount==10,"Kebab service lost plates or meals.");
        }
        private RestaurantStation Supply(int id)=>stations.Single(item=>item.SuppliedIngredient!=null && item.SuppliedIngredient.Identifier==id);
        private IEnumerator Collect(RestaurantStation spit,int expected)
        {
            Place(actor,spit); yield return null;
            var held=actor.Item; ulong sourceId=spit.Item.Identifier;
            var controller=actor.GetComponent<RestaurantInteractionController>();
            Require(controller.Target==spit,"Spit is not targeted."); controller.SetInteractionHeld(true);
            float deadline=Time.time+3;
            while(actor.Item.IsEmpty || actor.Item.Definition.Identifier!=expected)
            { Require(Time.time<deadline,"Meat did not arrive directly in hands/on tortilla."); yield return null; }
            controller.SetInteractionHeld(false);
            Require(actor.Item.Identifier==(held.IsEmpty?sourceId:held.Identifier),"Direct delivery lost the portion/tortilla identity.");
            yield return null;
            Require(spit.Item.Definition.Identifier==36 && spit.Item.Identifier!=sourceId && !spit.GetComponent<RestaurantPreparationStation>().IsWorking,
                "Direct delivery did not finish and restock exactly once.");
        }
        private IEnumerator Complete(RestaurantPreparationStation work,int output)
        {
            Place(actor,work.Station); ulong id=work.Station.Item.Identifier; float deadline=Time.time+work.Preparation.Duration+2;
            while(work.Station.Item.Definition.Identifier!=output)
            { Require(Time.time<deadline && actor.GetComponent<RestaurantPreparationAction>().RefreshAuthoritative(work.Station),"Work failed at " + work.name); yield return null; }
            Require(work.Station.Item.Identifier==id && !work.IsWorking,"Work changed identity or remained active.");
        }
        private void Transfer(RestaurantStation station) { Place(actor,station); Require(RestaurantInteractionRules.TryInteract(actor,station),"Transfer failed at " + station.name); }
        private static void Place(RestaurantCarrier carrier,RestaurantStation station,float x=0)
        {
            var motor=carrier.GetComponent<PlayerMotor>(); var snapshot=motor.CaptureSimulation(); snapshot.Position=station.transform.position+new Vector3(x,1.08f,-1.7f);
            snapshot.Velocity=snapshot.RequestedHorizontalVelocity=snapshot.ImpulseVelocity=snapshot.AppliedImpulseVelocity=Vector3.zero; snapshot.ImpulseRemaining=snapshot.ImpulseDuration=0; motor.RestoreSimulation(snapshot);
            var rotation=carrier.GetComponent<PlayerRotation>(); rotation.enabled=false; rotation.ResolvedModel.rotation=Quaternion.identity; Physics.SyncTransforms();
        }
        private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
        private static void Finish(string message,int code)
        {
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(),"Kucharze-Kebab-local.result"),message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
