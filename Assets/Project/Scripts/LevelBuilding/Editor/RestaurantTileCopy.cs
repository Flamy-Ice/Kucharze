#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Copies tile choices to a chosen cell, reusing an occupied tile instead of stacking floors.
public static class RestaurantTileCopy
{
    private static readonly string[] choiceFields =
    {
        "floor", "equipment", "quarterTurns", "equipmentOffset", "north", "east", "south", "west"
    };

    public static RestaurantTile CopyToCell(RestaurantTile source, Vector2Int cell)
    {
        if (source == null || source.Grid == null || Application.isPlaying) return null;
        RestaurantGrid grid = source.Grid;
        RestaurantTile[] occupants = RestaurantLevelAuthoring.Tiles(grid).Where(tile => tile.Cell == cell).ToArray();
        if (occupants.Length > 1) throw new InvalidOperationException("Resolve duplicate tiles in the target cell before copying.");
        RestaurantTile destination = occupants.FirstOrDefault();
        if (destination == source) return source;
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        if (destination == null)
        {
            var copy = Object.Instantiate(source.gameObject, grid.transform);
            copy.name = $"Tile_{cell.x}_{cell.y}";
            copy.transform.localPosition = grid.CellToLocal(cell);
            destination = copy.GetComponent<RestaurantTile>();
            destination.CommitCell(cell);
            Undo.RegisterCreatedObjectUndo(copy, "Copy restaurant tile");
        }
        else
        {
            // Only authored choices are replaced; the target keeps its address and custom children.
            var sourceSettings = new SerializedObject(source);
            var destinationSettings = new SerializedObject(destination);
            foreach (string field in choiceFields) destinationSettings.CopyFromSerializedProperty(sourceSettings.FindProperty(field));
            destinationSettings.ApplyModifiedProperties();
        }
        RestaurantLevelAuthoring.Rebuild(grid, true);
        Undo.SetCurrentGroupName("Copy restaurant tile");
        Undo.CollapseUndoOperations(group);
        return destination;
    }
}
#endif
