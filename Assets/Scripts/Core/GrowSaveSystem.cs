using System;
using System.Collections.Generic;
using System.IO;
using Grow.Plant;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Grow.Core
{
    [Serializable]
    public class GrowSaveData
    {
        public float sunlight;
        public float water;
        public float nutrients;
        public float plantX;
        public float plantY;
        public float plantZ;
        public bool runStarted;
        public string speciesId;
    }

    [Serializable]
    public class GrowSaveSlotEntry
    {
        public string id;
        public string displayName;
        public string savedAtUtc;
        public GrowSaveData data;
    }

    [Serializable]
    class GrowSaveLibrary
    {
        public GrowSaveSlotEntry[] slots = Array.Empty<GrowSaveSlotEntry>();
    }

    public static class GrowSaveSystem
    {
        const string LibraryFileName = "grow_save_library.json";
        const string PlayerPrefsLibraryKeyV3 = "Grow_SaveLibrary_v3";
        const string PlayerPrefsLibraryKeyV2 = "Grow_SaveLibrary_v2";
        const string PlayerPrefsLegacySaveKey = "Grow_Save_v1";

        static GrowSaveData pendingLoad;
        static string pendingSlotId;
        static bool autoResumeAfterSceneLoad;
        static string saveFilePath;

        public static bool HasSave => HasAnySave;
        public static bool HasAnySave => GetOrderedSlots().Count > 0;
        public static bool HasPendingLoad => pendingLoad != null;
        public static bool ShouldAutoResume => autoResumeAfterSceneLoad;

        public static string SaveFilePath
        {
            get
            {
                if (string.IsNullOrEmpty(saveFilePath))
                {
                    saveFilePath = Path.Combine(Application.persistentDataPath, LibraryFileName);
                }

                return saveFilePath;
            }
        }

        public static IReadOnlyList<GrowSaveSlotEntry> GetOrderedSlots()
        {
            GrowSaveSlotEntry[] slots = LoadLibrary().slots ?? Array.Empty<GrowSaveSlotEntry>();
            var ordered = new List<GrowSaveSlotEntry>(slots.Length);
            for (int i = 0; i < slots.Length; i++)
            {
                GrowSaveSlotEntry slot = slots[i];
                if (slot != null && slot.data != null)
                {
                    ordered.Add(slot);
                }
            }

            ordered.Sort((a, b) => string.Compare(b.savedAtUtc, a.savedAtUtc, StringComparison.Ordinal));
            return ordered;
        }

        public static void QueueContinueLoad()
        {
            IReadOnlyList<GrowSaveSlotEntry> slots = GetOrderedSlots();
            if (slots.Count > 0)
            {
                QueueLoadSlot(slots[0].id);
            }
        }

        public static void QueueLoadSlot(string slotId)
        {
            GrowSaveSlotEntry entry = FindSlotById(slotId);
            pendingLoad = entry?.data;
            pendingSlotId = slotId;
        }

        public static GrowSaveData ConsumePendingLoad()
        {
            GrowSaveData data = pendingLoad;
            pendingLoad = null;
            pendingSlotId = null;
            return data;
        }

        public static bool SaveNamed(string displayName)
        {
            GrowSaveData data = CaptureCurrentState();
            if (data == null)
            {
                Debug.LogWarning("GrowSaveSystem: Save failed — could not capture current game state.");
                return false;
            }

            string name = NormalizeSaveName(displayName);
            GrowSaveLibrary library = LoadLibrary();
            var slots = new List<GrowSaveSlotEntry>(library.slots ?? Array.Empty<GrowSaveSlotEntry>());
            GrowSaveSlotEntry existing = FindSlotByName(slots, name);
            string timestamp = DateTime.UtcNow.ToString("o");

            if (existing != null)
            {
                existing.data = data;
                existing.savedAtUtc = timestamp;
            }
            else
            {
                slots.Add(new GrowSaveSlotEntry
                {
                    id = Guid.NewGuid().ToString("N"),
                    displayName = name,
                    savedAtUtc = timestamp,
                    data = data
                });
            }

            library.slots = slots.ToArray();
            WriteLibrary(library);
            Debug.Log($"GrowSaveSystem: Saved \"{name}\" to {SaveFilePath} ({slots.Count} slot(s)).");
            return true;
        }

        public static void SaveCurrentRun()
        {
            SaveNamed("Quick Save");
        }

        public static GrowSaveData LoadSave()
        {
            IReadOnlyList<GrowSaveSlotEntry> slots = GetOrderedSlots();
            return slots.Count > 0 ? slots[0].data : null;
        }

        public static void DeleteSlot(string slotId)
        {
            if (string.IsNullOrEmpty(slotId))
            {
                return;
            }

            GrowSaveLibrary library = LoadLibrary();
            var slots = new List<GrowSaveSlotEntry>(library.slots ?? Array.Empty<GrowSaveSlotEntry>());
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                if (slots[i].id == slotId)
                {
                    slots.RemoveAt(i);
                    break;
                }
            }

            library.slots = slots.ToArray();
            WriteLibrary(library);
        }

        public static void DeleteSave()
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
            }

            PlayerPrefs.DeleteKey(PlayerPrefsLibraryKeyV3);
            PlayerPrefs.DeleteKey(PlayerPrefsLibraryKeyV2);
            PlayerPrefs.DeleteKey(PlayerPrefsLegacySaveKey);
            PlayerPrefs.Save();
        }

        public static void ApplyLoadedResources(GrowSaveData data)
        {
            if (data == null)
            {
                return;
            }

            GrowthResourceManager resources = GrowthResourceManager.Instance;
            if (resources == null)
            {
                resources = UnityEngine.Object.FindFirstObjectByType<GrowthResourceManager>(FindObjectsInactive.Include);
            }

            if (resources == null)
            {
                return;
            }

            resources.RestoreLevels(data.sunlight, data.water, data.nutrients);
        }

        public static void ClearAutoResume()
        {
            autoResumeAfterSceneLoad = false;
        }

        public static void RequestLoadAndReloadScene(string slotId)
        {
            QueueLoadSlot(slotId);
            autoResumeAfterSceneLoad = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static void RequestReturnToTitle()
        {
            pendingLoad = null;
            pendingSlotId = null;
            autoResumeAfterSceneLoad = false;
            SpeciesSession.Clear();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static string FormatSavedAt(string savedAtUtc)
        {
            if (string.IsNullOrEmpty(savedAtUtc))
            {
                return "Unknown date";
            }

            if (DateTime.TryParse(savedAtUtc, out DateTime utc))
            {
                return utc.ToLocalTime().ToString("MMM d, yyyy  h:mm tt");
            }

            return savedAtUtc;
        }

        public static string SuggestSaveName()
        {
            // When continuing the same run, keep the existing slot name.
            if (!string.IsNullOrEmpty(pendingSlotId))
            {
                GrowSaveSlotEntry entry = FindSlotById(pendingSlotId);
                if (entry != null && !string.IsNullOrWhiteSpace(entry.displayName))
                {
                    return entry.displayName;
                }
            }

            return SuggestFreshSaveName();
        }

        /// <summary>New save suggestion that won't copy another player's name.</summary>
        public static string SuggestFreshSaveName()
        {
            return $"Garden {DateTime.Now:MMM d h:mm tt}";
        }

        static GrowSaveLibrary LoadLibrary()
        {
            MigrateLegacySavesIfNeeded();

            if (!File.Exists(SaveFilePath))
            {
                return new GrowSaveLibrary();
            }

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new GrowSaveLibrary();
                }

                GrowSaveLibrary library = JsonUtility.FromJson<GrowSaveLibrary>(json);
                if (library == null || library.slots == null)
                {
                    Debug.LogWarning($"GrowSaveSystem: Save file at {SaveFilePath} could not be parsed.");
                    return new GrowSaveLibrary();
                }

                return library;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"GrowSaveSystem: Failed reading {SaveFilePath}: {exception.Message}");
                return new GrowSaveLibrary();
            }
        }

        static void WriteLibrary(GrowSaveLibrary library)
        {
            try
            {
                string directory = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonUtility.ToJson(library, prettyPrint: true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception exception)
            {
                Debug.LogError($"GrowSaveSystem: Failed writing {SaveFilePath}: {exception.Message}");
            }
        }

        static void MigrateLegacySavesIfNeeded()
        {
            if (File.Exists(SaveFilePath))
            {
                return;
            }

            GrowSaveLibrary migrated = TryLoadPlayerPrefsLibrary(PlayerPrefsLibraryKeyV3);
            if (migrated == null)
            {
                migrated = TryLoadPlayerPrefsLibrary(PlayerPrefsLibraryKeyV2);
            }

            if (migrated == null && PlayerPrefs.HasKey(PlayerPrefsLegacySaveKey))
            {
                string json = PlayerPrefs.GetString(PlayerPrefsLegacySaveKey);
                GrowSaveData legacy = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<GrowSaveData>(json);
                if (legacy != null)
                {
                    migrated = new GrowSaveLibrary
                    {
                        slots = new[]
                        {
                            new GrowSaveSlotEntry
                            {
                                id = Guid.NewGuid().ToString("N"),
                                displayName = "Continued Run",
                                savedAtUtc = DateTime.UtcNow.ToString("o"),
                                data = legacy
                            }
                        }
                    };
                }
            }

            if (migrated != null && migrated.slots != null && migrated.slots.Length > 0)
            {
                WriteLibrary(migrated);
                Debug.Log($"GrowSaveSystem: Migrated legacy save data to {SaveFilePath}.");
            }

            PlayerPrefs.DeleteKey(PlayerPrefsLibraryKeyV3);
            PlayerPrefs.DeleteKey(PlayerPrefsLibraryKeyV2);
            PlayerPrefs.DeleteKey(PlayerPrefsLegacySaveKey);
            PlayerPrefs.Save();
        }

        static GrowSaveLibrary TryLoadPlayerPrefsLibrary(string key)
        {
            if (!PlayerPrefs.HasKey(key))
            {
                return null;
            }

            string json = PlayerPrefs.GetString(key);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            GrowSaveLibrary library = JsonUtility.FromJson<GrowSaveLibrary>(json);
            if (library?.slots == null || library.slots.Length == 0)
            {
                return null;
            }

            bool hasValidSlot = false;
            for (int i = 0; i < library.slots.Length; i++)
            {
                if (library.slots[i]?.data != null)
                {
                    hasValidSlot = true;
                    break;
                }
            }

            return hasValidSlot ? library : null;
        }

        static GrowSaveSlotEntry FindSlotById(string slotId)
        {
            GrowSaveSlotEntry[] slots = LoadLibrary().slots ?? Array.Empty<GrowSaveSlotEntry>();
            for (int i = 0; i < slots.Length; i++)
            {
                GrowSaveSlotEntry slot = slots[i];
                if (slot != null && slot.id == slotId)
                {
                    return slot;
                }
            }

            return null;
        }

        static GrowSaveSlotEntry FindSlotByName(List<GrowSaveSlotEntry> slots, string displayName)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                GrowSaveSlotEntry slot = slots[i];
                if (slot != null
                    && string.Equals(slot.displayName, displayName, StringComparison.OrdinalIgnoreCase))
                {
                    return slot;
                }
            }

            return null;
        }

        static string NormalizeSaveName(string displayName)
        {
            string name = string.IsNullOrWhiteSpace(displayName) ? "Untitled Save" : displayName.Trim();
            if (name.Length > 40)
            {
                name = name.Substring(0, 40);
            }

            return name;
        }

        static GrowSaveData CaptureCurrentState()
        {
            GrowthResourceManager resources = GrowthResourceManager.Instance;
            if (resources == null)
            {
                resources = UnityEngine.Object.FindFirstObjectByType<GrowthResourceManager>(FindObjectsInactive.Include);
            }

            if (resources == null)
            {
                return null;
            }

            PlantCore plant = UnityEngine.Object.FindFirstObjectByType<PlantCore>(FindObjectsInactive.Include);
            Vector3 plantPosition = plant != null && plant.gameObject.activeInHierarchy
                ? plant.transform.position
                : Vector3.zero;

            GrowRunController run = GrowRunController.Instance;
            if (run == null)
            {
                run = UnityEngine.Object.FindFirstObjectByType<GrowRunController>(FindObjectsInactive.Include);
            }

            bool runStarted = run != null && run.IsRunActive;
            if (!runStarted && plant != null && plant.gameObject.activeInHierarchy)
            {
                runStarted = true;
            }

            return new GrowSaveData
            {
                sunlight = resources.Sunlight,
                water = resources.Water,
                nutrients = resources.Nutrients,
                plantX = plantPosition.x,
                plantY = plantPosition.y,
                plantZ = plantPosition.z,
                runStarted = runStarted,
                speciesId = SpeciesSession.Current?.id ?? string.Empty
            };
        }
    }
}