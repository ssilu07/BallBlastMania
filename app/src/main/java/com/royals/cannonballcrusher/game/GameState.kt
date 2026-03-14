package com.royals.cannonballcrusher.game

import androidx.compose.ui.graphics.Color

enum class Difficulty(
    val label: String,
    val ballSpeedMultiplier: Float,
    val spawnIntervalSeconds: Float,
    val hpMultiplier: Float,
    val maxBallsOnScreen: Int
) {
    EASY("Easy", 0.7f, 3.0f, 0.5f, 5),
    MEDIUM("Medium", 1.0f, 2.0f, 1.0f, 7),
    HARD("Hard", 1.3f, 1.2f, 1.5f, 10)
}

/** 8 cannon skins - unlockable with stars, each with a unique passive bonus */
enum class CannonType(
    val displayName: String,
    val starCost: Int,
    private val primaryHex: Long,
    private val accentHex: Long,
    private val darkHex: Long,
    private val glowHex: Long,
    val bonusDescription: String,
    val damageBonus: Float = 0f,
    val fireRateBonus: Float = 0f,
    val coinBonus: Float = 0f,
    val powerUpDurationBonus: Float = 0f,
    val hasPiercing: Boolean = false,
    val hasExplosive: Boolean = false,
    val critBonus: Float = 0f,
    val hasAutoRevive: Boolean = false
) {
    CLASSIC("Classic", 0, 0xFF5D6D7E, 0xFF85929E, 0xFF2D3748, 0xFFFFAA00,
        bonusDescription = "No bonus"),
    BRONZE("Bronze", 25, 0xFFCD7F32, 0xFFDDA15E, 0xFF8B5A2B, 0xFFFF8C00,
        bonusDescription = "+5% DMG, +5% Fire, +10% Coins",
        damageBonus = 0.05f, fireRateBonus = 0.05f, coinBonus = 0.10f),
    SILVER("Silver", 50, 0xFFB0B0B0, 0xFFD0D0D0, 0xFF707070, 0xFFE0E0FF,
        bonusDescription = "+10% DMG, +15% Fire, +10% Coins",
        damageBonus = 0.10f, fireRateBonus = 0.15f, coinBonus = 0.10f),
    GOLD("Gold", 75, 0xFFDAA520, 0xFFFFD700, 0xFF8B6914, 0xFFFFFF00,
        bonusDescription = "+20% DMG, +15% Fire, +15% Coins",
        damageBonus = 0.20f, fireRateBonus = 0.15f, coinBonus = 0.15f, powerUpDurationBonus = 0.10f),
    RUBY("Ruby", 100, 0xFFC0392B, 0xFFE74C3C, 0xFF7B241C, 0xFFFF4444,
        bonusDescription = "+25% DMG, +15% Fire, Explosive",
        damageBonus = 0.25f, fireRateBonus = 0.15f, coinBonus = 0.15f, powerUpDurationBonus = 0.10f,
        hasExplosive = true),
    EMERALD("Emerald", 125, 0xFF27AE60, 0xFF2ECC71, 0xFF1A7A42, 0xFF44FF88,
        bonusDescription = "+25% DMG, +20% Fire, +25% PwrUp",
        damageBonus = 0.25f, fireRateBonus = 0.20f, coinBonus = 0.20f, powerUpDurationBonus = 0.25f),
    SAPPHIRE("Sapphire", 150, 0xFF2980B9, 0xFF5DADE2, 0xFF1A5276, 0xFF44AAFF,
        bonusDescription = "+30% DMG, +20% Fire, Piercing",
        damageBonus = 0.30f, fireRateBonus = 0.20f, coinBonus = 0.20f, powerUpDurationBonus = 0.25f,
        hasPiercing = true),
    DIAMOND("Diamond", 200, 0xFFD5D8DC, 0xFFF0F3F4, 0xFF95A5A6, 0xFFFFFFFF,
        bonusDescription = "+35% DMG, +25% Fire, Pierce+Explode",
        damageBonus = 0.35f, fireRateBonus = 0.25f, coinBonus = 0.30f, powerUpDurationBonus = 0.30f,
        hasPiercing = true, hasExplosive = true),
    PLATINUM("Platinum", 250, 0xFFB8C5D4, 0xFFD5DEE8, 0xFF7A8FA0, 0xFFE8F0FF,
        bonusDescription = "+35% DMG, +28% Fire, +25% Coins, Pierce",
        damageBonus = 0.35f, fireRateBonus = 0.28f, coinBonus = 0.25f, powerUpDurationBonus = 0.30f,
        hasPiercing = true),
    OBSIDIAN("Obsidian", 300, 0xFF2C2C2C, 0xFF444444, 0xFF111111, 0xFF8844FF,
        bonusDescription = "+40% DMG, +25% Fire, Explosive, +15% Crit",
        damageBonus = 0.40f, fireRateBonus = 0.25f, coinBonus = 0.20f, powerUpDurationBonus = 0.15f,
        hasExplosive = true, critBonus = 0.15f),
    PHOENIX("Phoenix", 400, 0xFFFF6F00, 0xFFFF9100, 0xFFBF360C, 0xFFFFAB00,
        bonusDescription = "+40% DMG, +30% Fire, +30% Coins, Auto-Revive",
        damageBonus = 0.40f, fireRateBonus = 0.30f, coinBonus = 0.30f, powerUpDurationBonus = 0.35f,
        hasAutoRevive = true),
    COSMIC("Cosmic", 500, 0xFF1A237E, 0xFF3F51B5, 0xFF0D1442, 0xFF7C4DFF,
        bonusDescription = "+50% DMG, +35% Fire, Pierce+Explode, +20% Crit",
        damageBonus = 0.50f, fireRateBonus = 0.35f, coinBonus = 0.35f, powerUpDurationBonus = 0.40f,
        hasPiercing = true, hasExplosive = true, critBonus = 0.20f);

    val primary: Color get() = Color(primaryHex)
    val accent: Color get() = Color(accentHex)
    val dark: Color get() = Color(darkHex)
    val glow: Color get() = Color(glowHex)
}

enum class PowerUpType(val label: String, val color: Color, val duration: Float, val symbol: String) {
    TRIPLE_SHOT("Triple", Color(0xFF3498DB), 8f, "T"),
    RAPID_FIRE("Rapid", Color(0xFFE74C3C), 6f, "R"),
    SHIELD("Shield", Color(0xFF2ECC71), 12f, "S"),
    FREEZE("Freeze", Color(0xFF00BCD4), 5f, "F"),
    MAGNET("Magnet", Color(0xFFFF69B4), 8f, "M"),
    MEGA_BLAST("Mega", Color(0xFFFF6F00), 4f, "X")
}

data class Ball(
    val id: Int,
    var x: Float,
    var y: Float,
    var radius: Float,
    var hp: Int,
    val maxHp: Int,
    var velocityX: Float,
    var velocityY: Float,
    val color: Color,
    var hitFlash: Float = 0f,
    val sides: Int = 6,
    var armorHp: Int = 0,
    val isGolden: Boolean = false,
    val blockWidth: Float = 0f,   // >0 means this is a rectangular Tetris block
    val tetrisRow: Int = -1       // which row this block belongs to
)

data class ExplosionEffect(
    val x: Float,
    val y: Float,
    val size: Float,
    var timer: Float = 0f,
    val duration: Float = 0.6f
)

data class Bullet(
    var x: Float,
    var y: Float,
    val speed: Float = 1200f,
    var velocityX: Float = 0f,
    var hasPierced: Boolean = false,
    val isCritical: Boolean = false
)

data class Coin(
    var x: Float,
    var y: Float,
    var velocityX: Float = 0f,
    var velocityY: Float = -200f,
    val value: Int = 1,
    var life: Float = 8f,
    var onGround: Boolean = false
)

data class Particle(
    var x: Float,
    var y: Float,
    var velocityX: Float,
    var velocityY: Float,
    var radius: Float,
    val color: Color,
    var life: Float = 1f,
    val maxLife: Float = life
)

data class PowerUp(
    var x: Float,
    var y: Float,
    var velocityY: Float = 200f,
    val type: PowerUpType,
    var rotation: Float = 0f,
    var life: Float = 10f
)

data class FloatingText(
    var x: Float,
    var y: Float,
    val text: String,
    val color: Color,
    var life: Float = 1.2f,
    val maxLife: Float = 1.2f,
    var velocityY: Float = -130f,
    val fontSize: Float = 36f
)

/** Level style: determines ball behavior, spawning pattern, and visuals */
enum class LevelType {
    NORMAL,
    SNAKE_CHAIN,      // balls enter connected like a snake from the side
    BOSS,             // single big boss ball with high HP
    RAIN,             // tons of tiny low-HP balls falling rapidly
    ARMORED,          // balls have armor shields that absorb damage first
    MINI_BOSS_DUO,    // two medium-sized bosses at once
    SPEED_RUSH,       // everything moves 1.5x faster
    GOLDEN_WAVE,      // golden balls that drop 3x coins
    TETRIS_DROP,      // rows of rectangular blocks descending from the top
    SPLIT_FRENZY,     // one massive ball splits into 3 → chain reaction madness
    MIXED_WAVE,       // random mix of armored, golden, and normal balls
    BOUNCY_CHAOS,     // super bouncy balls with erratic movement
    GROWING,          // balls grow in size over time — kill them fast!
    ZIGZAG,           // balls zigzag horizontally while falling (sinusoidal)
    METEOR_SHOWER,    // fast-falling balls that explode into fragments on ground
    TITAN,            // one massive ball that spawns minion balls periodically
    GRAVITY_PULSE,    // gravity alternates between heavy and floaty every few seconds
    PINBALL,          // minimal gravity, balls ping-pong off walls at high speed
    DUEL,             // balls come one by one — each one tougher than the last
    BOSS_SPAWNER      // rectangle boss at top that spawns balls — destroy the spawner!
}

data class LevelConfig(
    val levelNumber: Int,
    val ballCount: Int,
    val baseHp: Int,
    val ballSpeed: Float,
    val ballRadiusMin: Float = 25f,
    val ballRadiusMax: Float = 55f,
    val formationType: FormationType = FormationType.RANDOM,
    val levelType: LevelType = LevelType.NORMAL,
    val isBoss: Boolean = false,
    val speedMultiplier: Float = 1.0f
)

// ===== Game Stats (end-of-level breakdown) =====

data class GameStats(
    val timePlayed: Float = 0f,
    val ballsDestroyed: Int = 0,
    val maxCombo: Int = 0,
    val bulletsFired: Int = 0,
    val bulletsHit: Int = 0
) {
    val accuracy: Int get() = if (bulletsFired > 0) ((bulletsHit.toFloat() / bulletsFired) * 100).toInt().coerceAtMost(100) else 0
    val timeFormatted: String get() {
        val secs = timePlayed.toInt()
        val mins = secs / 60
        val rem = secs % 60
        return if (mins > 0) "${mins}m ${rem}s" else "${rem}s"
    }
}

// ===== Cannon Upgrades =====

enum class UpgradeCategory(val displayName: String, val maxLevel: Int) {
    DPS("DAMAGE", 10),
    FIRE_RATE("FIRE RATE", 10),
    BULLET_STREAMS("STREAMS", 5),
    CRIT_CHANCE("CRIT CHANCE", 8),
    BULLET_SPEED("BULLET SPEED", 8)
}

data class CannonUpgrades(
    val dpsLevel: Int = 0,
    val fireRateLevel: Int = 0,
    val bulletStreamsLevel: Int = 0,
    val critChanceLevel: Int = 0,
    val bulletSpeedLevel: Int = 0
) {
    val damageMultiplier: Float get() = 1.0f + dpsLevel * 0.5f
    val fireInterval: Float get() = (0.18f - fireRateLevel * 0.012f).coerceAtLeast(0.05f)
    val bulletStreams: Int get() = 1 + bulletStreamsLevel
    val critChance: Float get() = 0.08f + critChanceLevel * 0.02f  // 8% to 24%
    val bulletSpeedMultiplier: Float get() = 1.0f + bulletSpeedLevel * 0.08f  // 1.0x to 1.64x

    fun getLevelFor(category: UpgradeCategory): Int = when (category) {
        UpgradeCategory.DPS -> dpsLevel
        UpgradeCategory.FIRE_RATE -> fireRateLevel
        UpgradeCategory.BULLET_STREAMS -> bulletStreamsLevel
        UpgradeCategory.CRIT_CHANCE -> critChanceLevel
        UpgradeCategory.BULLET_SPEED -> bulletSpeedLevel
    }

    fun withUpgrade(category: UpgradeCategory): CannonUpgrades = when (category) {
        UpgradeCategory.DPS -> copy(dpsLevel = (dpsLevel + 1).coerceAtMost(category.maxLevel))
        UpgradeCategory.FIRE_RATE -> copy(fireRateLevel = (fireRateLevel + 1).coerceAtMost(category.maxLevel))
        UpgradeCategory.BULLET_STREAMS -> copy(bulletStreamsLevel = (bulletStreamsLevel + 1).coerceAtMost(category.maxLevel))
        UpgradeCategory.CRIT_CHANCE -> copy(critChanceLevel = (critChanceLevel + 1).coerceAtMost(category.maxLevel))
        UpgradeCategory.BULLET_SPEED -> copy(bulletSpeedLevel = (bulletSpeedLevel + 1).coerceAtMost(category.maxLevel))
    }

    fun getStatText(category: UpgradeCategory): String = when (category) {
        UpgradeCategory.DPS -> "x${"%.1f".format(damageMultiplier)}"
        UpgradeCategory.FIRE_RATE -> "${"%.1f".format(1f / fireInterval)} shots/s"
        UpgradeCategory.BULLET_STREAMS -> "$bulletStreams"
        UpgradeCategory.CRIT_CHANCE -> "${(critChance * 100).toInt()}%"
        UpgradeCategory.BULLET_SPEED -> "x${"%.2f".format(bulletSpeedMultiplier)}"
    }

    companion object {
        // Costs scaled to coin economy: ~15-40 coins/level early, ~60-150 late
        // Each step ~1.4x-1.7x growth for smooth progression
        private val dpsCosts = listOf(15, 30, 55, 90, 140, 200, 280, 400, 550, 750)
        private val fireRateCosts = listOf(20, 40, 70, 110, 170, 250, 350, 480, 650, 850)
        private val streamsCosts = listOf(50, 130, 280, 500, 850)
        private val critChanceCosts = listOf(60, 120, 200, 300, 430, 600, 800, 1100)
        private val bulletSpeedCosts = listOf(80, 150, 250, 380, 530, 720, 950, 1250)

        fun getCost(category: UpgradeCategory, currentLevel: Int): Int? {
            if (currentLevel >= category.maxLevel) return null
            return when (category) {
                UpgradeCategory.DPS -> dpsCosts.getOrNull(currentLevel)
                UpgradeCategory.FIRE_RATE -> fireRateCosts.getOrNull(currentLevel)
                UpgradeCategory.BULLET_STREAMS -> streamsCosts.getOrNull(currentLevel)
                UpgradeCategory.CRIT_CHANCE -> critChanceCosts.getOrNull(currentLevel)
                UpgradeCategory.BULLET_SPEED -> bulletSpeedCosts.getOrNull(currentLevel)
            }
        }
    }
}

// ===== Ball Formation Patterns =====

enum class FormationType {
    RANDOM, V_FORMATION, LINE, SNAKE, WAVE, DIAGONAL, CLUSTER, PINCER, CASCADE, DIAMOND
}

data class FormationSlot(
    val xFraction: Float,
    val delaySeconds: Float,
    val velocityXBias: Float = 0f
)

object Formations {
    fun getFormationType(level: Int): FormationType = when {
        level <= 3 -> FormationType.RANDOM
        else -> {
            val types = FormationType.entries.filter { it != FormationType.RANDOM }
            types[(level - 4) % types.size]
        }
    }

    fun generateSlots(type: FormationType, count: Int): List<FormationSlot> = when (type) {
        FormationType.RANDOM -> List(count) { FormationSlot(0f, it * 0.4f) } // x=0 means random
        FormationType.V_FORMATION -> List(count) { i ->
            val half = count / 2f
            val offset = if (i % 2 == 0) 0.3f - (i / 2) * 0.06f else 0.7f + (i / 2) * 0.06f
            FormationSlot(offset.coerceIn(0.1f, 0.9f), i * 0.35f)
        }
        FormationType.LINE -> List(count) { i ->
            val x = 0.15f + (0.7f * i / (count - 1).coerceAtLeast(1))
            FormationSlot(x, i * 0.5f)
        }
        FormationType.SNAKE -> List(count) { i ->
            val x = if (i % 2 == 0) 0.2f + (i % 4) * 0.1f else 0.8f - (i % 4) * 0.1f
            FormationSlot(x.coerceIn(0.1f, 0.9f), i * 0.4f, if (i % 2 == 0) 50f else -50f)
        }
        FormationType.WAVE -> List(count) { i ->
            val x = 0.5f + 0.3f * kotlin.math.sin(i * 0.8f).toFloat()
            FormationSlot(x.coerceIn(0.1f, 0.9f), i * 0.35f)
        }
        FormationType.DIAGONAL -> List(count) { i ->
            val x = 0.1f + 0.8f * i / (count - 1).coerceAtLeast(1)
            FormationSlot(x, i * 0.3f, 30f)
        }
        FormationType.CLUSTER -> {
            val centers = listOf(0.25f, 0.5f, 0.75f)
            List(count) { i ->
                val center = centers[i % centers.size]
                val jitter = (i * 0.03f) % 0.1f
                FormationSlot((center + jitter).coerceIn(0.1f, 0.9f), (i / 3) * 0.6f)
            }
        }
        FormationType.PINCER -> List(count) { i ->
            val x = if (i % 2 == 0) 0.1f + (i * 0.04f) else 0.9f - (i * 0.04f)
            FormationSlot(x.coerceIn(0.1f, 0.9f), i * 0.3f, if (i % 2 == 0) 80f else -80f)
        }
        FormationType.CASCADE -> List(count) { i ->
            val row = i / 3
            val col = i % 3
            val x = 0.2f + col * 0.3f
            FormationSlot(x, row * 0.8f + col * 0.15f)
        }
        FormationType.DIAMOND -> List(count) { i ->
            val phase = i.toFloat() / count
            val x = 0.5f + 0.3f * kotlin.math.cos(phase * 2 * kotlin.math.PI).toFloat()
            val delay = 0.3f + 0.2f * kotlin.math.sin(phase * 2 * kotlin.math.PI).toFloat()
            FormationSlot(x.coerceIn(0.1f, 0.9f), i * delay.coerceAtLeast(0.2f))
        }
    }
}

object Levels {
    /**
     * Level progression: Easy → Medium → Hard with variety levels mixed in
     *
     * 📌 Level 1-4   : EASY — slow, few big balls
     * 📌 Level 5      : BOSS
     * 📌 Level 7      : RAIN — tiny balls chaos
     * 📌 Level 8      : GOLDEN_WAVE — reward level
     * 📌 Level 10     : BOSS
     * 📌 Level 12     : ARMORED — shielded balls
     * 📌 Level 14     : MINI_BOSS_DUO — double bosses
     * 📌 Level 17     : SPEED_RUSH — 1.5x speed
     * 📌 Level 19     : Giant split ball
     * 📌 Level 22     : GOLDEN_WAVE
     * 📌 Level 23+    : Snake chain levels
     * 📌 Level 27+    : Repeating variety cycle every 10 levels
     * 📌 Every 5th    : BOSS level
     */

    /** Returns special level type for non-boss levels, or null for normal/snake */
    private fun getSpecialType(n: Int): LevelType? = when (n) {
        7 -> LevelType.RAIN
        8 -> LevelType.GOLDEN_WAVE
        9 -> LevelType.PINBALL
        6 -> LevelType.BOSS_SPAWNER
        11 -> LevelType.DUEL
        12 -> LevelType.ARMORED
        13 -> LevelType.ZIGZAG
        14 -> LevelType.MINI_BOSS_DUO
        16 -> LevelType.BOUNCY_CHAOS
        17 -> LevelType.SPEED_RUSH
        18 -> LevelType.TETRIS_DROP
        19 -> LevelType.METEOR_SHOWER
        21 -> LevelType.SPLIT_FRENZY
        22 -> LevelType.GOLDEN_WAVE
        23 -> LevelType.GROWING
        24 -> LevelType.MIXED_WAVE
        26 -> LevelType.RAIN
        27 -> LevelType.GRAVITY_PULSE
        28 -> LevelType.TITAN
        else -> if (n >= 29) {
            when ((n - 29) % 20) {
                0 -> LevelType.RAIN
                1 -> LevelType.GOLDEN_WAVE
                2 -> LevelType.ARMORED
                3 -> LevelType.SPLIT_FRENZY
                4 -> LevelType.BOUNCY_CHAOS
                5 -> LevelType.MINI_BOSS_DUO
                6 -> LevelType.MIXED_WAVE
                7 -> LevelType.ZIGZAG
                8 -> LevelType.SPEED_RUSH
                9 -> LevelType.TETRIS_DROP
                10 -> LevelType.GROWING
                11 -> LevelType.METEOR_SHOWER
                12 -> LevelType.GRAVITY_PULSE
                13 -> LevelType.PINBALL
                14 -> LevelType.TITAN
                15 -> LevelType.DUEL
                16 -> LevelType.BOSS_SPAWNER
                else -> null
            }
        } else null
    }

    fun getLevel(number: Int): LevelConfig {
        val n = number.coerceAtLeast(1)

        // ════════════════════════════════════════
        //  BOSS every 5th level (5, 10, 15, ...)
        // ════════════════════════════════════════
        if (n % 5 == 0) {
            val bossHp = when {
                n <= 5  -> 30
                n <= 10 -> 20 + n * 5
                n <= 20 -> 20 + n * 6
                else    -> 20 + n * 8
            }
            val bossRadius = when {
                n <= 5  -> 100f
                n <= 10 -> 110f
                n <= 20 -> (110f + (n - 10) * 1.5f).coerceAtMost(130f)
                else    -> 130f
            }
            val bossSpeed = when {
                n <= 5  -> 20f
                n <= 10 -> 30f
                n <= 20 -> 45f
                else    -> (50f + (n - 20) * 1f).coerceAtMost(90f)
            }
            return LevelConfig(
                levelNumber = n, ballCount = 1, baseHp = bossHp,
                ballSpeed = bossSpeed, ballRadiusMin = bossRadius, ballRadiusMax = bossRadius,
                formationType = FormationType.RANDOM, levelType = LevelType.BOSS, isBoss = true
            )
        }

        // ════════════════════════════════════════
        //  Special variety levels
        // ════════════════════════════════════════
        val specialType = getSpecialType(n)
        if (specialType != null) return when (specialType) {
            LevelType.RAIN -> createRainConfig(n)
            LevelType.GOLDEN_WAVE -> createGoldenWaveConfig(n)
            LevelType.ARMORED -> createArmoredConfig(n)
            LevelType.MINI_BOSS_DUO -> createMiniBossDuoConfig(n)
            LevelType.SPEED_RUSH -> createSpeedRushConfig(n)
            LevelType.TETRIS_DROP -> createTetrisDropConfig(n)
            LevelType.SPLIT_FRENZY -> createSplitFrenzyConfig(n)
            LevelType.MIXED_WAVE -> createMixedWaveConfig(n)
            LevelType.BOUNCY_CHAOS -> createBouncyChaosConfig(n)
            LevelType.GROWING -> createGrowingConfig(n)
            LevelType.ZIGZAG -> createZigzagConfig(n)
            LevelType.METEOR_SHOWER -> createMeteorShowerConfig(n)
            LevelType.TITAN -> createTitanConfig(n)
            LevelType.GRAVITY_PULSE -> createGravityPulseConfig(n)
            LevelType.PINBALL -> createPinballConfig(n)
            LevelType.DUEL -> createDuelConfig(n)
            LevelType.BOSS_SPAWNER -> createBossSpawnerConfig(n)
            else -> createNormalConfig(n)
        }

        // Snake chain: rare special levels from level 33+
        val isSnakeLevel = n >= 33 && n % 10 == 3

        return createNormalConfig(n, if (isSnakeLevel) LevelType.SNAKE_CHAIN else LevelType.NORMAL)
    }

    // ════════════════════════════════════════
    //  Normal level config builder
    // ════════════════════════════════════════
    private fun createNormalConfig(n: Int, type: LevelType = LevelType.NORMAL): LevelConfig {
        val ballCount = when {
            n <= 2  -> 1
            n <= 4  -> 2
            n <= 9  -> (2 + (n - 5) / 2).coerceIn(2, 3)
            n <= 14 -> (3 + (n - 10) / 2).coerceIn(3, 5)
            n <= 19 -> (4 + (n - 15) / 2).coerceIn(4, 7)
            else    -> (5 + (n - 20) / 3).coerceIn(5, 15)
        }
        val baseHp = when {
            n <= 4  -> 4 + n
            n <= 9  -> 6 + n * 2
            n <= 19 -> 8 + n * 3
            else    -> 10 + n * 4
        }
        val radiusMin = when { n <= 4 -> 75f; n <= 9 -> 65f; n <= 19 -> 55f; else -> 50f }
        val radiusMax = when { n <= 4 -> 95f; n <= 9 -> 85f; n <= 19 -> 78f; else -> (70f + n * 0.3f).coerceAtMost(85f) }
        val ballSpeed = when {
            n <= 2  -> 15f; n <= 4 -> 22f
            n <= 9  -> 25f + (n - 5) * 5f
            n <= 19 -> 45f + (n - 10) * 4f
            else    -> (80f + (n - 20) * 2f).coerceAtMost(130f)
        }
        val formation = if (n <= 9) FormationType.RANDOM else Formations.getFormationType(n)
        return LevelConfig(
            levelNumber = n, ballCount = ballCount, baseHp = baseHp, ballSpeed = ballSpeed,
            ballRadiusMin = radiusMin, ballRadiusMax = radiusMax,
            formationType = formation, levelType = type
        )
    }

    // ════════════════════════════════════════
    //  RAIN — tons of tiny low-HP balls
    // ════════════════════════════════════════
    private fun createRainConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 10 -> 15; n <= 20 -> 18; else -> (20 + (n - 20) / 5).coerceAtMost(25) },
        baseHp = when { n <= 10 -> 2 + n / 3; n <= 20 -> 4 + n / 2; else -> 6 + n },
        ballSpeed = when { n <= 10 -> 60f; n <= 20 -> 80f; else -> (90f + (n - 20) * 2f).coerceAtMost(140f) },
        ballRadiusMin = 18f, ballRadiusMax = 28f,
        formationType = FormationType.RANDOM, levelType = LevelType.RAIN
    )

    // ════════════════════════════════════════
    //  GOLDEN_WAVE — golden balls, 3x coins
    // ════════════════════════════════════════
    private fun createGoldenWaveConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 10 -> 3; n <= 20 -> 4; else -> (4 + (n - 20) / 5).coerceAtMost(8) },
        baseHp = when { n <= 10 -> 5 + n; n <= 20 -> 8 + n * 2; else -> 10 + n * 3 },
        ballSpeed = 30f + n * 1.5f,
        ballRadiusMin = 45f, ballRadiusMax = 70f,
        formationType = FormationType.WAVE, levelType = LevelType.GOLDEN_WAVE
    )

    // ════════════════════════════════════════
    //  ARMORED — balls with armor shields
    // ════════════════════════════════════════
    private fun createArmoredConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 15 -> 3; n <= 25 -> 4; else -> (4 + (n - 25) / 5).coerceAtMost(7) },
        baseHp = when { n <= 15 -> 8 + n * 2; n <= 25 -> 10 + n * 3; else -> 12 + n * 4 },
        ballSpeed = 35f + n * 2f,
        ballRadiusMin = 50f, ballRadiusMax = 75f,
        formationType = FormationType.LINE, levelType = LevelType.ARMORED
    )

    // ════════════════════════════════════════
    //  MINI_BOSS_DUO — two medium bosses
    // ════════════════════════════════════════
    private fun createMiniBossDuoConfig(n: Int): LevelConfig {
        val bossHp = when { n <= 15 -> 20 + n * 3; n <= 25 -> 25 + n * 5; else -> 30 + n * 7 }
        val bossRadius = when { n <= 15 -> 80f; n <= 25 -> 90f; else -> (90f + (n - 25) * 1f).coerceAtMost(110f) }
        return LevelConfig(
            levelNumber = n, ballCount = 2, baseHp = bossHp,
            ballSpeed = 25f + n * 1f,
            ballRadiusMin = bossRadius, ballRadiusMax = bossRadius,
            formationType = FormationType.RANDOM, levelType = LevelType.MINI_BOSS_DUO, isBoss = true
        )
    }

    // ════════════════════════════════════════
    //  SPEED_RUSH — everything 1.5x faster
    // ════════════════════════════════════════
    private fun createSpeedRushConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 20 -> 4; else -> (4 + (n - 20) / 4).coerceAtMost(8) },
        baseHp = when { n <= 20 -> 5 + n * 2; else -> 8 + n * 3 },
        ballSpeed = 60f + n * 2.5f,
        ballRadiusMin = 35f, ballRadiusMax = 55f,
        formationType = FormationType.CASCADE, levelType = LevelType.SPEED_RUSH,
        speedMultiplier = 1.5f
    )

    // ════════════════════════════════════════
    //  TETRIS_DROP — rows of rectangular blocks descending
    // ════════════════════════════════════════
    private fun createTetrisDropConfig(n: Int) = LevelConfig(
        levelNumber = n,
        // ballCount = number of ROWS to spawn (each row has 3-6 blocks)
        ballCount = when { n <= 20 -> 8; n <= 30 -> 10; else -> (10 + (n - 30) / 5).coerceAtMost(15) },
        baseHp = when { n <= 20 -> 3 + n / 2; n <= 30 -> 5 + n; else -> 8 + n * 2 },
        ballSpeed = 40f + n * 1.5f, // descent speed (px/sec)
        ballRadiusMin = 30f,
        ballRadiusMax = 35f,
        formationType = FormationType.RANDOM,
        levelType = LevelType.TETRIS_DROP
    )

    // ════════════════════════════════════════
    //  SPLIT_FRENZY — one massive ball, splits into 3, chain reaction
    // ════════════════════════════════════════
    private fun createSplitFrenzyConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = 1,
        baseHp = when { n <= 25 -> 40 + n * 2; else -> 50 + n * 3 },
        ballSpeed = 25f,
        ballRadiusMin = 120f, ballRadiusMax = 120f,
        formationType = FormationType.RANDOM,
        levelType = LevelType.SPLIT_FRENZY
    )

    // ════════════════════════════════════════
    //  MIXED_WAVE — random mix of armored, golden, and normal balls
    // ════════════════════════════════════════
    private fun createMixedWaveConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 25 -> 5; n <= 35 -> 6; else -> (6 + (n - 35) / 5).coerceAtMost(10) },
        baseHp = when { n <= 25 -> 8 + n * 2; else -> 12 + n * 3 },
        ballSpeed = 35f + n * 2f,
        ballRadiusMin = 35f, ballRadiusMax = 75f,
        formationType = FormationType.WAVE,
        levelType = LevelType.MIXED_WAVE
    )

    // ════════════════════════════════════════
    //  METEOR_SHOWER — fast-falling balls that explode into fragments
    // ════════════════════════════════════════
    private fun createMeteorShowerConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 20 -> 6; n <= 30 -> 8; else -> (8 + (n - 30) / 4).coerceAtMost(14) },
        baseHp = when { n <= 20 -> 4 + n; n <= 30 -> 6 + n * 2; else -> 8 + n * 3 },
        ballSpeed = 120f + n * 3f, // very fast falling
        ballRadiusMin = 30f, ballRadiusMax = 55f,
        formationType = FormationType.RANDOM,
        levelType = LevelType.METEOR_SHOWER
    )

    // ════════════════════════════════════════
    //  TITAN — massive ball that spawns minions
    // ════════════════════════════════════════
    private fun createTitanConfig(n: Int): LevelConfig {
        val titanHp = when { n <= 30 -> 60 + n * 5; else -> 80 + n * 8 }
        val titanRadius = when { n <= 30 -> 140f; else -> (140f + (n - 30) * 0.5f).coerceAtMost(160f) }
        return LevelConfig(
            levelNumber = n, ballCount = 1, baseHp = titanHp,
            ballSpeed = 15f,
            ballRadiusMin = titanRadius, ballRadiusMax = titanRadius,
            formationType = FormationType.RANDOM,
            levelType = LevelType.TITAN, isBoss = true
        )
    }

    // ════════════════════════════════════════
    //  GRAVITY_PULSE — alternating heavy/floaty gravity
    // ════════════════════════════════════════
    private fun createGravityPulseConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 28 -> 4; n <= 38 -> 5; else -> (5 + (n - 38) / 4).coerceAtMost(8) },
        baseHp = when { n <= 28 -> 8 + n * 2; else -> 12 + n * 3 },
        ballSpeed = 40f + n * 2f,
        ballRadiusMin = 35f, ballRadiusMax = 65f,
        formationType = FormationType.DIAMOND,
        levelType = LevelType.GRAVITY_PULSE
    )

    // ════════════════════════════════════════
    //  PINBALL — minimal gravity, balls ping-pong at high speed
    // ════════════════════════════════════════
    private fun createPinballConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 12 -> 3; n <= 22 -> 4; else -> (4 + (n - 22) / 4).coerceAtMost(7) },
        baseHp = when { n <= 12 -> 5 + n * 2; n <= 22 -> 8 + n * 3; else -> 10 + n * 4 },
        ballSpeed = 80f + n * 3f,
        ballRadiusMin = 25f, ballRadiusMax = 45f,
        formationType = FormationType.PINCER,
        levelType = LevelType.PINBALL
    )

    // ════════════════════════════════════════
    //  BOUNCY_CHAOS — super bouncy erratic balls
    // ════════════════════════════════════════
    private fun createBouncyChaosConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 20 -> 4; n <= 30 -> 5; else -> (5 + (n - 30) / 4).coerceAtMost(9) },
        baseHp = when { n <= 20 -> 6 + n * 2; else -> 10 + n * 3 },
        ballSpeed = 50f + n * 3f,
        ballRadiusMin = 30f, ballRadiusMax = 60f,
        formationType = FormationType.RANDOM,
        levelType = LevelType.BOUNCY_CHAOS
    )

    // ════════════════════════════════════════
    //  GROWING — balls grow bigger over time
    // ════════════════════════════════════════
    private fun createGrowingConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 25 -> 3; n <= 35 -> 4; else -> (4 + (n - 35) / 5).coerceAtMost(7) },
        baseHp = when { n <= 25 -> 8 + n * 2; else -> 12 + n * 3 },
        ballSpeed = 30f + n * 1.5f,
        ballRadiusMin = 25f, ballRadiusMax = 40f,  // start small, they grow!
        formationType = FormationType.WAVE,
        levelType = LevelType.GROWING
    )

    // ════════════════════════════════════════
    //  ZIGZAG — balls zigzag horizontally while falling
    // ════════════════════════════════════════
    private fun createZigzagConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 15 -> 4; n <= 25 -> 5; else -> (5 + (n - 25) / 4).coerceAtMost(8) },
        baseHp = when { n <= 15 -> 6 + n * 2; n <= 25 -> 8 + n * 3; else -> 10 + n * 4 },
        ballSpeed = 35f + n * 2f,
        ballRadiusMin = 35f, ballRadiusMax = 65f,
        formationType = FormationType.SNAKE,
        levelType = LevelType.ZIGZAG
    )

    // ════════════════════════════════════════
    //  BOSS_SPAWNER — rectangle boss at top spawns balls
    // ════════════════════════════════════════
    private fun createBossSpawnerConfig(n: Int): LevelConfig {
        val bossHp = when { n <= 10 -> 80 + n * 8; n <= 20 -> 100 + n * 10; else -> 120 + n * 12 }
        return LevelConfig(
            levelNumber = n, ballCount = 1, baseHp = bossHp,
            ballSpeed = 60f + n * 3f,
            ballRadiusMin = 50f, ballRadiusMax = 50f,
            formationType = FormationType.RANDOM,
            levelType = LevelType.BOSS_SPAWNER, isBoss = true
        )
    }

    // ════════════════════════════════════════
    //  DUEL — balls come one by one, each tougher
    // ════════════════════════════════════════
    private fun createDuelConfig(n: Int) = LevelConfig(
        levelNumber = n,
        ballCount = when { n <= 12 -> 5; n <= 22 -> 6; else -> (6 + (n - 22) / 5).coerceAtMost(10) },
        baseHp = when { n <= 12 -> 10 + n * 3; n <= 22 -> 15 + n * 4; else -> 20 + n * 5 },
        ballSpeed = 30f + n * 1.5f,
        ballRadiusMin = 55f, ballRadiusMax = 85f, // bigger balls, one at a time
        formationType = FormationType.RANDOM,
        levelType = LevelType.DUEL
    )

    /** Difficulty label based on level number */
    fun getDifficulty(level: Int): Difficulty = when {
        level <= 10 -> Difficulty.EASY
        level <= 25 -> Difficulty.MEDIUM
        else -> Difficulty.HARD
    }

    fun calculateStars(level: Int, score: Int): Int {
        val threshold = level * 8 + 20
        return when {
            score >= threshold * 3 -> 3
            score >= threshold * 2 -> 2
            score >= threshold -> 1
            else -> 0
        }
    }
}
