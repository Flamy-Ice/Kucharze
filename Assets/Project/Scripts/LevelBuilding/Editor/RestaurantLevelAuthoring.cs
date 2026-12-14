#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Updates saved scenery only when a room's authoring choices change.
[InitializeOnLoad]
public static class RestaurantLevelAuthoring
{
    private static double nextUpdate;
    private static bool rebuilding;
    private static int pendingUndoGroup = -1;
    public static event Action<RestaurantGrid, bool> SceneryRebuilt;

    static RestaurantLevelAuthoring()
    {
        EditorApplication.update += Update;
        EditorSceneManager.sceneSaving += BeforeSave;
        Undo.postprocessModifications += RememberAuthoringAction;
        Undo.undoRedoPerformed += () => pendingUndoGroup = -1;
    }

    private static UndoPropertyModification[] RememberAuthoringAction(UndoPropertyModification[] changes)
    {
        if (rebuilding || Application.isPlaying) return changes;
        if (changes.Any(change => change.currentValue.target is RestaurantTile || change.currentValue.target is RestaurantGrid
            || change.currentValue.target is Transform item && item != null && item.GetComponent<RestaurantTile>() != null))
            pendingUndoGroup = pendingUndoGroup < 0 ? Undo.GetCurrentGroup() : Mathf.Min(pendingUndoGroup, Undo.GetCurrentGroup());
        return changes;
    }

    private static IEnumerable<RestaurantGrid> LoadedGrids() => Resources.FindObjectsOfTypeAll<RestaurantGrid>()
        .Where(grid => grid != null && grid.gameObject.scene.IsValid() && grid.gameObject.scene.isLoaded
            && !EditorUtility.IsPersistent(grid) && !EditorSceneManager.IsPreviewScene(grid.gameObject.scene));

    private static void Update()
    {
        if (EditorApplication.timeSinceStartup < nextUpdate || EditorApplication.isCompiling
            || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || rebuilding) return;
        nextUpdate = EditorApplication.timeSinceStartup + 0.15;
        int sourceGroup = pendingUndoGroup < 0 ? Undo.GetCurrentGroup() : pendingUndoGroup;
        bool changed = false;
        foreach (RestaurantGrid grid in LoadedGrids().ToArray())
        {
            if (grid.BakedSignature == Signature(grid)) continue;
            Rebuild(grid, true);
            changed = true;
        }
        // Snapping and its preview belong to the designer's original move or duplicate action.
        if (changed) Undo.CollapseUndoOperations(sourceGroup);
        pendingUndoGroup = -1;
    }

    private static void BeforeSave(Scene scene, string path)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || rebuilding) return;
        foreach (RestaurantGrid grid in LoadedGrids().Where(grid => grid.gameObject.scene == scene).ToArray())
            if (grid.BakedSignature != Signature(grid)) Rebuild(grid, true);
    }

    public static RestaurantTile[] Tiles(RestaurantGrid grid) => grid.GetComponentsInChildren<RestaurantTile>(true)
        .Where(tile => tile.Grid == grid).ToArray();

    private static void AppendAsset(StringBuilder text, Object asset)
    {
        string path = AssetDatabase.GetAssetPath(asset);
        text.Append('|').Append(AssetDatabase.AssetPathToGUID(path));
        if (!string.IsNullOrEmpty(path)) text.Append(AssetDatabase.GetAssetDependencyHash(path));
    }

    public static string Signature(RestaurantGrid grid)
    {
        var text = new StringBuilder("restaurant-v2|");
        text.Append(grid.CellSize.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        text.Append('|').Append(grid.GeneratedWalls != null ? grid.GeneratedWalls.childCount : -1);
        foreach (RestaurantTile tile in Tiles(grid))
        {
            text.Append('|').Append(tile.transform.localPosition.ToString("F5"));
            text.Append(tile.Cell);
            text.Append(tile.transform.localRotation.ToString("F5")).Append(tile.transform.localScale.ToString("F5"));
            text.Append(tile.transform.parent == grid.transform).Append(tile.QuarterTurns).Append(tile.EquipmentOffset.ToString("F5"));
            text.Append(tile.GeneratedVisuals != null ? tile.GeneratedVisuals.childCount : -1);
            AppendAsset(text, tile.Floor);
            AppendAsset(text, tile.Equipment);
            foreach (RestaurantSide side in Enum.GetValues(typeof(RestaurantSide))) AppendAsset(text, tile.Wall(side));
        }
        return Hash128.Compute(text.ToString()).ToString();
    }

    public static List<string> Validate(RestaurantGrid grid)
    {
        var issues = new List<string>();
        var cells = new HashSet<Vector2Int>();
        var edges = new Dictionary<RestaurantEdge, RestaurantWallDefinition>();
        int guestCanopies = 0, guestEntrances = 0;
        var tiles = Tiles(grid);
        foreach (RestaurantTile tile in tiles)
        {
            Vector2Int cell = AuthoringCell(grid, tile);
            if (!cells.Add(cell)) issues.Add($"Two tiles occupy cell {cell}. Move or remove the duplicate tile.");
            var marker = tile.Equipment != null && tile.Equipment.Prefab != null
                ? tile.Equipment.Prefab.GetComponent<RestaurantGuestRouteTile>() : null;
            bool canopy = marker != null && marker.ConcealedOrigin;
            if (canopy)
            {
                guestCanopies++;
                var next = marker.CoveredNeighbor(tile);
                if (!tiles.Any(other => other.Cell == next && other.Floor != null && other.Equipment == null))
                    issues.Add($"{tile.name}: Guest Canopy requires an adjacent floor tile without equipment at {next}.");
            }
            else if (marker != null) guestEntrances++;
            if (tile.Floor != null && tile.Floor.Prefab != null) ValidateFloor(tile.Floor, issues);
            else issues.Add($"{tile.name}: assign a floor definition with a prefab.");
            if (tile.Equipment != null && tile.Equipment.Prefab == null) issues.Add($"{tile.name}: equipment definition has no prefab.");
            foreach (RestaurantSide side in Enum.GetValues(typeof(RestaurantSide)))
            {
                RestaurantWallDefinition definition = tile.Wall(side);
                if (definition == null) continue;
                if (definition.Prefab == null) issues.Add($"{tile.name}: {side} wall definition has no prefab.");
                var edge = new RestaurantEdge(cell, side);
                if (edges.TryGetValue(edge, out RestaurantWallDefinition existing) && existing != definition)
                    issues.Add($"Conflicting wall definitions at {edge}. The first tile in the hierarchy wins.");
                else edges[edge] = definition;
            }
        }
        if (guestCanopies + guestEntrances > 0 && (guestCanopies != 1 || guestEntrances != 1))
            issues.Add("Assign one Guest Canopy and one Guest Entrance to the restaurant grid.");
        if (grid.transform.rotation != Quaternion.identity || grid.transform.lossyScale != Vector3.one)
            issues.Add("Keep the grid world rotation at zero and scale at one for world-XZ authoring.");
        return issues.Distinct().ToList();
    }

    private static void ValidateFloor(RestaurantFloorDefinition floor, List<string> issues)
    {
        Renderer[] renderers = floor.Prefab.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { issues.Add($"{floor.name}: floor prefab has no visible surface."); return; }
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer item in renderers.Skip(1)) bounds.Encapsulate(item.bounds);
        if (Mathf.Abs(bounds.size.x - floor.AuthoredCellSize) > 0.001f
            || Mathf.Abs(bounds.size.z - floor.AuthoredCellSize) > 0.001f
            || Mathf.Abs(bounds.center.x) > 0.001f || Mathf.Abs(bounds.center.z) > 0.001f)
            issues.Add($"{floor.name}: center the floor on X/Z and match its width/depth to Authored Cell Size to avoid gaps.");
    }

    public static void Rebuild(RestaurantGrid grid, bool recordUndo)
    {
        if (grid == null || Application.isPlaying || rebuilding) return;
        rebuilding = true;
        int group = Undo.GetCurrentGroup();
        try
        {
            if (recordUndo) { Undo.SetCurrentGroupName("Update restaurant scenery"); Undo.RegisterCompleteObjectUndo(grid, "Update restaurant scenery"); }
            var cells = new HashSet<Vector2Int>();
            var walls = new Dictionary<RestaurantEdge, RestaurantWallDefinition>();
            foreach (RestaurantTile tile in Tiles(grid))
            {
                if (recordUndo) { Undo.RegisterCompleteObjectUndo(tile, "Update tile"); Undo.RecordObject(tile.transform, "Snap tile"); }
                Vector2Int cell = AuthoringCell(grid, tile);
                if (tile.transform.parent != grid.transform)
                {
                    if (recordUndo) Undo.SetTransformParent(tile.transform, grid.transform, "Place tile in grid");
                    else tile.transform.SetParent(grid.transform, true);
                }
                tile.transform.localPosition = grid.CellToLocal(cell);
                tile.transform.localRotation = Quaternion.identity;
                tile.transform.localScale = Vector3.one;
                tile.CommitCell(cell);
                if (recordUndo) Undo.FlushUndoRecordObjects();
                if (tile.GeneratedVisuals == null) tile.GeneratedVisuals = CreateRoot("Generated Tile Scenery", tile.transform, recordUndo);
                RemoveOtherSlots(tile.GeneratedVisuals, new HashSet<string> { "Floor", "Equipment" }, recordUndo);
                bool unique = cells.Add(cell);
                Transform floor = EnsurePrefab(tile.GeneratedVisuals, "Floor", unique && tile.Floor != null ? tile.Floor.Prefab : null, recordUndo);
                if (floor != null)
                {
                    Place(floor, Vector3.zero, Quaternion.identity,
                        tile.Floor.Prefab.transform.localScale * (grid.CellSize / tile.Floor.AuthoredCellSize), recordUndo);
                }
                Transform equipment = EnsurePrefab(tile.GeneratedVisuals, "Equipment", unique && tile.Equipment != null ? tile.Equipment.Prefab : null, recordUndo);
                if (equipment != null)
                {
                    Place(equipment, tile.EquipmentOffset, Quaternion.Euler(0, tile.QuarterTurns * 90, 0),
                        tile.Equipment.Prefab.transform.localScale * (equipment.TryGetComponent<RestaurantGuestRouteTile>(out var marker)
                            && marker.FootprintLength == 2 ? grid.CellSize / 2f : 1f), recordUndo);
                }
                if (!unique) continue;
                foreach (RestaurantSide side in Enum.GetValues(typeof(RestaurantSide)))
                {
                    RestaurantWallDefinition definition = tile.Wall(side);
                    var edge = new RestaurantEdge(cell, side);
                    if (definition != null && definition.Prefab != null && !walls.ContainsKey(edge)) walls.Add(edge, definition);
                }
                EditorUtility.SetDirty(tile);
            }
            if (grid.GeneratedWalls == null) grid.GeneratedWalls = CreateRoot("Generated Shared Walls", grid.transform, recordUndo);
            RemoveOtherSlots(grid.GeneratedWalls, walls.Keys.Select(edge => "Wall_" + edge).ToHashSet(), recordUndo);
            foreach (var pair in walls)
            {
                Transform wall = EnsurePrefab(grid.GeneratedWalls, "Wall_" + pair.Key, pair.Value.Prefab, recordUndo);
                Vector3 scale = pair.Value.Prefab.transform.localScale;
                scale.x *= grid.CellSize / pair.Value.AuthoredLength;
                Place(wall, pair.Key.Center(grid.CellSize), Quaternion.Euler(0, pair.Key.AlongZ ? 90 : 0, 0), scale, recordUndo);
                RestaurantWallCollisionAuthoring.Apply(wall, grid.CellSize, recordUndo);
            }
            SceneryRebuilt?.Invoke(grid, recordUndo);
            grid.BakedSignature = Signature(grid);
            EditorUtility.SetDirty(grid);
            EditorSceneManager.MarkSceneDirty(grid.gameObject.scene);
            SceneView.RepaintAll();
        }
        finally
        {
            if (recordUndo) { Undo.FlushUndoRecordObjects(); Undo.CollapseUndoOperations(group); }
            rebuilding = false;
        }
    }

    private static Transform EnsurePrefab(Transform parent, string slot, GameObject prefab, bool undo)
    {
        Transform current = parent.Find(slot);
        if (current != null && (prefab == null || PrefabUtility.GetCorrespondingObjectFromSource(current.gameObject) != prefab))
        {
            Destroy(current, undo);
            current = null;
        }
        if (current == null && prefab != null)
        {
            current = Spawn(prefab, parent, undo);
            current.name = slot;
            PrefabUtility.RecordPrefabInstancePropertyModifications(current.gameObject);
        }
        return current;
    }

    private static void Place(Transform item, Vector3 position, Quaternion rotation, Vector3 scale, bool undo)
    {
        if (item.localPosition == position && item.localRotation == rotation && item.localScale == scale) return;
        if (undo) Undo.RecordObject(item, "Arrange scenery");
        item.SetLocalPositionAndRotation(position, rotation);
        item.localScale = scale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }

    private static void RemoveOtherSlots(Transform root, HashSet<string> names, bool undo)
    {
        foreach (Transform child in root.Cast<Transform>().ToArray())
            if (!names.Contains(child.name)) Destroy(child, undo);
    }

    private static Vector2Int AuthoringCell(RestaurantGrid grid, RestaurantTile tile)
    {
        // A spacing change keeps cell addresses; dragging a tile chooses a new address.
        return tile.transform.parent == grid.transform && tile.transform.localPosition == tile.BakedLocalPosition
            ? tile.Cell : grid.LocalToCell(grid.transform.InverseTransformPoint(tile.transform.position));
    }

    private static Transform CreateRoot(string name, Transform parent, bool undo)
    {
        var root = new GameObject(name);
        if (undo)
        {
            Undo.RegisterCreatedObjectUndo(root, "Create scenery");
            Undo.SetTransformParent(root.transform, parent, "Parent scenery");
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
        }
        else root.transform.SetParent(parent, false);
        return root.transform;
    }

    private static Transform Spawn(GameObject prefab, Transform parent, bool undo)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
        if (undo)
        {
            Undo.RegisterCreatedObjectUndo(instance, "Create scenery prefab");
            Undo.SetTransformParent(instance.transform, parent, "Parent scenery prefab");
        }
        else instance.transform.SetParent(parent, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        return instance.transform;
    }

    private static void Destroy(Transform root, bool undo)
    {
        if (root == null) return;
        if (undo) Undo.DestroyObjectImmediate(root.gameObject);
        else Object.DestroyImmediate(root.gameObject);
    }
}
#endif
