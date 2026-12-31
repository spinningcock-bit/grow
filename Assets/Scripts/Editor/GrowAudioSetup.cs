using Grow.Audio;
using UnityEditor;
using UnityEngine;

namespace Grow.Editor
{
    public static class GrowAudioSetup
    {
        const string AudioFolder = "Assets/Resources/Audio";

        [MenuItem("Grow/Wire Audio Clips")]
        public static void WireAudioClips()
        {
            GrowAudioDirector director = Object.FindFirstObjectByType<GrowAudioDirector>();
            if (director == null)
            {
                Debug.LogWarning("Grow: No GrowAudioDirector found in scene.");
                return;
            }

            SerializedObject so = new SerializedObject(director);
            Assign(so, "digClip", "dig");
            Assign(so, "rustleClip", "rustle");
            Assign(so, "thunderClip", "thunder");
            Assign(so, "rainLoopClip", "rain_loop");
            Assign(so, "birdChirpClip", "bird_chirp");
            Assign(so, "labMusicClip", "lab_music");
            Assign(so, "gardenMusicClip", "garden_music");
            Assign(so, "nutrientCollectClip", "nutrient_collect");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(director);
            Debug.Log("[Grow] Audio clips wired on GrowAudioDirector.");
        }

        static void Assign(SerializedObject so, string propertyName, string clipName)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning($"Grow: GrowAudioDirector is missing field '{propertyName}'.");
                return;
            }

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{clipName}.wav");
            if (clip == null)
            {
                Debug.LogWarning($"Grow: Audio clip not found at {AudioFolder}/{clipName}.wav");
                return;
            }

            property.objectReferenceValue = clip;
        }
    }
}