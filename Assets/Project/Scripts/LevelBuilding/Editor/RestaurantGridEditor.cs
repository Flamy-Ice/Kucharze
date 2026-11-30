#if UNITY_EDITOR
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Draws the room grid and exposes the small set of level-authoring commands.
[CustomEditor(typeof(RestaurantGrid))]
public sealed class RestaurantGridEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();
        var grid = (RestaurantGrid)target;
        if (EditorGUI.EndChangeCheck() && !Application.isPlaying) RestaurantLevelAuthoring.Rebuild(grid, true);
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button("Add Tile at Free Cell"))
            {
                int index = 0;
                var occupied = new System.Collections.Generic.HashSet<Vector2Int>();
                foreach (RestaurantTile tile in RestaurantLevelAuthoring.Tiles(grid)) occupied.Add(tile.Cell);
                while (occupied.Contains(new Vector2Int(index, 0))) index++;
                var item = new GameObject($"Tile_{index}_0");
                item.transform.SetParent(grid.transform, false);
                item.transform.localPosition = grid.CellToLocal(new Vector2Int(index, 0));
                item.AddComponent<RestaurantTile>();
                Undo.RegisterCreatedObjectUndo(item, "Add restaurant tile");
                RestaurantLevelAuthoring.Rebuild(grid, true);
                Selection.activeGameObject = item;
            }
            if (GUILayout.Button("Rebuild Saved Scenery")) RestaurantLevelAuthoring.Rebuild(grid, true);
        }
        foreach (string issue in RestaurantLevelAuthoring.Validate(grid)) EditorGUILayout.HelpBox(issue, MessageType.Warning);
    }

    private void OnSceneGUI()
    {
        var grid = (RestaurantGrid)target;
        Handles.color = new Color(0.4f, 0.85f, 0.8f, 0.6f);
        foreach (RestaurantTile tile in RestaurantLevelAuthoring.Tiles(grid))
        {
            Vector3 center = grid.CellToLocal(tile.Cell) + Vector3.up * 0.015f;
            float half = grid.CellSize / 2;
            Vector3[] corners = { new Vector3(-half, 0, -half), new Vector3(-half, 0, half),
                new Vector3(half, 0, half), new Vector3(half, 0, -half), new Vector3(-half, 0, -half) };
            for (int index = 0; index < corners.Length; index++) corners[index] = grid.transform.TransformPoint(center + corners[index]);
            Handles.DrawAAPolyLine(corners);
        }
    }
}
#endif
