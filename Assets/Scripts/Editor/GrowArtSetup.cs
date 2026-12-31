using System.Diagnostics;
using System.IO;
using Grow.Core;
using UnityEditor;
using UnityEngine;

namespace Grow.Editor
{
    public static class GrowArtSetup
    {
        const string ScriptRelativePath = "Assets/Art/BlenderScripts/generate_grow_assets.py";

        [MenuItem("Grow/Generate Blender Art (automatic)")]
        public static void GenerateBlenderArt()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string scriptPath = Path.Combine(projectRoot, ScriptRelativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(scriptPath))
            {
                EditorUtility.DisplayDialog(
                    "Grow Art",
                    $"Script not found:\n{scriptPath}",
                    "OK");
                return;
            }

            string blenderExe = FindBlenderExecutable();
            if (string.IsNullOrEmpty(blenderExe))
            {
                EditorUtility.DisplayDialog(
                    "Grow Art",
                    "Blender not found. Install from blender.org, then try again.",
                    "OK");
                return;
            }

            string outputDir = Path.Combine(Application.dataPath, "Resources", "GrowArt");
            Directory.CreateDirectory(outputDir);

            var startInfo = new ProcessStartInfo
            {
                FileName = blenderExe,
                Arguments = $"--background --python \"{scriptPath}\"",
                WorkingDirectory = projectRoot,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using Process process = Process.Start(startInfo);
            process?.WaitForExit();
            AssetDatabase.Refresh();
            GrowArtLibrary.Reload();

            bool hasLeaf = Resources.Load<GameObject>("GrowArt/Leaf") != null;
            bool hasGround = Resources.Load<GameObject>("GrowArt/Ground") != null;
            string message = hasLeaf
                ? "Plant models generated!\n\nLeaf, RootSegment, Seed, Nutrient, and Ground are in Assets/Resources/GrowArt.\n" +
                  (hasGround ? "Ground texture is in Assets/Resources/GrowTextures.\n\n" : string.Empty) +
                  "Neighborhood props (house, fence, trees) stay as built in Unity.\n" +
                  "Press Play to see them in-game."
                : "Blender ran but models were not found. Check the Console for errors.";

            EditorUtility.DisplayDialog("Grow Art", message, "OK");
            UnityEngine.Debug.Log("[Grow] Blender art generation finished.");
        }

        [MenuItem("Grow/Open Blender Beginner Guide")]
        public static void OpenBeginnerGuide()
        {
            string guidePath = Path.Combine(Application.dataPath, "Art", "BLENDER_BEGINNER_GUIDE.txt");
            if (!File.Exists(guidePath))
            {
                EditorUtility.DisplayDialog("Grow Art", "Guide file missing. Reimport project.", "OK");
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = guidePath,
                UseShellExecute = true,
            });
        }

        static string FindBlenderExecutable()
        {
            string[] patterns =
            {
                @"C:\Program Files\Blender Foundation\Blender*\blender.exe",
                Path.Combine(
                    System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "Blender Foundation", "Blender*", "blender.exe"),
            };

            foreach (string pattern in patterns)
            {
                string dir = Path.GetDirectoryName(pattern);
                string search = Path.GetFileName(pattern);
                if (!Directory.Exists(dir))
                {
                    continue;
                }

                string[] matches = Directory.GetDirectories(dir, "Blender*");
                for (int i = matches.Length - 1; i >= 0; i--)
                {
                    string candidate = Path.Combine(matches[i], "blender.exe");
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }

            return null;
        }
    }
}