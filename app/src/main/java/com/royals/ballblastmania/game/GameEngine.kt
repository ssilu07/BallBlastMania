package com.royals.ballblastmania.game

import androidx.compose.ui.graphics.Color
import kotlin.math.abs
import kotlin.math.sqrt

class GameEngine(
    val difficulty: Difficulty,
    val levelConfig: LevelConfig,
    val cannonUpgrades: CannonUpgrades = CannonUpgrades(),
    val cannonType: CannonType = CannonType.CLASSIC,
    var screenWidth: Float = 1080f,
    var screenHeight: Float = 1920f
) {
    companion object {
        private const val GRAVITY = 500f
        private const val BULLET_SPEED = 1200f
        private const val DEFAULT_FIRE_INTERVAL = 0.35f
        // MIN_BOUNCE_VELOCITY calculated dynamically for half-screen bounce
        const val BULLET_RADIUS = 6f
        private const val COIN_COLLECT_RADIUS = 70f
        private const val BASE_MIN_SPLIT_RADIUS = 35f  // early levels: last ball after split is still big
        private const val FINAL_MIN_SPLIT_RADIUS = 28f // later levels: last ball smaller but still visible
        const val GROUND_HEIGHT = 110f
        const val COIN_RADIUS = 9f
        const val POWERUP_RADIUS = 20f
        private const val POWERUP_DROP_CHANCE = 0.15f
        private const val CRITICAL_HIT_CHANCE = 0.08f // 8% chance per bullet
        const val COMBO_TIMEOUT = 2.5f
    }

    // Cannon (tall classic cannon like screenshot)
    var cannonX = screenWidth / 2f
    val cannonBaseWidth = 62f
    val cannonBaseHeight = 72f
    val cannonTopWidth = 44f
    val cannonBarrelWidth = 24f
    val cannonBarrelHeight = 22f
    val wheelRadius = 28f
    val wheelSpacing = 50f
    val cannonY get() = screenHeight - GROUND_HEIGHT

    // Entities
    val balls = mutableListOf<Ball>()
    val bullets = mutableListOf<Bullet>()
    val coins = mutableListOf<Coin>()
    val particles = mutableListOf<Particle>()
    val powerUps = mutableListOf<PowerUp>()
    val floatingTexts = mutableListOf<FloatingText>()
    val explosions = mutableListOf<ExplosionEffect>()

    // Game state
    var score = 0
    var coinsCollected = 0
    var isGameOver = false
    var isLevelComplete = false
    var isPaused = false
    var gameTime = 0f

    // Power-ups
    var activePowerUp: PowerUpType? = null
    var powerUpTimer = 0f
    var powerUpMaxTimer = 0f
    var hasShield = false

    // Combo
    var comboCount = 0
    var comboTimer = 0f
    val comboMultiplier: Int
        get() = when {
            comboCount >= 20 -> 5
            comboCount >= 12 -> 4
            comboCount >= 7 -> 3
            comboCount >= 3 -> 2
            else -> 1
        }

    // Screen shake
    var shakeIntensity = 0f
    var shakeOffsetX = 0f
    var shakeOffsetY = 0f

    // Cannon recoil
    var recoilOffset = 0f

    // Tracking
    var ballsDestroyed = 0
    var blastSoundPending = 0  // incremented on each ball destroy, GameScreen consumes it
    var fireSoundPending = 0   // incremented on each cannon fire, GameScreen consumes it
    var vibrationPending = 0   // vibration intensity in ms: light=20, medium=40, heavy=80, gameOver=200

    // Stats for end-of-level breakdown
    var totalBulletsFired = 0
    var bulletsHit = 0
    var maxComboReached = 0

    // Upgrade-derived properties (with cannon passive bonuses applied)
    val fireInterval: Float = (cannonUpgrades.fireInterval * (1f - cannonType.fireRateBonus)).coerceAtLeast(0.06f)
    val bulletStreams: Int = cannonUpgrades.bulletStreams
    val damageMultiplier: Int = (cannonUpgrades.damageMultiplier * (1f + cannonType.damageBonus)).toInt().coerceAtLeast(1)

    // Speed multiplier for SPEED_RUSH levels
    val levelSpeedMultiplier: Float = levelConfig.speedMultiplier

    // Min split radius: big at early levels, shrinks as levels increase
    // SPLIT_FRENZY uses base radius — 3-way split already creates enough balls
    private val minSplitRadius: Float = if (levelConfig.levelType == LevelType.SPLIT_FRENZY) 35f
        else (BASE_MIN_SPLIT_RADIUS - (levelConfig.levelNumber - 1) * 1.2f)
            .coerceIn(FINAL_MIN_SPLIT_RADIUS, BASE_MIN_SPLIT_RADIUS)

    // Formation state
    private val formationSlots: List<FormationSlot> =
        Formations.generateSlots(levelConfig.formationType, levelConfig.ballCount)
    private var formationIndex = 0
    private var formationTimer = 0f

    // Internal
    private var fireTimer = 0f
    private var spawnTimer = 0f
    var ballsSpawned = 0
        private set
    private var nextBallId = 0
    private val random = java.util.Random()

    // Snake chain state - balls move along pre-calculated zigzag path
    private var snakeActive = false
    private var snakePath: List<Pair<Float, Float>> = emptyList()
    private var snakeSpacingSteps = 1
    private var snakePathOffset = 0  // current head position in path (advances each frame)
    private var snakePathAccum = 0f // fractional accumulator for smooth snake movement

    // Tetris drop state - rows of blocks descending from top
    private var tetrisActive = false
    var tetrisRowsSpawned = 0
        private set
    private var tetrisRowSpawnTimer = 0f
    private var tetrisDescentSpeed = 0f
    private val tetrisBlockColors = listOf(
        Color(0xFFE74C3C), Color(0xFF3498DB), Color(0xFF2ECC71),
        Color(0xFFFF9800), Color(0xFF9C27B0), Color(0xFF00BCD4),
        Color(0xFFFF5722), Color(0xFFCDDC39)
    )
    private val TETRIS_BLOCK_HEIGHT = 60f
    private val TETRIS_BLOCK_GAP = 4f

    private val ballColors = listOf(
        Color(0xFFE74C3C), Color(0xFFE67E22), Color(0xFFF1C40F),
        Color(0xFF2ECC71), Color(0xFF1ABC9C), Color(0xFF3498DB),
        Color(0xFF9B59B6), Color(0xFFE91E63), Color(0xFF00BCD4),
        Color(0xFFFF5722), Color(0xFFAB47BC), Color(0xFF26C6DA)
    )

    init {
        when (levelConfig.levelType) {
            LevelType.BOSS -> spawnBossBall()
            LevelType.SNAKE_CHAIN -> spawnSnakeChain()
            LevelType.RAIN -> {
                val initialBurst = minOf(8, levelConfig.ballCount)
                repeat(initialBurst) { spawnRainBall() }
            }
            LevelType.ARMORED -> {
                val initialCount = minOf(1 + cannonUpgrades.fireRateLevel / 3, levelConfig.ballCount)
                repeat(initialCount) { spawnArmoredBall() }
            }
            LevelType.MINI_BOSS_DUO -> {
                spawnMiniBoss(leftSide = true)
                spawnMiniBoss(leftSide = false)
            }
            LevelType.GOLDEN_WAVE -> {
                val initialCount = minOf(1 + cannonUpgrades.fireRateLevel / 3, levelConfig.ballCount)
                repeat(initialCount) { spawnGoldenBall() }
            }
            LevelType.TETRIS_DROP -> {
                tetrisActive = true
                tetrisDescentSpeed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
                spawnTetrisRow()
                spawnTetrisRow()
            }
            LevelType.SPLIT_FRENZY -> spawnSplitFrenzyBall()
            LevelType.MIXED_WAVE -> {
                val initialCount = minOf(2, levelConfig.ballCount)
                repeat(initialCount) { spawnMixedBall() }
            }
            LevelType.SPEED_RUSH, LevelType.NORMAL -> {
                val upgradeBonus = cannonUpgrades.fireRateLevel / 3
                val initialCount = minOf(1 + upgradeBonus, levelConfig.ballCount)
                repeat(initialCount) { spawnBall() }
            }
        }
    }

    private fun rand(min: Float, max: Float) = min + random.nextFloat() * (max - min)

    fun updateScreenSize(width: Float, height: Float) {
        if (width > 0 && height > 0) {
            screenWidth = width
            screenHeight = height
            cannonX = cannonX.coerceIn(cannonBaseWidth / 2 + wheelSpacing, screenWidth - cannonBaseWidth / 2 - wheelSpacing)
        }
    }

    private fun spawnBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        if (balls.size >= difficulty.maxBallsOnScreen) return

        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier

        val sides = when {
            radius > 50f -> 8
            radius > 38f -> 7
            else -> 6
        }

        // Randomly choose spawn direction: top (60%), left (20%), right (20%)
        val spawnSide = random.nextInt(5) // 0,1,2 = top, 3 = left, 4 = right
        val startX: Float
        val startY: Float
        val velX: Float
        val velY: Float

        when (spawnSide) {
            3 -> { // From left, top area
                startX = -radius
                startY = rand(-radius, screenHeight * 0.15f)
                velX = speed * rand(0.4f, 0.8f)
                velY = rand(10f, speed * 0.15f)
            }
            4 -> { // From right, top area
                startX = screenWidth + radius
                startY = rand(-radius, screenHeight * 0.15f)
                velX = -speed * rand(0.4f, 0.8f)
                velY = rand(10f, speed * 0.15f)
            }
            else -> { // From top
                startX = rand(radius + 20f, screenWidth - radius - 20f)
                startY = -radius * 2
                velX = rand(-speed * 0.5f, speed * 0.5f)
                velY = rand(10f, speed * 0.12f)
            }
        }

        balls.add(
            Ball(
                id = nextBallId++,
                x = startX,
                y = startY,
                radius = radius,
                hp = hp, maxHp = hp,
                velocityX = velX,
                velocityY = velY,
                color = ballColors[random.nextInt(ballColors.size)],
                sides = sides
            )
        )
        ballsSpawned++
    }

    private fun spawnBossBall() {
        if (ballsSpawned >= levelConfig.ballCount) return

        val config = EnemyFormations.getConfig(levelConfig, difficulty, screenWidth, screenHeight)
        val radius = config.ballRadius
        val hp = config.ballHp
        val speed = config.ballSpeed

        balls.add(
            Ball(
                id = nextBallId++,
                x = screenWidth / 2f,
                y = -radius * 2,
                radius = radius,
                hp = hp, maxHp = hp,
                velocityX = rand(-speed * 0.3f, speed * 0.3f),
                velocityY = rand(8f, speed * 0.1f),
                color = config.colors.firstOrNull() ?: Color(0xFFE74C3C),
                sides = 8
            )
        )
        ballsSpawned++
    }

    private fun spawnSnakeChain() {
        val config = EnemyFormations.getConfig(levelConfig, difficulty, screenWidth, screenHeight)
        val count = config.ballCount
        val radius = config.ballRadius
        val colors = config.colors

        snakePath = config.snakePath
        snakeSpacingSteps = config.snakeSpacingSteps
        snakePathOffset = 0
        snakePathAccum = 0f
        snakeActive = true

        val sides = when {
            radius > 50f -> 8
            radius > 38f -> 7
            else -> 6
        }

        // Spawn all balls at their initial path positions
        for (i in 0 until count) {
            val hp = (config.ballHp * rand(0.85f, 1.15f)).toInt().coerceAtLeast(1)
            // Each ball is offset by i * spacingSteps in the path (reverse so head is first)
            val pathIdx = (i * snakeSpacingSteps).coerceAtMost(snakePath.size - 1)
            val (px, py) = snakePath[pathIdx]

            balls.add(
                Ball(
                    id = nextBallId++,
                    x = px,
                    y = py,
                    radius = radius,
                    hp = hp, maxHp = hp,
                    velocityX = 0f, velocityY = 0f,
                    color = colors[i % colors.size],
                    sides = sides
                )
            )
            ballsSpawned++
        }
    }

    private fun spawnRainBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        if (balls.size >= difficulty.maxBallsOnScreen * 2) return
        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.7f, 1.0f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        balls.add(Ball(
            id = nextBallId++,
            x = rand(radius + 10f, screenWidth - radius - 10f),
            y = -radius - rand(0f, 60f),
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.3f, speed * 0.3f),
            velocityY = rand(speed * 0.5f, speed * 1.0f),
            color = ballColors[random.nextInt(ballColors.size)], sides = 6
        ))
        ballsSpawned++
    }

    private fun spawnArmoredBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        if (balls.size >= difficulty.maxBallsOnScreen) return
        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        val armorHp = (hp * rand(0.3f, 0.5f)).toInt().coerceAtLeast(2)
        val sides = when { radius > 50f -> 8; radius > 38f -> 7; else -> 6 }
        balls.add(Ball(
            id = nextBallId++,
            x = rand(radius + 20f, screenWidth - radius - 20f), y = -radius * 2,
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.5f, speed * 0.5f),
            velocityY = rand(10f, speed * 0.12f),
            color = Color(0xFF8E8E8E), sides = sides, armorHp = armorHp
        ))
        ballsSpawned++
    }

    private fun spawnMiniBoss(leftSide: Boolean) {
        if (ballsSpawned >= levelConfig.ballCount) return
        val config = EnemyFormations.getConfig(levelConfig, difficulty, screenWidth, screenHeight)
        val radius = config.ballRadius
        val hp = config.ballHp
        val speed = config.ballSpeed
        balls.add(Ball(
            id = nextBallId++,
            x = if (leftSide) screenWidth * 0.3f else screenWidth * 0.7f,
            y = -radius * 2, radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.3f, speed * 0.3f),
            velocityY = rand(8f, speed * 0.1f),
            color = Color(0xFFE67E22), sides = 8
        ))
        ballsSpawned++
    }

    private fun spawnGoldenBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        if (balls.size >= difficulty.maxBallsOnScreen) return
        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        val sides = when { radius > 50f -> 8; radius > 38f -> 7; else -> 6 }
        balls.add(Ball(
            id = nextBallId++,
            x = rand(radius + 20f, screenWidth - radius - 20f), y = -radius * 2,
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.5f, speed * 0.5f),
            velocityY = rand(10f, speed * 0.12f),
            color = Color(0xFFFFD700), sides = sides, isGolden = true
        ))
        ballsSpawned++
    }

    private fun spawnSplitFrenzyBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        val radius = levelConfig.ballRadiusMax
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        balls.add(Ball(
            id = nextBallId++,
            x = screenWidth / 2f, y = -radius * 2,
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.3f, speed * 0.3f),
            velocityY = rand(8f, speed * 0.1f),
            color = Color(0xFFFF1744), sides = 8
        ))
        ballsSpawned++
    }

    private fun spawnMixedBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        if (balls.size >= difficulty.maxBallsOnScreen) return
        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        val sides = when { radius > 50f -> 8; radius > 38f -> 7; else -> 6 }
        // Randomly decide ball type: 40% normal, 30% armored, 30% golden
        val roll = random.nextFloat()
        val isGolden = roll > 0.7f
        val armorHp = if (roll in 0.4f..0.7f) (hp * rand(0.3f, 0.5f)).toInt().coerceAtLeast(2) else 0
        val color = when {
            isGolden -> Color(0xFFFFD700)
            armorHp > 0 -> Color(0xFF8E8E8E)
            else -> ballColors[random.nextInt(ballColors.size)]
        }
        balls.add(Ball(
            id = nextBallId++,
            x = rand(radius + 20f, screenWidth - radius - 20f), y = -radius * 2,
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.5f, speed * 0.5f),
            velocityY = rand(10f, speed * 0.12f),
            color = color, sides = sides, armorHp = armorHp, isGolden = isGolden
        ))
        ballsSpawned++
    }

    private fun spawnTetrisRow() {
        if (tetrisRowsSpawned >= levelConfig.ballCount) return

        val rowIndex = tetrisRowsSpawned
        val rowColor = tetrisBlockColors[rowIndex % tetrisBlockColors.size]
        val halfHeight = TETRIS_BLOCK_HEIGHT / 2f
        val y = -TETRIS_BLOCK_HEIGHT
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)

        // Fill screen width with 3-6 blocks of varying widths
        val margin = 8f
        val availableWidth = screenWidth - margin * 2
        val blockCount = 3 + random.nextInt(4) // 3 to 6
        val totalGaps = (blockCount - 1) * TETRIS_BLOCK_GAP
        val totalBlockWidth = availableWidth - totalGaps

        // Random widths that sum to totalBlockWidth
        val weights = List(blockCount) { 1f + random.nextFloat() * 2f }
        val weightSum = weights.sum()

        var currentX = margin
        for (i in 0 until blockCount) {
            val bw = totalBlockWidth * (weights[i] / weightSum)
            val blockCenterX = currentX + bw / 2f

            balls.add(
                Ball(
                    id = nextBallId++,
                    x = blockCenterX, y = y,
                    radius = halfHeight,
                    hp = hp, maxHp = hp,
                    velocityX = 0f, velocityY = 0f,
                    color = Color(
                        red = (rowColor.red + rand(-0.05f, 0.05f)).coerceIn(0f, 1f),
                        green = (rowColor.green + rand(-0.05f, 0.05f)).coerceIn(0f, 1f),
                        blue = (rowColor.blue + rand(-0.05f, 0.05f)).coerceIn(0f, 1f)
                    ),
                    sides = 4,
                    blockWidth = bw,
                    tetrisRow = rowIndex
                )
            )
            ballsSpawned++
            currentX += bw + TETRIS_BLOCK_GAP
        }
        tetrisRowsSpawned++
    }

    private fun updateTetrisBlocks(dt: Float) {
        if (!tetrisActive || balls.isEmpty()) return

        val descent = tetrisDescentSpeed * dt
        for (ball in balls) {
            ball.y += descent
            if (ball.hitFlash > 0f) ball.hitFlash -= dt * 5f
        }

        // Game over if any block reaches cannon area
        val gameOverY = cannonY - cannonBaseHeight - 10f
        for (ball in balls) {
            if (ball.blockWidth > 0f && ball.y + ball.radius >= gameOverY) {
                isGameOver = true
                shakeIntensity = 25f
                vibrationPending = 200
                repeat(30) {
                    particles.add(
                        Particle(
                            x = cannonX, y = cannonY,
                            velocityX = rand(-400f, 400f),
                            velocityY = rand(-450f, 150f),
                            radius = rand(4f, 14f),
                            color = Color(0xFFFF6600),
                            life = rand(0.6f, 1.8f), maxLife = 1.8f
                        )
                    )
                }
                return
            }
        }
    }

    private fun updateSnakeChain(dt: Float) {
        if (!snakeActive || balls.isEmpty() || snakePath.isEmpty()) {
            snakeActive = false
            return
        }

        // Advance path offset based on speed and dt
        // Speed controls how many path-steps per second the snake moves
        val stepsPerSecond = 1.2f + levelConfig.levelNumber * 0.08f // slow crawl, slightly faster at higher levels
        snakePathAccum += stepsPerSecond * dt * 1.5f
        val steps = snakePathAccum.toInt()
        if (steps > 0) {
            snakePathOffset += steps
            snakePathAccum -= steps.toFloat()
        }

        // Position each ball along the pre-calculated path
        for (i in balls.indices) {
            val pathIdx = (snakePathOffset + i * snakeSpacingSteps).coerceAtMost(snakePath.size - 1)
            val (px, py) = snakePath[pathIdx]
            balls[i].x = px
            balls[i].y = py

            // Hit flash decay
            if (balls[i].hitFlash > 0f) balls[i].hitFlash -= dt * 5f
        }

        // If the last ball has reached the end of the path, extend it dynamically
        val lastBallPathIdx = snakePathOffset + (balls.size - 1) * snakeSpacingSteps
        if (lastBallPathIdx >= snakePath.size - 10) {
            // Regenerate a longer path
            val ballRadius = balls.firstOrNull()?.radius ?: 50f
            snakePath = EnemyFormations.generateSnakePath(
                screenWidth, screenHeight,
                balls.size * 3 + 200,
                ballRadius
            )
            // Reset offset - place balls from the start of new path
            snakePathOffset = 0
            snakePathAccum = 0f
        }
    }

    fun update(deltaTime: Float) {
        if (isGameOver || isLevelComplete || isPaused) return
        val dt = deltaTime.coerceAtMost(0.033f)
        gameTime += dt

        updateCombo(dt)
        updatePowerUpState(dt)
        updateScreenShake(dt)
        updateFiring(dt)
        updateSpawning(dt)
        updateBullets(dt)
        updateBalls(dt)
        checkBulletBallCollisions()
        updatePowerUpItems(dt)
        checkPowerUpCollection()
        checkBallCannonCollision()
        updateCoins(dt)
        updateParticles(dt)
        updateFloatingTexts(dt)
        updateExplosions(dt)
        checkLevelComplete()
    }

    private fun updateCombo(dt: Float) {
        if (comboCount > 0) {
            comboTimer -= dt
            if (comboTimer <= 0f) {
                comboCount = 0
                comboTimer = 0f
            }
        }
    }

    private fun updatePowerUpState(dt: Float) {
        if (activePowerUp != null) {
            powerUpTimer -= dt
            if (powerUpTimer <= 0f) {
                activePowerUp = null
                powerUpTimer = 0f
            }
        }
    }

    private fun updateScreenShake(dt: Float) {
        if (shakeIntensity > 0.5f) {
            shakeIntensity *= (1f - 6f * dt) // fast decay
            shakeOffsetX = rand(-shakeIntensity, shakeIntensity)
            shakeOffsetY = rand(-shakeIntensity, shakeIntensity)
        } else {
            shakeIntensity = 0f
            shakeOffsetX = 0f
            shakeOffsetY = 0f
        }
        // Recoil spring-back decay
        if (recoilOffset > 0.1f) {
            recoilOffset *= (1f - 12f * dt) // fast spring back
        } else {
            recoilOffset = 0f
        }
    }

    private fun updateFiring(dt: Float) {
        val interval = if (activePowerUp == PowerUpType.RAPID_FIRE)
            fireInterval * 0.35f else fireInterval

        fireTimer += dt
        while (fireTimer >= interval) {
            fireTimer -= interval
            val bulletY = cannonY - cannonBaseHeight - cannonBarrelHeight

            // Determine active streams: base streams + triple shot power-up
            val streams = if (activePowerUp == PowerUpType.TRIPLE_SHOT)
                maxOf(bulletStreams, 3) else bulletStreams

            if (streams == 1) {
                val crit = Math.random() < CRITICAL_HIT_CHANCE
                bullets.add(Bullet(cannonX, bulletY, isCritical = crit))
                totalBulletsFired++
            } else {
                val totalSpread = (streams - 1) * 16f
                val startX = cannonX - totalSpread / 2f
                for (i in 0 until streams) {
                    val x = startX + i * (totalSpread / (streams - 1).coerceAtLeast(1))
                    val spreadAngle = (x - cannonX) * 3.5f
                    val crit = Math.random() < CRITICAL_HIT_CHANCE
                    bullets.add(Bullet(x, bulletY, velocityX = spreadAngle, isCritical = crit))
                }
                totalBulletsFired += streams
            }
            fireSoundPending++
            recoilOffset = 6f // kick back on each fire
        }
    }

    private fun updateSpawning(dt: Float) {
        // Tetris uses tetrisRowsSpawned instead of ballsSpawned for tracking
        if (levelConfig.levelType == LevelType.TETRIS_DROP) {
            if (tetrisRowsSpawned >= levelConfig.ballCount) return
            tetrisRowSpawnTimer += dt
            val rowInterval = (TETRIS_BLOCK_HEIGHT + 80f) / tetrisDescentSpeed
            if (tetrisRowSpawnTimer >= rowInterval) {
                tetrisRowSpawnTimer -= rowInterval
                spawnTetrisRow()
            }
            return
        }

        if (ballsSpawned >= levelConfig.ballCount) return

        when (levelConfig.levelType) {
            LevelType.BOSS -> {
                if (balls.isEmpty() && ballsSpawned < levelConfig.ballCount) spawnBossBall()
            }
            LevelType.MINI_BOSS_DUO -> {
                if (balls.isEmpty() && ballsSpawned < levelConfig.ballCount) spawnMiniBoss(leftSide = true)
            }
            LevelType.SNAKE_CHAIN -> { /* all spawned in init */ }
            LevelType.SPLIT_FRENZY -> { /* single ball spawned in init, children from splitting */ }
            LevelType.TETRIS_DROP -> { /* handled above */ }
            LevelType.RAIN -> {
                spawnTimer += dt
                val rainInterval = (difficulty.spawnIntervalSeconds * 0.3f).coerceAtLeast(0.15f)
                while (spawnTimer >= rainInterval && ballsSpawned < levelConfig.ballCount) {
                    spawnTimer -= rainInterval
                    spawnRainBall()
                }
            }
            LevelType.ARMORED -> {
                if (balls.size >= difficulty.maxBallsOnScreen) return
                formationTimer += dt
                while (formationIndex < formationSlots.size && formationTimer >= formationSlots[formationIndex].delaySeconds) {
                    if (balls.size >= difficulty.maxBallsOnScreen) break
                    spawnArmoredBall(); formationIndex++
                }
                if (formationIndex >= formationSlots.size && ballsSpawned < levelConfig.ballCount) {
                    spawnTimer += dt
                    if (spawnTimer >= difficulty.spawnIntervalSeconds) { spawnTimer -= difficulty.spawnIntervalSeconds; spawnArmoredBall() }
                }
            }
            LevelType.GOLDEN_WAVE -> {
                if (balls.size >= difficulty.maxBallsOnScreen) return
                formationTimer += dt
                while (formationIndex < formationSlots.size && formationTimer >= formationSlots[formationIndex].delaySeconds) {
                    if (balls.size >= difficulty.maxBallsOnScreen) break
                    spawnGoldenBall(); formationIndex++
                }
                if (formationIndex >= formationSlots.size && ballsSpawned < levelConfig.ballCount) {
                    spawnTimer += dt
                    if (spawnTimer >= difficulty.spawnIntervalSeconds) { spawnTimer -= difficulty.spawnIntervalSeconds; spawnGoldenBall() }
                }
            }
            LevelType.SPEED_RUSH -> {
                if (balls.size >= difficulty.maxBallsOnScreen) return
                formationTimer += dt * levelSpeedMultiplier
                while (formationIndex < formationSlots.size && formationTimer >= formationSlots[formationIndex].delaySeconds) {
                    if (balls.size >= difficulty.maxBallsOnScreen) break
                    val slot = formationSlots[formationIndex]; spawnBallFromFormation(slot); formationIndex++
                }
                if (formationIndex >= formationSlots.size && ballsSpawned < levelConfig.ballCount) {
                    spawnTimer += dt * levelSpeedMultiplier
                    if (spawnTimer >= difficulty.spawnIntervalSeconds) { spawnTimer -= difficulty.spawnIntervalSeconds; spawnBall() }
                }
            }
            LevelType.MIXED_WAVE -> {
                if (balls.size >= difficulty.maxBallsOnScreen) return
                formationTimer += dt
                while (formationIndex < formationSlots.size && formationTimer >= formationSlots[formationIndex].delaySeconds) {
                    if (balls.size >= difficulty.maxBallsOnScreen) break
                    spawnMixedBall(); formationIndex++
                }
                if (formationIndex >= formationSlots.size && ballsSpawned < levelConfig.ballCount) {
                    spawnTimer += dt
                    if (spawnTimer >= difficulty.spawnIntervalSeconds) { spawnTimer -= difficulty.spawnIntervalSeconds; spawnMixedBall() }
                }
            }
            LevelType.NORMAL -> {
                if (balls.size >= difficulty.maxBallsOnScreen) return
                formationTimer += dt
                while (formationIndex < formationSlots.size && formationTimer >= formationSlots[formationIndex].delaySeconds) {
                    if (balls.size >= difficulty.maxBallsOnScreen) break
                    val slot = formationSlots[formationIndex]; spawnBallFromFormation(slot); formationIndex++
                }
                if (formationIndex >= formationSlots.size && ballsSpawned < levelConfig.ballCount) {
                    spawnTimer += dt
                    if (spawnTimer >= difficulty.spawnIntervalSeconds) { spawnTimer -= difficulty.spawnIntervalSeconds; spawnBall() }
                }
            }
        }
    }

    private fun spawnBallFromFormation(slot: FormationSlot) {
        if (ballsSpawned >= levelConfig.ballCount) return

        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier

        val sides = when {
            radius > 50f -> 8
            radius > 38f -> 7
            else -> 6
        }

        // 30% chance to enter from a side instead of top
        val fromSide = random.nextInt(10) // 0-2 = left, 3-5 = right, 6-9 = top
        val startX: Float
        val startY: Float
        val velX: Float
        val velY: Float

        when {
            fromSide <= 2 -> { // From left, top area
                startX = -radius
                startY = rand(-radius, screenHeight * 0.15f)
                velX = speed * rand(0.4f, 0.7f) + slot.velocityXBias
                velY = rand(10f, speed * 0.15f)
            }
            fromSide <= 5 -> { // From right, top area
                startX = screenWidth + radius
                startY = rand(-radius, screenHeight * 0.15f)
                velX = -speed * rand(0.4f, 0.7f) + slot.velocityXBias
                velY = rand(10f, speed * 0.15f)
            }
            else -> { // From top (original behavior)
                startX = if (slot.xFraction == 0f) {
                    rand(radius + 20f, screenWidth - radius - 20f)
                } else {
                    (slot.xFraction * screenWidth).coerceIn(radius + 20f, screenWidth - radius - 20f)
                }
                startY = -radius * 2
                velX = rand(-speed * 0.5f, speed * 0.5f) + slot.velocityXBias
                velY = rand(10f, speed * 0.12f)
            }
        }

        balls.add(
            Ball(
                id = nextBallId++,
                x = startX,
                y = startY,
                radius = radius,
                hp = hp, maxHp = hp,
                velocityX = velX,
                velocityY = velY,
                color = ballColors[random.nextInt(ballColors.size)],
                sides = sides
            )
        )
        ballsSpawned++
    }

    private fun updateBullets(dt: Float) {
        val iter = bullets.iterator()
        while (iter.hasNext()) {
            val b = iter.next()
            b.x += b.velocityX * dt
            b.y -= b.speed * dt
            if (b.y < -20f || b.x < -20f || b.x > screenWidth + 20f) iter.remove()
        }
    }

    private fun updateBalls(dt: Float) {
        // Snake chain: controlled movement, not physics
        if (snakeActive) {
            updateSnakeChain(dt)
            return
        }

        // Tetris drop: constant descent, no physics
        if (tetrisActive) {
            updateTetrisBlocks(dt)
            return
        }

        val groundY = cannonY + wheelRadius
        val freezeMultiplier = if (activePowerUp == PowerUpType.FREEZE) 0.3f else 1f
        val effectiveDt = dt * levelSpeedMultiplier * freezeMultiplier
        for (ball in balls) {
            ball.velocityY += GRAVITY * effectiveDt
            ball.x += ball.velocityX * effectiveDt
            ball.y += ball.velocityY * effectiveDt

            // Hit flash decay
            if (ball.hitFlash > 0f) ball.hitFlash -= dt * 5f

            if (ball.x - ball.radius < 0f) {
                ball.x = ball.radius
                ball.velocityX = abs(ball.velocityX)
            }
            if (ball.x + ball.radius > screenWidth) {
                ball.x = screenWidth - ball.radius
                ball.velocityX = -abs(ball.velocityX)
            }
            if (ball.y - ball.radius < 0f) {
                ball.y = ball.radius
                ball.velocityY = abs(ball.velocityY) * 0.95f
            }
            if (ball.y + ball.radius > groundY) {
                ball.y = groundY - ball.radius
                // Velocity needed to bounce to half screen height
                val halfScreenHeight = (groundY - screenHeight * 0.5f).coerceAtLeast(100f)
                val minBounceVel = sqrt(2f * GRAVITY * halfScreenHeight)
                val reflected = abs(ball.velocityY) * 0.85f
                ball.velocityY = -maxOf(reflected, minBounceVel)
                ball.velocityX += rand(-30f, 30f)
            }
        }
    }

    private fun checkBulletBallCollisions() {
        val bulletsToRemove = mutableSetOf<Bullet>()
        val ballsToRemove = mutableSetOf<Ball>()
        val newBalls = mutableListOf<Ball>()

        for (bullet in bullets) {
            if (bullet in bulletsToRemove) continue
            for (ball in balls) {
                if (ball in ballsToRemove) continue
                // Skip off-screen blocks (not yet visible)
                if (ball.blockWidth > 0f && ball.y + ball.radius < 0f) continue

                val hit = if (ball.blockWidth > 0f) {
                    // AABB collision for rectangular Tetris blocks
                    val halfW = ball.blockWidth / 2f
                    val halfH = ball.radius
                    bullet.x in (ball.x - halfW - BULLET_RADIUS)..(ball.x + halfW + BULLET_RADIUS) &&
                    bullet.y in (ball.y - halfH - BULLET_RADIUS)..(ball.y + halfH + BULLET_RADIUS)
                } else {
                    val dx = bullet.x - ball.x
                    val dy = bullet.y - ball.y
                    val distSq = dx * dx + dy * dy
                    val minDist = ball.radius + BULLET_RADIUS
                    distSq < minDist * minDist
                }
                if (hit) {
                    bulletsHit++
                    // Piercing (Sapphire): bullet passes through first ball
                    if (cannonType.hasPiercing && !bullet.hasPierced) {
                        bullet.hasPierced = true
                        // Don't remove bullet — it continues
                    } else {
                        bulletsToRemove.add(bullet)
                    }

                    // Critical hit: 2x damage, Mega Blast: 5x damage
                    val critMultiplier = if (bullet.isCritical) 2 else 1
                    val megaMultiplier = if (activePowerUp == PowerUpType.MEGA_BLAST) 5 else 1
                    // Armor absorbs damage first
                    var dmg = damageMultiplier * critMultiplier * megaMultiplier
                    if (ball.armorHp > 0) {
                        val absorbed = dmg.coerceAtMost(ball.armorHp)
                        ball.armorHp -= absorbed
                        dmg -= absorbed
                        // Steel particles on armor hit
                        repeat(6) {
                            particles.add(
                                Particle(
                                    x = bullet.x, y = bullet.y,
                                    velocityX = rand(-200f, 200f),
                                    velocityY = rand(-220f, 50f),
                                    radius = rand(2f, 6f),
                                    color = Color(0xFFB0BEC5), // steel gray
                                    life = 0.35f, maxLife = 0.35f
                                )
                            )
                        }
                        if (ball.armorHp <= 0) {
                            // Armor break burst
                            repeat(12) {
                                particles.add(
                                    Particle(
                                        x = ball.x + rand(-ball.radius, ball.radius),
                                        y = ball.y + rand(-ball.radius, ball.radius),
                                        velocityX = rand(-300f, 300f),
                                        velocityY = rand(-300f, 100f),
                                        radius = rand(3f, 8f),
                                        color = Color(0xFF78909C), // darker steel
                                        life = 0.5f, maxLife = 0.5f
                                    )
                                )
                            }
                        }
                    }
                    ball.hp -= dmg
                    ball.hitFlash = 1f
                    score++

                    // Hit sparks
                    val sparkCount = if (bullet.isCritical) 10 else 4
                    repeat(sparkCount) {
                        particles.add(
                            Particle(
                                x = bullet.x, y = bullet.y,
                                velocityX = rand(-150f, 150f) * (if (bullet.isCritical) 1.5f else 1f),
                                velocityY = rand(-180f, 30f) * (if (bullet.isCritical) 1.5f else 1f),
                                radius = rand(2f, 5f) * (if (bullet.isCritical) 1.4f else 1f),
                                color = if (bullet.isCritical) Color(0xFFFF4444) else ball.color,
                                life = if (bullet.isCritical) 0.45f else 0.3f,
                                maxLife = if (bullet.isCritical) 0.45f else 0.3f
                            )
                        )
                    }

                    // Critical hit floating text
                    if (bullet.isCritical) {
                        floatingTexts.add(
                            FloatingText(
                                x = bullet.x,
                                y = bullet.y - 20f,
                                text = "CRIT!",
                                color = Color(0xFFFF4444),
                                fontSize = 22f,
                                life = 0.8f
                            )
                        )
                    }

                    if (ball.hp <= 0) {
                        ballsToRemove.add(ball)
                        ballsDestroyed++
                        blastSoundPending++
                        // Vibration: light for small ball, medium for big, heavy for boss
                        vibrationPending = if (levelConfig.isBoss) 80 else if (ball.radius > 60f) 40 else 20

                        // Combo
                        comboCount++
                        if (comboCount > maxComboReached) maxComboReached = comboCount
                        comboTimer = COMBO_TIMEOUT
                        val mult = comboMultiplier
                        val points = ball.maxHp * mult
                        score += points

                        // Floating score text
                        val txt = if (mult > 1) "+$points x$mult" else "+${ball.maxHp}"
                        val col = if (mult > 1) Color(0xFFFFD700) else Color.White
                        floatingTexts.add(
                            FloatingText(
                                x = ball.x, y = ball.y - ball.radius - 15f,
                                text = txt, color = col,
                                fontSize = 28f + mult * 3f
                            )
                        )

                        // Screen shake
                        shakeIntensity = (6f + ball.radius * 0.12f).coerceAtMost(18f)

                        // GIF explosion effect
                        explosions.add(ExplosionEffect(
                            x = ball.x,
                            y = ball.y,
                            size = ball.radius * 3f
                        ))

                        // Explosive (Ruby): AOE splash damage to nearby balls
                        if (cannonType.hasExplosive) {
                            val splashRadius = ball.radius * 2.5f
                            for (other in balls) {
                                if (other === ball || other in ballsToRemove) continue
                                val sdx = other.x - ball.x
                                val sdy = other.y - ball.y
                                val sDist = sqrt(sdx * sdx + sdy * sdy)
                                if (sDist < splashRadius + other.radius) {
                                    other.hp -= (damageMultiplier * 0.5f).toInt().coerceAtLeast(1)
                                    other.hitFlash = 1f
                                }
                            }
                            // Orange AOE particles
                            repeat(10) {
                                particles.add(
                                    Particle(
                                        x = ball.x + rand(-splashRadius * 0.5f, splashRadius * 0.5f),
                                        y = ball.y + rand(-splashRadius * 0.5f, splashRadius * 0.5f),
                                        velocityX = rand(-250f, 250f),
                                        velocityY = rand(-250f, 250f),
                                        radius = rand(4f, 10f),
                                        color = Color(0xFFFF6600),
                                        life = rand(0.4f, 0.8f), maxLife = 0.8f
                                    )
                                )
                            }
                        }

                        // Explosion particles
                        val particleCount = (12 + ball.radius * 0.2f).toInt()
                        repeat(particleCount) {
                            particles.add(
                                Particle(
                                    x = ball.x + rand(-ball.radius * 0.3f, ball.radius * 0.3f),
                                    y = ball.y + rand(-ball.radius * 0.3f, ball.radius * 0.3f),
                                    velocityX = rand(-320f, 320f),
                                    velocityY = rand(-320f, 320f),
                                    radius = rand(3f, 10f),
                                    color = ball.color,
                                    life = rand(0.4f, 1.0f),
                                    maxLife = 1.0f
                                )
                            )
                        }
                        // White flash particles
                        repeat(5) {
                            particles.add(
                                Particle(
                                    x = ball.x, y = ball.y,
                                    velocityX = rand(-200f, 200f),
                                    velocityY = rand(-200f, 200f),
                                    radius = rand(4f, 8f),
                                    color = Color.White,
                                    life = 0.2f, maxLife = 0.2f
                                )
                            )
                        }

                        // Drop coins only on final blast (ball can't split further) or boss
                        val canSplit = ball.radius > minSplitRadius * 1.5f
                        if (!canSplit || levelConfig.isBoss) {
                            val baseCoinCount = if (levelConfig.isBoss) rand(8f, 15f).toInt() else rand(2f, 6f).toInt()
                            val goldenMult = if (ball.isGolden) 3f else 1f
                            val coinCount = (baseCoinCount * (1f + cannonType.coinBonus) * goldenMult).toInt().coerceAtLeast(baseCoinCount)
                            repeat(coinCount) {
                                coins.add(
                                    Coin(
                                        x = ball.x + rand(-30f, 30f),
                                        y = ball.y,
                                        velocityX = rand(-100f, 100f),
                                        velocityY = rand(-300f, -80f)
                                    )
                                )
                            }
                        }

                        // Power-up drop from bigger balls
                        if (ball.radius > 28f && random.nextFloat() < POWERUP_DROP_CHANCE) {
                            val types = PowerUpType.entries.toTypedArray()
                            powerUps.add(
                                PowerUp(
                                    x = ball.x, y = ball.y,
                                    type = types[random.nextInt(types.size)]
                                )
                            )
                        }

                        // Split ball - cascading splits; SPLIT_FRENZY uses lower HP ratio
                        // since 3-way split creates exponentially more balls
                        // Tetris blocks don't split
                        if (ball.blockWidth <= 0f && ball.radius > minSplitRadius * 1.5f) {
                            val newRadius = ball.radius * 0.75f
                            val hpRatio = if (levelConfig.levelType == LevelType.SPLIT_FRENZY) 0.3f else 0.5f
                            val newHp = (ball.maxHp * hpRatio).toInt().coerceAtLeast(1)
                            val newSides = when {
                                newRadius > 50f -> 8
                                newRadius > 38f -> 7
                                else -> 6
                            }
                            // Color progression: golden children stay golden, else warm→green
                            val canChildSplit = newRadius > minSplitRadius * 1.5f
                            val childColor1: Color
                            val childColor2: Color
                            if (ball.isGolden) {
                                childColor1 = Color(0xFFFFD700)
                                childColor2 = Color(0xFFFFC107)
                            } else if (!canChildSplit) {
                                // Final balls are always green
                                childColor1 = Color(0xFF2ECC71)
                                childColor2 = Color(0xFF27AE60)
                            } else {
                                // Mid-stage: warm transition colors (red/orange range)
                                val warmColors = listOf(
                                    Color(0xFFE74C3C), Color(0xFFE67E22), Color(0xFFFF5722),
                                    Color(0xFFF39C12), Color(0xFFE91E63)
                                )
                                childColor1 = warmColors[random.nextInt(warmColors.size)]
                                childColor2 = warmColors.filter { it != childColor1 }
                                    .let { it[random.nextInt(it.size)] }
                            }

                            newBalls.add(
                                Ball(
                                    id = nextBallId++,
                                    x = ball.x - newRadius,
                                    y = ball.y,
                                    radius = newRadius,
                                    hp = newHp, maxHp = newHp,
                                    velocityX = -abs(ball.velocityX) - rand(30f, 100f),
                                    velocityY = -rand(200f, 400f),
                                    color = childColor1,
                                    sides = newSides,
                                    isGolden = ball.isGolden
                                )
                            )
                            newBalls.add(
                                Ball(
                                    id = nextBallId++,
                                    x = ball.x + newRadius,
                                    y = ball.y,
                                    radius = newRadius,
                                    hp = newHp, maxHp = newHp,
                                    velocityX = abs(ball.velocityX) + rand(30f, 100f),
                                    velocityY = -rand(200f, 400f),
                                    color = childColor2,
                                    sides = newSides,
                                    isGolden = ball.isGolden
                                )
                            )

                            // SPLIT_FRENZY: 3rd child goes straight up for extra chaos
                            // but only if ball count is still manageable (cap at 30)
                            if (levelConfig.levelType == LevelType.SPLIT_FRENZY
                                && (balls.size + newBalls.size - ballsToRemove.size) < 30) {
                                val childColor3 = if (ball.isGolden) Color(0xFFFFAB00)
                                    else if (!canChildSplit) Color(0xFF1ABC9C)
                                    else Color(0xFFFF5722)
                                newBalls.add(
                                    Ball(
                                        id = nextBallId++,
                                        x = ball.x,
                                        y = ball.y - newRadius,
                                        radius = newRadius,
                                        hp = newHp, maxHp = newHp,
                                        velocityX = rand(-60f, 60f),
                                        velocityY = -rand(350f, 550f),
                                        color = childColor3,
                                        sides = newSides,
                                        isGolden = ball.isGolden
                                    )
                                )
                            }
                        }
                    }
                    break
                }
            }
        }

        bullets.removeAll(bulletsToRemove)
        balls.removeAll(ballsToRemove)
        balls.addAll(newBalls)

        // If snake chain ball was destroyed, break the chain - remaining balls go to normal physics
        if (snakeActive && ballsToRemove.isNotEmpty()) {
            snakeActive = false
            // Give remaining snake balls some velocity so they start bouncing
            for (ball in balls) {
                ball.velocityX = rand(-80f, 80f)
                ball.velocityY = rand(20f, 80f)
            }
        }
    }

    private fun updatePowerUpItems(dt: Float) {
        val iter = powerUps.iterator()
        while (iter.hasNext()) {
            val pu = iter.next()
            pu.y += pu.velocityY * dt
            pu.rotation += 200f * dt
            pu.life -= dt
            if (pu.y > screenHeight + 50f || pu.life <= 0f) {
                iter.remove()
            }
        }
    }

    private fun checkPowerUpCollection() {
        val iter = powerUps.iterator()
        while (iter.hasNext()) {
            val pu = iter.next()
            val dx = pu.x - cannonX
            val dy = pu.y - cannonY
            val dist = sqrt(dx * dx + dy * dy)
            if (dist < POWERUP_RADIUS + cannonBaseWidth / 2 + 10f) {
                when (pu.type) {
                    PowerUpType.SHIELD -> hasShield = true
                    else -> {
                        activePowerUp = pu.type
                        powerUpTimer = pu.type.duration * (1f + cannonType.powerUpDurationBonus)
                        powerUpMaxTimer = powerUpTimer
                    }
                }
                floatingTexts.add(
                    FloatingText(
                        x = pu.x, y = pu.y - 30f,
                        text = pu.type.label.uppercase(),
                        color = pu.type.color, fontSize = 34f
                    )
                )
                repeat(12) {
                    particles.add(
                        Particle(
                            x = pu.x, y = pu.y,
                            velocityX = rand(-180f, 180f),
                            velocityY = rand(-180f, 180f),
                            radius = rand(2f, 7f),
                            color = pu.type.color,
                            life = rand(0.3f, 0.7f), maxLife = 0.7f
                        )
                    )
                }
                iter.remove()
            }
        }
    }

    private fun checkBallCannonCollision() {
        // Tetris blocks handle game-over in updateTetrisBlocks
        if (tetrisActive) return
        val cx1 = cannonX - cannonBaseWidth / 2
        val cy1 = cannonY - cannonBaseHeight
        val cx2 = cannonX + cannonBaseWidth / 2
        val cy2 = cannonY + wheelRadius

        for (ball in balls) {
            val closestX = ball.x.coerceIn(cx1, cx2)
            val closestY = ball.y.coerceIn(cy1, cy2)
            val dx = ball.x - closestX
            val dy = ball.y - closestY
            if (dx * dx + dy * dy < ball.radius * ball.radius) {
                if (hasShield) {
                    hasShield = false
                    ball.velocityY = -abs(ball.velocityY) * 1.5f
                    ball.velocityX += rand(-200f, 200f)
                    shakeIntensity = 12f
                    vibrationPending = 60  // shield absorb vibration
                    floatingTexts.add(
                        FloatingText(
                            cannonX, cannonY - 60f,
                            "SHIELD!", Color(0xFF2ECC71), fontSize = 38f
                        )
                    )
                    repeat(18) {
                        particles.add(
                            Particle(
                                x = cannonX, y = cannonY,
                                velocityX = rand(-250f, 250f),
                                velocityY = rand(-300f, 50f),
                                radius = rand(3f, 8f),
                                color = Color(0xFF2ECC71),
                                life = rand(0.4f, 0.8f), maxLife = 0.8f
                            )
                        )
                    }
                    continue
                }

                isGameOver = true
                shakeIntensity = 25f
                vibrationPending = 200  // heavy vibration on death
                repeat(30) {
                    particles.add(
                        Particle(
                            x = cannonX, y = cannonY,
                            velocityX = rand(-400f, 400f),
                            velocityY = rand(-450f, 150f),
                            radius = rand(4f, 14f),
                            color = Color(0xFFFF6600),
                            life = rand(0.6f, 1.8f), maxLife = 1.8f
                        )
                    )
                }
                return
            }
        }
    }

    private fun updateCoins(dt: Float) {
        val groundY = cannonY + wheelRadius - COIN_RADIUS
        val iter = coins.iterator()
        while (iter.hasNext()) {
            val coin = iter.next()
            coin.life -= dt

            if (coin.life <= 0f) {
                iter.remove()
                continue
            }

            if (!coin.onGround) {
                coin.velocityY += GRAVITY * 0.6f * dt
                coin.x += coin.velocityX * dt
                coin.y += coin.velocityY * dt

                // Bounce off walls
                if (coin.x < COIN_RADIUS) {
                    coin.x = COIN_RADIUS
                    coin.velocityX = abs(coin.velocityX) * 0.5f
                }
                if (coin.x > screenWidth - COIN_RADIUS) {
                    coin.x = screenWidth - COIN_RADIUS
                    coin.velocityX = -abs(coin.velocityX) * 0.5f
                }

                // Land on ground
                if (coin.y >= groundY) {
                    coin.y = groundY
                    if (abs(coin.velocityY) < 40f) {
                        coin.onGround = true
                        coin.velocityX = 0f
                        coin.velocityY = 0f
                    } else {
                        coin.velocityY = -abs(coin.velocityY) * 0.3f
                        coin.velocityX *= 0.5f
                    }
                }
            }

            // Magnet: attract coins toward cannon
            if (activePowerUp == PowerUpType.MAGNET) {
                val mx = cannonX - coin.x
                val my = cannonY - coin.y
                val mDist = sqrt(mx * mx + my * my).coerceAtLeast(1f)
                val pullSpeed = 600f
                coin.x += (mx / mDist) * pullSpeed * dt
                coin.y += (my / mDist) * pullSpeed * dt
                coin.onGround = false
            }

            // Collect only when cannon moves over the coin on the ground
            val dx = coin.x - cannonX
            val dy = coin.y - cannonY
            val distSq = dx * dx + dy * dy
            if (distSq < COIN_COLLECT_RADIUS * COIN_COLLECT_RADIUS) {
                coinsCollected += coin.value
                iter.remove()
            }
        }
    }

    private fun updateParticles(dt: Float) {
        val iter = particles.iterator()
        while (iter.hasNext()) {
            val p = iter.next()
            p.x += p.velocityX * dt
            p.y += p.velocityY * dt
            p.velocityY += GRAVITY * 0.3f * dt
            p.life -= dt
            if (p.life <= 0f) iter.remove()
        }
    }

    private fun updateFloatingTexts(dt: Float) {
        val iter = floatingTexts.iterator()
        while (iter.hasNext()) {
            val ft = iter.next()
            ft.y += ft.velocityY * dt
            ft.life -= dt
            if (ft.life <= 0f) iter.remove()
        }
    }

    private fun updateExplosions(dt: Float) {
        val iter = explosions.iterator()
        while (iter.hasNext()) {
            val e = iter.next()
            e.timer += dt
            if (e.timer >= e.duration) iter.remove()
        }
    }

    private fun checkLevelComplete() {
        if (levelConfig.levelType == LevelType.TETRIS_DROP) {
            // All rows spawned AND all blocks destroyed
            if (balls.isEmpty() && tetrisRowsSpawned >= levelConfig.ballCount) {
                isLevelComplete = true
            }
        } else if (balls.isEmpty() && ballsSpawned >= levelConfig.ballCount) {
            isLevelComplete = true
        }
    }

    /** Revive after game over: reset state, push balls away, grant shield */
    fun revive() {
        isGameOver = false
        hasShield = true
        shakeIntensity = 15f

        // Push all balls upward and away from cannon
        for (ball in balls) {
            ball.velocityY = -abs(ball.velocityY).coerceAtLeast(200f)
            if (ball.y > cannonY - 150f) {
                ball.y = cannonY - 200f
            }
        }

        // Revive visual burst
        repeat(20) {
            particles.add(
                Particle(
                    x = cannonX, y = cannonY,
                    velocityX = rand(-300f, 300f),
                    velocityY = rand(-400f, -50f),
                    radius = rand(3f, 10f),
                    color = Color(0xFF2ECC71),
                    life = rand(0.5f, 1.2f), maxLife = 1.2f
                )
            )
        }
        floatingTexts.add(
            FloatingText(
                x = cannonX, y = cannonY - 60f,
                text = "REVIVED!", color = Color(0xFF2ECC71),
                fontSize = 38f
            )
        )
    }
}
