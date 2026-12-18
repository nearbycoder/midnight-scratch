using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MidnightScratch
{
    [Serializable]
    public class CardProgressEntry
    {
        public string cardId;
        public int level;
        public int maxEverLevel;
        public double xp;
        public int scratchedCount;
        public bool unlocked;
    }

    [Serializable]
    public class AlmanacLevelEntry
    {
        public string nodeId;
        public int level;
    }

    [Serializable]
    public class GameStateData
    {
        public double cash = 12.0;
        public double runEarned = 0.0;
        public double lifetimeEarned = 0.0;
        public int luckyStamps = 0;
        public int totalStampsEarned = 0;
        public int shiftsCompleted = 0;

        public int coinTier = 0;
        public int coinSizeLevel = 0;
        public int bobbleLevel = 0;

        public int scissorsLevel = 0;
        public bool autoScratcherUnlocked = false;
        public int autoSpeedLevel = 0;
        public int autoCapacityLevel = 0;
        public bool magnetUnlocked = false;
        public int magnetLevel = 0;

        public int currentAct = 1;
        public int highestActDialogueSeen = 0;
        public int crownWins = 0;
        public bool gameBeaten = false;
        public bool endlessMode = false;

        public int totalCardsScratched = 0;
        public int totalJackpots = 0;
        public int totalTipJarClicks = 0;
        public double biggestSingleWin = 0.0;
        public double totalPlaySeconds = 0.0;

        public string selectedCardId = "lucky_penny";

        public List<CardProgressEntry> cardProgress = new List<CardProgressEntry>();
        public List<AlmanacLevelEntry> almanacLevels = new List<AlmanacLevelEntry>();
        public List<string> ownedStickers = new List<string>();

        public CardProgressEntry GetCardProgress(string cardId)
        {
            for (int i = 0; i < cardProgress.Count; i++)
                if (cardProgress[i].cardId == cardId)
                    return cardProgress[i];
            var entry = new CardProgressEntry { cardId = cardId, unlocked = cardId == "lucky_penny" };
            cardProgress.Add(entry);
            return entry;
        }

        public int GetAlmanacLevel(string nodeId)
        {
            for (int i = 0; i < almanacLevels.Count; i++)
                if (almanacLevels[i].nodeId == nodeId)
                    return almanacLevels[i].level;
            return 0;
        }

        public void SetAlmanacLevel(string nodeId, int lvl)
        {
            for (int i = 0; i < almanacLevels.Count; i++)
            {
                if (almanacLevels[i].nodeId == nodeId)
                {
                    almanacLevels[i].level = lvl;
                    return;
                }
            }
            almanacLevels.Add(new AlmanacLevelEntry { nodeId = nodeId, level = lvl });
        }

        public bool HasSticker(string stickerId) => ownedStickers.Contains(stickerId);
    }

    public static class SaveSystem
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "midnight_scratch_save.json");

        public static bool HasSave() => File.Exists(SavePath);

        public static void Save(GameStateData state)
        {
            try
            {
                string json = JsonUtility.ToJson(state, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed to save: {ex.Message}");
            }
        }

        public static GameStateData LoadOrCreate(GameConfigData cfg)
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    var loaded = JsonUtility.FromJson<GameStateData>(json);
                    if (loaded != null)
                    {
                        EnsureDefaults(loaded, cfg);
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Load error, starting fresh: {ex.Message}");
            }
            return CreateFresh(cfg);
        }

        public static GameStateData CreateFresh(GameConfigData cfg)
        {
            var s = new GameStateData
            {
                cash = cfg.startingCash,
                currentAct = 1,
                selectedCardId = cfg.cards != null && cfg.cards.Count > 0 ? cfg.cards[0].id : "lucky_penny"
            };
            EnsureDefaults(s, cfg);
            return s;
        }

        public static void DeleteSave()
        {
            try
            {
                if (File.Exists(SavePath))
                    File.Delete(SavePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] DeleteSave error: {ex.Message}");
            }
        }

        public static void EnsureDefaults(GameStateData state, GameConfigData cfg)
        {
            if (cfg == null || cfg.cards == null) return;
            foreach (var c in cfg.cards)
            {
                var p = state.GetCardProgress(c.id);
                if (c.id == "lucky_penny") p.unlocked = true;
            }
            if (string.IsNullOrEmpty(state.selectedCardId))
                state.selectedCardId = "lucky_penny";
        }
    }
}
