using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Blueprinter;

namespace Blueprinter.Tools
{
    public static class DumpScriptGuids
    {
        public static void Dump()
        {
            var sb = new StringBuilder();
            sb.AppendLine("TypeName,Guid,FileId,Assembly");
            foreach (var info in RuntimeScriptInfo.GetAll())
            {
                sb.AppendLine($"{info.FullTypeName},{info.Guid},{info.FileId},{info.AssemblyName}");
            }
            var targetPath = Path.Combine(Application.dataPath, "script_guids.csv");
            File.WriteAllText(targetPath, sb.ToString(), Encoding.UTF8);
            Debug.Log($"[DumpScriptGuids] Successfully dumped script GUIDs to {targetPath}");
        }

        [InitializeOnLoadMethod]
        private static void AutoBuildOnRequest()
        {
            EditorApplication.update -= CheckBuildRequest;
            EditorApplication.update += CheckBuildRequest;
            CheckBuildRequest();
        }

        private static void CheckBuildRequest()
        {
            var trigger = Path.Combine(Directory.GetCurrentDirectory(), "build_requested.txt");
            if (File.Exists(trigger))
            {
                try { File.Delete(trigger); } catch { }
                BuildShuttleMod();
            }
        }

        [MenuItem("Blueprinter/Build Type-12 Shuttle Mod Now", false, 1)]
        public static void BuildShuttleModMenu()
        {
            BuildShuttleMod();
        }

        public static void BuildShuttleMod()
        {
            Debug.Log("[BuildShuttleMod] Starting build of Type12Shuttle...");
            var modName = "Type12Shuttle";
            var info = ModInfo.Load(modName);
            var displayName = string.IsNullOrWhiteSpace(info.displayName) ? "Type-12 Tactical Shuttle" : info.displayName;
            var version = string.IsNullOrWhiteSpace(info.version) ? "0.1.12" : info.version;
            var outputFolder = @"C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\Type-12";
            
            ModBuilder.Build(modName, displayName, version, outputFolder);
            Debug.Log("[BuildShuttleMod] Finished build of Type12Shuttle!");
        }
    }
}
