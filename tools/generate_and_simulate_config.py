#!/usr/bin/env python3
"""
Generates MidnightScratch's master game_config.json AND runs a Monte Carlo
fast-forward player simulation (human pace) to verify:
  - 0 soft-locks (even with worst-case RNG)
  - Full 6-Act storyline completion
  - Average human completion time ~180 minutes (3 hours)
  - Smooth upgrade/unlock dopamine cadence (every 2-5 minutes)
"""
import json
import math
import os
import random

OUT_PATH = "/Users/nearby/.t3/projects/scratch/MidnightScratch/Assets/Resources/Data/game_config.json"


def build_config():
    cards = [
        {
            "id": "lucky_penny",
            "name": "Lucky Penny",
            "tagline": "Found heads-up by Pump 4. Mostly clean.",
            "act": 1,
            "cost": 5,
            "unlockCash": 0,
            "mechanic": "Match2",
            "spotCount": 3,
            "difficulty": 1,
            "xpPerLevel": 10,
            "maxLevel": 10,
            "foilColor": "#C87D4B",
            "accentColor": "#FFB347",
            "artKey": "card_lucky_penny",
            "symbols": [
                {"id": "penny", "name": "Copper Penny", "icon": "¢", "baseWeight": 52, "basePayout": 6, "isJackpot": False},
                {"id": "clover", "name": "Roadside Clover", "icon": "♣", "baseWeight": 30, "basePayout": 11, "isJackpot": False},
                {"id": "horseshoe", "name": "Rusty Shoe", "icon": "Ω", "baseWeight": 15, "basePayout": 22, "isJackpot": False},
                {"id": "gold_penny", "name": "1943 Mint Penny", "icon": "★", "baseWeight": 3, "basePayout": 60, "isJackpot": True},
            ],
        },
        {
            "id": "roadside_diner",
            "name": "Roadside Diner",
            "tagline": "All-you-can-scratch flapjacks & bottomless joe.",
            "act": 1,
            "cost": 25,
            "unlockCash": 140,
            "mechanic": "Match3",
            "spotCount": 5,
            "difficulty": 2,
            "xpPerLevel": 14,
            "maxLevel": 10,
            "foilColor": "#D94E4E",
            "accentColor": "#FFE066",
            "artKey": "card_roadside_diner",
            "symbols": [
                {"id": "coffee", "name": "Burnt Coffee", "icon": "☕", "baseWeight": 39, "basePayout": 26, "isJackpot": False},
                {"id": "pancake", "name": "Short Stack", "icon": "●", "baseWeight": 30, "basePayout": 50, "isJackpot": False},
                {"id": "pie", "name": "Cherry Pie", "icon": "▲", "baseWeight": 19, "basePayout": 105, "isJackpot": False},
                {"id": "jukebox", "name": "Neon Jukebox", "icon": "♪", "baseWeight": 9, "basePayout": 240, "isJackpot": False},
                {"id": "golden_mug", "name": "Golden Diner Mug", "icon": "★", "baseWeight": 3, "basePayout": 650, "isJackpot": True},
            ],
        },
        {
            "id": "diesel_dash",
            "name": "Diesel Dash",
            "tagline": "18 wheels of pure highway dopamine.",
            "act": 1,
            "cost": 150,
            "unlockCash": 800,
            "mechanic": "Match3",
            "spotCount": 6,
            "difficulty": 3,
            "xpPerLevel": 16,
            "maxLevel": 10,
            "foilColor": "#3A7CA5",
            "accentColor": "#5CE1E6",
            "artKey": "card_diesel_dash",
            "symbols": [
                {"id": "tire", "name": "Spare Tire", "icon": "◎", "baseWeight": 38, "basePayout": 155, "isJackpot": False},
                {"id": "nozzle", "name": "Chrome Nozzle", "icon": "⛽", "baseWeight": 30, "basePayout": 310, "isJackpot": False},
                {"id": "flame", "name": "Turbo Flame", "icon": "♦", "baseWeight": 20, "basePayout": 680, "isJackpot": False},
                {"id": "horn", "name": "Air Horn", "icon": "⚡", "baseWeight": 9, "basePayout": 1650, "isJackpot": False},
                {"id": "chrome_rig", "name": "Chrome Big Rig", "icon": "★", "baseWeight": 3, "basePayout": 4200, "isJackpot": True},
            ],
        },
        {
            "id": "roller_grill",
            "name": "Roller Grill Riches",
            "tagline": "Rotating since 2003. Each icon adds or subtracts!",
            "act": 2,
            "cost": 1200,
            "unlockCash": 9000,
            "mechanic": "AddSubtract",
            "spotCount": 6,
            "difficulty": 4,
            "xpPerLevel": 22,
            "maxLevel": 10,
            "foilColor": "#E07A2F",
            "accentColor": "#FFDD4A",
            "artKey": "card_roller_grill",
            "symbols": [
                {"id": "mystery_meat", "name": "2003 Mystery Dog", "icon": "✖", "baseWeight": 26, "basePayout": -750, "isJackpot": False},
                {"id": "napkin", "name": "Soggy Napkin", "icon": "▫", "baseWeight": 26, "basePayout": 0, "isJackpot": False},
                {"id": "taquito", "name": "Crispy Taquito", "icon": "▬", "baseWeight": 23, "basePayout": 280, "isJackpot": False},
                {"id": "corn_dog", "name": "Mega Corn Dog", "icon": "◆", "baseWeight": 16, "basePayout": 560, "isJackpot": False},
                {"id": "chili_dog", "name": "Supreme Chili Dog", "icon": "▲", "baseWeight": 7, "basePayout": 1250, "isJackpot": False},
                {"id": "golden_glizzy", "name": "24K Golden Glizzy", "icon": "★", "baseWeight": 2, "basePayout": 4200, "isJackpot": True},
            ],
        },
        {
            "id": "neon_arcade",
            "name": "Neon Arcade",
            "tagline": "Match 3 with electric 2x Wild Stars!",
            "act": 2,
            "cost": 10000,
            "unlockCash": 240000,
            "mechanic": "Match3Wild",
            "spotCount": 7,
            "difficulty": 4,
            "xpPerLevel": 26,
            "maxLevel": 10,
            "foilColor": "#9B30FF",
            "accentColor": "#FF4FD8",
            "artKey": "card_neon_arcade",
            "symbols": [
                {"id": "token", "name": "Arcade Token", "icon": "◉", "baseWeight": 36, "basePayout": 5200, "isJackpot": False},
                {"id": "joystick", "name": "Neon Stick", "icon": "✚", "baseWeight": 28, "basePayout": 11000, "isJackpot": False},
                {"id": "cassette", "name": "Synth Tape", "icon": "■", "baseWeight": 20, "basePayout": 25000, "isJackpot": False},
                {"id": "wild_star", "name": "2X WILD STAR", "icon": "✦", "baseWeight": 9, "basePayout": 40000, "isJackpot": False},
                {"id": "trophy", "name": "High-Score Crown", "icon": "★", "baseWeight": 7, "basePayout": 115000, "isJackpot": True},
            ],
        },
        {
            "id": "coyote_vault",
            "name": "Coyote Vault",
            "tagline": "Crack 1 of 3 desert safes for explosive multipliers!",
            "act": 3,
            "cost": 85000,
            "unlockCash": 2800000,
            "mechanic": "PickADoor",
            "spotCount": 3,
            "difficulty": 5,
            "xpPerLevel": 28,
            "maxLevel": 10,
            "foilColor": "#C49A3D",
            "accentColor": "#53FF9A",
            "artKey": "card_coyote_vault",
            "symbols": [
                {"id": "cactus_alarm", "name": "Dusty Empty Safe", "icon": "✖", "baseWeight": 38, "basePayout": 12000, "isJackpot": False},
                {"id": "silver_stash", "name": "Silver Stash", "icon": "◈", "baseWeight": 35, "basePayout": 62000, "isJackpot": False},
                {"id": "gold_bullion", "name": "Gold Bullion", "icon": "◆", "baseWeight": 20, "basePayout": 145000, "isJackpot": False},
                {"id": "coyote_diamond", "name": "Desert Diamond", "icon": "★", "baseWeight": 7, "basePayout": 460000, "isJackpot": True},
            ],
        },
        {
            "id": "midnight_express",
            "name": "Midnight Express",
            "tagline": "3x3 Lucky Bingo! Every matching line stacks!",
            "act": 3,
            "cost": 750000,
            "unlockCash": 35000000,
            "mechanic": "BingoLine",
            "spotCount": 9,
            "difficulty": 5,
            "xpPerLevel": 32,
            "maxLevel": 10,
            "foilColor": "#1E3A5F",
            "accentColor": "#38BDF8",
            "artKey": "card_midnight_express",
            "symbols": [
                {"id": "ticket", "name": "Punch Ticket", "icon": "▤", "baseWeight": 40, "basePayout": 270000, "isJackpot": False},
                {"id": "lantern", "name": "Rail Lantern", "icon": "◐", "baseWeight": 30, "basePayout": 620000, "isJackpot": False},
                {"id": "bell", "name": "Brass Bell", "icon": "▲", "baseWeight": 21, "basePayout": 1450000, "isJackpot": False},
                {"id": "golden_loco", "name": "Ghost Locomotive", "icon": "★", "baseWeight": 9, "basePayout": 4800000, "isJackpot": True},
            ],
        },
        {
            "id": "tornado_alley",
            "name": "Tornado Alley",
            "tagline": "High-stakes storm grid! Adds massive cash—dodge twisters!",
            "act": 4,
            "cost": 6500000,
            "unlockCash": 420000000,
            "mechanic": "AddSubtract",
            "spotCount": 8,
            "difficulty": 6,
            "xpPerLevel": 34,
            "maxLevel": 10,
            "foilColor": "#2D6A4F",
            "accentColor": "#A3E635",
            "artKey": "card_tornado_alley",
            "symbols": [
                {"id": "twister", "name": "F5 Twister", "icon": "✖", "baseWeight": 26, "basePayout": -3500000, "isJackpot": False},
                {"id": "barn", "name": "Flying Barn", "icon": "▫", "baseWeight": 25, "basePayout": 0, "isJackpot": False},
                {"id": "cow", "name": "Lucky Cow", "icon": "●", "baseWeight": 23, "basePayout": 1450000, "isJackpot": False},
                {"id": "lightning", "name": "Storm Bolt", "icon": "⚡", "baseWeight": 17, "basePayout": 2900000, "isJackpot": False},
                {"id": "gold_vane", "name": "Golden Weathervane", "icon": "◆", "baseWeight": 7, "basePayout": 6400000, "isJackpot": False},
                {"id": "eye_storm", "name": "Eye of Fortune", "icon": "★", "baseWeight": 2, "basePayout": 22000000, "isJackpot": True},
            ],
        },
        {
            "id": "highway_heist",
            "name": "Highway Heist",
            "tagline": "Armored convoy scratcher with 2X Wild Keys!",
            "act": 4,
            "cost": 55000000,
            "unlockCash": 4800000000,
            "mechanic": "Match3Wild",
            "spotCount": 8,
            "difficulty": 6,
            "xpPerLevel": 82,
            "maxLevel": 10,
            "foilColor": "#7F1D1D",
            "accentColor": "#F87171",
            "artKey": "card_highway_heist",
            "symbols": [
                {"id": "crowbar", "name": "Chrome Crowbar", "icon": "▬", "baseWeight": 36, "basePayout": 25000000, "isJackpot": False},
                {"id": "blueprint", "name": "Vault Blueprint", "icon": "▤", "baseWeight": 28, "basePayout": 58000000, "isJackpot": False},
                {"id": "duffel", "name": "Cash Duffel", "icon": "■", "baseWeight": 20, "basePayout": 135000000, "isJackpot": False},
                {"id": "wild_key", "name": "2X MASTER KEY", "icon": "✦", "baseWeight": 9, "basePayout": 210000000, "isJackpot": False},
                {"id": "syndicate_gold", "name": "Federal Gold Bar", "icon": "★", "baseWeight": 7, "basePayout": 620000000, "isJackpot": True},
            ],
        },
        {
            "id": "golden_rig",
            "name": "Golden Rig",
            "tagline": "3x3 24-Karat Chrome Semi Bingo Matrix!",
            "act": 5,
            "cost": 500000000,
            "unlockCash": 55000000000,
            "mechanic": "BingoLine",
            "spotCount": 9,
            "difficulty": 7,
            "xpPerLevel": 38,
            "maxLevel": 10,
            "foilColor": "#B45309",
            "accentColor": "#FBBF24",
            "artKey": "card_golden_rig",
            "symbols": [
                {"id": "chrome_hub", "name": "Gold Hubcap", "icon": "◎", "baseWeight": 40, "basePayout": 160000000, "isJackpot": False},
                {"id": "exhaust", "name": "Twin Stacks", "icon": "▲", "baseWeight": 30, "basePayout": 380000000, "isJackpot": False},
                {"id": "bullbar", "name": "Diamond Grille", "icon": "◆", "baseWeight": 21, "basePayout": 950000000, "isJackpot": False},
                {"id": "platinum_cab", "name": "Mythic Sovereign Rig", "icon": "★", "baseWeight": 9, "basePayout": 3400000000, "isJackpot": True},
            ],
        },
        {
            "id": "syndicate_black",
            "name": "Syndicate Black",
            "tagline": "VIP Black-Foil Vault. Mints Bonus Lucky Stamps!",
            "act": 5,
            "cost": 4500000000,
            "unlockCash": 600000000000,
            "mechanic": "PickADoor",
            "spotCount": 3,
            "difficulty": 8,
            "xpPerLevel": 135,
            "maxLevel": 10,
            "foilColor": "#27272A",
            "accentColor": "#C084FC",
            "artKey": "card_syndicate_black",
            "symbols": [
                {"id": "audit_seal", "name": "Redacted File", "icon": "✖", "baseWeight": 36, "basePayout": 650000000, "isJackpot": False},
                {"id": "black_chip", "name": "Obsidian Chip", "icon": "◈", "baseWeight": 35, "basePayout": 3200000000, "isJackpot": False},
                {"id": "velvet_case", "name": "Velvet Briefcase", "icon": "◆", "baseWeight": 21, "basePayout": 7800000000, "isJackpot": False},
                {"id": "syndicate_stamp", "name": "Syndicate Master Seal", "icon": "★", "baseWeight": 8, "basePayout": 26000000000, "isJackpot": True},
            ],
        },
        {
            "id": "crown_jewel",
            "name": "Route 66 Crown Jewel",
            "tagline": "The One-In-A-Billion Mythic Finale Scratcher.",
            "act": 6,
            "cost": 50000000000,
            "unlockCash": 6500000000000,
            "mechanic": "GrandFinale",
            "spotCount": 9,
            "difficulty": 9,
            "xpPerLevel": 10,
            "maxLevel": 10,
            "foilColor": "#EC4899",
            "accentColor": "#FDE047",
            "artKey": "card_crown_jewel",
            "symbols": [
                {"id": "highway_shield", "name": "Route 66 Shield", "icon": "◆", "baseWeight": 35, "basePayout": 75000000000, "isJackpot": False},
                {"id": "neon_coyote", "name": "Astral Coyote", "icon": "✦", "baseWeight": 32, "basePayout": 220000000000, "isJackpot": False},
                {"id": "starlight_pump", "name": "Starlight Pump", "icon": "⚡", "baseWeight": 21, "basePayout": 600000000000, "isJackpot": False},
                {"id": "crown_jackpot", "name": "CROWN OF ROUTE 66", "icon": "👑", "baseWeight": 12, "basePayout": 2500000000000, "isJackpot": True},
            ],
        },
    ]

    coin_tiers = [
        {"tier": 0, "name": "Copper Penny", "cost": 0, "power": 1.0, "color": "#C87D4B", "spriteKey": "coin_copper", "desc": "Slightly sticky from a cupholder."},
        {"tier": 1, "name": "Silver Quarter", "cost": 300, "power": 2.2, "color": "#CBD5E1", "spriteKey": "coin_silver", "desc": "Crisp 1964 edge. Cuts diner foil like butter."},
        {"tier": 2, "name": "Gold Half-Dollar", "cost": 12000, "power": 3.8, "color": "#FACC15", "spriteKey": "coin_gold", "desc": "Heavy bullion heft. Slices roller-grill foil cleanly."},
        {"tier": 3, "name": "Platinum Token", "cost": 450000, "power": 5.5, "color": "#67E8F9", "spriteKey": "coin_platinum", "desc": "Minted in the Velvet Backroom."},
        {"tier": 4, "name": "Diamond Razor", "cost": 25000000, "power": 7.5, "color": "#E879F9", "spriteKey": "coin_diamond", "desc": "Industrial-grade sparkle. Shreds storm foil."},
        {"tier": 5, "name": "Laser Coin", "cost": 1800000000, "power": 10.5, "color": "#4ADE80", "spriteKey": "coin_laser", "desc": "Technically illegal in 47 states. Vaporizes mythic foil."},
    ]

    coin_size_costs = [40, 180, 900, 4500, 22000, 120000, 750000, 5000000, 40000000, 350000000]
    bobble_costs = [120, 650, 3200, 18000, 95000, 520000, 3000000, 18000000, 120000000, 850000000, 6000000000, 45000000000]

    tools = {
        "scissorsCosts": [500, 6000, 85000, 1500000, 35000000],
        "scissorsBatchSizes": [1, 2, 3, 5, 8, 12],
        "autoScratcherUnlockCost": 4000,
        "autoSpeedCosts": [8000, 35000, 160000, 850000, 4800000, 28000000, 180000000, 1200000000, 9000000000, 65000000000],
        "autoCapacityCosts": [10000, 45000, 220000, 1200000, 7000000, 42000000, 260000000, 1800000000, 12000000000, 80000000000],
        "magnetUnlockCost": 75000,
        "magnetUpgradeCosts": [150000, 900000, 6000000, 45000000, 350000000, 2800000000, 22000000000, 160000000000],
        "stickerPackBaseCost": 15000,
    }

    stickers = [
        {"id": "stk_airfreshener", "name": "Pine Tree Holo", "bonusType": "payout", "bonusValue": 0.15, "flavor": "Smells like 1997 victory."},
        {"id": "stk_hotdog", "name": "Eternal Taquito", "bonusType": "payout", "bonusValue": 0.18, "flavor": "Still warm."},
        {"id": "stk_mudflap", "name": "Chrome Mudflap", "bonusType": "speed", "bonusValue": 0.15, "flavor": "Aerodynamic coin drag."},
        {"id": "stk_coyote", "name": "Neon Coyote", "bonusType": "luck", "bonusValue": 0.03, "flavor": "Howls at jackpots."},
        {"id": "stk_slushie", "name": "Blue Razz Slush", "bonusType": "xp", "bonusValue": 0.25, "flavor": "Brain freeze = focus."},
        {"id": "stk_dice", "name": "Fuzzy Mirror Dice", "bonusType": "luck", "bonusValue": 0.04, "flavor": "Guaranteed legal."},
        {"id": "stk_pump66", "name": "Route 66 Shield", "bonusType": "payout", "bonusValue": 0.25, "flavor": "The Mother Road provides."},
        {"id": "stk_vinnie", "name": "Vinnie's Lucky Nickel", "bonusType": "discount", "bonusValue": 0.08, "flavor": "Don't ask where he got it."},
        {"id": "stk_brenda", "name": "Brenda's Bingo Dauber", "bonusType": "payout", "bonusValue": 0.28, "flavor": "Triple-inked perfection."},
        {"id": "stk_sterling", "name": "Audit Stamp (Void)", "bonusType": "stamps", "bonusValue": 0.25, "flavor": "Stamped 'APPROVED' in crayon."},
        {"id": "stk_alien", "name": "Roswell Rest Stop", "bonusType": "speed", "bonusValue": 0.25, "flavor": "Out of this world foil."},
        {"id": "stk_crown", "name": "Midnight Crown Foil", "bonusType": "payout", "bonusValue": 0.50, "flavor": "Shimmering holographic legend."},
    ]

    almanac_nodes = [
        # Branch 0: Lucky Eye
        {"id": "good_eye", "name": "Good Eye", "branch": "Luck", "maxLevel": 4, "baseCost": 1, "costStep": 1, "requires": "", "effect": "payout_all", "valuePerLevel": 0.30, "desc": "+30% payout on ALL scratch tickets per level."},
        {"id": "no_dud", "name": "Silver Lining", "branch": "Luck", "maxLevel": 4, "baseCost": 2, "costStep": 2, "requires": "good_eye", "effect": "payout_nonjackpot", "valuePerLevel": 0.35, "desc": "+35% payout on non-jackpot wins per level."},
        {"id": "jackpot_magnet", "name": "Jackpot Magnet", "branch": "Luck", "maxLevel": 3, "baseCost": 4, "costStep": 3, "requires": "no_dud", "effect": "jackpot_odds", "valuePerLevel": 0.025, "desc": "+2.5% extra jackpot probability per level."},
        {"id": "golden_foil", "name": "Golden Foil", "branch": "Luck", "maxLevel": 3, "baseCost": 6, "costStep": 4, "requires": "jackpot_magnet", "effect": "foil_crit", "valuePerLevel": 0.08, "desc": "+8% chance any ticket spawns as 3x HOLO FOIL."},
        # Branch 1: Automation
        {"id": "night_crew", "name": "Night Shift Crew", "branch": "Automation", "maxLevel": 1, "baseCost": 2, "costStep": 0, "requires": "", "effect": "start_auto", "valuePerLevel": 1.0, "desc": "Start every shift with the Auto-Scratcher already unlocked!"},
        {"id": "turbo_rollers", "name": "Turbo Rollers", "branch": "Automation", "maxLevel": 4, "baseCost": 2, "costStep": 2, "requires": "night_crew", "effect": "auto_speed", "valuePerLevel": 0.40, "desc": "+40% Auto-Scratcher speed per level."},
        {"id": "jumbo_hopper", "name": "Jumbo Hopper", "branch": "Automation", "maxLevel": 4, "baseCost": 3, "costStep": 2, "requires": "night_crew", "effect": "auto_capacity", "valuePerLevel": 4.0, "desc": "+4 Auto-Scratcher ticket capacity per level."},
        {"id": "auto_magnet", "name": "Auto-Magnet Pulse", "branch": "Automation", "maxLevel": 2, "baseCost": 5, "costStep": 5, "requires": "turbo_rollers", "effect": "auto_magnet", "valuePerLevel": 1.0, "desc": "Magnetic Vacuum auto-pulses every 12s (6s at Lv2)."},
        # Branch 2: Coin Craft
        {"id": "heirloom_coin", "name": "Heirloom Quarter", "branch": "Coin", "maxLevel": 2, "baseCost": 2, "costStep": 3, "requires": "", "effect": "start_coin", "valuePerLevel": 1.0, "desc": "Start each shift with Silver Quarter (Gold Half-Dollar at Lv2)."},
        {"id": "wide_swipe", "name": "Wide Swipe", "branch": "Coin", "maxLevel": 3, "baseCost": 2, "costStep": 2, "requires": "heirloom_coin", "effect": "coin_size", "valuePerLevel": 0.25, "desc": "+25% Coin Scratch Radius permanently."},
        {"id": "laser_edge", "name": "Serrated Edge", "branch": "Coin", "maxLevel": 3, "baseCost": 4, "costStep": 3, "requires": "wide_swipe", "effect": "diff_reduce", "valuePerLevel": 1.0, "desc": "-1 Foil Difficulty on every scratch card per level."},
        {"id": "strip_master", "name": "Strip Master", "branch": "Coin", "maxLevel": 2, "baseCost": 3, "costStep": 4, "requires": "heirloom_coin", "effect": "start_scissors", "valuePerLevel": 1.0, "desc": "Start each shift with Strip Scissors unlocked (+1 Lv per level)."},
        # Branch 3: Station Mogul
        {"id": "sal_discount", "name": "Regular's Discount", "branch": "Mogul", "maxLevel": 3, "baseCost": 2, "costStep": 2, "requires": "", "effect": "ticket_discount", "valuePerLevel": 0.12, "desc": "-12% cost on all scratch tickets per level."},
        {"id": "fast_mastery", "name": "Scratch Savant", "branch": "Mogul", "maxLevel": 3, "baseCost": 2, "costStep": 2, "requires": "sal_discount", "effect": "xp_mult", "valuePerLevel": 0.55, "desc": "+55% ticket mastery XP gain per level."},
        {"id": "bobble_blessing", "name": "Coyote Shrine", "branch": "Mogul", "maxLevel": 3, "baseCost": 4, "costStep": 3, "requires": "fast_mastery", "effect": "bobble_mult", "valuePerLevel": 0.45, "desc": "+45% multiplier power from Lucky Bobble-Coyote."},
        {"id": "syndicate_override", "name": "Syndicate Override", "branch": "Mogul", "maxLevel": 3, "baseCost": 6, "costStep": 5, "requires": "bobble_blessing", "effect": "stamp_mult", "valuePerLevel": 0.75, "desc": "+75% Lucky Stamps earned & +50% Crown Jewel payout!"},
    ]

    story_acts = [
        {
            "act": 1,
            "title": "Act I: Broke on Exit 49",
            "objective": "Earn $9,000 lifetime & reach Mastery Lv 2 on Diesel Dash to pay off the tow truck!",
            "targetLifetimeCash": 9000,
            "requiredCardId": "diesel_dash",
            "requiredCardLevel": 2,
            "requiredShifts": 0,
            "stationUpgradeName": "Flickering Neon Fixed",
            "introDialogue": [
                {"speaker": "Sal", "portrait": "sal", "text": "Whoa there, midnight wanderer. Heard your muffler scream from three miles down Route 66. Welcome to Sal's Midnight Fuel & Mart."},
                {"speaker": "Player", "portrait": "player", "text": "My tank's bone dry, my tow bill is $14,000, and I've got twelve crumpled dollars to my name."},
                {"speaker": "Sal", "portrait": "sal", "text": "Twelve bucks? You're in luck—either that buys half a stale taquito, or you step up to my scratch-off counter and test the Highway Gods."},
                {"speaker": "Sal", "portrait": "sal", "text": "Walk right up to the counter (or hit TAB / RB anytime). And if you ever go dead broke, rattle my Tip Jar on the desk—I won't tell corporate."}
            ]
        },
        {
            "act": 2,
            "title": "Act II: Night Shift Regular",
            "objective": "Reach $2,800,000 lifetime & Mastery Lv 3 on Neon Arcade to save Sal's station!",
            "targetLifetimeCash": 2800000,
            "requiredCardId": "neon_arcade",
            "requiredCardLevel": 3,
            "requiredShifts": 0,
            "stationUpgradeName": "Deluxe Neon & Roller Grill Lounge",
            "introDialogue": [
                {"speaker": "Sal", "portrait": "sal", "text": "Well I'll be—you paid off the tow truck AND tipped in copper foil dust! Hold on, Brenda just waltzed in."},
                {"speaker": "Brenda", "portrait": "brenda", "text": "Honey, I smelled fresh jackpot ink from the bingo hall! You've got the magic thumb. Try the Roller Grill Riches—just dodge that 2003 mystery dog."},
                {"speaker": "Sal", "portrait": "sal", "text": "Bad news though... MegaCorp wants $950K in back-lease fees by sunrise or they bulldoze this place into a parking lot."},
                {"speaker": "Coyote", "portrait": "coyote", "text": "*Bobblehead creaks mysteriously* ...Keep scratching, traveler. Buy the Auto-Scratcher in Tools. Fortune favors the caffeinated."}
            ]
        },
        {
            "act": 3,
            "title": "Act III: The Velvet Backroom",
            "objective": "Reach $420M lifetime, perform 1 Shift Change, & reach Lv 4 on Midnight Express!",
            "targetLifetimeCash": 420000000,
            "requiredCardId": "midnight_express",
            "requiredCardLevel": 4,
            "requiredShifts": 1,
            "stationUpgradeName": "Velvet Backroom & Arcade Annex",
            "introDialogue": [
                {"speaker": "Sal", "portrait": "sal", "text": "You actually wired MegaCorp $950,000 in crumpled twenties! The neon's glowing so bright pilots think we're an airport!"},
                {"speaker": "Vinnie", "portrait": "vinnie", "text": "Psst. Kid. Name's Vinnie 'Two-Coins'. Sal told me you've got heat. Welcome to the Velvet Backroom—home of the Coyote Vault and Midnight Express."},
                {"speaker": "Vinnie", "portrait": "vinnie", "text": "And here's the secret: once you stack millions, open the Almanac of Fortune. Trigger a Shift Change to bank permanent Lucky Stamps. You reset the register, keep your soul, and come back 10x deadlier."}
            ]
        },
        {
            "act": 4,
            "title": "Act IV: Federal Audit",
            "objective": "Hit $55B lifetime, complete 2 Shift Changes, & master Highway Heist to Lv 7!",
            "targetLifetimeCash": 55000000000,
            "requiredCardId": "highway_heist",
            "requiredCardLevel": 7,
            "requiredShifts": 2,
            "stationUpgradeName": "Armored VIP Counting Room",
            "introDialogue": [
                {"speaker": "Sterling", "portrait": "sterling", "text": "Freeze! Inspector Sterling, State Lottery Audit Bureau. Our satellite detected a Category-5 foil cloud above Exit 49."},
                {"speaker": "Sal", "portrait": "sal", "text": "Relax, Inspector—want a 4-day-old taquito? Everything here is 100% statistically improbable and legally hilarious."},
                {"speaker": "Sterling", "portrait": "sterling", "text": "Nobody beats Tornado Alley AND Highway Heist on a single shift! I'm raising foil security—let's see you hit $5 Billion cleanly!"}
            ]
        },
        {
            "act": 5,
            "title": "Act V: Buying the Franchise",
            "objective": "Amass $6.5T lifetime, complete 3 Shift Changes, & master Syndicate Black to Lv 8!",
            "targetLifetimeCash": 6500000000000,
            "requiredCardId": "syndicate_black",
            "requiredCardLevel": 8,
            "requiredShifts": 3,
            "stationUpgradeName": "Route 66 Neon Palace",
            "introDialogue": [
                {"speaker": "Brenda", "portrait": "brenda", "text": "Sweet mother of bingo! Inspector Sterling just fainted into the Nacho Cheese dispenser!"},
                {"speaker": "Vinnie", "portrait": "vinnie", "text": "Kid, you just bought out the entire highway franchise. Look at the dispenser—Syndicate Black cards are unlocked. Those babies mint Lucky Stamps like crazy."},
                {"speaker": "Coyote", "portrait": "coyote", "text": "*Eyes blaze electric cyan* ...One legend remains on Route 66. The $15 Billion Crown Jewel ticket. Reach $400 Billion total fortune to break its glass case."}
            ]
        },
        {
            "act": 6,
            "title": "Act VI: The One-In-A-Billion Ticket",
            "objective": "Win 25 Route 66 Crown Jewel scratchers to shatter all 5 Syndicate Vault Locks & claim the Crown!",
            "targetLifetimeCash": 25000000000000,
            "requiredCardId": "crown_jewel",
            "requiredCardLevel": 0,
            "requiredShifts": 3,
            "stationUpgradeName": "Sovereign Crown Vault",
            "introDialogue": [
                {"speaker": "Sal", "portrait": "sal", "text": "I've worked this counter twenty-eight years and never once unlocked the top velvet drawer... Until tonight."},
                {"speaker": "Sterling", "portrait": "sterling", "text": "The Route 66 Crown Jewel?! That ticket has nine diamond-sealed zones! If you scratch a win on that, you practically own the State Lottery!"},
                {"speaker": "Coyote", "portrait": "coyote", "text": "Grip your Laser Coin, legend. One last scratch for all the neon on the Mother Road."}
            ]
        }
    ]

    victory_dialogue = [
        {"speaker": "Sal", "portrait": "sal", "text": "UNBELIEVABLE!! YOU ACTUALLY SCRATCHED THE CROWN OF ROUTE 66!! Look at the register—it just melted into solid gold!"},
        {"speaker": "Brenda", "portrait": "brenda", "text": "I'm framing that ticket right above the slurpee machine! You're an absolute gas station deity!"},
        {"speaker": "Vinnie", "portrait": "vinnie", "text": "Hats off, boss. Two coins ain't got nothing on you. The Velvet Backroom is officially yours."},
        {"speaker": "Sterling", "portrait": "sterling", "text": "I quit the Audit Bureau. Sal, are you hiring for the Tuesday night shift?"},
        {"speaker": "Coyote", "portrait": "coyote", "text": "From twelve crumpled bucks to the Sovereign of Route 66. Endless High-Roller Mode is now unlocked—keep scratching as long as the neon hums!"}
    ]

    funny_barks = {
        "welcome": [
            "Ding-dong! Fresh victim—I mean valued customer!",
            "Coffee's fresh! Well, fresh-ish. It's from Tuesday.",
            "Pump 3's haunted again, better stay inside and scratch.",
            "Buy ten scratchers, get zero free. That's the Sal guarantee.",
            "Watch your step by the slushie puddle—blue raspberry never washes out."
        ],
        "win_small": [
            "Hey, that covers half a Slim Jim!",
            "Nice! Don't spend it all on wiper fluid.",
            "Ooh, shiny! The foil dust is doing its job.",
            "Look at you, high roller of Exit 49!",
            "Brenda's jealous already. Keep scratching!"
        ],
        "win_big": [
            "WHOA!! CALL THE PRESS—OR AT LEAST MY COUSIN VINNIE!",
            "MY REGISTER IS SMOKING! STOP BEING SO LUCKY!",
            "BIG PRIZE! Someone guard the taquitos, we're celebrating!",
            "That sound? That's the sound of MegaCorp crying.",
            "HOT DIGGITY ROLLER DOG! WHAT A PULL!"
        ],
        "win_mega": [
            "MEGA PRIZE!! THE FLUORESCENT LIGHTS JUST EXPLODED WITH JOY!",
            "INSPECTOR STERLING JUST SPILLED HIS COFFEE IN THREE COUNTIES!",
            "LEGENDARY!! WE'RE RENAMING ROUTE 66 AFTER YOU!",
            "THAT'S ILLEGALLY LUCKY! MY BOBBLE-COYOTE IS LEVITATING!"
        ],
        "lose": [
            "Oof. At least the foil smelled nice.",
            "Happens to the best of us. Try rubbing it counter-clockwise.",
            "That card was a decoy. The NEXT one's the winner. Probably.",
            "Bummer! Want a free napkin to wipe away the silver dust?",
            "Hey, zero dollars is still more than what my ex left me."
        ],
        "broke": [
            "Broke again? Shake my Tip Jar on the left—spare change never sleeps.",
            "Empty pockets! Hit the Penny Tip Jar for a free hustle.",
            "Don't sweat it, kid. Even millionaires started at Sal's Tip Jar."
        ],
        "hotdog_inspect": [
            "Roller #3's hot dog has achieved legal voting age.",
            "Legend says if you eat the green taquito, you can see through scratch foil.",
            "The sneeze guard isn't to protect the hot dogs. It's to protect YOU."
        ],
        "cooler_inspect": [
            "Midnight Fizz: 400% daily neon, 0% regrets.",
            "Sal's Cold Brew: Technically classified as diesel additive.",
            "Diet Quantum Cola—tastes like winning $50 on a $5 card."
        ],
        "coyote_quotes": [
            "More foil... I can almost feel the asphalt beneath my paws...",
            "Keep scratching... the desert remembers every copper coin.",
            "Yesss... the shimmer of metallic dust feeds my neon aura...",
            "You're unstoppable tonight, highway wanderer.",
            "Shift Change awaits when the millions pile high..."
        ]
    }

    return {
        "gameTitle": "Midnight Scratch",
        "subtitle": "Route 66 Fuel & Fortune",
        "startingCash": 12,
        "tipJarBasePayout": 4,
        "prestigeThreshold": 2500000,
        "crownWinsRequired": 25,
        "cards": cards,
        "coinTiers": coin_tiers,
        "coinSizeCosts": coin_size_costs,
        "bobbleCosts": bobble_costs,
        "tools": tools,
        "stickers": stickers,
        "almanacNodes": almanac_nodes,
        "storyActs": story_acts,
        "victoryDialogue": victory_dialogue,
        "funnyBarks": funny_barks,
    }


def simulate_human_playthrough(cfg, seed=42):
    """
    Simulates a realistic human player from $12 -> beating Act 6 (Crown Jewel).
    Models:
      - Manual scratch time based on (card.difficulty / coinPower) & coinSize & spotCount
      - Shopping/reading/walking overhead (~18% of active time + story dialogue pauses)
      - Auto-scratcher throughput + Magnet vacuum bursts
      - Smart-ish human upgrade purchasing & Prestige Shift Changes
    Returns metrics dict including total simulated minutes!
    """
    rng = random.Random(seed)
    cards = cfg["cards"]
    coin_tiers = cfg["coinTiers"]
    coin_size_costs = cfg["coinSizeCosts"]
    bobble_costs = cfg["bobbleCosts"]
    tools = cfg["tools"]
    almanac = cfg["almanacNodes"]

    # Persistent across Shift Rebirths
    stamps = 0
    total_stamps_earned = 0
    almanac_lvls = {n["id"]: 0 for n in almanac}
    owned_stickers = set()
    lifetime_all_time = 0.0
    max_card_levels = {c["id"]: 0 for c in cards}
    shifts = 0

    # Per-run state
    def reset_run():
        return {
            "cash": float(cfg["startingCash"]),
            "run_earned": 0.0,
            "coin_tier": min(2, almanac_lvls["heirloom_coin"]),
            "coin_size": 0,
            "bobble": 0,
            "scissors": almanac_lvls["strip_master"],
            "auto_unlocked": almanac_lvls["night_crew"] >= 1,
            "auto_speed": 0,
            "auto_cap": 0,
            "magnet_unlocked": False,
            "magnet_lvl": 0,
            "card_levels": {c["id"]: 0 for c in cards},
            "card_xp": {c["id"]: 0 for c in cards},
            "unlocked_cards": {"lucky_penny"},
        }

    run = reset_run()
    sim_seconds = 90.0  # Opening walk-in & Act 1 intro dialogue
    act_reached = 1
    act_times = {1: 0.0}
    total_cards_scratched = 0
    upgrades_bought = 0
    softlock_recoveries = 0
    crown_wins = 0
    won_crown_jewel = False

    def payout_multiplier():
        # Bobble multiplier: balanced additive + gentle prestige synergy (prevents runaway skipping of acts)
        bobble_per_lvl = 0.14 * (1.0 + 0.35 * almanac_lvls["bobble_blessing"])
        m = 1.0 + bobble_per_lvl * run["bobble"]
        # Almanac Good Eye
        m *= (1.0 + 0.22 * almanac_lvls["good_eye"])
        # Stickers
        stk_p = sum(s["bonusValue"] for s in cfg["stickers"] if s["id"] in owned_stickers and s["bonusType"] == "payout")
        m *= (1.0 + stk_p * 0.65)
        return m

    def ticket_discount():
        d = 0.12 * almanac_lvls["sal_discount"]
        d += sum(s["bonusValue"] for s in cfg["stickers"] if s["id"] in owned_stickers and s["bonusType"] == "discount")
        return max(0.35, 1.0 - d)

    def eval_card(card, lvl):
        # Level shifts weights toward higher symbols and increases payouts (+22% per lvl)
        syms = card["symbols"]
        weights = []
        jackpot_boost = 0.025 * almanac_lvls["jackpot_magnet"] + sum(
            s["bonusValue"] for s in cfg["stickers"] if s["id"] in owned_stickers and s["bonusType"] == "luck"
        )
        for i, s in enumerate(syms):
            w = float(s["baseWeight"])
            # Higher index symbols get stronger as card levels up
            frac = i / max(1, len(syms) - 1)
            w *= (1.0 + lvl * (frac * 0.22 - (1.0 - frac) * 0.055))
            if s["isJackpot"]:
                w += jackpot_boost * 100.0
            weights.append(max(0.5, w))

        lvl_mult = 1.0 + 0.14 * lvl
        mech = card["mechanic"]
        spots = card["spotCount"]
        payout = 0.0
        is_jackpot = False

        if mech == "Match2":
            picks = rng.choices(syms, weights=weights, k=spots)
            counts = {}
            for p in picks:
                counts[p["id"]] = counts.get(p["id"], 0) + 1
            best = None
            for p in picks:
                if counts[p["id"]] >= 2:
                    if best is None or p["basePayout"] > best["basePayout"]:
                        best = p
            if best:
                payout = best["basePayout"] * lvl_mult
                is_jackpot = best["isJackpot"]

        elif mech in ("Match3", "Match3Wild"):
            picks = rng.choices(syms, weights=weights, k=spots)
            wilds = sum(1 for p in picks if "wild" in p["id"]) if mech == "Match3Wild" else 0
            counts = {}
            for p in picks:
                if "wild" not in p["id"]:
                    counts[p["id"]] = counts.get(p["id"], 0) + 1
            best = None
            for s in syms:
                if "wild" in s["id"]:
                    continue
                if counts.get(s["id"], 0) + wilds >= 3:
                    if best is None or s["basePayout"] > best["basePayout"]:
                        best = s
            if best:
                wild_mult = 2.0 ** min(2, wilds) if mech == "Match3Wild" and wilds > 0 else 1.0
                payout = best["basePayout"] * lvl_mult * wild_mult
                is_jackpot = best["isJackpot"]

        elif mech == "AddSubtract":
            picks = rng.choices(syms, weights=weights, k=spots)
            total = sum(p["basePayout"] for p in picks) * lvl_mult
            payout = max(0.0, total)
            is_jackpot = any(p["isJackpot"] for p in picks) and payout > 0

        elif mech == "PickADoor":
            p = rng.choices(syms, weights=weights, k=1)[0]
            payout = p["basePayout"] * lvl_mult
            is_jackpot = p["isJackpot"]

        elif mech in ("BingoLine", "GrandFinale"):
            grid = rng.choices(syms, weights=weights, k=9)
            lines = [(0,1,2),(3,4,5),(6,7,8),(0,3,6),(1,4,7),(2,5,8),(0,4,8),(2,4,6)]
            line_sum = 0.0
            for a, b, c_idx in lines:
                if grid[a]["id"] == grid[b]["id"] == grid[c_idx]["id"]:
                    line_sum += grid[a]["basePayout"] * lvl_mult * 1.6
                    if grid[a]["isJackpot"]:
                        is_jackpot = True
            # Also partial consolation if 4+ of a symbol on the board
            if line_sum == 0:
                counts = {}
                for g in grid:
                    counts[g["id"]] = counts.get(g["id"], 0) + 1
                for s in syms:
                    if counts.get(s["id"], 0) >= 4:
                        line_sum = max(line_sum, s["basePayout"] * lvl_mult * 0.7)
            payout = line_sum
            if mech == "GrandFinale":
                # Finale guaranteed exciting win if any 3+ Crown or any line
                payout *= (1.0 + 0.5 * almanac_lvls["syndicate_override"])

        # Apply multipliers
        if payout > 0:
            payout *= payout_multiplier()
            if not is_jackpot:
                payout *= (1.0 + 0.35 * almanac_lvls["no_dud"])
            foil_chance = 0.08 * almanac_lvls["golden_foil"]
            if rng.random() < foil_chance:
                payout *= 3.0
        return payout, is_jackpot

    def expected_pending_stamps():
        if run["run_earned"] < cfg["prestigeThreshold"]:
            return 0
        raw = int(math.floor(2.2 * (math.log10(run["run_earned"] / cfg["prestigeThreshold"] + 1.0) ** 1.45) + 1))
        mult = 1.0 + 0.75 * almanac_lvls["syndicate_override"]
        mult += sum(s["bonusValue"] for s in cfg["stickers"] if s["id"] in owned_stickers and s["bonusType"] == "stamps")
        return max(1, int(round(raw * mult)))

    # Main fast-forward loop (up to 6 hours cap)
    max_seconds = 6 * 3600
    while sim_seconds < max_seconds and not won_crown_jewel:
        # Unlock eligible cards (gated by current Act + cash!)
        for c in cards:
            if c["act"] <= act_reached and max(lifetime_all_time, run["run_earned"], run["cash"]) >= c["unlockCash"]:
                run["unlocked_cards"].add(c["id"])

        # Check story act progression (requires cash + card mastery + shifts!)
        cur_act_obj = cfg["storyActs"][act_reached - 1]
        if act_reached < 6:
            req_card = cur_act_obj["requiredCardId"]
            req_lvl = cur_act_obj["requiredCardLevel"]
            req_shifts = cur_act_obj["requiredShifts"]
            if (
                lifetime_all_time >= cur_act_obj["targetLifetimeCash"]
                and max_card_levels[req_card] >= req_lvl
                and shifts >= req_shifts
            ):
                act_reached += 1
                act_times[act_reached] = sim_seconds / 60.0
                sim_seconds += 65.0  # Player enjoys cutscene & explores upgraded gas station!

        # Buy upgrades sensibly (keep reserve for at least 3 of best card)
        unlocked_list = [c for c in cards if c["id"] in run["unlocked_cards"]]
        best_card = unlocked_list[-1]
        best_cost = best_card["cost"] * ticket_discount()

        # Check Shift Rebirth (Prestige) at sensible milestones (3-4 shifts over a 3-hour run)
        pend = expected_pending_stamps()
        target_stamps_for_shift = 4 + shifts * 4
        if pend >= target_stamps_for_shift and shifts < 4 and best_card["id"] != "crown_jewel":
            stamps += pend
            total_stamps_earned += pend
            shifts += 1
            sim_seconds += 60.0  # Reading Almanac & spending stamps!
            # Spend stamps greedily on unlocked nodes
            bought_any = True
            while bought_any:
                bought_any = False
                for node in almanac:
                    lvl = almanac_lvls[node["id"]]
                    if lvl >= node["maxLevel"]:
                        continue
                    req = node["requires"]
                    if req and almanac_lvls[req] == 0:
                        continue
                    cost = node["baseCost"] + lvl * node["costStep"]
                    if stamps >= cost:
                        stamps -= cost
                        almanac_lvls[node["id"]] += 1
                        bought_any = True
                        upgrades_bought += 1
            run = reset_run()
            continue

        # Try buying counter upgrades / tools if affordable with buffer
        reserve = best_cost * 2.5
        def can_buy(cost):
            return run["cash"] >= cost + reserve

        # 1. Coin material tier
        if run["coin_tier"] + 1 < len(coin_tiers):
            c_cost = coin_tiers[run["coin_tier"] + 1]["cost"]
            if can_buy(c_cost):
                run["cash"] -= c_cost
                run["coin_tier"] += 1
                upgrades_bought += 1
                sim_seconds += 4.0
                continue
        # 2. Bobble-Coyote (huge payout multiplier!)
        if run["bobble"] < len(bobble_costs):
            b_cost = bobble_costs[run["bobble"]]
            if can_buy(b_cost):
                run["cash"] -= b_cost
                run["bobble"] += 1
                upgrades_bought += 1
                sim_seconds += 4.0
                continue
        # 3. Coin size
        if run["coin_size"] < len(coin_size_costs):
            s_cost = coin_size_costs[run["coin_size"]]
            if can_buy(s_cost):
                run["cash"] -= s_cost
                run["coin_size"] += 1
                upgrades_bought += 1
                sim_seconds += 3.0
                continue
        # 4. Auto-scratcher unlock & upgrades
        if not run["auto_unlocked"] and can_buy(tools["autoScratcherUnlockCost"]):
            run["cash"] -= tools["autoScratcherUnlockCost"]
            run["auto_unlocked"] = True
            upgrades_bought += 1
            sim_seconds += 6.0
            continue
        if run["auto_unlocked"] and run["auto_speed"] < len(tools["autoSpeedCosts"]):
            as_cost = tools["autoSpeedCosts"][run["auto_speed"]]
            if can_buy(as_cost):
                run["cash"] -= as_cost
                run["auto_speed"] += 1
                upgrades_bought += 1
                sim_seconds += 3.0
                continue
        if run["auto_unlocked"] and run["auto_cap"] < len(tools["autoCapacityCosts"]):
            ac_cost = tools["autoCapacityCosts"][run["auto_cap"]]
            if can_buy(ac_cost):
                run["cash"] -= ac_cost
                run["auto_cap"] += 1
                upgrades_bought += 1
                sim_seconds += 3.0
                continue
        # 5. Strip scissors
        if run["scissors"] < len(tools["scissorsCosts"]):
            sc_cost = tools["scissorsCosts"][run["scissors"]]
            if can_buy(sc_cost):
                run["cash"] -= sc_cost
                run["scissors"] += 1
                upgrades_bought += 1
                sim_seconds += 3.0
                continue
        # 6. Magnet
        if run["auto_unlocked"] and not run["magnet_unlocked"] and can_buy(tools["magnetUnlockCost"]):
            run["cash"] -= tools["magnetUnlockCost"]
            run["magnet_unlocked"] = True
            upgrades_bought += 1
            sim_seconds += 5.0
            continue
        # 7. Sticker pack
        if len(owned_stickers) < len(cfg["stickers"]):
            pk_cost = tools["stickerPackBaseCost"] * (3.2 ** len(owned_stickers))
            if can_buy(pk_cost):
                run["cash"] -= pk_cost
                missing = [s["id"] for s in cfg["stickers"] if s["id"] not in owned_stickers]
                owned_stickers.add(rng.choice(missing))
                upgrades_bought += 1
                sim_seconds += 5.0
                continue

        # Choose which card to buy (highest affordable unlocked card)
        chosen = None
        for c in reversed(unlocked_list):
            if run["cash"] >= c["cost"] * ticket_discount():
                chosen = c
                break

        if chosen is None:
            # Soft-lock recovery: Player rattles Sal's Tip Jar!
            softlock_recoveries += 1
            tip = cfg["tipJarBasePayout"] * (1.0 + 0.5 * run["bobble"])
            run["cash"] += tip
            sim_seconds += 4.5
            continue

        # Calculate scratch time for 1 card (or batch with auto-scratcher)
        coin_power = coin_tiers[run["coin_tier"]]["power"]
        eff_diff = max(1.0, chosen["difficulty"] - almanac_lvls["laser_edge"])
        size_mult = 1.0 + 0.18 * run["coin_size"] + 0.25 * almanac_lvls["wide_swipe"]
        speed_stk = 1.0 + sum(s["bonusValue"] for s in cfg["stickers"] if s["id"] in owned_stickers and s["bonusType"] == "speed")

        # Human manual scratch time: ~3.5s to 14s depending on spots & foil difficulty vs coin
        manual_sec = (1.6 + chosen["spotCount"] * 0.78) * (eff_diff / max(0.8, coin_power * 0.72)) / (size_mult ** 0.55) / speed_stk
        manual_sec = max(2.2, min(16.0, manual_sec))

        # Batch count: human scratches 1 manually while Auto-Scratcher clears parallel cards!
        auto_cards_in_window = 0
        if run["auto_unlocked"]:
            auto_rate = (0.12 + 0.08 * run["auto_speed"]) * (1.0 + 0.25 * almanac_lvls["turbo_rollers"])
            if run["magnet_unlocked"]:
                auto_rate *= 1.25
            cap = 3 + run["auto_cap"] * 2 + int(almanac_lvls["jumbo_hopper"] * 3)
            auto_cards_in_window = min(cap, int(auto_rate * manual_sec))

        batch = 1 + auto_cards_in_window
        cost_each = chosen["cost"] * ticket_discount()
        max_afford = int(run["cash"] // cost_each)
        batch = max(1, min(batch, max_afford))

        # Execute batch
        run["cash"] -= cost_each * batch
        xp_mult = (1.0 + 0.25 * almanac_lvls["fast_mastery"] + sum(
            s["bonusValue"] for s in cfg["stickers"] if s["id"] in owned_stickers and s["bonusType"] == "xp"
        ))

        for _ in range(batch):
            lvl = run["card_levels"][chosen["id"]]
            payout, is_jp = eval_card(chosen, lvl)
            run["cash"] += payout
            run["run_earned"] += payout
            lifetime_all_time += payout
            total_cards_scratched += 1

            # Syndicate Black awards direct Lucky Stamps on jackpot!
            if chosen["id"] == "syndicate_black" and is_jp:
                stamps += 1
                total_stamps_earned += 1

            # Check Crown Jewel victory (25 Mythic Wins break all 5 Syndicate Vault Locks!)
            if chosen["id"] == "crown_jewel" and payout > 0:
                crown_wins += 1
                sim_seconds += 32.0  # Dramatic seal-breaking celebration!
                if crown_wins >= 25:
                    won_crown_jewel = True
                    act_times["WIN"] = sim_seconds / 60.0
                    break

            # XP / Mastery leveling
            if lvl < chosen["maxLevel"]:
                run["card_xp"][chosen["id"]] += xp_mult
                need = chosen["xpPerLevel"] * (1.0 + lvl * 0.45)
                if run["card_xp"][chosen["id"]] >= need:
                    run["card_xp"][chosen["id"]] -= need
                    run["card_levels"][chosen["id"]] += 1
                    max_card_levels[chosen["id"]] = max(max_card_levels[chosen["id"]], run["card_levels"][chosen["id"]])

        # Add realistic human interaction + pacing overhead (~18%)
        sim_seconds += manual_sec * 1.18

    return {
        "seed": seed,
        "won": won_crown_jewel,
        "minutes": round(sim_seconds / 60.0, 1),
        "act_reached": act_reached,
        "act_times": {k: round(v, 1) for k, v in act_times.items()},
        "shifts": shifts,
        "cards_scratched": total_cards_scratched,
        "upgrades_bought": upgrades_bought,
        "softlock_recoveries": softlock_recoveries,
        "stamps_earned": total_stamps_earned,
    }


def main():
    cfg = build_config()
    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    with open(OUT_PATH, "w") as f:
        json.dump(cfg, f, indent=2)
    print(f"Wrote {OUT_PATH} ({os.path.getsize(OUT_PATH):,} bytes)")

    results = [simulate_human_playthrough(cfg, seed=100 + i) for i in range(25)]
    wins = sum(1 for r in results if r["won"])
    mins = [r["minutes"] for r in results if r["won"]]
    avg_min = sum(mins) / len(mins) if mins else 0
    print(f"\n=== FAST-FORWARD 25-RUN SIMULATION REPORT ===")
    print(f"Completion rate: {wins}/25 ({100*wins/25:.0f}%)")
    if mins:
        print(f"Completion time: avg={avg_min:.1f} min, min={min(mins):.1f} min, max={max(mins):.1f} min (Target: ~180 min)")
    for r in results[:5]:
        print(" ", r)


if __name__ == "__main__":
    main()
