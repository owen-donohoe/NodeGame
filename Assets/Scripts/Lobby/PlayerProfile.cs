using UnityEngine;
using System.IO;
using NodeWar.Contracts;
using NodeWar.Settings;

namespace NodeWar.Lobby
{
    /// <summary>Persists local preferences and loadouts across scene transitions.</summary>
    public class PlayerProfile : MonoBehaviour, NodeWar.Settings.IGameSettingsStore, NodeWar.Contracts.ILocalLoadoutSource
    {
        private static PlayerProfile instance;
        public static PlayerProfile Instance => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnEnterPlayMode()
        {
            instance = null;
        }

        public PlayerProfileData data;

        private string SavePath => Path.Combine(Application.persistentDataPath, "player_profile.json");

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Debug.Log("[PlayerProfile] Save path: " + SavePath);

            instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }


        public string Username => data.username;
        public string UUID => data.uuid;
        public int Trophies => data.trophies;
        public GameMode SelectedGameMode
        {
            get => (GameMode)data.selectedGameModeIndex;
            set { data.selectedGameModeIndex = (int)value; Save(); }
        }
        public LoadoutData Loadout => data.loadout.ToLoadout();

        public bool AccountLinkPromptShown => data.accountLinkPromptShown;

        public void MarkAccountLinkPromptShown()
        {
            if (data.accountLinkPromptShown) return;
            data.accountLinkPromptShown = true;
            Save();
        }

        public int WorkshopTabIndex
        {
            get => data.workshopTabIndex;
            set
            {
                if (data.workshopTabIndex == value) return;
                data.workshopTabIndex = value;
                Save();
            }
        }

        public int BoxesAvailable => data.boxesAvailable;

        public float BoxProgress => data.boxProgress;

        public void SetUsername(string newName)
        {
            if (!ValidateUsername(newName)) return;
            data.username = newName;
            Save();
        }

        public void AddTrophies(int amount)
        {
            data.trophies += amount;
            if (data.trophies < 0) data.trophies = 0;
            Save();
        }

        public void SetLoadout(LoadoutData loadout)
        {
            LoadoutPresets.Store(ref data, LoadoutData.Normalized(loadout));
            Save();
        }

        public GameSettingsData Settings => data.settings;

        public void SetSettings(GameSettingsData settings)
        {
            GameSettingsData normalized = GameSettingsData.Normalized(settings);
            if (!GameSettingsData.Differ(normalized, data.settings)) return;

            data.settings = normalized;
            NodeWar.View.WaterQuality.Apply();
            Save();
        }


        public static bool ValidateUsername(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (name.Length > 16) return false;

            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (!char.IsLetterOrDigit(c) && c != ' ' && c != '_')
                    return false;
            }
            return true;
        }


        public void Save()
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
        }

        public void Load()
        {
            if (File.Exists(SavePath))
            {
                string json = File.ReadAllText(SavePath);
                data = JsonUtility.FromJson<PlayerProfileData>(json);

                bool migrated = TryMigrateLegacyLoadout(json, ref data.loadout);
                // Rank is not confirmed at startup. Preserve a canonical saved high deck;
                // arena-aware editing/launch will resize it once the local rank is known.
                LoadoutData saved = LoadoutData.Normalized(data.loadout.ToLoadout());
                migrated |= !NodeWar.Backend.DistrictMigration.Equal(data.loadout.suitIDs, saved.suitIDs);
                migrated |= !NodeWar.Backend.DistrictMigration.Equal(data.loadout.nodeIDs, saved.districtIDs);
                int[] savedEras = data.loadout.districtEras;
                if (savedEras == null || savedEras.Length != saved.districtEras.Length) migrated = true;
                else
                    for (int i = 0; i < savedEras.Length; i++)
                        if (savedEras[i] != saved.districtEras[i]) migrated = true;
                data.loadout = LoadoutRecord.From(saved);
                string[] unlocks = NodeWar.Backend.DistrictMigration.Deck(data.UnlockedDistrictIDs,
                    data.UnlockedDistrictIDs == null ? 0 : data.UnlockedDistrictIDs.Length);
                migrated |= !NodeWar.Backend.DistrictMigration.Equal(data.UnlockedDistrictIDs, unlocks);
                data.UnlockedDistrictIDs = unlocks;

                // A save written before settings existed deserialises to an
                // all-zero block, which Normalized turns into the defaults.
                // Rewriting the file here makes that a one-time cost rather
                // than something re-derived on every launch.
                bool settingsAbsent = data.settings.version < GameSettingsData.CurrentVersion;
                data.settings = GameSettingsData.Normalized(data.settings);

                if (migrated)
                    Debug.Log("[PlayerProfile] Migrated saved loadout to the current choices and equipment.");

                if (settingsAbsent)
                    Debug.Log("[PlayerProfile] Added default settings to an older save.");

                bool presetsAbsent = LoadoutPresets.Migrate(ref data);
                if (migrated || settingsAbsent || presetsAbsent) Save();
            }
            else
            {
                CreateDefaults();
                LoadoutPresets.Migrate(ref data);
                Save();
            }
        }


        [System.Serializable]
        private struct LegacyLoadout
        {
            public string suitID0;
            public string suitID1;
            public string suitID2;
            public string nodeID0;
            public string nodeID1;
        }

        [System.Serializable]
        private struct LegacyProfile
        {
            public LegacyLoadout loadout;
        }

        // JsonUtility ignores scalar legacy keys; recover the fixed three-suit/two-district format first.
        private static bool TryMigrateLegacyLoadout(string json, ref LoadoutRecord loadout)
        {
            bool alreadyMigrated =
                (loadout.suitIDs != null && loadout.suitIDs.Length > 0) ||
                (loadout.nodeIDs != null && loadout.nodeIDs.Length > 0);

            if (alreadyMigrated) return false;
            if (string.IsNullOrEmpty(json)) return false;
            if (json.IndexOf("suitID0", System.StringComparison.Ordinal) < 0) return false;

            LegacyProfile legacy = JsonUtility.FromJson<LegacyProfile>(json);

            loadout = new LoadoutRecord
            {
                suitIDs = new string[]
                {
                    legacy.loadout.suitID0,
                    legacy.loadout.suitID1,
                    legacy.loadout.suitID2
                },
                nodeIDs = new string[]
                {
                    legacy.loadout.nodeID0,
                    legacy.loadout.nodeID1
                }
            };

            return true;
        }

        private void CreateDefaults()
        {
            string uuid = GenerateUUID();

            data = new PlayerProfileData
            {
                username = "player_" + uuid,
                uuid = uuid,
                trophies = 0,
                loadout = LoadoutRecord.From(LoadoutData.CreateEmpty(1)),
                unlockedSuitIDs = new string[] { "suit_warrior", "suit_guardian" },
                UnlockedDistrictIDs = new string[] { "node_watchtower", "node_market" },
                selectedGameModeIndex = (int)GameMode.Bot,
                boxesAvailable = 0,
                boxProgress = 0f,
                settings = GameSettingsData.CreateDefault()
            };
        }

        private static string GenerateUUID()
        {
            const string chars = "0123456789abcdefghijklmnopqrstuvwxyz";
            char[] result = new char[8];
            for (int i = 0; i < 8; i++)
            {
                result[i] = chars[Random.Range(0, chars.Length)];
            }
            return new string(result);
        }
    }
}

