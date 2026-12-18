using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MidnightScratch.Tests
{
    public class FastForwardPlaythroughTests
    {
        private GameConfigData LoadConfig()
        {
            var ta = Resources.Load<TextAsset>("Data/game_config");
            Assert.IsNotNull(ta, "game_config.json must exist in Resources/Data");
            var cfg = JsonUtility.FromJson<GameConfigData>(ta.text);
            Assert.IsNotNull(cfg);
            Assert.AreEqual(12, cfg.cards.Count, "Expected 12 original scratch cards");
            Assert.AreEqual(6, cfg.storyActs.Count, "Expected 6 story acts");
            Assert.AreEqual(16, cfg.almanacNodes.Count, "Expected 16 Almanac permanent skill nodes");
            Assert.AreEqual(12, cfg.stickers.Count, "Expected 12 collectible Holo Stickers");
            return cfg;
        }

        [Test]
        public void AllOriginalArtAndAudioAssetsExist()
        {
            var cfg = LoadConfig();
            string[] coreArt = {
                "bg_gas_station", "bg_counter_mat", "bg_title", "ui_title_logo",
                "ui_paper", "ui_paper_aged", "ui_inset", "ui_inset_paper", "ui_case", "ui_crate", "ui_speech", "ui_speech_tail",
                "ui_tab_on", "ui_tab_off", "ui_spot", "ui_spot_win", "ui_book_open", "ui_gamepad",
                "ui_starburst", "ui_starburst_mega", "ui_big_prize_text", "ui_mega_prize_text", "ui_jackpot_text",
                "npc_sal", "npc_sal_1", "npc_brenda", "npc_brenda_1", "npc_vinnie", "npc_vinnie_1", "npc_sterling", "npc_sterling_1",
                "player_idle_0", "player_idle_1", "player_walk_0", "player_walk_1", "player_walk_2", "player_walk_3",
                "portrait_sal", "portrait_sal_happy", "portrait_sal_worried", "portrait_player", "portrait_brenda",
                "portrait_vinnie", "portrait_sterling", "portrait_coyote",
                "bobble_1", "bobble_1_b", "bobble_2", "bobble_2_b", "bobble_3", "bobble_3_b",
                "prop_scissors", "prop_scissors_open", "prop_auto_scratcher", "prop_auto_scratcher_1", "prop_magnet", "prop_tip_jar",
                "cardback", "cardmini_back", "fx_spark", "fx_coin_bit",
                "coin_copper", "coin_silver", "coin_gold", "coin_platinum", "coin_diamond", "coin_laser"
            };
            foreach (var style in new[] { "lime", "pink", "blue", "gold", "red", "purp", "teal", "orng", "paper", "ink" })
            {
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/ui_btn_{style}"), $"Missing button ui_btn_{style}");
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/ui_btn_{style}_p"), $"Missing pressed button ui_btn_{style}_p");
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/ui_row_{style}"), $"Missing row ui_row_{style}");
            }
            foreach (var key in coreArt)
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/{key}"), $"Missing art asset: Art/{key}");

            foreach (var card in cfg.cards)
            {
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/{card.artKey}"), $"Missing card art: Art/{card.artKey}");
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/cardmini_{card.id}"), $"Missing mini card: cardmini_{card.id}");
                Assert.IsTrue(UIStyleHelper.GetArtRect(card.artKey, "play").HasValue, $"Card {card.artKey} has no play rect in the manifest");
                foreach (var sym in card.symbols)
                    Assert.IsNotNull(Resources.Load<Texture2D>($"Art/sym_{sym.id}"), $"Missing symbol art: sym_{sym.id} (card {card.id})");
            }
            foreach (var st in cfg.stickers)
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/{st.id}"), $"Missing sticker art: {st.id}");
            foreach (var node in cfg.almanacNodes)
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/alm_{node.id}"), $"Missing almanac art: alm_{node.id}");
            foreach (var tier in cfg.coinTiers)
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/{tier.spriteKey}"), $"Missing coin art: {tier.spriteKey}");

            string[] coreAudio = {
                "bgm_station_chill", "bgm_highroller", "sfx_scratch_loop", "sfx_spot_pop",
                "sfx_buy_ticket", "sfx_coin_clink", "sfx_cash_win", "sfx_big_prize",
                "sfx_mega_prize", "sfx_lose_wah", "sfx_door_chime", "sfx_upgrade",
                "sfx_scissors", "sfx_magnet", "sfx_prestige", "sfx_blip_sal"
            };
            foreach (var key in coreAudio)
                Assert.IsNotNull(Resources.Load<AudioClip>($"Audio/{key}"), $"Missing audio asset: Audio/{key}");
        }

        [Test]
        public void TipJarPreventsSoftLockAtZeroDollars()
        {
            var cfg = LoadConfig();
            var state = SaveSystem.CreateFresh(cfg);
            var engine = new ScratchEngine(cfg, seed: 123);
            state.cash = 0;

            double tip = engine.GetTipJarPayout(state);
            Assert.GreaterOrEqual(tip, 4.0, "Tip jar must grant free emergency cash");
            state.cash += tip * 2;
            Assert.GreaterOrEqual(state.cash, engine.GetEffectiveCardCost(state, cfg.cards[0]),
                "Player must be able to afford Lucky Penny within 2 tip jar clicks");
        }

        [Test]
        public void AllSixCardMechanicsEvaluateCleanly()
        {
            var cfg = LoadConfig();
            var state = SaveSystem.CreateFresh(cfg);
            var engine = new ScratchEngine(cfg, seed: 777);

            foreach (var card in cfg.cards)
            {
                double totalPaid = 0;
                for (int i = 0; i < 40; i++)
                {
                    var roll = engine.RollCard(state, card);
                    Assert.AreEqual(card.spotCount, roll.spots.Count, $"Spot count mismatch on {card.id}");
                    Assert.GreaterOrEqual(roll.totalPayout, 0.0, $"Payout must never be negative on {card.id}");
                    totalPaid += roll.totalPayout;
                }
                Assert.Greater(totalPaid, 0.0, $"Card {card.id} ({card.mechanic}) must pay out wins across 40 rolls");
            }
        }

        [Test]
        public void FastForwardFullCampaignIsBeatableInTarget3HourPacing()
        {
            var cfg = LoadConfig();
            int wins = 0;
            double totalMinutes = 0;

            for (int runIdx = 0; runIdx < 5; runIdx++)
            {
                var engine = new ScratchEngine(cfg, seed: 500 + runIdx);
                var state = SaveSystem.CreateFresh(cfg);
                double simSeconds = 90.0;
                int safetyTicks = 0;

                while (!state.gameBeaten && simSeconds < 6 * 3600 && safetyTicks++ < 50000)
                {
                    engine.RefreshUnlocksAndStoryAct(state);

                    // Pick highest unlocked card
                    CardDef bestUnlocked = cfg.cards[0];
                    foreach (var c in cfg.cards)
                        if (state.GetCardProgress(c.id).unlocked)
                            bestUnlocked = c;

                    // Trigger Shift Change when stamps ready
                    int pend = engine.GetPendingPrestigeStamps(state);
                    int targetStamps = 4 + state.shiftsCompleted * 4;
                    if (pend >= targetStamps && state.shiftsCompleted < 4 && bestUnlocked.id != "crown_jewel")
                    {
                        Assert.IsTrue(engine.PerformShiftRebirth(state));
                        simSeconds += 60.0;
                        // Spend stamps greedily on Almanac
                        bool bought = true;
                        while (bought)
                        {
                            bought = false;
                            foreach (var node in cfg.almanacNodes)
                            {
                                int cur = state.GetAlmanacLevel(node.id);
                                if (cur >= node.maxLevel) continue;
                                if (!string.IsNullOrEmpty(node.requires) && state.GetAlmanacLevel(node.requires) == 0) continue;
                                int cost = node.baseCost + cur * node.costStep;
                                if (state.luckyStamps >= cost)
                                {
                                    state.luckyStamps -= cost;
                                    state.SetAlmanacLevel(node.id, cur + 1);
                                    bought = true;
                                }
                            }
                        }
                        continue;
                    }

                    // Buy affordable counter upgrades with safety reserve
                    double reserve = engine.GetEffectiveCardCost(state, bestUnlocked) * 2.5;
                    if (state.coinTier + 1 < cfg.coinTiers.Count && state.cash >= cfg.coinTiers[state.coinTier + 1].cost + reserve)
                    {
                        state.cash -= cfg.coinTiers[state.coinTier + 1].cost;
                        state.coinTier++;
                        simSeconds += 4.0;
                        continue;
                    }
                    if (state.bobbleLevel < cfg.bobbleCosts.Count && state.cash >= cfg.bobbleCosts[state.bobbleLevel] + reserve)
                    {
                        state.cash -= cfg.bobbleCosts[state.bobbleLevel];
                        state.bobbleLevel++;
                        simSeconds += 4.0;
                        continue;
                    }
                    if (state.coinSizeLevel < cfg.coinSizeCosts.Count && state.cash >= cfg.coinSizeCosts[state.coinSizeLevel] + reserve)
                    {
                        state.cash -= cfg.coinSizeCosts[state.coinSizeLevel];
                        state.coinSizeLevel++;
                        simSeconds += 3.0;
                        continue;
                    }
                    if (!state.autoScratcherUnlocked && state.cash >= cfg.tools.autoScratcherUnlockCost + reserve)
                    {
                        state.cash -= cfg.tools.autoScratcherUnlockCost;
                        state.autoScratcherUnlocked = true;
                        simSeconds += 6.0;
                        continue;
                    }
                    if (state.autoScratcherUnlocked && state.autoSpeedLevel < cfg.tools.autoSpeedCosts.Count && state.cash >= cfg.tools.autoSpeedCosts[state.autoSpeedLevel] + reserve)
                    {
                        state.cash -= cfg.tools.autoSpeedCosts[state.autoSpeedLevel];
                        state.autoSpeedLevel++;
                        simSeconds += 3.0;
                        continue;
                    }
                    if (state.autoScratcherUnlocked && state.autoCapacityLevel < cfg.tools.autoCapacityCosts.Count && state.cash >= cfg.tools.autoCapacityCosts[state.autoCapacityLevel] + reserve)
                    {
                        state.cash -= cfg.tools.autoCapacityCosts[state.autoCapacityLevel];
                        state.autoCapacityLevel++;
                        simSeconds += 3.0;
                        continue;
                    }
                    if (state.autoScratcherUnlocked && !state.magnetUnlocked && state.cash >= cfg.tools.magnetUnlockCost + reserve)
                    {
                        state.cash -= cfg.tools.magnetUnlockCost;
                        state.magnetUnlocked = true;
                        simSeconds += 5.0;
                        continue;
                    }

                    // Buy highest affordable unlocked card
                    CardDef chosen = null;
                    for (int i = cfg.cards.Count - 1; i >= 0; i--)
                    {
                        var c = cfg.cards[i];
                        if (state.GetCardProgress(c.id).unlocked && state.cash >= engine.GetEffectiveCardCost(state, c))
                        {
                            chosen = c;
                            break;
                        }
                    }

                    if (chosen == null)
                    {
                        state.cash += engine.GetTipJarPayout(state);
                        simSeconds += 4.5;
                        continue;
                    }

                    double costEach = engine.GetEffectiveCardCost(state, chosen);
                    float coinPow = engine.GetCoinPower(state);
                    float effDiff = engine.GetEffectiveDifficulty(state, chosen);
                    float sizeMult = engine.GetCoinRadiusMultiplier(state);
                    double manualSec = Math.Clamp(
                        (1.6 + chosen.spotCount * 0.78) * (effDiff / Math.Max(0.8, coinPow * 0.72)) / Math.Pow(sizeMult, 0.55),
                        2.2, 16.0);

                    int autoBatch = state.autoScratcherUnlocked
                        ? Math.Min(engine.GetAutoScratcherCapacity(state), (int)(engine.GetAutoScratcherCardsPerSecond(state) * manualSec))
                        : 0;
                    int batch = Math.Max(1, Math.Min(1 + autoBatch, (int)Math.Floor(state.cash / costEach)));

                    state.cash -= costEach * batch;
                    for (int b = 0; b < batch; b++)
                    {
                        var roll = engine.RollCard(state, chosen);
                        engine.ApplyCardResult(state, roll, out _, out bool wonNow);
                        if (chosen.id == "crown_jewel" && roll.totalPayout > 0)
                            simSeconds += 32.0;
                        if (wonNow) break;
                    }
                    simSeconds += manualSec * 1.18;
                }

                Assert.IsTrue(state.gameBeaten, $"Seed {500 + runIdx} failed to beat the campaign! Reached Act {state.currentAct}");
                wins++;
                double mins = simSeconds / 60.0;
                totalMinutes += mins;
                Debug.Log($"[FastForwardTest] Seed {500 + runIdx}: BEAT CAMPAIGN in {mins:0.0} active min! Cards={state.totalCardsScratched}, Shifts={state.shiftsCompleted}, Lifetime={MoneyFmt.Format(state.lifetimeEarned)}");
            }

            double avgMin = totalMinutes / wins;
            Assert.AreEqual(5, wins, "All 5 simulated campaigns must be 100% beatable!");
            Assert.Greater(avgMin, 110.0, "Campaign should not be too short (target ~3 hours human pace)");
            Assert.Less(avgMin, 240.0, "Campaign should not drag past 4 hours");
        }
    }
}
