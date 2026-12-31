using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Intentionally global (no namespace) so the menu always registers when editor scripts compile.
public static class GrowBuildCheckMenu
{
    [MenuItem("Grow/Hello Compile Works", false, 0)]
    public static void Hello()
    {
        EditorUtility.DisplayDialog("Grow", "Editor scripts compile. Good.", "OK");
    }

    [MenuItem("Grow/Validate Build Retention", false, 50)]
    public static void ValidateBuildRetention()
    {
        EnsureMaterials();

        var report = new StringBuilder();
        int missing = 0;

        string[] materials =
        {
            "GrowMaterials/Lit",
            "GrowMaterials/Unlit",
            "GrowMaterials/ParticlesUnlit",
            "GrowMaterials/PlantClay",
            "GrowMaterials/RootClay",
            "GrowMaterials/Soil",
            "GrowMaterials/UndergroundSoil",
            "GrowMaterials/NutrientCrystal",
            "GrowMaterials/RootTipGlow",
        };

        foreach (string path in materials)
        {
            Material mat = Resources.Load<Material>(path);
            if (mat == null)
            {
                missing++;
                report.AppendLine("MISSING material: Resources/" + path);
            }
            else if (mat.shader == null || mat.shader.name.Contains("InternalError"))
            {
                missing++;
                report.AppendLine("BAD SHADER: Resources/" + path);
            }
            else
            {
                report.AppendLine("OK material: " + path + " -> " + mat.shader.name);
            }
        }

        string[] audio =
        {
            "Audio/dig", "Audio/rustle", "Audio/thunder", "Audio/rain_loop",
            "Audio/bird_chirp", "Audio/lab_music", "Audio/garden_music", "Audio/nutrient_collect",
        };
        foreach (string path in audio)
        {
            if (Resources.Load<AudioClip>(path) == null)
            {
                missing++;
                report.AppendLine("MISSING audio: Resources/" + path);
            }
            else
            {
                report.AppendLine("OK audio: " + path);
            }
        }

        string[] shaders =
        {
            "Grow/PlantClay", "Grow/RootClay", "Grow/Soil", "Grow/UndergroundSoil",
            "Grow/NutrientCrystal", "Grow/RootTipGlow",
        };
        foreach (string shaderName in shaders)
        {
            if (Shader.Find(shaderName) == null)
            {
                missing++;
                report.AppendLine("MISSING shader: " + shaderName);
            }
            else
            {
                report.AppendLine("OK shader: " + shaderName);
            }
        }

        if (File.Exists("Assets/link.xml"))
        {
            report.AppendLine("OK link.xml present");
        }
        else
        {
            missing++;
            report.AppendLine("MISSING Assets/link.xml");
        }

        string title = missing == 0
            ? "Grow Build Retention - OK"
            : "Grow Build Retention - " + missing + " issue(s)";
        Debug.Log("[Grow] " + title + "\n" + report);
        EditorUtility.DisplayDialog(title, report.ToString(), "OK");
    }

    [MenuItem("Grow/Ensure Build Materials", false, 49)]
    public static void EnsureBuildMaterials()
    {
        EnsureMaterials();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog(
            "Grow",
            "Build materials updated in Resources/GrowMaterials.\nRebuild the player after this.",
            "OK");
    }

    static void EnsureMaterials()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        if (!AssetDatabase.IsValidFolder("Assets/Resources/GrowMaterials"))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "GrowMaterials");
        }

        CreateMat("Lit", "Universal Render Pipeline/Lit");
        CreateMat("Unlit", "Universal Render Pipeline/Unlit");
        CreateMat("ParticlesUnlit", "Universal Render Pipeline/Particles/Unlit");
        CreateMat("PlantClay", "Grow/PlantClay");
        CreateMat("RootClay", "Grow/RootClay");
        CreateMat("Soil", "Grow/Soil");
        CreateMat("UndergroundSoil", "Grow/UndergroundSoil");
        CreateMat("NutrientCrystal", "Grow/NutrientCrystal");
        CreateMat("RootTipGlow", "Grow/RootTipGlow");
    }

    static void CreateMat(string assetName, string shaderName)
    {
        string path = "Assets/Resources/GrowMaterials/" + assetName + ".mat";
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogWarning("[Grow] Shader not found: " + shaderName);
            return;
        }

        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.shader = shader;
            EditorUtility.SetDirty(existing);
            return;
        }

        AssetDatabase.CreateAsset(new Material(shader) { name = assetName }, path);
    }
}

// rebuild 639211926077581919