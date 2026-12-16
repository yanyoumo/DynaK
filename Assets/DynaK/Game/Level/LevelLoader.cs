using System.IO;
using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Loads levels from ScriptableObjects or JSON into a baked <see cref="BuiltLevel"/>.
    /// Baking is deterministic: the same <see cref="LevelSpec"/> always yields the same collision-grid hash.
    /// </summary>
    public static class LevelLoader
    {
        public static BuiltLevel FromAsset(LevelData data)
        {
            if (data == null) throw new System.ArgumentNullException("data");
            return data.Build();
        }

        public static BuiltLevel FromJson(string json)
        {
            return LevelSpecJson.Parse(json).Build();
        }

        public static BuiltLevel FromJsonFile(string path)
        {
            return FromJson(File.ReadAllText(path));
        }

        /// <summary>
        /// Loads a TextAsset (e.g. a .json under Resources or a scene reference) and bakes it.
        /// </summary>
        public static BuiltLevel FromTextAsset(TextAsset asset)
        {
            if (asset == null) throw new System.ArgumentNullException("asset");
            return FromJson(asset.text);
        }

        public static string ToJson(LevelData data, bool pretty = true)
        {
            if (data == null) throw new System.ArgumentNullException("data");
            return data.ToJson(pretty);
        }

        public static void WriteJsonFile(LevelData data, string path, bool pretty = true)
        {
            File.WriteAllText(path, ToJson(data, pretty));
        }
    }
}
