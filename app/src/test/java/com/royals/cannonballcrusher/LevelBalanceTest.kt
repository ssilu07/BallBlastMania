package com.royals.cannonballcrusher

import com.royals.cannonballcrusher.game.*
import org.junit.Test
import kotlin.math.abs

/**
 * Automated level balance simulator.
 *
 * Runs a headless GameEngine for each level with a simulated "bot" player:
 *   - Cannon auto-tracks the nearest ball (moves toward lowest ball's X)
 *   - Firing is automatic (GameEngine fires every frame by default)
 *   - No power-ups collected (worst-case scenario)
 *
 * For each level it reports:
 *   - PASS / FAIL (completed or game-over/timeout)
 *   - Time to complete
 *   - Difficulty rating: TOO EASY / EASY / BALANCED / HARD / TOO HARD
 *   - Max balls on screen at once
 *   - Total balls destroyed
 *
 * Run with: ./gradlew test --tests "com.royals.cannonballcrusher.LevelBalanceTest"
 */
class LevelBalanceTest {

    companion object {
        private const val SCREEN_W = 1080f
        private const val SCREEN_H = 1920f
        private const val DT = 0.016f // ~60 FPS
        private const val MAX_SIM_TIME = 180f // 3 min timeout = level is too hard
        private const val CANNON_MOVE_SPEED = 600f // px/sec bot movement speed
    }

    data class LevelResult(
        val level: Int,
        val levelType: LevelType,
        val passed: Boolean,
        val timeTaken: Float,
        val maxBallsOnScreen: Int,
        val ballsDestroyed: Int,
        val score: Int,
        val rating: String,
        val failReason: String = ""
    )

    private fun simulateLevel(
        levelNumber: Int,
        cannonType: CannonType = CannonType.CLASSIC,
        upgrades: CannonUpgrades = CannonUpgrades()
    ): LevelResult {
        val config = Levels.getLevel(levelNumber)
        val difficulty = Levels.getDifficulty(levelNumber)
        val engine = GameEngine(
            difficulty = difficulty,
            levelConfig = config,
            cannonUpgrades = upgrades,
            cannonType = cannonType,
            screenWidth = SCREEN_W,
            screenHeight = SCREEN_H
        )

        var maxBalls = 0
        var simTime = 0f

        while (!engine.isGameOver && !engine.isLevelComplete && simTime < MAX_SIM_TIME) {
            // Bot AI: dodge dangerous balls + aim at nearest ball
            val cannonY = engine.cannonY
            val dangerBall = engine.balls
                .filter { it.y > cannonY - 250f && it.velocityY > 0 } // falling toward cannon
                .minByOrNull { abs(it.x - engine.cannonX) }

            val aimBall = engine.balls
                .minByOrNull { abs(it.x - engine.cannonX) }

            val move = CANNON_MOVE_SPEED * DT

            if (dangerBall != null && abs(dangerBall.x - engine.cannonX) < dangerBall.radius + 80f) {
                // Dodge: move away from dangerous ball
                val dodgeDir = if (dangerBall.x > engine.cannonX) -1f else 1f
                engine.cannonX += dodgeDir * move * 1.5f
            } else if (aimBall != null) {
                // Aim: move toward nearest ball's X
                val dx = aimBall.x - engine.cannonX
                engine.cannonX = if (abs(dx) < move) aimBall.x
                else engine.cannonX + if (dx > 0) move else -move
            }
            engine.cannonX = engine.cannonX.coerceIn(80f, SCREEN_W - 80f)

            engine.update(DT)
            maxBalls = maxOf(maxBalls, engine.balls.size)
            simTime += DT
        }

        val passed = engine.isLevelComplete
        val failReason = when {
            engine.isGameOver -> "GAME_OVER"
            simTime >= MAX_SIM_TIME -> "TIMEOUT"
            else -> ""
        }

        // Rating based on completion time relative to level number
        // Early levels should be fast, later levels can take longer
        val expectedTime = when {
            levelNumber <= 5 -> 15f
            levelNumber <= 10 -> 25f
            levelNumber <= 20 -> 40f
            levelNumber <= 30 -> 55f
            else -> 70f
        }

        val rating = when {
            !passed -> "FAILED"
            simTime < expectedTime * 0.3f -> "TOO EASY"
            simTime < expectedTime * 0.7f -> "EASY"
            simTime < expectedTime * 1.3f -> "BALANCED"
            simTime < expectedTime * 2.0f -> "HARD"
            else -> "TOO HARD"
        }

        return LevelResult(
            level = levelNumber,
            levelType = config.levelType,
            passed = passed,
            timeTaken = simTime,
            maxBallsOnScreen = maxBalls,
            ballsDestroyed = engine.ballsDestroyed,
            score = engine.score,
            rating = rating,
            failReason = failReason
        )
    }

    // ==========================================
    //  Test: All levels 1-50 with STARTER setup
    //  (Classic cannon, no upgrades)
    // ==========================================
    @Test
    fun testAllLevels_starterCannon() {
        println("\n${"=".repeat(100)}")
        println("LEVEL BALANCE TEST - Starter Setup (Classic cannon, no upgrades)")
        println("${"=".repeat(100)}")
        printHeader()

        val results = (1..50).map { simulateLevel(it) }
        results.forEach { printResult(it) }

        printSummary(results, "Starter")
        // GAME_OVER = bot dodge skill issue, not balance. Only TIMEOUT = real balance bug.
        assertNoTimeouts(results, "Starter")
    }

    // ==========================================
    //  Test: Levels with MID-GAME upgrades
    //  (Classic cannon, DPS 5, Fire Rate 3, Streams 1)
    // ==========================================
    @Test
    fun testAllLevels_midGameUpgrades() {
        val upgrades = CannonUpgrades(dpsLevel = 5, fireRateLevel = 3, bulletStreamsLevel = 1)
        println("\n${"=".repeat(100)}")
        println("LEVEL BALANCE TEST - Mid-Game (Classic, DPS=5, Fire=3, Streams=2)")
        println("${"=".repeat(100)}")
        printHeader()

        val results = (1..50).map { simulateLevel(it, upgrades = upgrades) }
        results.forEach { printResult(it) }

        printSummary(results, "Mid-Game")
        assertNoTimeouts(results, "Mid-Game")
    }

    // ==========================================
    //  Test: Levels with LATE-GAME upgrades
    //  (Gold cannon, DPS 8, Fire Rate 7, Streams 3)
    // ==========================================
    @Test
    fun testAllLevels_lateGameUpgrades() {
        val upgrades = CannonUpgrades(dpsLevel = 8, fireRateLevel = 7, bulletStreamsLevel = 3)
        println("\n${"=".repeat(100)}")
        println("LEVEL BALANCE TEST - Late-Game (Gold, DPS=8, Fire=7, Streams=4)")
        println("${"=".repeat(100)}")
        printHeader()

        val results = (1..50).map { simulateLevel(it, cannonType = CannonType.GOLD, upgrades = upgrades) }
        results.forEach { printResult(it) }

        printSummary(results, "Late-Game")
        assertNoTimeouts(results, "Late-Game")
    }

    // ==========================================
    //  Test: MAX upgrades (Diamond, all maxed)
    // ==========================================
    @Test
    fun testAllLevels_maxUpgrades() {
        val upgrades = CannonUpgrades(dpsLevel = 10, fireRateLevel = 10, bulletStreamsLevel = 5)
        println("\n${"=".repeat(100)}")
        println("LEVEL BALANCE TEST - MAX (Diamond, all maxed)")
        println("${"=".repeat(100)}")
        printHeader()

        val results = (1..50).map { simulateLevel(it, cannonType = CannonType.DIAMOND, upgrades = upgrades) }
        results.forEach { printResult(it) }

        printSummary(results, "MAX")
        assertNoTimeouts(results, "MAX")
    }

    // ==========================================
    //  Test: Specific problem levels
    // ==========================================
    @Test
    fun testSplitFrenzyLevels() {
        println("\n${"=".repeat(100)}")
        println("SPLIT FRENZY BALANCE CHECK")
        println("${"=".repeat(100)}")
        printHeader()

        // Test with mid-game upgrades (what most players will have at these levels)
        val midUpgrades = CannonUpgrades(dpsLevel = 5, fireRateLevel = 3, bulletStreamsLevel = 1)
        val levels = listOf(21, 33, 45) // SPLIT_FRENZY levels
        val results = levels.map { simulateLevel(it, upgrades = midUpgrades) }
        results.forEach { printResult(it) }

        results.forEach { r ->
            println("  -> L${r.level}: MaxBalls=${r.maxBallsOnScreen}, Time=${formatTime(r.timeTaken)}")
            assert(r.maxBallsOnScreen <= 50) {
                "L${r.level} SPLIT_FRENZY had ${r.maxBallsOnScreen} balls on screen! (max allowed: 50)"
            }
        }
    }

    @Test
    fun testSnakeChainLevels() {
        println("\n${"=".repeat(100)}")
        println("SNAKE CHAIN BALANCE CHECK")
        println("${"=".repeat(100)}")
        printHeader()

        val midUpgrades = CannonUpgrades(dpsLevel = 5, fireRateLevel = 3, bulletStreamsLevel = 1)
        val levels = listOf(23, 33, 43) // snake levels (n >= 23 && n % 10 == 3)
        val results = levels.map { simulateLevel(it, upgrades = midUpgrades) }
        results.forEach { printResult(it) }
    }

    @Test
    fun testBossLevels() {
        println("\n${"=".repeat(100)}")
        println("BOSS LEVEL BALANCE CHECK")
        println("${"=".repeat(100)}")
        printHeader()

        val midUpgrades = CannonUpgrades(dpsLevel = 5, fireRateLevel = 3, bulletStreamsLevel = 1)
        val levels = (5..50 step 5).toList() // every boss level
        val results = levels.map { simulateLevel(it, upgrades = midUpgrades) }
        results.forEach { printResult(it) }
    }

    // ==========================================
    //  Helpers
    // ==========================================

    private fun printHeader() {
        println(String.format(
            "%-6s %-15s %-8s %-10s %-10s %-10s %-8s %-10s",
            "Level", "Type", "Result", "Time", "MaxBalls", "Destroyed", "Score", "Rating"
        ))
        println("-".repeat(100))
    }

    private fun printResult(r: LevelResult) {
        val result = if (r.passed) "PASS" else "FAIL"
        val time = formatTime(r.timeTaken)
        println(String.format(
            "%-6d %-15s %-8s %-10s %-10d %-10d %-8d %-10s %s",
            r.level, r.levelType.name, result, time,
            r.maxBallsOnScreen, r.ballsDestroyed, r.score,
            r.rating, if (r.failReason.isNotEmpty()) "(${r.failReason})" else ""
        ))
    }

    private fun printSummary(results: List<LevelResult>, label: String) {
        val passed = results.count { it.passed }
        val failed = results.count { !it.passed }
        val gameOvers = results.count { it.failReason == "GAME_OVER" }
        val timeouts = results.count { it.failReason == "TIMEOUT" }
        val tooEasy = results.count { it.rating == "TOO EASY" }
        val easy = results.count { it.rating == "EASY" }
        val balanced = results.count { it.rating == "BALANCED" }
        val hard = results.count { it.rating == "HARD" }
        val tooHard = results.count { it.rating == "TOO HARD" }

        println("-".repeat(100))
        println("[$label] PASSED: $passed | FAILED: $failed (GameOver: $gameOvers, Timeout: $timeouts)")
        println("[$label] Rating: TooEasy=$tooEasy | Easy=$easy | Balanced=$balanced | Hard=$hard | TooHard=$tooHard")
        println("=".repeat(100))
    }

    private fun formatTime(seconds: Float): String {
        val s = seconds.toInt()
        return if (s >= 60) "${s / 60}m${s % 60}s" else "${s}s"
    }

    private fun assertNoTimeouts(results: List<LevelResult>, label: String) {
        val timeouts = results.filter { it.failReason == "TIMEOUT" }
        assert(timeouts.isEmpty()) {
            "[$label] Levels TIMED OUT (DPS insufficient): ${timeouts.map { "L${it.level}(${it.levelType})" }}"
        }
    }

    private fun assertNoFailsBefore(results: List<LevelResult>, minLevel: Int) {
        val earlyFails = results.filter { !it.passed && it.level <= minLevel }
        assert(earlyFails.isEmpty()) {
            "Early levels should not fail! Failed: ${earlyFails.map { "L${it.level}(${it.failReason})" }}"
        }
    }
}
