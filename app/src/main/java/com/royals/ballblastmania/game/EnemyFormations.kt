package com.royals.ballblastmania.game

import androidx.compose.ui.graphics.Color
import kotlin.math.abs
import kotlin.math.sqrt

/** Types of enemy formations */
enum class EnemyShape {
    FALLING,        // Normal falling balls with gravity/bounce
    SNAKE_ZIGZAG,   // Connected chain zigzagging across screen
    BOSS            // Single large boss ball
}

/** Complete config for a level's enemies */
data class EnemyConfig(
    val shape: EnemyShape,
    val ballCount: Int,
    val ballRadius: Float,
    val ballHp: Int,
    val ballSpeed: Float,
    val colors: List<Color>,
    /** Pre-calculated path points for SNAKE_ZIGZAG; empty for other shapes */
    val snakePath: List<Pair<Float, Float>> = emptyList(),
    /** How many path indices between each ball in the snake */
    val snakeSpacingSteps: Int = 1
)

/** Factory that returns EnemyConfig for each level */
object EnemyFormations {

    private val snakeColors = listOf(
        Color(0xFF2ECC71), Color(0xFF1ABC9C), Color(0xFF27AE60),
        Color(0xFF16A085), Color(0xFF00BCD4), Color(0xFF26C6DA)
    )

    private val bossColor = Color(0xFFE74C3C)

    fun getConfig(
        levelConfig: LevelConfig,
        difficulty: Difficulty,
        screenWidth: Float,
        screenHeight: Float
    ): EnemyConfig {
        return when (levelConfig.levelType) {
            LevelType.BOSS, LevelType.MINI_BOSS_DUO -> getBossConfig(levelConfig, difficulty)
            LevelType.SNAKE_CHAIN -> getSnakeConfig(levelConfig, difficulty, screenWidth, screenHeight)
            else -> getFallingConfig(levelConfig, difficulty)
        }
    }

    private fun getFallingConfig(levelConfig: LevelConfig, difficulty: Difficulty): EnemyConfig {
        return EnemyConfig(
            shape = EnemyShape.FALLING,
            ballCount = levelConfig.ballCount,
            ballRadius = (levelConfig.ballRadiusMin + levelConfig.ballRadiusMax) / 2f,
            ballHp = (levelConfig.baseHp * difficulty.hpMultiplier).toInt().coerceAtLeast(1),
            ballSpeed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier,
            colors = emptyList() // uses random colors from GameEngine
        )
    }

    private fun getBossConfig(levelConfig: LevelConfig, difficulty: Difficulty): EnemyConfig {
        return EnemyConfig(
            shape = EnemyShape.BOSS,
            ballCount = 1,
            ballRadius = levelConfig.ballRadiusMax,
            ballHp = (levelConfig.baseHp * difficulty.hpMultiplier).toInt().coerceAtLeast(10),
            ballSpeed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier * 0.6f,
            colors = listOf(bossColor)
        )
    }

    private fun getSnakeConfig(
        levelConfig: LevelConfig,
        difficulty: Difficulty,
        screenWidth: Float,
        screenHeight: Float
    ): EnemyConfig {
        val ballRadius = levelConfig.ballRadiusMin * 1.1f
        val ballCount = levelConfig.ballCount
        val spacing = ballRadius * 2.2f // guaranteed no overlap
        val spacingSteps = 1 // one ball per path point (points are spaced by diameter)

        val path = generateSnakePath(screenWidth, screenHeight, ballCount, ballRadius, spacing)

        return EnemyConfig(
            shape = EnemyShape.SNAKE_ZIGZAG,
            ballCount = ballCount,
            ballRadius = ballRadius,
            ballHp = (levelConfig.baseHp * difficulty.hpMultiplier).toInt().coerceAtLeast(1),
            ballSpeed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier,
            colors = snakeColors,
            snakePath = path,
            snakeSpacingSteps = spacingSteps
        )
    }

    /**
     * Generate a zigzag path across the screen.
     *
     * The path starts off-screen at the top-left, moves right until hitting the right wall,
     * drops down, moves left until hitting the left wall, drops down, and repeats.
     * Points are spaced exactly by [spacing] pixels along the path to prevent overlap.
     *
     * We generate many more points than balls need so they can animate along the path.
     */
    fun generateSnakePath(
        screenWidth: Float,
        screenHeight: Float,
        ballCount: Int,
        ballRadius: Float,
        spacing: Float = ballRadius * 2.2f
    ): List<Pair<Float, Float>> {
        val margin = ballRadius + 10f
        val leftX = margin
        val rightX = screenWidth - margin
        val dropAmount = ballRadius * 2.5f

        // We need enough points for all balls plus extra for animation movement
        // Generate 3x the ball count for smooth animation runway
        val totalPoints = ballCount * 3 + 200
        val points = mutableListOf<Pair<Float, Float>>()

        var x = leftX
        var y = -ballRadius // start above screen
        var movingRight = true

        // Walk along the zigzag path, placing a point every [spacing] pixels
        while (points.size < totalPoints) {
            points.add(Pair(x, y))

            if (movingRight) {
                x += spacing
                if (x >= rightX) {
                    x = rightX
                    // Drop down
                    y += dropAmount
                    movingRight = false
                    // Add the corner point
                    points.add(Pair(x, y))
                }
            } else {
                x -= spacing
                if (x <= leftX) {
                    x = leftX
                    // Drop down
                    y += dropAmount
                    movingRight = true
                    // Add the corner point
                    points.add(Pair(x, y))
                }
            }
        }

        return points
    }
}
