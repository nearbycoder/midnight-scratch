using System;
using System.Collections.Generic;

namespace MidnightScratch
{
    public class ScratchCardRoll
    {
        public CardDef card;
        public int cardLevel;
        public bool isHoloFoil;
        public List<SymbolDef> spots = new List<SymbolDef>();
        public double totalPayout;
        public bool isJackpot;
        public bool isBigPrize;
        public bool isMegaPrize;
        public int winningDoorIndex = -1; // Used for PickADoor when player picks a spot
        public List<int> winningSpotIndices = new List<int>();
        public string summaryText;
    }

    public struct SymbolOddsEntry
    {
        public SymbolDef symbol;
        public float probabilityPercent;
        public double effectivePayout;
    }

    /// <summary>
    /// Pure economy & scratch-off outcome engine shared identically by gameplay runtime
    /// and EditMode/PlayMode automated fast-forward verification tests!
    /// </summary>
    public class ScratchEngine
    {
        public readonly GameConfigData Config;
        private System.Random _rng;

        /// <summary>Showcase/trailer only: make the next rolls deterministic.</summary>
        public void Reseed(int seed) { _rng = new System.Random(seed); }

        public ScratchEngine(GameConfigData config, int? seed = null)
        {
            Config = config;
            _rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        public CardDef GetCardDef(string cardId)
        {
            for (int i = 0; i < Config.cards.Count; i++)
                if (Config.cards[i].id == cardId)
                    return Config.cards[i];
            return Config.cards[0];
        }

        public double GetStickerSum(GameStateData state, string bonusType)
        {
            double sum = 0.0;
            for (int i = 0; i < Config.stickers.Count; i++)
            {
                var s = Config.stickers[i];
                if (s.bonusType == bonusType && state.HasSticker(s.id))
                    sum += s.bonusValue;
            }
            return sum;
        }

        public double GetGlobalPayoutMultiplier(GameStateData state)
        {
            double bobblePerLvl = 0.14 * (1.0 + 0.35 * state.GetAlmanacLevel("bobble_blessing"));
            double m = 1.0 + bobblePerLvl * state.bobbleLevel;
            m *= 1.0 + 0.22 * state.GetAlmanacLevel("good_eye");
            m *= 1.0 + GetStickerSum(state, "payout") * 0.65;
            return m;
        }

        public double GetTicketDiscountFactor(GameStateData state)
        {
            double disc = 0.12 * state.GetAlmanacLevel("sal_discount") + GetStickerSum(state, "discount");
            return Math.Max(0.35, 1.0 - disc);
        }

        public double GetEffectiveCardCost(GameStateData state, CardDef card)
        {
            return Math.Max(1.0, Math.Round(card.cost * GetTicketDiscountFactor(state)));
        }

        public float GetEffectiveDifficulty(GameStateData state, CardDef card)
        {
            return Math.Max(1f, card.difficulty - state.GetAlmanacLevel("laser_edge"));
        }

        public float GetCoinPower(GameStateData state)
        {
            int idx = Math.Clamp(state.coinTier, 0, Config.coinTiers.Count - 1);
            return Config.coinTiers[idx].power;
        }

        public float GetCoinRadiusMultiplier(GameStateData state)
        {
            return 1.0f + 0.18f * state.coinSizeLevel + 0.25f * state.GetAlmanacLevel("wide_swipe");
        }

        public int GetStripBatchSize(GameStateData state)
        {
            var sizes = Config.tools.scissorsBatchSizes;
            int idx = Math.Clamp(state.scissorsLevel, 0, sizes.Count - 1);
            return sizes[idx];
        }

        public double GetAutoScratcherCardsPerSecond(GameStateData state)
        {
            if (!state.autoScratcherUnlocked) return 0.0;
            double rate = (0.12 + 0.08 * state.autoSpeedLevel) * (1.0 + 0.25 * state.GetAlmanacLevel("turbo_rollers"));
            if (state.magnetUnlocked) rate *= 1.25;
            rate *= 1.0 + GetStickerSum(state, "speed");
            return rate;
        }

        public int GetAutoScratcherCapacity(GameStateData state)
        {
            return 3 + state.autoCapacityLevel * 2 + state.GetAlmanacLevel("jumbo_hopper") * 3;
        }

        public double GetXpMultiplier(GameStateData state)
        {
            return 1.0 + 0.25 * state.GetAlmanacLevel("fast_mastery") + GetStickerSum(state, "xp");
        }

        public double GetTipJarPayout(GameStateData state)
        {
            return Math.Round(Config.tipJarBasePayout * (1.0 + 0.5 * state.bobbleLevel));
        }

        public double GetStickerPackCost(GameStateData state)
        {
            return Math.Round(Config.tools.stickerPackBaseCost * Math.Pow(3.2, state.ownedStickers.Count));
        }

        public int GetPendingPrestigeStamps(GameStateData state)
        {
            if (state.runEarned < Config.prestigeThreshold) return 0;
            double logVal = Math.Log10(state.runEarned / Config.prestigeThreshold + 1.0);
            double raw = Math.Floor(2.2 * Math.Pow(logVal, 1.45) + 1.0);
            double mult = 1.0 + 0.75 * state.GetAlmanacLevel("syndicate_override") + GetStickerSum(state, "stamps");
            return Math.Max(1, (int)Math.Round(raw * mult));
        }

        public List<SymbolOddsEntry> GetLiveOddsTable(GameStateData state, CardDef card)
        {
            var prog = state.GetCardProgress(card.id);
            int lvl = prog.level;
            double jackpotBoost = 0.025 * state.GetAlmanacLevel("jackpot_magnet") + GetStickerSum(state, "luck");
            double lvlMult = 1.0 + 0.14 * lvl;
            double globalMult = GetGlobalPayoutMultiplier(state);
            double nonJpMult = 1.0 + 0.35 * state.GetAlmanacLevel("no_dud");

            double totalWeight = 0.0;
            double[] weights = new double[card.symbols.Count];
            for (int i = 0; i < card.symbols.Count; i++)
            {
                var s = card.symbols[i];
                double w = s.baseWeight;
                double frac = card.symbols.Count > 1 ? (double)i / (card.symbols.Count - 1) : 1.0;
                w *= 1.0 + lvl * (frac * 0.22 - (1.0 - frac) * 0.055);
                if (s.isJackpot) w += jackpotBoost * 100.0;
                w = Math.Max(0.5, w);
                weights[i] = w;
                totalWeight += w;
            }

            var list = new List<SymbolOddsEntry>(card.symbols.Count);
            for (int i = 0; i < card.symbols.Count; i++)
            {
                var s = card.symbols[i];
                double effPay = s.basePayout * lvlMult * globalMult;
                if (effPay > 0 && !s.isJackpot) effPay *= nonJpMult;
                list.Add(new SymbolOddsEntry
                {
                    symbol = s,
                    probabilityPercent = (float)(weights[i] / totalWeight * 100.0),
                    effectivePayout = Math.Round(effPay)
                });
            }
            return list;
        }

        private SymbolDef WeightedPick(List<SymbolOddsEntry> odds)
        {
            double roll = _rng.NextDouble() * 100.0;
            double acc = 0.0;
            for (int i = 0; i < odds.Count; i++)
            {
                acc += odds[i].probabilityPercent;
                if (roll <= acc) return odds[i].symbol;
            }
            return odds[odds.Count - 1].symbol;
        }

        public ScratchCardRoll RollCard(GameStateData state, CardDef card)
        {
            var prog = state.GetCardProgress(card.id);
            int lvl = prog.level;
            var odds = GetLiveOddsTable(state, card);
            double lvlMult = 1.0 + 0.14 * lvl;
            bool holo = _rng.NextDouble() < 0.08 * state.GetAlmanacLevel("golden_foil");

            var result = new ScratchCardRoll
            {
                card = card,
                cardLevel = lvl,
                isHoloFoil = holo
            };

            for (int i = 0; i < card.spotCount; i++)
                result.spots.Add(WeightedPick(odds));

            EvaluateRoll(state, result, lvlMult, pickedDoorIndex: 0);
            return result;
        }

        /// <summary>
        /// Evaluates payout & winning spot highlights. For PickADoor cards, can be re-evaluated
        /// for whichever vault door (0..2) the player scratched first!
        /// </summary>
        public void EvaluateRoll(GameStateData state, ScratchCardRoll roll, double lvlMult, int pickedDoorIndex = 0)
        {
            var card = roll.card;
            roll.winningSpotIndices.Clear();
            double payout = 0.0;
            bool isJackpot = false;
            string mech = card.mechanic;

            if (mech == "Match2")
            {
                SymbolDef best = null;
                foreach (var s in card.symbols)
                {
                    int c = 0;
                    for (int i = 0; i < roll.spots.Count; i++)
                        if (roll.spots[i].id == s.id) c++;
                    if (c >= 2 && (best == null || s.basePayout > best.basePayout))
                        best = s;
                }
                if (best != null)
                {
                    payout = best.basePayout * lvlMult;
                    isJackpot = best.isJackpot;
                    for (int i = 0; i < roll.spots.Count; i++)
                        if (roll.spots[i].id == best.id) roll.winningSpotIndices.Add(i);
                    roll.summaryText = $"MATCH 2 {best.name.ToUpper()}!";
                }
                else roll.summaryText = "NO MATCH";
            }
            else if (mech == "Match3" || mech == "Match3Wild")
            {
                int wilds = 0;
                if (mech == "Match3Wild")
                {
                    for (int i = 0; i < roll.spots.Count; i++)
                        if (roll.spots[i].id.Contains("wild")) wilds++;
                }
                SymbolDef best = null;
                foreach (var s in card.symbols)
                {
                    if (s.id.Contains("wild")) continue;
                    int c = 0;
                    for (int i = 0; i < roll.spots.Count; i++)
                        if (roll.spots[i].id == s.id) c++;
                    if (c + wilds >= 3 && (best == null || s.basePayout > best.basePayout))
                        best = s;
                }
                if (best != null)
                {
                    double wMult = (mech == "Match3Wild" && wilds > 0) ? Math.Pow(2.0, Math.Min(2, wilds)) : 1.0;
                    payout = best.basePayout * lvlMult * wMult;
                    isJackpot = best.isJackpot;
                    for (int i = 0; i < roll.spots.Count; i++)
                        if (roll.spots[i].id == best.id || (mech == "Match3Wild" && roll.spots[i].id.Contains("wild")))
                            roll.winningSpotIndices.Add(i);
                    roll.summaryText = wMult > 1 ? $"WILD {wMult:0}X {best.name.ToUpper()}!" : $"MATCH 3 {best.name.ToUpper()}!";
                }
                else roll.summaryText = "NO MATCH";
            }
            else if (mech == "AddSubtract")
            {
                double sum = 0.0;
                for (int i = 0; i < roll.spots.Count; i++)
                {
                    sum += roll.spots[i].basePayout;
                    if (roll.spots[i].basePayout > 0) roll.winningSpotIndices.Add(i);
                    if (roll.spots[i].isJackpot) isJackpot = true;
                }
                payout = Math.Max(0.0, sum * lvlMult);
                if (payout <= 0) isJackpot = false;
                roll.summaryText = payout > 0 ? "NET GRILL PROFIT!" : "BURNT MYSTERY MEAT!";
            }
            else if (mech == "PickADoor")
            {
                int idx = Math.Clamp(pickedDoorIndex, 0, roll.spots.Count - 1);
                roll.winningDoorIndex = idx;
                var picked = roll.spots[idx];
                payout = picked.basePayout * lvlMult;
                isJackpot = picked.isJackpot;
                if (payout > 0) roll.winningSpotIndices.Add(idx);
                roll.summaryText = $"VAULT #{idx + 1}: {picked.name.ToUpper()}!";
            }
            else if (mech == "BingoLine" || mech == "GrandFinale")
            {
                int[,] lines = {
                    {0,1,2},{3,4,5},{6,7,8},
                    {0,3,6},{1,4,7},{2,5,8},
                    {0,4,8},{2,4,6}
                };
                int lineCount = 0;
                double lineSum = 0.0;
                for (int l = 0; l < 8; l++)
                {
                    int a = lines[l, 0], b = lines[l, 1], c = lines[l, 2];
                    if (roll.spots[a].id == roll.spots[b].id && roll.spots[b].id == roll.spots[c].id)
                    {
                        lineCount++;
                        lineSum += roll.spots[a].basePayout * lvlMult * 1.6;
                        if (roll.spots[a].isJackpot) isJackpot = true;
                        if (!roll.winningSpotIndices.Contains(a)) roll.winningSpotIndices.Add(a);
                        if (!roll.winningSpotIndices.Contains(b)) roll.winningSpotIndices.Add(b);
                        if (!roll.winningSpotIndices.Contains(c)) roll.winningSpotIndices.Add(c);
                    }
                }
                if (lineCount == 0)
                {
                    foreach (var s in card.symbols)
                    {
                        int cnt = 0;
                        for (int i = 0; i < roll.spots.Count; i++)
                            if (roll.spots[i].id == s.id) cnt++;
                        if (cnt >= 4)
                        {
                            double val = s.basePayout * lvlMult * 0.7;
                            if (val > lineSum)
                            {
                                lineSum = val;
                                roll.winningSpotIndices.Clear();
                                for (int i = 0; i < roll.spots.Count; i++)
                                    if (roll.spots[i].id == s.id) roll.winningSpotIndices.Add(i);
                            }
                        }
                    }
                }
                payout = lineSum;
                if (mech == "GrandFinale")
                    payout *= 1.0 + 0.5 * state.GetAlmanacLevel("syndicate_override");
                roll.summaryText = lineCount > 0
                    ? (lineCount > 1 ? $"{lineCount}X BINGO LINE COMBO!" : "BINGO LINE WIN!")
                    : (payout > 0 ? "4+ SYMBOL BONUS!" : "NO BINGO LINE");
            }

            if (payout > 0)
            {
                payout *= GetGlobalPayoutMultiplier(state);
                if (!isJackpot)
                    payout *= 1.0 + 0.35 * state.GetAlmanacLevel("no_dud");
                if (roll.isHoloFoil)
                    payout *= 3.0;
            }

            roll.totalPayout = Math.Round(payout);
            roll.isJackpot = isJackpot;
            double effCost = GetEffectiveCardCost(state, card);
            roll.isMegaPrize = isJackpot || roll.totalPayout >= effCost * 12.0;
            roll.isBigPrize = !roll.isMegaPrize && roll.totalPayout >= effCost * 3.5;
        }

        /// <summary>
        /// Applies a finished card roll to GameState (cash, XP, mastery level, Syndicate stamps,
        /// Crown Jewel seal progress, card unlocks, and Story Act unlocks).
        /// Returns true if a new Story Act or Victory was just unlocked!
        /// </summary>
        public bool ApplyCardResult(GameStateData state, ScratchCardRoll roll, out bool leveledUp, out bool wonGameNow)
        {
            leveledUp = false;
            wonGameNow = false;
            state.totalCardsScratched++;

            if (roll.totalPayout > 0)
            {
                state.cash += roll.totalPayout;
                state.runEarned += roll.totalPayout;
                state.lifetimeEarned += roll.totalPayout;
                if (roll.totalPayout > state.biggestSingleWin)
                    state.biggestSingleWin = roll.totalPayout;
                if (roll.isJackpot)
                    state.totalJackpots++;
            }

            if (roll.card.id == "syndicate_black" && roll.isJackpot)
            {
                state.luckyStamps++;
                state.totalStampsEarned++;
            }

            if (roll.card.id == "crown_jewel" && roll.totalPayout > 0)
            {
                state.crownWins++;
                if (state.crownWins >= Config.crownWinsRequired && !state.gameBeaten)
                {
                    state.gameBeaten = true;
                    state.endlessMode = true;
                    wonGameNow = true;
                }
            }

            var prog = state.GetCardProgress(roll.card.id);
            prog.scratchedCount++;
            if (prog.level < roll.card.maxLevel)
            {
                prog.xp += GetXpMultiplier(state);
                double need = roll.card.xpPerLevel * (1.0 + prog.level * 0.45);
                while (prog.xp >= need && prog.level < roll.card.maxLevel)
                {
                    prog.xp -= need;
                    prog.level++;
                    if (prog.level > prog.maxEverLevel) prog.maxEverLevel = prog.level;
                    leveledUp = true;
                    need = roll.card.xpPerLevel * (1.0 + prog.level * 0.45);
                }
            }

            bool actAdvanced = RefreshUnlocksAndStoryAct(state);
            return actAdvanced || wonGameNow;
        }

        public bool RefreshUnlocksAndStoryAct(GameStateData state)
        {
            bool actAdvanced = false;
            double maxWealth = Math.Max(state.lifetimeEarned, Math.Max(state.runEarned, state.cash));

            // Advance Act if current act requirements are met
            if (state.currentAct < Config.storyActs.Count)
            {
                var curAct = Config.storyActs[state.currentAct - 1];
                int reqCardBestLvl = string.IsNullOrEmpty(curAct.requiredCardId)
                    ? 0
                    : state.GetCardProgress(curAct.requiredCardId).maxEverLevel;

                if (state.lifetimeEarned >= curAct.targetLifetimeCash
                    && reqCardBestLvl >= curAct.requiredCardLevel
                    && state.shiftsCompleted >= curAct.requiredShifts)
                {
                    state.currentAct++;
                    actAdvanced = true;
                }
            }

            // Unlock eligible cards
            for (int i = 0; i < Config.cards.Count; i++)
            {
                var c = Config.cards[i];
                if (c.act <= state.currentAct && maxWealth >= c.unlockCash)
                {
                    state.GetCardProgress(c.id).unlocked = true;
                }
            }

            return actAdvanced;
        }

        public bool PerformShiftRebirth(GameStateData state)
        {
            int gained = GetPendingPrestigeStamps(state);
            if (gained <= 0) return false;

            state.luckyStamps += gained;
            state.totalStampsEarned += gained;
            state.shiftsCompleted++;

            // Reset per-shift register & tools (keeping Almanac permanent unlocks!)
            state.cash = Config.startingCash;
            state.runEarned = 0.0;
            state.coinTier = Math.Min(2, state.GetAlmanacLevel("heirloom_coin"));
            state.coinSizeLevel = 0;
            state.bobbleLevel = 0;
            state.scissorsLevel = state.GetAlmanacLevel("strip_master");
            state.autoScratcherUnlocked = state.GetAlmanacLevel("night_crew") >= 1;
            state.autoSpeedLevel = 0;
            state.autoCapacityLevel = 0;
            state.magnetUnlocked = false;
            state.magnetLevel = 0;
            state.selectedCardId = "lucky_penny";

            for (int i = 0; i < state.cardProgress.Count; i++)
            {
                var p = state.cardProgress[i];
                p.level = 0;
                p.xp = 0;
                p.unlocked = p.cardId == "lucky_penny";
            }

            RefreshUnlocksAndStoryAct(state);
            return true;
        }
    }
}
