#if UNITY_EDITOR
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Gives designers quick tile edits with a saved, undoable scene preview.
[CustomEditor(typeof(RestaurantTile)), CanEditMultipleObjects]
public sealed class RestaurantTileEditor : Editor
{
    private Vector2Int targetCell;
    private void OnEnable() => targetCell = ((RestaurantTile)target).Cell + Vector2Int.right;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.HelpBox("Equipment: None = Empty. Tiles snap to the parent grid. Edit choices here; generated scenery is replaced automatically.", MessageType.Info);
        EditorGUI.BeginChangeCheck();
        DrawPropertiesExcluding(serializedObject, "m_Script");
        bool changed = EditorGUI.EndChangeCheck();
        serializedObject.ApplyModifiedProperties();
        if (changed) RebuildSelected();
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Rotate Left")) Rotate(-1);
                if (GUILayout.Button("Rotate Right")) Rotate(1);
            }
            if (targets.Length == 1) DrawCopyControls((RestaurantTile)target);
        }
        RestaurantGrid grid = ((RestaurantTile)target).Grid;
        if (grid == null) EditorGUILayout.HelpBox("Place this tile under a Restaurant Grid.", MessageType.Warning);
        else foreach (string issue in RestaurantLevelAuthoring.Validate(grid)) EditorGUILayout.HelpBox(issue, MessageType.Warning);
    }

    private void Rotate(int direction)
    {
        foreach (RestaurantTile tile in targets)
        {
            var data = new SerializedObject(tile);
            data.FindProperty("quarterTurns").intValue = (tile.QuarterTurns + direction + 4) % 4;
            data.ApplyModifiedProperties();
        }
        RebuildSelected();
    }

    private void RebuildSelected()
    {
        if (Application.isPlaying) return;
        foreach (RestaurantGrid grid in targets.Cast<RestaurantTile>().Select(tile => tile.Grid).Where(grid => grid != null).Distinct())
            RestaurantLevelAuthoring.Rebuild(grid, true);
    }

    private void DrawCopyControls(RestaurantTile source)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Copy Tile", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Choose a neighbor or enter any target cell. An occupied cell receives this tile's floor, equipment and walls. Undo restores its previous choices.", MessageType.Info);
        using (new EditorGUI.DisabledScope(source.Grid == null))
        {
            if (GUILayout.Button("Up (+Z)")) Copy(source, source.Cell + Vector2Int.up);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Left (-X)")) Copy(source, source.Cell + Vector2Int.left);
                if (GUILayout.Button("Right (+X)")) Copy(source, source.Cell + Vector2Int.right);
            }
            if (GUILayout.Button("Down (-Z)")) Copy(source, source.Cell + Vector2Int.down);
            targetCell = EditorGUILayout.Vector2IntField("Target Cell (X, Z)", targetCell);
            if (GUILayout.Button("Copy to Target Cell")) Copy(source, targetCell);
        }
    }

    private static void Copy(RestaurantTile source, Vector2Int cell)
    {
        RestaurantTile result = RestaurantTileCopy.CopyToCell(source, cell);
        if (result != null) Selection.activeGameObject = result.gameObject;
    }
}
#endif
