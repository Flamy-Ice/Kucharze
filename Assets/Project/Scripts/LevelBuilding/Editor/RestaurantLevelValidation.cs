#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Checks the saved example and exercises editing on a disposable scene copy.
public static class RestaurantLevelValidation
{
    private const string TemporaryScene = RestaurantExampleSetup.AssetRoot + "/ValidationTemporary.unity";

    [MenuItem("Tools/Kucharze/Level Building/Validate Saved Gameplay Example")]
    public static void ValidateSaved()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before checking the saved scene.");
        Scene scene = SceneManager.GetSceneByPath(RestaurantExampleSetup.ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(RestaurantExampleSetup.ScenePath, OpenSceneMode.Additive);
        else if (scene.isDirty) throw new InvalidOperationException("Save Gameplay.unity before checking its saved contents.");
        try { CheckScene(scene); Debug.Log("PASS: saved Gameplay tiles, floor seams, equipment, shared walls and camera references."); }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    public static void RunBatch()
    {
        Require(Application.isBatchMode, "RunBatch is for an isolated batch editor only.");
        Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(TemporaryScene) == null, "A previous temporary scene exists; refusing to overwrite it.");
        Scene source = EditorSceneManager.OpenScene(RestaurantExampleSetup.ScenePath, OpenSceneMode.Single);
        RestaurantGrid sourceGrid = Grid(source);
        RestaurantLevelAuthoring.Rebuild(sourceGrid, false);
        Require(EditorSceneManager.SaveScene(source), "Could not save the prepared example.");
        CheckScene(source);
        Require(EditorSceneManager.SaveScene(source, TemporaryScene, true), "Could not create the disposable test scene.");
        try
        {
            Scene scene = EditorSceneManager.OpenScene(TemporaryScene, OpenSceneMode.Single);
            RestaurantGrid grid = Grid(scene);
            string originalSignature = RestaurantLevelAuthoring.Signature(grid);
            Require(originalSignature == grid.BakedSignature, "Reopening changed the baked signature.");
            int originalCount = grid.GetComponentsInChildren<Transform>(true).Length;
            for (int index = 0; index < 3; index++) RestaurantLevelAuthoring.Rebuild(grid, false);
            Require(grid.GetComponentsInChildren<Transform>(true).Length == originalCount, "Repeated previews duplicated scenery.");
            CheckUndo(grid);
            CheckVariantUndo(grid);
            CheckSharedEdge(grid);
            CheckSpacing(grid);
            CheckDuplicateAndSnap(grid);
            CheckDirectionalCopy(grid);
            CheckCameraSizing(grid);
            Require(EditorSceneManager.SaveScene(scene), "Could not save the edited test copy.");
            scene = EditorSceneManager.OpenScene(TemporaryScene, OpenSceneMode.Single);
            grid = Grid(scene);
            Require(grid.BakedSignature == RestaurantLevelAuthoring.Signature(grid), "Reopening lost authored values or prefab overrides.");
            CheckScene(scene);
            Debug.Log("PASS: editing, Undo/Redo, shared edges, directional and arbitrary-cell copying, occupied-cell replacement, camera growth/minimum distance and save/reopen.");
        }
        finally
        {
            EditorSceneManager.OpenScene(RestaurantExampleSetup.ScenePath, OpenSceneMode.Single);
            AssetDatabase.DeleteAsset(TemporaryScene);
            Undo.ClearAll();
        }
        EditorApplication.EnterPlaymode();
    }

    private static RestaurantGrid Grid(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<RestaurantGrid>()).Single();

    private static void CheckScene(Scene scene)
    {
        RestaurantGrid grid = Grid(scene);
        var tiles = RestaurantLevelAuthoring.Tiles(grid);
        Require(tiles.Length == 48, "The example needs 48 tiles.");
        var issues = RestaurantLevelAuthoring.Validate(grid);
        Require(issues.Count == 0, string.Join("; ", issues));
        Require(grid.GeneratedWalls != null && grid.GeneratedWalls.childCount == 26, "Expected 26 unique outer walls with a two-cell entrance.");
        foreach (RestaurantTile tile in tiles)
        {
            Require(tile.transform.localPosition == grid.CellToLocal(tile.Cell), "An unsnapped tile was saved.");
            Require(tile.GeneratedVisuals != null && tile.GeneratedVisuals.parent == tile.transform, "Missing tile-owned scenery.");
            Require(tile.GeneratedVisuals.childCount == (tile.Equipment == null ? 1 : 2), "Empty or equipped tile has the wrong scenery count.");
            Renderer floor = tile.GeneratedVisuals.Find("Floor").GetComponentInChildren<Renderer>();
            Require(Mathf.Abs(floor.bounds.size.x - grid.CellSize) < 0.001f && Mathf.Abs(floor.bounds.size.z - grid.CellSize) < 0.001f,
                "Floor does not fill its cell.");
            RestaurantTile neighbor = tiles.FirstOrDefault(other => other.Cell == tile.Cell + Vector2Int.right);
            if (neighbor != null)
            {
                Renderer next = neighbor.GeneratedVisuals.Find("Floor").GetComponentInChildren<Renderer>();
                Require(Mathf.Abs(floor.bounds.max.x - next.bounds.min.x) < 0.001f, "There is a floor gap or overlap on X.");
            }
            neighbor = tiles.FirstOrDefault(other => other.Cell == tile.Cell + Vector2Int.up);
            if (neighbor != null)
            {
                Renderer next = neighbor.GeneratedVisuals.Find("Floor").GetComponentInChildren<Renderer>();
                Require(Mathf.Abs(floor.bounds.max.z - next.bounds.min.z) < 0.001f, "There is a floor gap or overlap on Z.");
            }
        }
        var components = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
        Require(!components.Any(component => component == null), "The scene has a missing script.");
        Require(components.OfType<RestaurantCameraRig>().Count() == 1 && components.OfType<CinemachineBrain>().Count() == 1, "Missing Cinemachine camera rig.");
        Require(components.OfType<RestaurantCameraTarget>().Count() == 2, "Expected two tracked development players.");
    }

    private static void CheckUndo(RestaurantGrid grid)
    {
        RestaurantTile tile = RestaurantLevelAuthoring.Tiles(grid).First(item => item.Equipment != null);
        int before = tile.QuarterTurns;
        Vector3 oldOffset = tile.EquipmentOffset;
        Undo.ClearAll();
        Undo.IncrementCurrentGroup();
        var settings = new SerializedObject(tile);
        settings.FindProperty("quarterTurns").intValue = (before + 1) % 4;
        settings.FindProperty("equipmentOffset").vector3Value = new Vector3(0.15f, 0.05f, -0.1f);
        settings.ApplyModifiedProperties();
        RestaurantLevelAuthoring.Rebuild(grid, true);
        Require(tile.GeneratedVisuals.Find("Equipment").localPosition == tile.EquipmentOffset, "Offset preview failed.");
        Require(Quaternion.Angle(tile.GeneratedVisuals.Find("Equipment").localRotation, Quaternion.Euler(0, tile.QuarterTurns * 90, 0)) < 0.01f,
            "Rotation preview failed.");
        Undo.PerformUndo();
        Require(tile.QuarterTurns == before && tile.EquipmentOffset == oldOffset, "Undo did not restore tile settings.");
        Require(tile.GeneratedVisuals != null && tile.GeneratedVisuals.Find("Equipment").localPosition == oldOffset, "Undo did not restore scenery.");
        Require(grid.BakedSignature == RestaurantLevelAuthoring.Signature(grid), "Undo left a stale preview signature.");
        Undo.PerformRedo();
        Require(tile.QuarterTurns == (before + 1) % 4 && tile.GeneratedVisuals.Find("Equipment").localPosition == tile.EquipmentOffset, "Redo did not restore the edited preview.");
        Undo.PerformUndo();
        Undo.ClearAll();
    }

    private static void CheckVariantUndo(RestaurantGrid grid)
    {
        RestaurantTile tile = RestaurantLevelAuthoring.Tiles(grid).First(item => item.Equipment != null);
        RestaurantFloorDefinition original = tile.Floor;
        RestaurantObjectDefinition equipment = tile.Equipment;
        var alternative = AssetDatabase.LoadAssetAtPath<RestaurantFloorDefinition>(RestaurantExampleSetup.AssetRoot
            + "/Definitions/" + (original.name == "FloorA" ? "FloorB" : "FloorA") + ".asset");
        Undo.ClearAll(); Undo.IncrementCurrentGroup();
        var settings = new SerializedObject(tile);
        settings.FindProperty("floor").objectReferenceValue = alternative;
        settings.FindProperty("equipment").objectReferenceValue = null;
        settings.ApplyModifiedProperties();
        RestaurantLevelAuthoring.Rebuild(grid, true);
        Require(tile.GeneratedVisuals.childCount == 1 && tile.Equipment == null, "Empty left an equipment instance behind.");
        Undo.PerformUndo();
        Require(tile.Floor == original && tile.Equipment == equipment && tile.GeneratedVisuals.childCount == 2,
            "Undo did not restore replaced floor and removed equipment.");
        Undo.PerformRedo();
        Require(tile.Floor == alternative && tile.GeneratedVisuals.childCount == 1,
            "Redo did not restore the Empty tile with its replacement floor.");
        Undo.PerformUndo(); Undo.ClearAll();
        Require(grid.BakedSignature == RestaurantLevelAuthoring.Signature(grid), "Variant Undo left a stale preview.");
    }

    private static void CheckSharedEdge(RestaurantGrid grid)
    {
        RestaurantTile a = RestaurantLevelAuthoring.Tiles(grid).First(item => item.Cell == new Vector2Int(-4, -3));
        RestaurantTile b = RestaurantLevelAuthoring.Tiles(grid).First(item => item.Cell == new Vector2Int(-3, -3));
        var low = AssetDatabase.LoadAssetAtPath<RestaurantWallDefinition>(RestaurantExampleSetup.AssetRoot + "/Definitions/LowWall.asset");
        var high = AssetDatabase.LoadAssetAtPath<RestaurantWallDefinition>(RestaurantExampleSetup.AssetRoot + "/Definitions/HighWall.asset");
        SetReference(a, "east", low); SetReference(b, "west", low);
        RestaurantLevelAuthoring.Rebuild(grid, false);
        Require(grid.GeneratedWalls.childCount == 27, "Two sides created overlapping shared walls.");
        SetReference(b, "west", high);
        Require(RestaurantLevelAuthoring.Validate(grid).Any(issue => issue.Contains("Conflicting wall")), "Wall conflict was not reported.");
        RestaurantLevelAuthoring.Rebuild(grid, false);
        Require(grid.GeneratedWalls.childCount == 27, "Conflicting definitions created duplicate walls.");
        SetReference(a, "east", null); SetReference(b, "west", null);
        RestaurantLevelAuthoring.Rebuild(grid, false);
    }

    private static void CheckSpacing(RestaurantGrid grid)
    {
        var addresses = RestaurantLevelAuthoring.Tiles(grid).Select(tile => tile.Cell).ToArray();
        var data = new SerializedObject(grid);
        data.FindProperty("cellSize").floatValue = 2.5f;
        data.ApplyModifiedPropertiesWithoutUndo();
        RestaurantLevelAuthoring.Rebuild(grid, false);
        Require(RestaurantLevelAuthoring.Tiles(grid).Select(tile => tile.Cell).SequenceEqual(addresses), "Changing cell size changed tile addresses.");
        CheckScene(grid.gameObject.scene);
        data.Update(); data.FindProperty("cellSize").floatValue = 2; data.ApplyModifiedPropertiesWithoutUndo();
        RestaurantLevelAuthoring.Rebuild(grid, false);
    }

    private static void CheckDuplicateAndSnap(RestaurantGrid grid)
    {
        RestaurantTile source = RestaurantLevelAuthoring.Tiles(grid).First();
        var copy = Object.Instantiate(source.gameObject, grid.transform);
        copy.transform.localPosition = new Vector3(20.21f, 0.2f, 0.19f);
        Undo.ClearAll(); Undo.IncrementCurrentGroup();
        Undo.RegisterCreatedObjectUndo(copy, "Duplicate test tile");
        RestaurantLevelAuthoring.Rebuild(grid, true);
        RestaurantTile duplicate = copy.GetComponent<RestaurantTile>();
        Require(duplicate.Cell == new Vector2Int(10, 0) && copy.transform.localPosition == new Vector3(20, 0, 0), "Duplicated tile did not snap to the grid.");
        Require(source.GeneratedVisuals.parent == source.transform && duplicate.GeneratedVisuals.parent == duplicate.transform, "Duplicating a tile stole its source's scenery.");
        Undo.PerformUndo();
        Require(RestaurantLevelAuthoring.Tiles(grid).Length == 48, "Undo did not remove the duplicated tile.");
        Undo.PerformRedo();
        Require(RestaurantLevelAuthoring.Tiles(grid).Length == 49, "Redo did not restore the duplicated tile.");
        Undo.PerformUndo(); Undo.ClearAll();
        RestaurantLevelAuthoring.Rebuild(grid, false);
    }

    private static void SetReference(Object target, string field, Object value)
    {
        var settings = new SerializedObject(target);
        settings.FindProperty(field).objectReferenceValue = value;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CheckDirectionalCopy(RestaurantGrid grid)
    {
        RestaurantTile source = RestaurantLevelAuthoring.Tiles(grid).First(tile => tile.Equipment != null);
        foreach (Vector2Int direction in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down, new Vector2Int(15, -12) })
        {
            Vector2Int cell = source.Cell + direction;
            RestaurantTile before = RestaurantLevelAuthoring.Tiles(grid).FirstOrDefault(tile => tile.Cell == cell);
            RestaurantFloorDefinition oldFloor = before != null ? before.Floor : null;
            RestaurantObjectDefinition oldEquipment = before != null ? before.Equipment : null;
            int oldCount = RestaurantLevelAuthoring.Tiles(grid).Length;
            Undo.ClearAll();
            RestaurantTile result = RestaurantTileCopy.CopyToCell(source, cell);
            Require(result != source && result.Cell == cell && result.Floor == source.Floor && result.Equipment == source.Equipment,
                "Copy did not reach the chosen cell with the source choices.");
            foreach (RestaurantSide side in Enum.GetValues(typeof(RestaurantSide))) Require(result.Wall(side) == source.Wall(side), "Copy lost a wall choice.");
            Require(result.QuarterTurns == source.QuarterTurns && result.EquipmentOffset == source.EquipmentOffset, "Copy lost equipment orientation/offset.");
            Require(RestaurantLevelAuthoring.Tiles(grid).Count(tile => tile.Cell == cell) == 1, "Copy stacked duplicate tiles.");
            Require(before == null || result == before, "Occupied copy replaced the tile object instead of its choices.");
            Undo.PerformUndo();
            Require(RestaurantLevelAuthoring.Tiles(grid).Length == oldCount, "Copy Undo did not restore tile count.");
            if (before != null) Require(before.Floor == oldFloor && before.Equipment == oldEquipment, "Copy Undo lost the target's previous choices.");
            Undo.PerformRedo();
            Require(RestaurantLevelAuthoring.Tiles(grid).Single(tile => tile.Cell == cell).Equipment == source.Equipment, "Copy Redo lost equipment.");
            Undo.PerformUndo(); Undo.ClearAll();
        }
        Require(RestaurantTileCopy.CopyToCell(source, source.Cell) == source, "Copying a tile onto itself must leave it intact.");
        RestaurantLevelAuthoring.Rebuild(grid, false);
    }

    private static void CheckCameraSizing(RestaurantGrid grid)
    {
        RestaurantCameraRig rig = grid.gameObject.scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<RestaurantCameraRig>()).Single();
        rig.FrameNow();
        Vector3 originalPosition = rig.transform.position;
        RestaurantTile source = RestaurantLevelAuthoring.Tiles(grid).First();
        Undo.ClearAll();
        RestaurantTileCopy.CopyToCell(source, new Vector2Int(20, 15));
        rig.FrameNow();
        Require(Vector3.Distance(rig.transform.position, originalPosition) > 10, "The camera did not fit an expanded room in edit mode.");
        CheckRoomFrame(rig, grid.GetWorldBounds());
        Undo.PerformUndo(); Undo.ClearAll();
        rig.FrameNow();
        Require(Vector3.Distance(rig.transform.position, originalPosition) < 0.001f, "The camera did not return after undoing map expansion.");
        var settings = new SerializedObject(rig);
        float originalMinimum = settings.FindProperty("minimumDistance").floatValue;
        settings.FindProperty("minimumDistance").floatValue = 150;
        settings.ApplyModifiedPropertiesWithoutUndo();
        rig.FrameNow();
        Require(Vector3.Distance(grid.GetWorldBounds().center, rig.transform.position) >= 149.99f, "The camera ignored Minimum Distance.");
        settings.Update(); settings.FindProperty("minimumDistance").floatValue = originalMinimum; settings.ApplyModifiedPropertiesWithoutUndo();
        rig.FrameNow();
    }

    private static void CheckRoomFrame(RestaurantCameraRig rig, Bounds bounds)
    {
        var lens = rig.GetComponent<CinemachineCamera>().Lens;
        var settings = new SerializedObject(rig);
        var camera = (Camera)settings.FindProperty("outputCamera").objectReferenceValue;
        camera.transform.SetPositionAndRotation(rig.transform.position, rig.transform.rotation);
        camera.fieldOfView = lens.FieldOfView;
        for (int index = 0; index < 8; index++)
        {
            Vector3 point = bounds.center + Vector3.Scale(bounds.extents, new Vector3(
                (index & 1) == 0 ? -1 : 1, (index & 2) == 0 ? -1 : 1, (index & 4) == 0 ? -1 : 1));
            Vector3 viewport = camera.WorldToViewportPoint(point);
            Require(viewport.z > 0 && viewport.x >= 0 && viewport.x <= 1 && viewport.y >= 0 && viewport.y <= 1, "Expanded map leaves the camera frame.");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
