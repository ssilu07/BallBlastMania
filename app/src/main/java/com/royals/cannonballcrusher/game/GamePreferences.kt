package com.royals.cannonballcrusher.game

import android.content.Context
import java.util.Calendar

class GamePreferences(context: Context) {
    private val prefs = context.getSharedPreferences("ball_blast_prefs", Context.MODE_PRIVATE)

    // ===== Current level (auto-save/resume) =====
    var currentLevel: Int
        get() = prefs.getInt("current_level", 1)
        set(value) { prefs.edit().putInt("current_level", value).apply() }

    // ===== Stars =====
    var totalStars: Int
        get() = prefs.getInt("total_stars", 0)
        set(value) { prefs.edit().putInt("total_stars", value).apply() }

    fun addStars(amount: Int) {
        totalStars += amount
    }

    // ===== Cannons =====
    var selectedCannon: CannonType
        get() {
            val name = prefs.getString("selected_cannon", CannonType.CLASSIC.name)
            return try { CannonType.valueOf(name ?: "CLASSIC") } catch (_: Exception) { CannonType.CLASSIC }
        }
        set(value) { prefs.edit().putString("selected_cannon", value.name).apply() }

    fun isCannonUnlocked(cannon: CannonType): Boolean {
        if (cannon == CannonType.CLASSIC) return true
        return prefs.getBoolean("cannon_unlocked_${cannon.name}", false)
    }

    /** Spend stars to unlock a cannon. Returns true if successful. */
    fun unlockCannon(cannon: CannonType): Boolean {
        if (isCannonUnlocked(cannon)) return true
        if (totalStars >= cannon.starCost) {
            totalStars -= cannon.starCost
            prefs.edit().putBoolean("cannon_unlocked_${cannon.name}", true).apply()
            return true
        }
        return false
    }

    // ===== Coins =====
    var totalCoins: Int
        get() = prefs.getInt("total_coins", 0)
        set(value) { prefs.edit().putInt("total_coins", value).apply() }

    fun addCoins(amount: Int) {
        totalCoins += amount
    }

    fun spendCoins(amount: Int): Boolean {
        if (totalCoins >= amount) {
            totalCoins -= amount
            return true
        }
        return false
    }

    // ===== Cannon Upgrades =====
    fun getCannonUpgrades(cannon: CannonType): CannonUpgrades {
        val key = "upgrades_${cannon.name}"
        return CannonUpgrades(
            dpsLevel = prefs.getInt("${key}_dps", 0),
            fireRateLevel = prefs.getInt("${key}_fire_rate", 0),
            bulletStreamsLevel = prefs.getInt("${key}_streams", 0),
            critChanceLevel = prefs.getInt("${key}_crit", 0),
            bulletSpeedLevel = prefs.getInt("${key}_bullet_speed", 0)
        )
    }

    fun saveCannonUpgrades(cannon: CannonType, upgrades: CannonUpgrades) {
        val key = "upgrades_${cannon.name}"
        prefs.edit()
            .putInt("${key}_dps", upgrades.dpsLevel)
            .putInt("${key}_fire_rate", upgrades.fireRateLevel)
            .putInt("${key}_streams", upgrades.bulletStreamsLevel)
            .putInt("${key}_crit", upgrades.critChanceLevel)
            .putInt("${key}_bullet_speed", upgrades.bulletSpeedLevel)
            .apply()
    }

    /** Purchase an upgrade. Returns new CannonUpgrades if successful, null if can't afford. */
    fun purchaseUpgrade(cannon: CannonType, category: UpgradeCategory): CannonUpgrades? {
        val current = getCannonUpgrades(cannon)
        val cost = CannonUpgrades.getCost(category, current.getLevelFor(category)) ?: return null
        if (!spendCoins(cost)) return null
        val upgraded = current.withUpgrade(category)
        saveCannonUpgrades(cannon, upgraded)
        return upgraded
    }

    // ===== High scores =====
    fun getHighScore(level: Int): Int {
        return prefs.getInt("highscore_$level", 0)
    }

    fun saveHighScore(level: Int, score: Int) {
        val current = getHighScore(level)
        if (score > current) {
            prefs.edit().putInt("highscore_$level", score).apply()
        }
    }

    // ===== Settings =====
    var soundEnabled: Boolean
        get() = prefs.getBoolean("sound", true)
        set(value) { prefs.edit().putBoolean("sound", value).apply() }

    var vibrationEnabled: Boolean
        get() = prefs.getBoolean("vibration", true)
        set(value) { prefs.edit().putBoolean("vibration", value).apply() }

    var selectedTheme: String
        get() = prefs.getString("game_theme", "SPACE_DARK") ?: "SPACE_DARK"
        set(value) { prefs.edit().putString("game_theme", value).apply() }

    // ===== Tutorial =====
    var tutorialComplete: Boolean
        get() = prefs.getBoolean("tutorial_complete", false)
        set(value) { prefs.edit().putBoolean("tutorial_complete", value).apply() }

    // ===== Daily Rewards =====
    private val dailyRewards = listOf(50, 75, 100, 150, 200, 300, 500)

    var dailyStreak: Int
        get() = prefs.getInt("daily_streak", 0)
        private set(value) { prefs.edit().putInt("daily_streak", value).apply() }

    private var lastClaimDay: Long
        get() = prefs.getLong("last_claim_day", 0L)
        set(value) { prefs.edit().putLong("last_claim_day", value).apply() }

    private fun todayDayStamp(): Long {
        val cal = Calendar.getInstance()
        return cal.get(Calendar.YEAR) * 10000L + cal.get(Calendar.DAY_OF_YEAR)
    }

    /** Returns coin reward amount if daily reward is available, 0 if already claimed today */
    fun getDailyRewardAmount(): Int {
        if (lastClaimDay == todayDayStamp()) return 0
        val day = dailyStreak % dailyRewards.size
        return dailyRewards[day]
    }

    /** Returns true if today is day 7 of streak (bonus star day) */
    fun isDailyBonusStarDay(): Boolean = (dailyStreak % dailyRewards.size) == dailyRewards.size - 1

    /** Claim the daily reward. Returns coins earned. */
    fun claimDailyReward(): Int {
        val today = todayDayStamp()
        if (lastClaimDay == today) return 0

        // Check if streak continues (claimed yesterday) or resets
        val yesterday = run {
            val cal = Calendar.getInstance()
            cal.add(Calendar.DAY_OF_YEAR, -1)
            cal.get(Calendar.YEAR) * 10000L + cal.get(Calendar.DAY_OF_YEAR)
        }
        if (lastClaimDay != yesterday) {
            dailyStreak = 0 // streak broken
        }

        val day = dailyStreak % dailyRewards.size
        val reward = dailyRewards[day]

        addCoins(reward)
        if (day == dailyRewards.size - 1) addStars(1) // bonus star on day 7

        dailyStreak += 1
        lastClaimDay = today
        return reward
    }
}
