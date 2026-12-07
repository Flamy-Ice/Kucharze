using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Verifies work survives requested movement and passive impulses while the same station remains targeted.
    public sealed class RestaurantMovingWorkProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(Environment.GetCommandLineArgs().Contains("-kucharze-moving-work")) new GameObject("Explicit moving work probe").AddComponent<RestaurantMovingWorkProbe>();
        }
        private IEnumerator Start()
        {
            var run=Run();
            while(true)
            {
                object current;
                try { if(!run.MoveNext()) break; current=run.Current; }
                catch(Exception exception) { Finish("FAILED: "+exception,1); yield break; }
                yield return current;
            }
            Finish("PASS: work progress continues through actual requested movement and passive pushes on the same target; target loss, release and input blocking still cancel it.",0);
        }
        private IEnumerator Run()
        {
            var actor=FindObjectsByType<RestaurantCarrier>().Single();
            actor.GetComponent<RestaurantInteractionInput>().enabled=false;
            var resolver=actor.GetComponent<PlayerMovementResolver>(); resolver.ManualSimulation=true; resolver.SimulationEnabled=true;
            var motor=actor.GetComponent<PlayerMotor>();
            var station=FindObjectsByType<RestaurantPreparationStation>().Single(work=>work.Preparation.Input.Identifier==7);
            var state=motor.CaptureSimulation(); state.Position=station.transform.position+new Vector3(0,1.08f,-1.7f);
            state.Velocity=state.RequestedHorizontalVelocity=state.ImpulseVelocity=state.AppliedImpulseVelocity=Vector3.zero; state.ImpulseRemaining=state.ImpulseDuration=0;
            motor.RestoreSimulation(state); var rotation=actor.GetComponent<PlayerRotation>(); rotation.enabled=false; rotation.ResolvedModel.rotation=Quaternion.identity; Physics.SyncTransforms();
            actor.SetItem(new RestaurantItem(940001,actor.Catalog.Find(9))); actor.NotifyChanged();
            yield return null;
            var controller=actor.GetComponent<RestaurantInteractionController>(); Require(controller.Target==station.Station,"Preparation station was not selected.");
            controller.Interact(); controller.SetInteractionHeld(true); yield return null;
            float previous=station.Seconds; var origin=actor.transform.position;
            for(int step=0;step<5;step++)
            {
                resolver.Simulate(1f/60,new PlayerInputSnapshot{Move=new Vector2(0.2f,1)}); yield return null;
                Require(controller.Target==station.Station && station.IsWorking && station.Seconds>=previous,"Requested movement reset work while its target stayed selected."); previous=station.Seconds;
            }
            Require(actor.GetComponent<PlayerStates>().RequestedHorizontalVelocity.sqrMagnitude>0.01f && Vector3.Distance(origin,actor.transform.position)>0.01f,"Movement fixture did not actually walk.");
            Require(motor.TryAddHorizontalImpulse(Vector3.right*0.5f,0.2f),"Passive push fixture was rejected.");
            origin=actor.transform.position;
            for(int step=0;step<5;step++)
            {
                resolver.Simulate(1f/60,default); yield return null;
                Require(controller.Target==station.Station && station.IsWorking && station.Seconds>=previous,"A passive push reset work while its target stayed selected."); previous=station.Seconds;
            }
            Require(Vector3.Distance(origin,actor.transform.position)>0.005f,"The passive impulse did not displace the actor.");
            controller.SetInteractionHeld(false); Require(!station.IsWorking && station.Seconds==0,"Release stopped cancelling work.");
            controller.SetInteractionHeld(true); yield return null;
            actor.GetComponent<PlayerInputActions>().SetControlsBlocked(true); yield return null;
            Require(!station.IsWorking && station.Seconds==0,"Menu block stopped cancelling work.");
            actor.GetComponent<PlayerInputActions>().SetControlsBlocked(false); yield return null;
            controller.SetInteractionHeld(true); yield return null;
            state=motor.CaptureSimulation(); state.Position+=Vector3.right*15; motor.RestoreSimulation(state); Physics.SyncTransforms(); yield return null;
            Require(controller.Target!=station.Station && !station.IsWorking && station.Seconds==0,"Losing the target kept work alive.");
        }
        private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
        private static void Finish(string message,int code)
        {
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(),"Kucharze-moving-work.result"),message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}