using System.IO;
using UnityEditor;
using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game.Editor
{
    [CustomEditor(typeof(LevelData))]
    public sealed class LevelDataEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            LevelData level = (LevelData)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("JSON", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Export JSON…"))
                {
                    string path = EditorUtility.SaveFilePanel("Export Level JSON", Application.dataPath, level.Id ?? "level", "json");
                    if (!string.IsNullOrEmpty(path))
                    {
                        File.WriteAllText(path, level.ToJson(pretty: true));
                        AssetDatabase.Refresh();
                        EditorUtility.DisplayDialog("DynaK", "Wrote " + path, "OK");
                    }
                }

                if (GUILayout.Button("Import JSON…"))
                {
                    string path = EditorUtility.OpenFilePanel("Import Level JSON", Application.dataPath, "json");
                    if (!string.IsNullOrEmpty(path))
                    {
                        Undo.RecordObject(level, "Import Level JSON");
                        level.ApplyJson(File.ReadAllText(path));
                        EditorUtility.SetDirty(level);
                        EditorUtility.DisplayDialog("DynaK", "Imported " + Path.GetFileName(path), "OK");
                    }
                }
            }

            if (GUILayout.Button("Log bake hash"))
            {
                BuiltLevel built = level.Build();
                Debug.Log(
                    "Level '" + level.Id + "' grid hash=0x" + built.Level.Grid.Hash().ToString("x16")
                    + " walls=" + built.Level.Grid.WallCount
                    + " blocked=" + built.Level.Grid.BlockedCount
                    + " cellSize=" + built.Level.Params.CellSize);
            }
        }
    }
}
