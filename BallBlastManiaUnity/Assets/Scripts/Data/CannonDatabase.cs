using System.Collections.Generic;
using UnityEngine;

namespace BallBlastMania.Data
{
    public struct CannonSpec
    {
        public CannonType Type;
        public string DisplayName;
        public int StarCost;
        public Color Primary;
        public Color Accent;
        public Color Dark;
        public Color Glow;
        public float Metallic;
        public float Smoothness;
        public string BonusDescription;
        public float DamageBonus;
        public float FireRateBonus;
        public float CoinBonus;
        public float PowerUpDurationBonus;
        public bool HasPiercing;
        public bool HasExplosive;
        public float CritBonus;
        public bool HasAutoRevive;
    }

    public struct PowerUpSpec
    {
        public PowerUpType Type;
        public string Label;
        public Color Color;
        public float Duration;
        public string Symbol;
    }

    public static class CannonDatabase
    {
        private static readonly Dictionary<CannonType, CannonSpec> Specs = new()
        {
            [CannonType.Classic] = new CannonSpec
            {
                Type = CannonType.Classic, DisplayName = "Classic", StarCost = 0,
                Primary = Hex(0x5D6D7E), Accent = Hex(0x85929E), Dark = Hex(0x2D3748), Glow = Hex(0xFFAA00),
                Metallic = 0.65f, Smoothness = 0.55f,
                BonusDescription = "Balanced starter cannon"
            },
            [CannonType.Bronze] = new CannonSpec
            {
                Type = CannonType.Bronze, DisplayName = "Bronze", StarCost = 25,
                Primary = Hex(0xCD7F32), Accent = Hex(0xDDA15E), Dark = Hex(0x8B5A2B), Glow = Hex(0xFF8C00),
                Metallic = 0.80f, Smoothness = 0.68f,
                BonusDescription = "+5% DMG, +5% Fire, +10% Coins",
                DamageBonus = 0.05f, FireRateBonus = 0.05f, CoinBonus = 0.10f
            },
            [CannonType.Silver] = new CannonSpec
            {
                Type = CannonType.Silver, DisplayName = "Silver", StarCost = 50,
                Primary = Hex(0xB8C2CC), Accent = Hex(0xE2E8F0), Dark = Hex(0x64748B), Glow = Hex(0x93C5FD),
                Metallic = 0.90f, Smoothness = 0.80f,
                BonusDescription = "+10% DMG, +15% Fire, +10% Coins",
                DamageBonus = 0.10f, FireRateBonus = 0.15f, CoinBonus = 0.10f
            },
            [CannonType.Gold] = new CannonSpec
            {
                Type = CannonType.Gold, DisplayName = "Gold", StarCost = 75,
                Primary = Hex(0xDAA520), Accent = Hex(0xFFD700), Dark = Hex(0x8B6914), Glow = Hex(0xFFEE58),
                Metallic = 0.92f, Smoothness = 0.84f,
                BonusDescription = "+20% DMG, +15% Fire, +15% Coins",
                DamageBonus = 0.20f, FireRateBonus = 0.15f, CoinBonus = 0.15f, PowerUpDurationBonus = 0.10f
            },
            [CannonType.Ruby] = new CannonSpec
            {
                Type = CannonType.Ruby, DisplayName = "Ruby", StarCost = 100,
                Primary = Hex(0xC0392B), Accent = Hex(0xE74C3C), Dark = Hex(0x7B241C), Glow = Hex(0xFF4444),
                Metallic = 0.55f, Smoothness = 0.90f,
                BonusDescription = "+25% DMG, +15% Fire, Explosive",
                DamageBonus = 0.25f, FireRateBonus = 0.15f, CoinBonus = 0.15f, PowerUpDurationBonus = 0.10f,
                HasExplosive = true
            },
            [CannonType.Emerald] = new CannonSpec
            {
                Type = CannonType.Emerald, DisplayName = "Emerald", StarCost = 125,
                Primary = Hex(0x27AE60), Accent = Hex(0x2ECC71), Dark = Hex(0x1A7A42), Glow = Hex(0x44FF88),
                Metallic = 0.55f, Smoothness = 0.90f,
                BonusDescription = "+25% DMG, +20% Fire, +25% PwrUp",
                DamageBonus = 0.25f, FireRateBonus = 0.20f, CoinBonus = 0.20f, PowerUpDurationBonus = 0.25f
            },
            [CannonType.Sapphire] = new CannonSpec
            {
                Type = CannonType.Sapphire, DisplayName = "Sapphire", StarCost = 150,
                Primary = Hex(0x2980B9), Accent = Hex(0x5DADE2), Dark = Hex(0x1A5276), Glow = Hex(0x44AAFF),
                Metallic = 0.60f, Smoothness = 0.92f,
                BonusDescription = "+30% DMG, +20% Fire, Piercing",
                DamageBonus = 0.30f, FireRateBonus = 0.20f, CoinBonus = 0.20f, PowerUpDurationBonus = 0.25f,
                HasPiercing = true
            },
            [CannonType.Diamond] = new CannonSpec
            {
                Type = CannonType.Diamond, DisplayName = "Diamond", StarCost = 200,
                Primary = Hex(0xD5E8F0), Accent = Hex(0xF8FAFC), Dark = Hex(0x94A3B8), Glow = Hex(0xE0F7FA),
                Metallic = 0.45f, Smoothness = 0.98f,
                BonusDescription = "+35% DMG, +25% Fire, Pierce+Explode",
                DamageBonus = 0.35f, FireRateBonus = 0.25f, CoinBonus = 0.30f, PowerUpDurationBonus = 0.30f,
                HasPiercing = true, HasExplosive = true
            },
            [CannonType.Platinum] = new CannonSpec
            {
                Type = CannonType.Platinum, DisplayName = "Platinum", StarCost = 250,
                Primary = Hex(0xB8C5D4), Accent = Hex(0xE2EBF4), Dark = Hex(0x7A8FA0), Glow = Hex(0xC7D2FE),
                Metallic = 0.95f, Smoothness = 0.88f,
                BonusDescription = "+35% DMG, +28% Fire, +25% Coins, Pierce",
                DamageBonus = 0.35f, FireRateBonus = 0.28f, CoinBonus = 0.25f, PowerUpDurationBonus = 0.30f,
                HasPiercing = true
            },
            [CannonType.Obsidian] = new CannonSpec
            {
                Type = CannonType.Obsidian, DisplayName = "Obsidian", StarCost = 300,
                Primary = Hex(0x262630), Accent = Hex(0x424254), Dark = Hex(0x111118), Glow = Hex(0xA855F7),
                Metallic = 0.72f, Smoothness = 0.88f,
                BonusDescription = "+40% DMG, +25% Fire, Explosive, +15% Crit",
                DamageBonus = 0.40f, FireRateBonus = 0.25f, CoinBonus = 0.20f, PowerUpDurationBonus = 0.15f,
                HasExplosive = true, CritBonus = 0.15f
            },
            [CannonType.Phoenix] = new CannonSpec
            {
                Type = CannonType.Phoenix, DisplayName = "Phoenix", StarCost = 400,
                Primary = Hex(0xFF6F00), Accent = Hex(0xFFAB00), Dark = Hex(0xBF360C), Glow = Hex(0xFFDD00),
                Metallic = 0.78f, Smoothness = 0.82f,
                BonusDescription = "+40% DMG, +30% Fire, +30% Coins, Auto-Revive",
                DamageBonus = 0.40f, FireRateBonus = 0.30f, CoinBonus = 0.30f, PowerUpDurationBonus = 0.35f,
                HasAutoRevive = true
            },
            [CannonType.Cosmic] = new CannonSpec
            {
                Type = CannonType.Cosmic, DisplayName = "Cosmic", StarCost = 500,
                Primary = Hex(0x1A237E), Accent = Hex(0x5C6BC0), Dark = Hex(0x0D1442), Glow = Hex(0x00E5FF),
                Metallic = 0.85f, Smoothness = 0.94f,
                BonusDescription = "+50% DMG, +35% Fire, Pierce+Explode, +20% Crit",
                DamageBonus = 0.50f, FireRateBonus = 0.35f, CoinBonus = 0.35f, PowerUpDurationBonus = 0.40f,
                HasPiercing = true, HasExplosive = true, CritBonus = 0.20f
            }
        };

        private static readonly Dictionary<PowerUpType, PowerUpSpec> PowerUps = new()
        {
            [PowerUpType.TripleShot] = new PowerUpSpec { Type = PowerUpType.TripleShot, Label = "TRIPLE", Color = Hex(0x3498DB), Duration = 8f, Symbol = "T" },
            [PowerUpType.RapidFire] = new PowerUpSpec { Type = PowerUpType.RapidFire, Label = "RAPID", Color = Hex(0xE74C3C), Duration = 6f, Symbol = "R" },
            [PowerUpType.Shield] = new PowerUpSpec { Type = PowerUpType.Shield, Label = "SHIELD", Color = Hex(0x2ECC71), Duration = 12f, Symbol = "S" },
            [PowerUpType.Freeze] = new PowerUpSpec { Type = PowerUpType.Freeze, Label = "FREEZE", Color = Hex(0x00BCD4), Duration = 5f, Symbol = "F" },
            [PowerUpType.Magnet] = new PowerUpSpec { Type = PowerUpType.Magnet, Label = "MAGNET", Color = Hex(0xFF69B4), Duration = 8f, Symbol = "M" },
            [PowerUpType.MegaBlast] = new PowerUpSpec { Type = PowerUpType.MegaBlast, Label = "MEGA", Color = Hex(0xFF6F00), Duration = 4f, Symbol = "X" }
        };

        public static CannonSpec Get(CannonType type) => Specs[type];
        public static PowerUpSpec GetPowerUp(PowerUpType type) => PowerUps[type];

        public static readonly CannonType[] AllCannons =
        {
            CannonType.Classic, CannonType.Bronze, CannonType.Silver, CannonType.Gold,
            CannonType.Ruby, CannonType.Emerald, CannonType.Sapphire, CannonType.Diamond,
            CannonType.Platinum, CannonType.Obsidian, CannonType.Phoenix, CannonType.Cosmic
        };

        public static Color Hex(uint rgb)
        {
            float r = ((rgb >> 16) & 0xFF) / 255f;
            float g = ((rgb >> 8) & 0xFF) / 255f;
            float b = (rgb & 0xFF) / 255f;
            return new Color(r, g, b, 1f);
        }
    }
}
