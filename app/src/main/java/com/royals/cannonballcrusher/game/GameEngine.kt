package com.royals.cannonballcrusher.game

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
        private const val BULLET_SPEED = 1800f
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
        private const val BASE_CRITICAL_HIT_CHANCE = 0.08f // 8% base chance per bullet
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

    // Effective crit chance (upgrade + cannon bonus)
    val effectiveCritChance: Float = cannonUpgrades.critChance + cannonType.critBonus

    // Auto-revive for Phoenix cannon
    var autoReviveAvailable: Boolean = cannonType.hasAutoRevive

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
    private val TETRIS_BLOCK_GAP = 6f

    // Boss Spawner state - rectangle boss at top that spawns balls
    private var bossSpawnerActive = false
    private var bossSpawnTimer = 0f
    private val bossSpawnInterval = 0.8f // seconds between ball spawns (fast)

    // Titan state - spawns minions periodically
    private var titanMinionTimer = 0f
    private val titanMinionInterval = 3.5f // seconds between minion spawns

    // Gravity pulse state
    private var gravityPulseTimer = 0f
    private val gravityPulseCycle = 4f // seconds per full cycle (2s heavy + 2s floaty)

    private val ballColors = listOf(
        Color(0xFFE74C3C), Color(0xFFE67E22), Color(0xFFF1C40F),
        Color(0xFF2ECC71), Color(0xFF1ABC9C), Color(0xFF3498DB),
        Color(0xFF9B59B6), Color(0xFFE91E63), Color(0xFF00BCD4),
        Color(0xFFFF5722), Color(0xFFAB47BC), Color(0xFF26C6DA),
        Color(0xFF8D6E63), // brown
        Color(0xFFA1887F), // light brown
        Color(0xFF795548), // dark brown
        Color(0xFFD4E157), // lime yellow
        Color(0xFFFF7043), // deep orange
        Color(0xFF5C6BC0), // indigo
        Color(0xFF42A5F5), // light blue
        Color(0xFFEC407A), // pink
        Color(0xFF66BB6A), // green
        Color(0xFFFFCA28)  // amber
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
            LevelType.BOUNCY_CHAOS -> {
                val initialCount = minOf(2, levelConfig.ballCount)
                repeat(initialCount) { spawnBouncyBall() }
            }
            LevelType.GROWING -> {
                val initialCount = minOf(1 + cannonUpgrades.fireRateLevel / 3, levelConfig.ballCount)
                repeat(initialCount) { spawnGrowingBall() }
            }
            LevelType.ZIGZAG -> {
                val initialCount = minOf(2, levelConfig.ballCount)
                repeat(initialCount) { spawnZigzagBall() }
            }
            LevelType.DUEL -> spawnDuelBall()
            LevelType.BOSS_SPAWNER -> {
                bossSpawnerActive = true
                spawnBossSpawnerBlock()
            }
            LevelType.METEOR_SHOWER -> {
                repeat(minOf(3, levelConfig.ballCount)) { spawnMeteorBall() }
            }
            LevelType.TITAN -> spawnTitanBall()
            LevelType.GRAVITY_PULSE -> {
                repeat(minOf(2, levelConfig.ballCount)) { spawnBall() }
            }
            LevelType.PINBALL -> {
                repeat(minOf(2, levelConfig.ballCount)) { spawnPinballBall() }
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

    private fun spawnBossSpawnerBlock() {
        val bossSize = screenWidth * 0.35f // square-ish block
        val bossHalfHeight = bossSize / 2f
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier).toInt().coerceAtLeast(10)
        balls.add(Ball(
            id = nextBallId++,
            x = screenWidth / 2f, y = screenHeight * 0.18f + bossHalfHeight, // well below HUD
            radius = bossHalfHeight, hp = hp, maxHp = hp,
            velocityX = 0f, velocityY = 0f,
            color = Color(0xFFB71C1C), // dark red
            sides = 4,
            blockWidth = bossSize,
            tetrisRow = -99 // special marker for boss spawner
        ))
        ballsSpawned++
    }

    private fun spawnBossSpawnerBall() {
        // Find the boss block
        val boss = balls.find { it.tetrisRow == -99 } ?: return
        val radius = rand(22f, 40f)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.15f, 0.3f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        val sides = when { radius > 50f -> 8; radius > 38f -> 7; else -> 6 }
        // Ball spawns from the bottom of the boss block
        balls.add(Ball(
            id = nextBallId++,
            x = boss.x + rand(-boss.blockWidth * 0.3f, boss.blockWidth * 0.3f),
            y = boss.y + boss.radius + radius + 5f,
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.4f, speed * 0.4f),
            velocityY = rand(speed * 0.2f, speed * 0.5f),
            color = ballColors[random.nextInt(ballColors.size)], sides = sides
        ))
        // Spawn burst particles from boss
        repeat(6) {
            particles.add(Particle(
                x = boss.x + rand(-boss.blockWidth * 0.2f, boss.blockWidth * 0.2f),
                y = boss.y + boss.radius,
                velocityX = rand(-100f, 100f), velocityY = rand(50f, 200f),
                radius = rand(3f, 6f), color = Color(0xFFFF5252),
                life = rand(0.3f, 0.5f), maxLife = 0.5f
            ))
        }
    }

    private fun spawnDuelBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        // Each successive ball is tougher: HP and radius scale with wave number
        val wave = ballsSpawned + 1
        val totalWaves = levelConfig.ballCount
        val progress = wave.toFloat() / totalWaves // 0..1
        val radius = levelConfig.ballRadiusMin + (levelConfig.ballRadiusMax - levelConfig.ballRadiusMin) * progress
        val hpScale = 0.6f + progress * 0.8f // first ball 60% HP, last ball 140% HP
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * hpScale).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        val sides = when { radius > 50f -> 8; radius > 38f -> 7; else -> 6 }
        // Color gets warmer as waves progress (green → yellow → orange → red)
        val duelColors = listOf(
            Color(0xFF2ECC71), Color(0xFF27AE60), Color(0xFFF1C40F),
            Color(0xFFE67E22), Color(0xFFE74C3C), Color(0xFFC0392B),
            Color(0xFF8E44AD), Color(0xFF6C3483), Color(0xFFFF1744), Color(0xFFD50000)
        )
        val colorIdx = ((progress * (duelColors.size - 1)).toInt()).coerceIn(0, duelColors.size - 1)
        balls.add(Ball(
            id = nextBallId++,
            x = screenWidth / 2f, y = -radius * 2,
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.3f, speed * 0.3f),
            velocityY = rand(8f, speed * 0.1f),
            color = duelColors[colorIdx], sides = sides
        ))
        ballsSpawned++
        // Floating text announcing wave number
        floatingTexts.add(FloatingText(
            x = screenWidth / 2f, y = screenHeight * 0.25f,
            text = "$wave / $totalWaves",
            color = duelColors[colorIdx],
            fontSize = 40f, life = 1.5f
        ))
    }

    private fun spawnMeteorBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        val sides = when { radius > 50f -> 8; radius > 38f -> 7; else -> 6 }
        val meteorColors = listOf(Color(0xFFFF6600), Color(0xFFFF4444), Color(0xFFFF8800), Color(0xFFDD2C00))
        balls.add(Ball(
            id = nextBallId++,
            x = rand(radius + 30f, screenWidth - radius - 30f), y = -radius * 3,
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.2f, speed * 0.2f),
            velocityY = speed * rand(0.7f, 1.0f), // fast downward
            color = meteorColors[random.nextInt(meteorColors.size)], sides = sides
        ))
        ballsSpawned++
    }

    private fun spawnTitanBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        val config = EnemyFormations.getConfig(levelConfig, difficulty, screenWidth, screenHeight)
        val radius = config.ballRadius
        val hp = config.ballHp
        balls.add(Ball(
            id = nextBallId++,
            x = screenWidth / 2f, y = -radius * 2,
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-10f, 10f), velocityY = rand(5f, 12f),
            color = Color(0xFF6A1B9A), sides = 8 // deep purple for titan
        ))
        ballsSpawned++
    }

    private fun spawnTitanMinion() {
        // Find the titan ball (largest ball on screen)
        val titan = balls.maxByOrNull { it.radius } ?: return
        val minionRadius = rand(18f, 28f)
        val minionHp = (levelConfig.baseHp * difficulty.hpMultiplier * 0.15f).toInt().coerceAtLeast(1)
        val speed = 60f + levelConfig.levelNumber * 2f
        val angle = random.nextFloat() * 2f * kotlin.math.PI.toFloat()
        val minionColors = listOf(Color(0xFFAB47BC), Color(0xFFCE93D8), Color(0xFF9C27B0), Color(0xFFBA68C8))
        balls.add(Ball(
            id = nextBallId++,
            x = titan.x + kotlin.math.cos(angle.toDouble()).toFloat() * (titan.radius + minionRadius),
            y = titan.y + kotlin.math.sin(angle.toDouble()).toFloat() * (titan.radius + minionRadius),
            radius = minionRadius, hp = minionHp, maxHp = minionHp,
            velocityX = kotlin.math.cos(angle.toDouble()).toFloat() * speed + rand(-40f, 40f),
            velocityY = kotlin.math.sin(angle.toDouble()).toFloat() * speed,
            color = minionColors[random.nextInt(minionColors.size)], sides = 6
        ))
        // Spawn particle burst from titan
        repeat(8) {
            particles.add(Particle(
                x = titan.x, y = titan.y,
                velocityX = rand(-200f, 200f), velocityY = rand(-200f, 200f),
                radius = rand(3f, 7f), color = Color(0xFFCE93D8),
                life = rand(0.3f, 0.6f), maxLife = 0.6f
            ))
        }
    }

    private fun spawnPinballBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        if (balls.size >= difficulty.maxBallsOnScreen) return
        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        val sides = when { radius > 50f -> 8; radius > 38f -> 7; else -> 6 }
        // Enter from sides with high horizontal speed
        val fromLeft = random.nextBoolean()
        val pinballColors = listOf(Color(0xFFFFD600), Color(0xFFFF6D00), Color(0xFF00E5FF), Color(0xFFFF1744), Color(0xFF76FF03))
        balls.add(Ball(
            id = nextBallId++,
            x = if (fromLeft) -radius else screenWidth + radius,
            y = rand(radius, screenHeight * 0.3f),
            radius = radius, hp = hp, maxHp = hp,
            velocityX = if (fromLeft) speed * rand(0.6f, 1.0f) else -speed * rand(0.6f, 1.0f),
            velocityY = rand(-speed * 0.3f, speed * 0.3f),
            color = pinballColors[random.nextInt(pinballColors.size)], sides = sides
        ))
        ballsSpawned++
    }

    private fun spawnBouncyBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        if (balls.size >= difficulty.maxBallsOnScreen) return
        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        val sides = when { radius > 50f -> 8; radius > 38f -> 7; else -> 6 }
        // Bouncy balls enter from random sides with high velocity
        val spawnSide = random.nextInt(3)
        val startX: Float; val startY: Float; val velX: Float; val velY: Float
        when (spawnSide) {
            0 -> { startX = -radius; startY = rand(-radius, screenHeight * 0.1f); velX = speed * rand(0.6f, 1.0f); velY = rand(10f, speed * 0.2f) }
            1 -> { startX = screenWidth + radius; startY = rand(-radius, screenHeight * 0.1f); velX = -speed * rand(0.6f, 1.0f); velY = rand(10f, speed * 0.2f) }
            else -> { startX = rand(radius + 20f, screenWidth - radius - 20f); startY = -radius * 2; velX = rand(-speed * 0.7f, speed * 0.7f); velY = rand(speed * 0.3f, speed * 0.5f) }
        }
        val bouncyColors = listOf(Color(0xFFFF1744), Color(0xFFFF9100), Color(0xFFFFEA00), Color(0xFF00E676), Color(0xFF00B0FF), Color(0xFFD500F9))
        balls.add(Ball(
            id = nextBallId++, x = startX, y = startY, radius = radius,
            hp = hp, maxHp = hp, velocityX = velX, velocityY = velY,
            color = bouncyColors[random.nextInt(bouncyColors.size)], sides = sides
        ))
        ballsSpawned++
    }

    private fun spawnGrowingBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        if (balls.size >= difficulty.maxBallsOnScreen) return
        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax) // starts small
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        val sides = when { radius > 50f -> 8; radius > 38f -> 7; else -> 6 }
        val growColors = listOf(Color(0xFF76FF03), Color(0xFF00E676), Color(0xFF1DE9B6), Color(0xFF00BFA5), Color(0xFF64DD17))
        balls.add(Ball(
            id = nextBallId++,
            x = rand(radius + 20f, screenWidth - radius - 20f), y = -radius * 2,
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.4f, speed * 0.4f),
            velocityY = rand(10f, speed * 0.12f),
            color = growColors[random.nextInt(growColors.size)], sides = sides
        ))
        ballsSpawned++
    }

    private fun spawnZigzagBall() {
        if (ballsSpawned >= levelConfig.ballCount) return
        if (balls.size >= difficulty.maxBallsOnScreen) return
        val radius = rand(levelConfig.ballRadiusMin, levelConfig.ballRadiusMax)
        val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.8f, 1.2f)).toInt().coerceAtLeast(1)
        val speed = levelConfig.ballSpeed * difficulty.ballSpeedMultiplier
        val sides = when { radius > 50f -> 8; radius > 38f -> 7; else -> 6 }
        val zigzagColors = listOf(Color(0xFF448AFF), Color(0xFF536DFE), Color(0xFF7C4DFF), Color(0xFFE040FB), Color(0xFF18FFFF))
        balls.add(Ball(
            id = nextBallId++,
            x = rand(radius + 40f, screenWidth - radius - 40f), y = -radius * 2,
            radius = radius, hp = hp, maxHp = hp,
            velocityX = rand(-speed * 0.3f, speed * 0.3f),
            velocityY = rand(10f, speed * 0.12f),
            color = zigzagColors[random.nextInt(zigzagColors.size)], sides = sides
        ))
        ballsSpawned++
    }

    private fun spawnTetrisRow() {
        if (tetrisRowsSpawned >= levelConfig.ballCount) return

        val rowIndex = tetrisRowsSpawned
        val margin = 10f
        val availableWidth = screenWidth - margin * 2

        // Each row: 3-6 blocks with random widths, heights, positions, and gaps
        val blockCount = 3 + random.nextInt(4) // 3 to 6

        // Decide row pattern: full-width, left-heavy, right-heavy, or scattered
        val pattern = random.nextInt(4)

        // Random block sizes (width and height vary independently)
        data class BlockSpec(val width: Float, val height: Float, val x: Float, val color: Color, val hp: Int)
        val blocks = mutableListOf<BlockSpec>()

        // Calculate block widths with natural gaps
        val coverageRatio = rand(0.65f, 0.9f) // don't fill entire width
        val totalBlockWidth = availableWidth * coverageRatio
        val weights = List(blockCount) { 0.5f + random.nextFloat() * 2f }
        val weightSum = weights.sum()

        // Starting offset based on pattern
        val startOffset = when (pattern) {
            0 -> margin + (availableWidth - totalBlockWidth - (blockCount - 1) * TETRIS_BLOCK_GAP) / 2f // centered
            1 -> margin // left-aligned
            2 -> margin + availableWidth - totalBlockWidth - (blockCount - 1) * TETRIS_BLOCK_GAP // right-aligned
            else -> margin + rand(0f, availableWidth - totalBlockWidth - (blockCount - 1) * TETRIS_BLOCK_GAP) // random offset
        }

        var currentX = startOffset.coerceAtLeast(margin)
        val maxBlockHeight = 90f

        for (i in 0 until blockCount) {
            val bw = (totalBlockWidth * (weights[i] / weightSum)).coerceIn(50f, availableWidth * 0.45f)
            val bh = rand(50f, maxBlockHeight) // varied heights per block
            val hp = (levelConfig.baseHp * difficulty.hpMultiplier * rand(0.7f, 1.3f)).toInt().coerceAtLeast(1)
            val color = tetrisBlockColors[random.nextInt(tetrisBlockColors.size)]

            // Random small gap between blocks (sometimes bigger for holes)
            val extraGap = if (random.nextFloat() < 0.25f) rand(20f, 50f) else 0f

            if (currentX + bw <= screenWidth - margin + 5f) {
                blocks.add(BlockSpec(bw, bh, currentX + bw / 2f, color, hp))
            }
            currentX += bw + TETRIS_BLOCK_GAP + extraGap
        }

        // Spawn the blocks
        for (spec in blocks) {
            val halfHeight = spec.height / 2f
            balls.add(
                Ball(
                    id = nextBallId++,
                    x = spec.x, y = -spec.height,
                    radius = halfHeight,
                    hp = spec.hp, maxHp = spec.hp,
                    velocityX = 0f, velocityY = 0f,
                    color = spec.color,
                    sides = 4,
                    blockWidth = spec.width,
                    tetrisRow = rowIndex
                )
            )
            ballsSpawned++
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
                if (autoReviveAvailable) {
                    autoReviveAvailable = false
                    revive()
                    // Phoenix fire burst effect
                    repeat(25) {
                        particles.add(Particle(
                            x = cannonX + rand(-40f, 40f), y = cannonY + rand(-40f, 40f),
                            velocityX = rand(-350f, 350f), velocityY = rand(-450f, -50f),
                            radius = rand(4f, 12f), color = Color(0xFFFF6F00),
                            life = rand(0.6f, 1.4f), maxLife = 1.4f
                        ))
                    }
                    floatingTexts.add(FloatingText(
                        cannonX, cannonY - 80f, "PHOENIX REVIVE!", Color(0xFFFF9100), fontSize = 36f
                    ))
                    return
                }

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
        val stepsPerSecond = 1.0f + levelConfig.levelNumber * 0.04f // gentle ramp, not overwhelming
        snakePathAccum += stepsPerSecond * dt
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
                val crit = Math.random() < effectiveCritChance
                bullets.add(Bullet(cannonX, bulletY, speed = BULLET_SPEED * cannonUpgrades.bulletSpeedMultiplier, isCritical = crit))
                totalBulletsFired++
            } else {
                val totalSpread = (streams - 1) * 16f
                val startX = cannonX - totalSpread / 2f
                for (i in 0 until streams) {
                    val x = startX + i * (totalSpread / (streams - 1).coerceAtLeast(1))
                    val spreadAngle = (x - cannonX) * 3.5f
                    val crit = Math.random() < effectiveCritChance
                    bullets.add(Bullet(x, bulletY, speed = BULLET_SPEED * cannonUpgrades.bulletSpeedMultiplier, velocityX = spreadAngle, isCritical = crit))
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
            val rowInterval = (90f + 80f) / tetrisDescentSpeed // max block height + gap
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
            LevelType.DUEL -> {
                // One at a time — spawn next only when all balls (including split children) are gone
                if (balls.isEmpty() && ballsSpawned < levelConfig.ballCount) {
                    spawnDuelBall()
                }
            }
            LevelType.BOSS_SPAWNER -> {
                // Boss spawner continuously spawns balls fast while the boss block is alive
                if (bossSpawnerActive && balls.any { it.tetrisRow == -99 }) {
                    bossSpawnTimer += dt
                    if (bossSpawnTimer >= bossSpawnInterval && balls.size < 10) {
                        bossSpawnTimer -= bossSpawnInterval
                        // Spawn 3-4 balls at once, fast
                        val count = if (random.nextFloat() < 0.4f) 4 else 3
                        repeat(count) { spawnBossSpawnerBall() }
                    }
                }
            }
            LevelType.METEOR_SHOWER -> {
                spawnTimer += dt
                val meteorInterval = (difficulty.spawnIntervalSeconds * 0.5f).coerceAtLeast(0.3f)
                while (spawnTimer >= meteorInterval && ballsSpawned < levelConfig.ballCount) {
                    spawnTimer -= meteorInterval; spawnMeteorBall()
                }
            }
            LevelType.TITAN -> {
                // Titan spawns minions periodically (minions don't count toward ballCount)
                titanMinionTimer += dt
                if (titanMinionTimer >= titanMinionInterval && balls.size < 12) {
                    titanMinionTimer -= titanMinionInterval
                    spawnTitanMinion()
                }
            }
            LevelType.GRAVITY_PULSE -> {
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
            LevelType.PINBALL -> {
                if (balls.size >= difficulty.maxBallsOnScreen) return
                spawnTimer += dt
                val pinballInterval = difficulty.spawnIntervalSeconds * 0.9f
                while (spawnTimer >= pinballInterval && ballsSpawned < levelConfig.ballCount) {
                    if (balls.size >= difficulty.maxBallsOnScreen) break
                    spawnTimer -= pinballInterval; spawnPinballBall()
                }
            }
            LevelType.BOUNCY_CHAOS -> {
                if (balls.size >= difficulty.maxBallsOnScreen) return
                spawnTimer += dt
                val bouncyInterval = difficulty.spawnIntervalSeconds * 0.8f
                while (spawnTimer >= bouncyInterval && ballsSpawned < levelConfig.ballCount) {
                    if (balls.size >= difficulty.maxBallsOnScreen) break
                    spawnTimer -= bouncyInterval; spawnBouncyBall()
                }
            }
            LevelType.GROWING -> {
                if (balls.size >= difficulty.maxBallsOnScreen) return
                formationTimer += dt
                while (formationIndex < formationSlots.size && formationTimer >= formationSlots[formationIndex].delaySeconds) {
                    if (balls.size >= difficulty.maxBallsOnScreen) break
                    spawnGrowingBall(); formationIndex++
                }
                if (formationIndex >= formationSlots.size && ballsSpawned < levelConfig.ballCount) {
                    spawnTimer += dt
                    if (spawnTimer >= difficulty.spawnIntervalSeconds) { spawnTimer -= difficulty.spawnIntervalSeconds; spawnGrowingBall() }
                }
            }
            LevelType.ZIGZAG -> {
                if (balls.size >= difficulty.maxBallsOnScreen) return
                formationTimer += dt
                while (formationIndex < formationSlots.size && formationTimer >= formationSlots[formationIndex].delaySeconds) {
                    if (balls.size >= difficulty.maxBallsOnScreen) break
                    spawnZigzagBall(); formationIndex++
                }
                if (formationIndex >= formationSlots.size && ballsSpawned < levelConfig.ballCount) {
                    spawnTimer += dt
                    if (spawnTimer >= difficulty.spawnIntervalSeconds) { spawnTimer -= difficulty.spawnIntervalSeconds; spawnZigzagBall() }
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
        // Cap bullets to prevent buildup when fire rate is very high
        if (bullets.size > 80) {
            bullets.subList(0, bullets.size - 80).clear()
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
        val isBouncy = levelConfig.levelType == LevelType.BOUNCY_CHAOS
        val isGrowing = levelConfig.levelType == LevelType.GROWING
        val isZigzag = levelConfig.levelType == LevelType.ZIGZAG
        val isMeteor = levelConfig.levelType == LevelType.METEOR_SHOWER
        val isPinball = levelConfig.levelType == LevelType.PINBALL
        val isGravityPulse = levelConfig.levelType == LevelType.GRAVITY_PULSE

        // GRAVITY_PULSE: alternate between heavy (2x) and floaty (0.25x) every few seconds
        val gravityMultiplier = if (isGravityPulse) {
            gravityPulseTimer += dt
            val phase = (gravityPulseTimer % gravityPulseCycle) / gravityPulseCycle
            if (phase < 0.5f) 2.0f else 0.25f // heavy then floaty
        } else 1f

        val meteorsToExplode = mutableListOf<Ball>()

        for (ball in balls) {
            // Boss Spawner block stays fixed at the top
            if (ball.tetrisRow == -99) {
                if (ball.hitFlash > 0f) ball.hitFlash -= dt * 5f
                continue
            }
            val effectiveGravity = when {
                isPinball -> GRAVITY * 0.15f // minimal gravity for pinball
                else -> GRAVITY * gravityMultiplier
            }
            ball.velocityY += effectiveGravity * effectiveDt
            ball.x += ball.velocityX * effectiveDt
            ball.y += ball.velocityY * effectiveDt

            // ZIGZAG: sinusoidal horizontal overlay
            if (isZigzag) {
                val zigzagAmplitude = 120f + levelConfig.levelNumber * 2f
                val zigzagFrequency = 3f + levelConfig.levelNumber * 0.05f
                ball.x += kotlin.math.sin((gameTime * zigzagFrequency + ball.id * 1.5f).toDouble()).toFloat() * zigzagAmplitude * effectiveDt
            }

            // GROWING: slowly increase radius over time
            if (isGrowing && ball.blockWidth <= 0f) {
                val growRate = 2f + levelConfig.levelNumber * 0.05f // px/sec
                val maxRadius = 80f
                if (ball.radius < maxRadius) {
                    ball.radius = (ball.radius + growRate * effectiveDt).coerceAtMost(maxRadius)
                }
            }

            // Hit flash decay
            if (ball.hitFlash > 0f) ball.hitFlash -= dt * 5f

            if (ball.x - ball.radius < 0f) {
                ball.x = ball.radius
                ball.velocityX = abs(ball.velocityX)
                if (isPinball) ball.velocityX *= 1.05f // slight speedup on wall bounce
            }
            if (ball.x + ball.radius > screenWidth) {
                ball.x = screenWidth - ball.radius
                ball.velocityX = -abs(ball.velocityX)
                if (isPinball) ball.velocityX *= 1.05f
            }
            if (ball.y - ball.radius < 0f) {
                ball.y = ball.radius
                ball.velocityY = abs(ball.velocityY) * (if (isPinball) 1.0f else 0.95f)
            }
            if (ball.y + ball.radius > groundY) {
                if (isMeteor && ball.radius >= 25f) {
                    // METEOR: only large meteors explode on ground, fragments bounce normally
                    meteorsToExplode.add(ball)
                } else {
                    ball.y = groundY - ball.radius
                    // Velocity needed to bounce to half screen height
                    val halfScreenHeight = (groundY - screenHeight * 0.5f).coerceAtLeast(100f)
                    val minBounceVel = sqrt(2f * GRAVITY * halfScreenHeight)
                    val reflected = abs(ball.velocityY) * 0.85f
                    when {
                        isBouncy -> {
                            // BOUNCY_CHAOS: bounce to 70-90% of screen height, random X bursts
                            val bouncyHeight = (groundY - screenHeight * rand(0.1f, 0.3f)).coerceAtLeast(200f)
                            val bouncyMinVel = sqrt(2f * GRAVITY * bouncyHeight)
                            ball.velocityY = -maxOf(reflected * 1.1f, bouncyMinVel)
                            ball.velocityX += rand(-150f, 150f)
                        }
                        isPinball -> {
                            // PINBALL: high elasticity bounce, maintain speed
                            ball.velocityY = -abs(ball.velocityY) * 0.95f
                            ball.velocityX += rand(-50f, 50f)
                        }
                        else -> {
                            ball.velocityY = -maxOf(reflected, minBounceVel)
                            ball.velocityX += rand(-30f, 30f)
                        }
                    }
                }
            }
        }

        // METEOR_SHOWER: handle ground explosions — spawn tiny fragments
        for (meteor in meteorsToExplode) {
            balls.remove(meteor)
            ballsDestroyed++
            blastSoundPending++
            score += meteor.maxHp
            shakeIntensity = 10f
            vibrationPending = 40
            // Explosion effect
            explosions.add(ExplosionEffect(meteor.x, meteor.y, meteor.radius * 3f))
            // Fire particles for meteor impact
            repeat(8) {
                particles.add(Particle(
                    x = meteor.x + rand(-meteor.radius, meteor.radius),
                    y = groundY - rand(5f, 30f),
                    velocityX = rand(-300f, 300f), velocityY = rand(-400f, -100f),
                    radius = rand(3f, 8f),
                    color = listOf(Color(0xFFFF6600), Color(0xFFFF4444), Color(0xFFFFAA00))[random.nextInt(3)],
                    life = rand(0.4f, 0.9f), maxLife = 0.9f
                ))
            }
            // Spawn 2-3 tiny fragments that bounce upward (cap at 12 total balls)
            val fragCount = if (balls.size < 12) 2 + random.nextInt(2) else 0
            repeat(fragCount) {
                val fragRadius = rand(14f, 22f)
                val fragHp = (meteor.hp * 0.15f).toInt().coerceAtLeast(1)
                balls.add(Ball(
                    id = nextBallId++,
                    x = meteor.x + rand(-meteor.radius * 0.5f, meteor.radius * 0.5f),
                    y = groundY - fragRadius - 20f,
                    radius = fragRadius, hp = fragHp, maxHp = fragHp,
                    velocityX = rand(-200f, 200f),
                    velocityY = rand(-700f, -400f), // strong bounce upward
                    color = Color(0xFFFF8800), sides = 6
                ))
            }
            // Drop coins from meteor impact
            repeat(rand(2f, 5f).toInt()) {
                coins.add(Coin(
                    x = meteor.x + rand(-30f, 30f), y = groundY - 20f,
                    velocityX = rand(-100f, 100f), velocityY = rand(-300f, -80f)
                ))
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
                        repeat(3) {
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
                            repeat(6) {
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

                    // Hit sparks (reduced count for performance)
                    val sparkCount = if (bullet.isCritical) 5 else 2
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
                            repeat(5) {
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

                        // Explosion particles (capped for performance)
                        val particleCount = (8 + ball.radius * 0.1f).toInt().coerceAtMost(14)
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
                        repeat(3) {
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
                        // Cap total balls on screen to prevent lag from chain-splitting
                        val maxTotalBalls = when (levelConfig.levelType) {
                            LevelType.SPLIT_FRENZY -> 30
                            LevelType.GROWING -> 12
                            else -> 18
                        }
                        val currentTotal = balls.size + newBalls.size - ballsToRemove.size
                        if (ball.blockWidth <= 0f && ball.radius > minSplitRadius * 1.5f && currentTotal < maxTotalBalls) {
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

                if (autoReviveAvailable) {
                    autoReviveAvailable = false
                    revive()
                    // Phoenix fire burst effect
                    repeat(25) {
                        particles.add(Particle(
                            x = cannonX + rand(-40f, 40f), y = cannonY + rand(-40f, 40f),
                            velocityX = rand(-350f, 350f), velocityY = rand(-450f, -50f),
                            radius = rand(4f, 12f), color = Color(0xFFFF6F00),
                            life = rand(0.6f, 1.4f), maxLife = 1.4f
                        ))
                    }
                    floatingTexts.add(FloatingText(
                        cannonX, cannonY - 80f, "PHOENIX REVIVE!", Color(0xFFFF9100), fontSize = 36f
                    ))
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
        // Cap coins to prevent lag
        if (coins.size > 60) {
            // Auto-collect oldest coins
            val excess = coins.size - 60
            repeat(excess) { coinsCollected += coins[0].value; coins.removeAt(0) }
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
        // Cap particles to prevent lag
        if (particles.size > 150) {
            particles.subList(0, particles.size - 150).clear()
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
        // Cap floating texts
        if (floatingTexts.size > 15) {
            floatingTexts.subList(0, floatingTexts.size - 15).clear()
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
        var complete = false
        if (levelConfig.levelType == LevelType.TETRIS_DROP) {
            if (balls.isEmpty() && tetrisRowsSpawned >= levelConfig.ballCount) complete = true
        } else if (levelConfig.levelType == LevelType.BOSS_SPAWNER) {
            if (bossSpawnerActive && balls.none { it.tetrisRow == -99 }) {
                bossSpawnerActive = false
                balls.clear()
                complete = true
            }
        } else if (levelConfig.levelType == LevelType.TITAN) {
            if (ballsSpawned >= levelConfig.ballCount && balls.none { it.radius >= 100f }) {
                balls.clear()
                complete = true
            }
        } else if (balls.isEmpty() && ballsSpawned >= levelConfig.ballCount) {
            complete = true
        }

        if (complete) {
            // Auto-collect all remaining coins on the ground
            for (coin in coins) {
                coinsCollected += coin.value
            }
            coins.clear()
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
