#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Checks moved content and verifies allocation reductions without weakening interaction occlusion.
[InitializeOnLoad]
public static class ProjectMaintenanceValidation
{
    private const string AllocationRequest = "Kucharze.MeasureAllocations";
    static ProjectMaintenanceValidation()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(AllocationRequest,false)) return;
            SessionState.EraseBool(AllocationRequest);
            EditorApplication.delayCall += () =>
            {
                try { Reachability(); EditorApplication.Exit(0); }
                catch(Exception exception) { Debug.LogException(exception); File.WriteAllText(Path.Combine(Path.GetTempPath(),"Kucharze-optimization.result"),"FAILED: " + exception); EditorApplication.Exit(1); }
            };
        };
    }
    public static void Check()
    {
        ProjectStructureValidation.Validate();
        if(File.Exists(ProjectAssetUsageAudit.SnapshotPath)) ProjectAssetUsageAudit.ValidateGuids();
        foreach(string path in new[]{ProjectAssetPaths.MenuScene,ProjectAssetPaths.LobbyScene,ProjectAssetPaths.GameScene,
            ProjectAssetPaths.BurgerExampleScene,ProjectAssetPaths.PizzaExampleScene,ProjectAssetPaths.KebabExampleScene,
            ProjectAssetPaths.RestaurantInteractionScene,ProjectAssetPaths.PizzaInteractionScene,ProjectAssetPaths.KebabInteractionScene,
            ProjectAssetPaths.LocalPrototypeScene,ProjectAssetPaths.OnlineTestScene})
        {
            var scene=EditorSceneManager.OpenScene(path);
            foreach(var root in scene.GetRootGameObjects()) foreach(var item in root.GetComponentsInChildren<Transform>(true))
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject)>0) throw new InvalidOperationException("Missing script after move: " + path);
        }
        RestaurantBurgerValidation.CheckRules(); RestaurantPizzaRecipeValidation.Check(); RestaurantKebabValidation.CheckRules();
        RestaurantDiningValidation.CheckRules();
        ProjectAssetUsageAudit.WriteReport();
        Debug.Log("PASS: organized layout, available GUID baseline, all owned scenes load without missing scripts, recipes and plate rules.");
    }
    private static void Reachability()
    {
        var fixture=UnityEngine.SceneManagement.SceneManager.CreateScene("Temporary allocation fixture");
        var root=new GameObject("Temporary interaction allocation fixture"); root.transform.position=new Vector3(1000,0,1000);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,fixture);
        try
        {
            var actor=new GameObject("Actor"); actor.transform.SetParent(root.transform,false); var carrier=actor.AddComponent<RestaurantCarrier>();
            var target=new GameObject("Target"); target.transform.SetParent(root.transform,false); target.transform.localPosition=new Vector3(0,0,1.8f); var station=target.AddComponent<RestaurantStation>();
            var targetCollider=target.AddComponent<BoxCollider>(); targetCollider.center=new Vector3(0,0.6f,-0.5f); targetCollider.size=Vector3.one*0.4f;
            Physics.SyncTransforms(); for(int index=0;index<10;index++) RestaurantInteractionRules.CanReach(carrier,station);
            long start=GC.GetAllocatedBytesForCurrentThread();
            for(int index=0;index<5000;index++) if(!RestaurantInteractionRules.CanReach(carrier,station)) throw new InvalidOperationException("Open interaction unexpectedly blocked.");
            long optimized=GC.GetAllocatedBytesForCurrentThread()-start;
            Vector3 delta=station.InteractionPoint-carrier.transform.position;
            if(Physics.RaycastAll(carrier.transform.position,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore).Length==0)
                throw new InvalidOperationException("Reference ray must hit the target collider.");
            start=GC.GetAllocatedBytesForCurrentThread();
            var allocationProbe=new byte[4096]; GC.KeepAlive(allocationProbe);
            bool counterAvailable=GC.GetAllocatedBytesForCurrentThread()>start;
            start=GC.GetAllocatedBytesForCurrentThread();
            for(int index=0;index<5000;index++) Physics.RaycastAll(carrier.transform.position,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore);
            long allocating=GC.GetAllocatedBytesForCurrentThread()-start;
            for(int index=0;index<40;index++)
            {
                var ignored=new GameObject("Ignored player collider"); ignored.transform.SetParent(actor.transform,false);
                ignored.transform.position=carrier.transform.position+delta.normalized*(0.2f+index*0.025f); ignored.AddComponent<BoxCollider>().size=Vector3.one*0.012f;
            }
            Physics.SyncTransforms(); if(!RestaurantInteractionRules.CanReach(carrier,station)) throw new InvalidOperationException("Player colliders obstructed an overflow ray.");
            var wall=new GameObject("Blocking wall"); wall.transform.SetParent(root.transform,false); wall.transform.position=carrier.transform.position+delta.normalized*1.5f;
            wall.AddComponent<BoxCollider>().size=Vector3.one*0.08f; Physics.SyncTransforms();
            if(RestaurantInteractionRules.CanReach(carrier,station)) throw new InvalidOperationException("Overflow hid a wall from authoritative interaction.");
            var poolObject=new GameObject("Pool"); poolObject.transform.SetParent(root.transform,false); var pool=poolObject.AddComponent<RestaurantPlatePool>();
            if(RestaurantPlatePool.FindForScene(pool.gameObject.scene)!=pool) throw new InvalidOperationException("Enabled pool was not registered.");
            start=GC.GetAllocatedBytesForCurrentThread(); for(int index=0;index<5000;index++) RestaurantPlatePool.FindForScene(pool.gameObject.scene);
            long registry=GC.GetAllocatedBytesForCurrentThread()-start;
            pool.enabled=false; if(RestaurantPlatePool.FindForScene(pool.gameObject.scene)==pool) throw new InvalidOperationException("Disabled pool stayed registered.");
            pool.enabled=true; if(RestaurantPlatePool.FindForScene(pool.gameObject.scene)!=pool) throw new InvalidOperationException("Pool did not register again.");
            string summary=counterAvailable
                ? "5000 open reachability calls: " + optimized + " B; RaycastAll reference queries: " + allocating + " B; 5000 scene-pool lookups: " + registry + " B."
                : "PASS: open/blocked rays, 32-hit buffer overflow fallback and scene-pool enable/disable. Managed allocation counter is unavailable in this Unity runtime (even a 4096-byte control allocation reports zero); no quantitative allocation claim.";
            File.WriteAllText(Path.Combine(Path.GetTempPath(),"Kucharze-optimization.result"),summary); Debug.Log(summary);
            if(counterAvailable && (allocating<=0 || optimized>=allocating || registry>1024)) throw new InvalidOperationException("Expected allocation reduction was not observed.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(fixture); }
    }
    public static void Build()
    {
        Check(); RestaurantKebabSetup.BuildTest();
    }
    public static void BuildLobby()
    {
        Check();
        string destination=Path.Combine(Path.GetTempPath(),"KucharzeOrganizationLobby","Lobby.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes=new[]{ProjectAssetPaths.LobbyScene,ProjectAssetPaths.GameScene,ProjectAssetPaths.MenuScene},
            locationPathName=destination,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development
        });
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new InvalidOperationException("Organized lobby build failed.");
    }
    public static void PlayAllocations() { Check(); SessionState.SetBool(AllocationRequest,true); EditorApplication.EnterPlaymode(); }
}
#endif
