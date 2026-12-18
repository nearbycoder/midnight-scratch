using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightScratch
{
    [Serializable]
    public class GameConfigData
    {
        public string gameTitle;
        public string subtitle;
        public double startingCash;
        public double tipJarBasePayout;
        public double prestigeThreshold;
        public int crownWinsRequired = 25;
        public List<CardDef> cards;
        public List<CoinTierDef> coinTiers;
        public List<double> coinSizeCosts;
        public List<double> bobbleCosts;
        public ToolsDef tools;
        public List<StickerDef> stickers;
        public List<AlmanacNodeDef> almanacNodes;
        public List<StoryActDef> storyActs;
        public List<DialogueLineDef> victoryDialogue;
        public FunnyBarksDef funnyBarks;
    }

    [Serializable]
    public class CardDef
    {
        public string id;
        public string name;
        public string tagline;
        public int act;
        public double cost;
        public double unlockCash;
        public string mechanic; // Match2, Match3, AddSubtract, Match3Wild, PickADoor, BingoLine, GrandFinale
        public int spotCount;
        public int difficulty;
        public double xpPerLevel;
        public int maxLevel;
        public string foilColor;
        public string accentColor;
        public string artKey;
        public List<SymbolDef> symbols;
    }

    [Serializable]
    public class SymbolDef
    {
        public string id;
        public string name;
        public string icon;
        public double baseWeight;
        public double basePayout;
        public bool isJackpot;
    }

    [Serializable]
    public class CoinTierDef
    {
        public int tier;
        public string name;
        public double cost;
        public float power;
        public string color;
        public string spriteKey;
        public string desc;
    }

    [Serializable]
    public class ToolsDef
    {
        public List<double> scissorsCosts;
        public List<int> scissorsBatchSizes;
        public double autoScratcherUnlockCost;
        public List<double> autoSpeedCosts;
        public List<double> autoCapacityCosts;
        public double magnetUnlockCost;
        public List<double> magnetUpgradeCosts;
        public double stickerPackBaseCost;
    }

    [Serializable]
    public class StickerDef
    {
        public string id;
        public string name;
        public string bonusType; // payout, speed, luck, xp, discount, stamps
        public double bonusValue;
        public string flavor;
    }

    [Serializable]
    public class AlmanacNodeDef
    {
        public string id;
        public string name;
        public string branch; // Luck, Automation, Coin, Mogul
        public int maxLevel;
        public int baseCost;
        public int costStep;
        public string requires;
        public string effect;
        public double valuePerLevel;
        public string desc;
    }

    [Serializable]
    public class StoryActDef
    {
        public int act;
        public string title;
        public string objective;
        public double targetLifetimeCash;
        public string requiredCardId;
        public int requiredCardLevel;
        public int requiredShifts;
        public string stationUpgradeName;
        public List<DialogueLineDef> introDialogue;
    }

    [Serializable]
    public class DialogueLineDef
    {
        public string speaker;
        public string portrait;
        public string text;
    }

    [Serializable]
    public class FunnyBarksDef
    {
        public List<string> welcome;
        public List<string> win_small;
        public List<string> win_big;
        public List<string> win_mega;
        public List<string> lose;
        public List<string> broke;
        public List<string> hotdog_inspect;
        public List<string> cooler_inspect;
        public List<string> coyote_quotes;
    }

    public static class MoneyFmt
    {
        public static string Format(double amount, bool includeSign = false)
        {
            string sign = "";
            if (amount < 0)
            {
                sign = "-";
                amount = -amount;
            }
            else if (includeSign && amount > 0)
            {
                sign = "+";
            }

            if (amount >= 1e15) return $"{sign}${amount / 1e15:0.##}Q";
            if (amount >= 1e12) return $"{sign}${amount / 1e12:0.##}T";
            if (amount >= 1e9)  return $"{sign}${amount / 1e9:0.##}B";
            if (amount >= 1e6)  return $"{sign}${amount / 1e6:0.##}M";
            if (amount >= 1e3)  return $"{sign}${amount / 1e3:0.##}K";
            if (amount < 10 && Math.Abs(amount - Math.Round(amount)) > 0.01)
                return $"{sign}${amount:0.##}";
            return $"{sign}${Math.Round(amount):N0}";
        }

        public static Color ParseHex(string hex, Color fallback)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return fallback;
        }
    }
}
