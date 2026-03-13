package com.royals.cannonballcrusher.screens

import android.graphics.Paint
import android.graphics.Typeface
import androidx.activity.compose.BackHandler
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Text
import androidx.compose.animation.core.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.ImageBitmap
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.graphics.nativeCanvas
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.unit.IntSize
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import android.media.AudioAttributes
import android.media.SoundPool
import android.os.Build
import android.os.VibrationEffect
import android.os.Vibrator
import android.os.VibratorManager
import com.airbnb.lottie.compose.LottieAnimation
import com.airbnb.lottie.compose.LottieCompositionSpec
import com.airbnb.lottie.compose.rememberLottieComposition
import com.royals.cannonballcrusher.R
import com.royals.cannonballcrusher.game.*
import com.royals.cannonballcrusher.ui.theme.GameThemeColors
import com.royals.cannonballcrusher.ui.theme.LocalGameTheme
import com.royals.cannonballcrusher.ui.theme.applyTint
import kotlinx.coroutines.isActive
import kotlin.math.PI
import kotlin.math.cos
import kotlin.math.sin
import kotlin.random.Random

@Composable
fun GameScreen(
    level: Int,
    cannonType: CannonType,
    gamePreferences: GamePreferences,
    onGameOver: (score: Int, coinsEarned: Int, stats: GameStats) -> Unit,
    onLevelComplete: (score: Int, coinsEarned: Int, stats: GameStats) -> Unit,
    onRestart: () -> Unit = {},
    onBack: () -> Unit
) {
    val themeColors = LocalGameTheme.current
    val difficulty = Levels.getDifficulty(level)
    val levelConfig = Levels.getLevel(level)
    val cannonUpgrades = remember { gamePreferences.getCannonUpgrades(cannonType) }
    val engine = remember { GameEngine(difficulty, levelConfig, cannonUpgrades, cannonType) }
    var tick by remember { mutableLongStateOf(0L) }
    var showPauseMenu by remember { mutableStateOf(false) }


    // Boss entrance animation
    val isBossLevel = levelConfig.isBoss || levelConfig.levelType == LevelType.MINI_BOSS_DUO
    var bossIntroPhase by remember { mutableIntStateOf(if (isBossLevel) 0 else -1) }
    // -1 = no intro, 0 = WARNING flash, 1 = boss title, 2 = fade out

    // Level intro screen - waits for user tap to start
    var levelIntroPhase by remember { mutableIntStateOf(0) }

    // Tutorial system (level 1 only, first time)
    val showTutorial = level == 1 && !gamePreferences.tutorialComplete && !isBossLevel
    var tutorialStep by remember { mutableIntStateOf(if (showTutorial) 0 else -1) }
    // -1 = no tutorial, 0-4 = tutorial steps

    // Engine stays paused until user taps to start
    LaunchedEffect(Unit) {
        engine.isPaused = true
    }

    LaunchedEffect(isBossLevel) {
        if (isBossLevel) {
            // Wait for level intro to finish
            while (levelIntroPhase != -1) {
                kotlinx.coroutines.delay(50)
            }
            engine.isPaused = true
            bossIntroPhase = 0
            kotlinx.coroutines.delay(1000)
            bossIntroPhase = 1
            kotlinx.coroutines.delay(1200)
            bossIntroPhase = 2
            kotlinx.coroutines.delay(500)
            bossIntroPhase = -1
            engine.isPaused = false
        }
    }

    // Load coin drawable as bitmap
    val context = LocalContext.current
    val coinBitmap = remember {
        val coinSize = 36
        val drawable = context.getDrawable(R.drawable.coin)!!
        val bitmap = android.graphics.Bitmap.createBitmap(coinSize, coinSize, android.graphics.Bitmap.Config.ARGB_8888)
        val canvas = android.graphics.Canvas(bitmap)
        drawable.setBounds(0, 0, coinSize, coinSize)
        drawable.draw(canvas)
        bitmap.asImageBitmap()
    }

    // Blast sound
    val soundPool = remember {
        SoundPool.Builder()
            .setMaxStreams(4)
            .setAudioAttributes(
                AudioAttributes.Builder()
                    .setUsage(AudioAttributes.USAGE_GAME)
                    .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
                    .build()
            )
            .build()
    }
    val blastSoundId = remember { soundPool.load(context, R.raw.bubble_blast, 1) }
    val fireSoundId = remember { soundPool.load(context, R.raw.cannon_fire, 1) }
    val soundEnabled = remember { gamePreferences.soundEnabled }

    // Vibrator
    @Suppress("DEPRECATION")
    val vibrator = remember {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
            val vm = context.getSystemService(android.content.Context.VIBRATOR_MANAGER_SERVICE) as VibratorManager
            vm.defaultVibrator
        } else {
            context.getSystemService(android.content.Context.VIBRATOR_SERVICE) as Vibrator
        }
    }

    DisposableEffect(Unit) {
        onDispose { soundPool.release() }
    }

    // Load Lottie blast animation
    val blastComposition by rememberLottieComposition(LottieCompositionSpec.Asset("blast.json"))

    val hpPaint = remember {
        Paint().apply {
            color = android.graphics.Color.WHITE
            textAlign = Paint.Align.CENTER
            typeface = Typeface.DEFAULT_BOLD
            isAntiAlias = true
        }
    }

    val floatPaint = remember {
        Paint().apply {
            textAlign = Paint.Align.CENTER
            typeface = Typeface.DEFAULT_BOLD
            isAntiAlias = true
        }
    }

    // Background stars (fixed positions)
    val bgStars = remember {
        val r = Random(level * 7)
        List(60) { Triple(r.nextFloat(), r.nextFloat(), r.nextFloat() * 1.5f + 0.5f) }
    }

    LaunchedEffect(showPauseMenu) {
        // Don't unpause if level intro or boss intro or tutorial is active
        if (showPauseMenu) {
            engine.isPaused = true
        } else if (levelIntroPhase == -1 && bossIntroPhase == -1 && tutorialStep == -1) {
            engine.isPaused = false
        }
    }

    // Game frame loop
    LaunchedEffect(Unit) {
        var lastTime = 0L
        while (isActive) {
            val currentTime = withFrameNanos { it }
            if (lastTime > 0L) {
                val dt = (currentTime - lastTime) / 1_000_000_000f
                engine.update(dt)

                // Play cannon fire sound (low volume, it fires a lot)
                if (engine.fireSoundPending > 0 && soundEnabled) {
                    soundPool.play(fireSoundId, 0.3f, 0.3f, 0, 0, 1f)
                    engine.fireSoundPending = 0
                }
                // Play blast sound
                if (engine.blastSoundPending > 0 && soundEnabled) {
                    soundPool.play(blastSoundId, 0.7f, 0.7f, 1, 0, 1f)
                    engine.blastSoundPending = 0
                }
                // Vibration feedback
                if (engine.vibrationPending > 0) {
                    val ms = engine.vibrationPending.toLong()
                    if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
                        val amplitude = (ms * 2).toInt().coerceIn(1, 255)
                        vibrator.vibrate(VibrationEffect.createOneShot(ms, amplitude))
                    } else {
                        @Suppress("DEPRECATION")
                        vibrator.vibrate(ms)
                    }
                    engine.vibrationPending = 0
                }
            }
            lastTime = currentTime
            tick = currentTime
        }
    }

    // Game end detection
    LaunchedEffect(Unit) {
        while (isActive) {
            kotlinx.coroutines.delay(100)
            if (engine.isGameOver) {
                kotlinx.coroutines.delay(300)
                onGameOver(engine.score, engine.coinsCollected, GameStats(
                        timePlayed = engine.gameTime,
                        ballsDestroyed = engine.ballsDestroyed,
                        maxCombo = engine.maxComboReached,
                        bulletsFired = engine.totalBulletsFired,
                        bulletsHit = engine.bulletsHit
                    ))
                return@LaunchedEffect
            }
            if (engine.isLevelComplete) {
                kotlinx.coroutines.delay(1000)
                onLevelComplete(engine.score, engine.coinsCollected, GameStats(
                        timePlayed = engine.gameTime,
                        ballsDestroyed = engine.ballsDestroyed,
                        maxCombo = engine.maxComboReached,
                        bulletsFired = engine.totalBulletsFired,
                        bulletsHit = engine.bulletsHit
                    ))
                return@LaunchedEffect
            }
        }
    }

    BackHandler {
        showPauseMenu = !showPauseMenu
    }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(themeColors.bgPrimary)
    ) {
        // Game canvas with screen shake
        Canvas(
            modifier = Modifier
                .fillMaxSize()
                .graphicsLayer {
                    translationX = engine.shakeOffsetX
                    translationY = engine.shakeOffsetY
                }
                .pointerInput(Unit) {
                    awaitPointerEventScope {
                        while (true) {
                            val event = awaitPointerEvent()
                            event.changes.forEach { change ->
                                if (change.pressed) {
                                    engine.cannonX = change.position.x.coerceIn(
                                        engine.cannonBaseWidth,
                                        engine.screenWidth - engine.cannonBaseWidth
                                    )
                                }
                                change.consume()
                            }
                        }
                    }
                }
        ) {
            tick.let { }
            engine.updateScreenSize(size.width, size.height)

            // Background
            drawRect(
                brush = Brush.verticalGradient(
                    colors = themeColors.bgGradient
                )
            )

            // Background stars
            val gamePhase = engine.gameTime
            bgStars.forEachIndexed { i, (xf, yf, s) ->
                val alpha = (sin(gamePhase * 0.8f + i * 0.6f) * 0.4f + 0.5f).coerceIn(0f, 0.7f)
                drawCircle(themeColors.starColor.copy(alpha = alpha), s, Offset(xf * size.width, yf * size.height))
            }

            // Ground
            drawRect(
                brush = Brush.verticalGradient(
                    colors = listOf(themeColors.groundTop, themeColors.groundBottom),
                    startY = engine.cannonY + engine.wheelRadius
                ),
                topLeft = Offset(0f, engine.cannonY + engine.wheelRadius),
                size = Size(size.width, size.height - engine.cannonY)
            )
            drawLine(
                brush = Brush.horizontalGradient(
                    colors = listOf(Color.Transparent, themeColors.groundLine, Color.Transparent)
                ),
                start = Offset(0f, engine.cannonY + engine.wheelRadius),
                end = Offset(size.width, engine.cannonY + engine.wheelRadius),
                strokeWidth = 2f
            )

            // Speed rush motion lines
            if (levelConfig.levelType == LevelType.SPEED_RUSH) {
                val lineAlpha = 0.08f + 0.04f * sin(gamePhase * 6f)
                val lineColor = themeColors.speedRushLines.copy(alpha = lineAlpha)
                val lineCount = 12
                for (i in 0 until lineCount) {
                    val lx = (i.toFloat() / lineCount) * size.width + sin(gamePhase * 3f + i) * 20f
                    val ly = ((gamePhase * 400f + i * 170f) % (size.height + 200f)) - 100f
                    drawLine(lineColor, Offset(lx, ly), Offset(lx, ly + 60f + i * 5f), strokeWidth = 2f)
                }
            }

            // Draw game entities
            drawParticles(engine)
            drawCoins(engine, coinBitmap, themeColors)
            drawPowerUps(engine, gamePhase)
            drawBullets(engine, themeColors)
            drawBalls(engine, hpPaint, themeColors)
            drawFloatingTexts(engine, floatPaint)

            if (!engine.isGameOver) {
                drawCannon(engine, gamePhase, cannonType, themeColors)
            }
        }

        // Lottie explosion overlay (with screen shake)
        val density = LocalDensity.current
        Box(
            modifier = Modifier
                .fillMaxSize()
                .graphicsLayer {
                    translationX = engine.shakeOffsetX
                    translationY = engine.shakeOffsetY
                }
        ) {
            tick.let { }
            for (explosion in engine.explosions) {
                val progress = (explosion.timer / explosion.duration).coerceIn(0f, 1f)
                val drawSizePx = explosion.size * (1f + progress * 0.3f)
                val alpha = if (progress > 0.7f) (1f - progress) / 0.3f else 1f
                val drawSizeDp = with(density) { drawSizePx.toDp() }
                val offsetX = with(density) { (explosion.x - drawSizePx / 2).toDp() }
                val offsetY = with(density) { (explosion.y - drawSizePx / 2).toDp() }
                LottieAnimation(
                    composition = blastComposition,
                    progress = { progress },
                    modifier = Modifier
                        .size(drawSizeDp)
                        .offset(x = offsetX, y = offsetY)
                        .graphicsLayer { this.alpha = alpha.coerceIn(0f, 1f) }
                )
            }
        }

        // ============ HUD ============
        tick.let { }

        // Top bar
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .statusBarsPadding()
                .padding(horizontal = 16.dp, vertical = 10.dp),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.Top
        ) {
            // Left: Level number
            Text("LEVEL $level", fontSize = 15.sp, fontWeight = FontWeight.Bold, color = themeColors.hudTextPrimary)

            // Center: Pause
            Box(
                modifier = Modifier
                    .size(36.dp)
                    .clip(CircleShape)
                    .background(themeColors.hudPanelDark.copy(alpha = 0.4f))
                    .clickable(
                        interactionSource = remember { MutableInteractionSource() },
                        indication = null
                    ) { showPauseMenu = true },
                contentAlignment = Alignment.Center
            ) {
                Text("| |", color = themeColors.hudTextPrimary, fontSize = 11.sp, fontWeight = FontWeight.Bold)
            }

            // Right: Score + coins
            Column(horizontalAlignment = Alignment.End) {
                Text(
                    "${engine.score}",
                    fontSize = 22.sp, fontWeight = FontWeight.ExtraBold, color = themeColors.hudTextPrimary
                )
                Row(verticalAlignment = Alignment.CenterVertically) {
                    Canvas(modifier = Modifier.size(9.dp)) { drawCircle(themeColors.coinGlow) }
                    Spacer(Modifier.width(4.dp))
                    Text(
                        "${engine.coinsCollected}",
                        fontSize = 13.sp, color = themeColors.coinGlow, fontWeight = FontWeight.Bold
                    )
                }
            }
        }

        // Combo display with timer bar and color progression
        if (engine.comboMultiplier > 1) {
            val mult = engine.comboMultiplier
            val comboColor = when (mult) {
                2 -> Color(0xFFFFD700)   // Gold
                3 -> Color(0xFFFF8C00)   // Dark orange
                4 -> Color(0xFFFF4444)   // Red
                else -> Color(0xFFDA70D6) // Purple for x5
            }
            val comboScale by animateFloatAsState(
                targetValue = 1f,
                animationSpec = tween(150),
                label = "comboScale"
            )
            val timerFraction = (engine.comboTimer / GameEngine.COMBO_TIMEOUT).coerceIn(0f, 1f)

            Column(
                modifier = Modifier
                    .align(Alignment.TopCenter)
                    .statusBarsPadding()
                    .padding(top = 66.dp),
                horizontalAlignment = Alignment.CenterHorizontally
            ) {
                // Combo multiplier text
                Text(
                    "x$mult COMBO!",
                    fontSize = (18 + mult * 2).sp,
                    fontWeight = FontWeight.ExtraBold,
                    color = comboColor,
                    letterSpacing = 2.sp,
                    modifier = Modifier.graphicsLayer {
                        scaleX = comboScale
                        scaleY = comboScale
                    }
                )
                // Kill count
                Text(
                    "${engine.comboCount} kills",
                    fontSize = 10.sp,
                    fontWeight = FontWeight.Bold,
                    color = comboColor.copy(alpha = 0.7f)
                )
                Spacer(Modifier.height(3.dp))
                // Combo timer bar
                Box(
                    modifier = Modifier
                        .width(100.dp)
                        .height(3.dp)
                        .clip(RoundedCornerShape(2.dp))
                        .background(themeColors.progressTrack)
                ) {
                    Box(
                        modifier = Modifier
                            .fillMaxHeight()
                            .fillMaxWidth(timerFraction)
                            .clip(RoundedCornerShape(2.dp))
                            .background(comboColor)
                    )
                }
            }
        }

        // Active power-up indicator with circular timer
        if (engine.activePowerUp != null || engine.hasShield) {
            Row(
                modifier = Modifier
                    .align(Alignment.TopCenter)
                    .statusBarsPadding()
                    .padding(top = 86.dp),
                horizontalArrangement = Arrangement.spacedBy(10.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                // Timed power-up (Triple Shot / Rapid Fire)
                engine.activePowerUp?.let { pu ->
                    val fraction = if (engine.powerUpMaxTimer > 0f)
                        (engine.powerUpTimer / engine.powerUpMaxTimer).coerceIn(0f, 1f) else 0f
                    val isLow = engine.powerUpTimer <= 2f
                    val pulseAlpha = if (isLow) {
                        (0.5f + 0.5f * kotlin.math.sin(engine.gameTime * 10f).toFloat())
                    } else 1f

                    Box(contentAlignment = Alignment.Center) {
                        // Circular timer ring
                        Canvas(
                            modifier = Modifier.size(46.dp)
                        ) {
                            val strokeW = 4.dp.toPx()
                            val arcSize = size.width - strokeW
                            // Background ring
                            drawArc(
                                color = themeColors.progressTrack,
                                startAngle = -90f,
                                sweepAngle = 360f,
                                useCenter = false,
                                topLeft = Offset(strokeW / 2, strokeW / 2),
                                size = Size(arcSize, arcSize),
                                style = Stroke(width = strokeW)
                            )
                            // Progress ring
                            drawArc(
                                color = pu.color.copy(alpha = pulseAlpha),
                                startAngle = -90f,
                                sweepAngle = 360f * fraction,
                                useCenter = false,
                                topLeft = Offset(strokeW / 2, strokeW / 2),
                                size = Size(arcSize, arcSize),
                                style = Stroke(width = strokeW)
                            )
                            // Center filled circle
                            drawCircle(
                                color = themeColors.hudPanelDark.copy(alpha = 0.9f),
                                radius = arcSize / 2 - strokeW
                            )
                        }
                        // Symbol + seconds
                        Column(horizontalAlignment = Alignment.CenterHorizontally) {
                            Text(
                                pu.symbol,
                                fontSize = 14.sp,
                                fontWeight = FontWeight.ExtraBold,
                                color = pu.color.copy(alpha = pulseAlpha)
                            )
                            Text(
                                "${engine.powerUpTimer.toInt()}s",
                                fontSize = 9.sp,
                                fontWeight = FontWeight.Bold,
                                color = if (isLow) Color(0xFFFF4444) else themeColors.buttonSecondaryText
                            )
                        }
                    }
                }

                // Shield badge (no timer - hit-based)
                if (engine.hasShield) {
                    Box(contentAlignment = Alignment.Center) {
                        Canvas(modifier = Modifier.size(46.dp)) {
                            val strokeW = 4.dp.toPx()
                            val arcSize = size.width - strokeW
                            // Full green ring for shield
                            drawArc(
                                color = PowerUpType.SHIELD.color,
                                startAngle = -90f,
                                sweepAngle = 360f,
                                useCenter = false,
                                topLeft = Offset(strokeW / 2, strokeW / 2),
                                size = Size(arcSize, arcSize),
                                style = Stroke(width = strokeW)
                            )
                            drawCircle(
                                color = themeColors.hudPanelDark.copy(alpha = 0.9f),
                                radius = arcSize / 2 - strokeW
                            )
                        }
                        Column(horizontalAlignment = Alignment.CenterHorizontally) {
                            Text(
                                "S",
                                fontSize = 14.sp,
                                fontWeight = FontWeight.ExtraBold,
                                color = PowerUpType.SHIELD.color
                            )
                            Text(
                                "ON",
                                fontSize = 9.sp,
                                fontWeight = FontWeight.Bold,
                                color = Color(0xFF2ECC71)
                            )
                        }
                    }
                }
            }
        }

        // ============ LEVEL PROGRESS BAR ============
        if (!engine.isGameOver && !engine.isLevelComplete) {
            when (levelConfig.levelType) {
                // ── BOSS: Single HP bar ──
                LevelType.BOSS -> {
                    if (engine.balls.isNotEmpty()) {
                        val boss = engine.balls.first()
                        val hpFraction by animateFloatAsState(
                            targetValue = (boss.hp.toFloat() / boss.maxHp.toFloat()).coerceIn(0f, 1f),
                            animationSpec = tween(200),
                            label = "bossHp"
                        )
                        Column(
                            modifier = Modifier
                                .align(Alignment.TopCenter)
                                .statusBarsPadding()
                                .padding(top = 44.dp)
                                .padding(horizontal = 24.dp),
                            horizontalAlignment = Alignment.CenterHorizontally
                        ) {
                            Box(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .height(8.dp)
                                    .clip(RoundedCornerShape(4.dp))
                                    .background(themeColors.progressTrack)
                            ) {
                                Box(
                                    modifier = Modifier
                                        .fillMaxHeight()
                                        .fillMaxWidth(hpFraction)
                                        .clip(RoundedCornerShape(4.dp))
                                        .background(
                                            Brush.horizontalGradient(
                                                themeColors.progressBoss
                                            )
                                        )
                                )
                            }
                            Spacer(Modifier.height(2.dp))
                            Text(
                                "${boss.hp} / ${boss.maxHp}",
                                fontSize = 9.sp,
                                color = Color(0xFFFF6666),
                                fontWeight = FontWeight.Bold
                            )
                        }
                    }
                }

                // ── SPLIT FRENZY: Total HP remaining across all balls ──
                LevelType.SPLIT_FRENZY -> {
                    if (engine.balls.isNotEmpty()) {
                        val totalHp = engine.balls.sumOf { it.hp }
                        val totalMaxHp = engine.balls.sumOf { it.maxHp }
                        val hpFraction by animateFloatAsState(
                            targetValue = if (totalMaxHp > 0) (totalHp.toFloat() / totalMaxHp.toFloat()).coerceIn(0f, 1f) else 0f,
                            animationSpec = tween(200),
                            label = "splitFrenzyHp"
                        )
                        Column(
                            modifier = Modifier
                                .align(Alignment.TopCenter)
                                .statusBarsPadding()
                                .padding(top = 44.dp)
                                .padding(horizontal = 24.dp),
                            horizontalAlignment = Alignment.CenterHorizontally
                        ) {
                            Box(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .height(8.dp)
                                    .clip(RoundedCornerShape(4.dp))
                                    .background(themeColors.progressTrack)
                            ) {
                                Box(
                                    modifier = Modifier
                                        .fillMaxHeight()
                                        .fillMaxWidth(hpFraction)
                                        .clip(RoundedCornerShape(4.dp))
                                        .background(
                                            Brush.horizontalGradient(
                                                themeColors.progressSplitFrenzy
                                            )
                                        )
                                )
                            }
                            Spacer(Modifier.height(2.dp))
                            Text(
                                "${engine.balls.size} balls",
                                fontSize = 9.sp,
                                color = Color(0xFFFF5252),
                                fontWeight = FontWeight.Bold
                            )
                        }
                    }
                }

                // ── MINI BOSS DUO: Dual HP bars ──
                LevelType.MINI_BOSS_DUO -> {
                    if (engine.balls.isNotEmpty()) {
                        Row(
                            modifier = Modifier
                                .align(Alignment.TopCenter)
                                .statusBarsPadding()
                                .padding(top = 44.dp)
                                .padding(horizontal = 24.dp),
                            horizontalArrangement = Arrangement.spacedBy(12.dp)
                        ) {
                            engine.balls.take(2).forEachIndexed { idx, boss ->
                                val hpFrac by animateFloatAsState(
                                    targetValue = (boss.hp.toFloat() / boss.maxHp.toFloat()).coerceIn(0f, 1f),
                                    animationSpec = tween(200),
                                    label = "miniBoss$idx"
                                )
                                Column(
                                    modifier = Modifier.weight(1f),
                                    horizontalAlignment = Alignment.CenterHorizontally
                                ) {
                                    Text(
                                        "BOSS ${idx + 1}",
                                        fontSize = 10.sp,
                                        fontWeight = FontWeight.ExtraBold,
                                        color = Color(0xFFFF8800),
                                        letterSpacing = 1.sp
                                    )
                                    Spacer(Modifier.height(2.dp))
                                    Box(
                                        modifier = Modifier
                                            .fillMaxWidth()
                                            .height(6.dp)
                                            .clip(RoundedCornerShape(3.dp))
                                            .background(themeColors.progressTrack)
                                    ) {
                                        Box(
                                            modifier = Modifier
                                                .fillMaxHeight()
                                                .fillMaxWidth(hpFrac)
                                                .clip(RoundedCornerShape(3.dp))
                                                .background(
                                                    Brush.horizontalGradient(
                                                        themeColors.progressMiniBoss
                                                    )
                                                )
                                        )
                                    }
                                    Text(
                                        "${boss.hp}/${boss.maxHp}",
                                        fontSize = 9.sp,
                                        color = Color(0xFFFFAA44),
                                        fontWeight = FontWeight.Bold
                                    )
                                }
                            }
                        }
                    }
                }

                // ── TETRIS DROP: Row-based progress ──
                LevelType.TETRIS_DROP -> {
                    val progress by animateFloatAsState(
                        targetValue = if (levelConfig.ballCount > 0)
                            (engine.tetrisRowsSpawned.toFloat() / levelConfig.ballCount.toFloat()).coerceIn(0f, 1f)
                        else 0f,
                        animationSpec = tween(300),
                        label = "tetrisProgress"
                    )
                    Column(
                        modifier = Modifier
                            .align(Alignment.TopCenter)
                            .statusBarsPadding()
                            .padding(top = 44.dp)
                            .padding(horizontal = 24.dp),
                        horizontalAlignment = Alignment.CenterHorizontally
                    ) {
                        Box(
                            modifier = Modifier
                                .fillMaxWidth()
                                .height(6.dp)
                                .clip(RoundedCornerShape(3.dp))
                                .background(themeColors.progressTrack)
                        ) {
                            Box(
                                modifier = Modifier
                                    .fillMaxHeight()
                                    .fillMaxWidth(progress)
                                    .clip(RoundedCornerShape(3.dp))
                                    .background(
                                        Brush.horizontalGradient(
                                            themeColors.progressTetris
                                        )
                                    )
                            )
                        }
                        Spacer(Modifier.height(2.dp))
                        Text(
                            "${engine.tetrisRowsSpawned}/${levelConfig.ballCount} rows",
                            fontSize = 9.sp,
                            color = themeColors.hudTextMuted,
                            fontWeight = FontWeight.Bold
                        )
                    }
                }

                // ── ALL OTHER LEVELS: Spawn-based progress ──
                else -> {
                    val progress by animateFloatAsState(
                        targetValue = if (levelConfig.ballCount > 0)
                            (engine.ballsSpawned.toFloat() / levelConfig.ballCount.toFloat()).coerceIn(0f, 1f)
                        else 0f,
                        animationSpec = tween(300),
                        label = "spawnProgress"
                    )
                    val remaining = engine.balls.size
                    Column(
                        modifier = Modifier
                            .align(Alignment.TopCenter)
                            .statusBarsPadding()
                            .padding(top = 44.dp)
                            .padding(horizontal = 24.dp),
                        horizontalAlignment = Alignment.CenterHorizontally
                    ) {
                        Box(
                            modifier = Modifier
                                .fillMaxWidth()
                                .height(6.dp)
                                .clip(RoundedCornerShape(3.dp))
                                .background(themeColors.progressTrack)
                        ) {
                            Box(
                                modifier = Modifier
                                    .fillMaxHeight()
                                    .fillMaxWidth(progress)
                                    .clip(RoundedCornerShape(3.dp))
                                    .background(
                                        Brush.horizontalGradient(
                                            themeColors.progressNormal
                                        )
                                    )
                            )
                        }
                        Spacer(Modifier.height(2.dp))
                        Text(
                            if (engine.ballsSpawned >= levelConfig.ballCount)
                                "$remaining left"
                            else
                                "${engine.ballsSpawned}/${levelConfig.ballCount}",
                            fontSize = 9.sp,
                            color = themeColors.hudTextMuted,
                            fontWeight = FontWeight.Bold
                        )
                    }
                }
            }
        }

        // ============ OVERLAYS ============

        // Tutorial overlay
        if (tutorialStep >= 0) {
            val steps = listOf(
                Triple("\uD83D\uDD2B", "MOVE YOUR CANNON", "Drag left and right to aim"),
                Triple("\uD83D\uDCA5", "AUTO FIRE", "Your cannon fires automatically at enemies"),
                Triple("\u26AA", "DESTROY BALLS", "Balls split when hit — destroy all pieces"),
                Triple("\uD83E\uDE99", "COLLECT COINS", "Coins drop from destroyed balls\nUse them to upgrade your cannon"),
                Triple("\u26A1", "GRAB POWER-UPS", "Triple Shot, Rapid Fire, and Shield\ndrop from large balls")
            )
            val (icon, title, desc) = steps[tutorialStep]

            Box(
                modifier = Modifier
                    .fillMaxSize()
                    .background(themeColors.overlayBg)
                    .clickable {
                        if (tutorialStep < steps.size - 1) {
                            tutorialStep++
                        } else {
                            tutorialStep = -1
                            gamePreferences.tutorialComplete = true
                            engine.isPaused = false
                        }
                    },
                contentAlignment = Alignment.Center
            ) {
                Column(
                    horizontalAlignment = Alignment.CenterHorizontally,
                    modifier = Modifier.padding(40.dp)
                ) {
                    Text(icon, fontSize = 56.sp)

                    Spacer(Modifier.height(16.dp))

                    Text(
                        title,
                        fontSize = 26.sp,
                        fontWeight = FontWeight.ExtraBold,
                        color = Color.White,
                        letterSpacing = 2.sp,
                        textAlign = TextAlign.Center
                    )

                    Spacer(Modifier.height(10.dp))

                    Text(
                        desc,
                        fontSize = 15.sp,
                        fontWeight = FontWeight.Medium,
                        color = themeColors.hudTextAccent,
                        textAlign = TextAlign.Center,
                        lineHeight = 22.sp
                    )

                    Spacer(Modifier.height(24.dp))

                    // Step indicator dots
                    Row(horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                        for (i in steps.indices) {
                            Box(
                                modifier = Modifier
                                    .size(if (i == tutorialStep) 10.dp else 7.dp)
                                    .background(
                                        if (i == tutorialStep) Color(0xFFFFD700) else Color(0xFF2D3748),
                                        RoundedCornerShape(50)
                                    )
                            )
                        }
                    }

                    Spacer(Modifier.height(20.dp))

                    Text(
                        if (tutorialStep < steps.size - 1) "TAP TO CONTINUE" else "TAP TO START",
                        fontSize = 14.sp,
                        fontWeight = FontWeight.Bold,
                        color = Color(0xFF3498DB),
                        letterSpacing = 2.sp
                    )
                }
            }
        }

        // Level intro screen overlay - tap to start
        if (levelIntroPhase >= 0) {
            val levelTypeName = when (levelConfig.levelType) {
                LevelType.BOSS -> "BOSS FIGHT"
                LevelType.MINI_BOSS_DUO -> "DUAL BOSS"
                LevelType.RAIN -> "RAIN STORM"
                LevelType.ARMORED -> "ARMORED WAVE"
                LevelType.SPEED_RUSH -> "SPEED RUSH"
                LevelType.GOLDEN_WAVE -> "GOLDEN WAVE"
                LevelType.SNAKE_CHAIN -> "SNAKE CHAIN"
                LevelType.TETRIS_DROP -> "TETRIS DROP"
                LevelType.SPLIT_FRENZY -> "SPLIT FRENZY"
                LevelType.MIXED_WAVE -> "MIXED WAVE"
                LevelType.BOUNCY_CHAOS -> "BOUNCY CHAOS"
                LevelType.GROWING -> "GROWING THREAT"
                LevelType.ZIGZAG -> "ZIGZAG MADNESS"
                LevelType.METEOR_SHOWER -> "METEOR SHOWER"
                LevelType.TITAN -> "TITAN BATTLE"
                LevelType.GRAVITY_PULSE -> "GRAVITY PULSE"
                LevelType.PINBALL -> "PINBALL FRENZY"
                LevelType.DUEL -> "DUEL"
                LevelType.BOSS_SPAWNER -> "BOSS SPAWNER"
                LevelType.NORMAL -> ""
            }
            val typeColor = when (levelConfig.levelType) {
                LevelType.BOSS -> Color(0xFFFF4444)
                LevelType.MINI_BOSS_DUO -> Color(0xFFFF8800)
                LevelType.RAIN -> Color(0xFF00BCD4)
                LevelType.GOLDEN_WAVE -> Color(0xFFFFD700)
                LevelType.ARMORED -> Color(0xFF78909C)
                LevelType.SPEED_RUSH -> Color(0xFFFF5722)
                LevelType.SNAKE_CHAIN -> Color(0xFF1ABC9C)
                LevelType.TETRIS_DROP -> Color(0xFF00BCD4)
                LevelType.SPLIT_FRENZY -> Color(0xFFFF1744)
                LevelType.MIXED_WAVE -> Color(0xFF7C4DFF)
                LevelType.BOUNCY_CHAOS -> Color(0xFFFF1744)
                LevelType.GROWING -> Color(0xFF76FF03)
                LevelType.ZIGZAG -> Color(0xFF536DFE)
                LevelType.METEOR_SHOWER -> Color(0xFFFF6600)
                LevelType.TITAN -> Color(0xFF6A1B9A)
                LevelType.GRAVITY_PULSE -> Color(0xFF00E5FF)
                LevelType.PINBALL -> Color(0xFFFFD600)
                LevelType.DUEL -> Color(0xFFC0392B)
                LevelType.BOSS_SPAWNER -> Color(0xFFB71C1C)
                LevelType.NORMAL -> Color(0xFF5D7A9A)
            }

            // Pulsing animation for "TAP TO START"
            val tapPulse = rememberInfiniteTransition(label = "tapPulse")
            val tapAlpha by tapPulse.animateFloat(
                initialValue = 0.4f, targetValue = 1f,
                animationSpec = infiniteRepeatable(
                    tween(800, easing = FastOutSlowInEasing),
                    RepeatMode.Reverse
                ), label = "tapAlpha"
            )

            Box(
                modifier = Modifier
                    .fillMaxSize()
                    .background(themeColors.overlayBg)
                    .clickable {
                        levelIntroPhase = -1
                        if (!isBossLevel && !showTutorial) {
                            engine.isPaused = false
                        }
                    },
                contentAlignment = Alignment.Center
            ) {
                Column(
                    horizontalAlignment = Alignment.CenterHorizontally
                ) {
                    Text(
                        "LEVEL",
                        fontSize = 18.sp,
                        fontWeight = FontWeight.Bold,
                        color = themeColors.hudTextMuted,
                        letterSpacing = 6.sp
                    )
                    Text(
                        "$level",
                        fontSize = 72.sp,
                        fontWeight = FontWeight.ExtraBold,
                        color = Color.White,
                        letterSpacing = 2.sp
                    )
                    if (levelTypeName.isNotEmpty()) {
                        Spacer(Modifier.height(8.dp))
                        Text(
                            levelTypeName,
                            fontSize = 22.sp,
                            fontWeight = FontWeight.ExtraBold,
                            color = typeColor,
                            letterSpacing = 4.sp
                        )
                    }
                    Spacer(Modifier.height(12.dp))
                    Text(
                        difficulty.label.uppercase(),
                        fontSize = 14.sp,
                        fontWeight = FontWeight.Bold,
                        color = when (difficulty) {
                            Difficulty.EASY -> Color(0xFF2ECC71)
                            Difficulty.MEDIUM -> Color(0xFFFFD700)
                            Difficulty.HARD -> Color(0xFFFF4444)
                        },
                        letterSpacing = 3.sp
                    )
                    Spacer(Modifier.height(40.dp))
                    Text(
                        "TAP TO START",
                        fontSize = 20.sp,
                        fontWeight = FontWeight.ExtraBold,
                        color = Color.White.copy(alpha = tapAlpha),
                        letterSpacing = 4.sp
                    )
                }
            }
        }

        // Boss entrance animation
        if (bossIntroPhase >= 0) {
            val bgAlpha by animateFloatAsState(
                targetValue = if (bossIntroPhase == 2) 0f else 0.85f,
                animationSpec = tween(if (bossIntroPhase == 2) 400 else 300),
                label = "bossIntroBg"
            )
            Box(
                modifier = Modifier
                    .fillMaxSize()
                    .background(Color(0xFF000000).copy(alpha = bgAlpha)),
                contentAlignment = Alignment.Center
            ) {
                Column(horizontalAlignment = Alignment.CenterHorizontally) {
                    // Phase 0: WARNING flash
                    if (bossIntroPhase == 0) {
                        val warningAlpha by animateFloatAsState(
                            targetValue = 1f,
                            animationSpec = tween(200),
                            label = "warningAlpha"
                        )
                        Text(
                            "WARNING",
                            fontSize = 42.sp,
                            fontWeight = FontWeight.ExtraBold,
                            color = themeColors.warningColor.copy(alpha = warningAlpha),
                            letterSpacing = 8.sp
                        )
                        Spacer(Modifier.height(8.dp))
                        // Red line dividers
                        Box(
                            modifier = Modifier
                                .fillMaxWidth(0.7f)
                                .height(3.dp)
                                .background(themeColors.warningColor.copy(alpha = warningAlpha * 0.6f))
                        )
                    }

                    // Phase 1: Boss title
                    if (bossIntroPhase >= 1) {
                        val titleScale by animateFloatAsState(
                            targetValue = 1f,
                            animationSpec = tween(400),
                            label = "bossScale"
                        )
                        Text(
                            "LEVEL $level",
                            fontSize = 16.sp,
                            fontWeight = FontWeight.Bold,
                            color = themeColors.hudTextAccent,
                            letterSpacing = 3.sp
                        )
                        Spacer(Modifier.height(12.dp))
                        Text(
                            if (levelConfig.levelType == LevelType.MINI_BOSS_DUO) "MINI BOSSES" else "BOSS FIGHT",
                            fontSize = 38.sp,
                            fontWeight = FontWeight.ExtraBold,
                            color = if (levelConfig.levelType == LevelType.MINI_BOSS_DUO) Color(0xFFFF8800) else Color(0xFFFF4444),
                            letterSpacing = 4.sp,
                            modifier = Modifier.graphicsLayer {
                                scaleX = titleScale
                                scaleY = titleScale
                            }
                        )
                        Spacer(Modifier.height(8.dp))
                        Box(
                            modifier = Modifier
                                .fillMaxWidth(0.5f)
                                .height(2.dp)
                                .background(Color(0xFFFF4444).copy(alpha = 0.4f))
                        )
                        Spacer(Modifier.height(12.dp))
                        // Boss HP preview
                        val bossHp = engine.balls.firstOrNull()?.maxHp ?: 0
                        if (bossHp > 0) {
                            Text(
                                "HP: $bossHp",
                                fontSize = 20.sp,
                                fontWeight = FontWeight.Bold,
                                color = Color(0xFFFF6666),
                                letterSpacing = 2.sp
                            )
                        }
                    }
                }
            }
        }


        // Pause menu
        if (showPauseMenu) {
            var pauseSoundOn by remember { mutableStateOf(gamePreferences.soundEnabled) }
            var pauseVibrationOn by remember { mutableStateOf(gamePreferences.vibrationEnabled) }

            Box(
                modifier = Modifier
                    .fillMaxSize()
                    .background(themeColors.overlayBg),
                contentAlignment = Alignment.Center
            ) {
                Column(
                    horizontalAlignment = Alignment.CenterHorizontally,
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(horizontal = 40.dp)
                ) {
                    // Pause icon
                    Box(
                        modifier = Modifier
                            .size(60.dp)
                            .background(themeColors.hudPanelBorder, CircleShape),
                        contentAlignment = Alignment.Center
                    ) {
                        Text("| |", color = themeColors.hudTextPrimary, fontSize = 22.sp, fontWeight = FontWeight.ExtraBold)
                    }

                    Spacer(Modifier.height(12.dp))

                    Text(
                        "PAUSED",
                        fontSize = 36.sp, fontWeight = FontWeight.ExtraBold,
                        color = themeColors.hudTextPrimary, letterSpacing = 6.sp
                    )

                    Spacer(Modifier.height(6.dp))

                    // Level & score info
                    Text(
                        "Level $level  \u2022  Score: ${engine.score}",
                        fontSize = 14.sp, fontWeight = FontWeight.Medium,
                        color = themeColors.hudTextAccent
                    )

                    Spacer(Modifier.height(24.dp))

                    // Settings toggles
                    Column(
                        modifier = Modifier
                            .fillMaxWidth()
                            .background(themeColors.hudPanelBg, RoundedCornerShape(16.dp))
                            .padding(16.dp),
                        verticalArrangement = Arrangement.spacedBy(10.dp)
                    ) {
                        // Sound toggle
                        Row(
                            modifier = Modifier
                                .fillMaxWidth()
                                .clip(RoundedCornerShape(10.dp))
                                .background(if (pauseSoundOn) themeColors.toggleActiveBg else themeColors.toggleInactiveBg)
                                .clickable {
                                    pauseSoundOn = !pauseSoundOn
                                    gamePreferences.soundEnabled = pauseSoundOn
                                }
                                .padding(horizontal = 16.dp, vertical = 12.dp),
                            horizontalArrangement = Arrangement.SpaceBetween,
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            Row(verticalAlignment = Alignment.CenterVertically) {
                                Text(
                                    if (pauseSoundOn) "\uD83D\uDD0A" else "\uD83D\uDD07",
                                    fontSize = 18.sp
                                )
                                Spacer(Modifier.width(10.dp))
                                Text(
                                    "Sound",
                                    fontSize = 16.sp, fontWeight = FontWeight.Bold,
                                    color = themeColors.hudTextPrimary
                                )
                            }
                            Text(
                                if (pauseSoundOn) "ON" else "OFF",
                                fontSize = 14.sp, fontWeight = FontWeight.ExtraBold,
                                color = if (pauseSoundOn) Color(0xFF2ECC71) else Color(0xFFE74C3C)
                            )
                        }

                        // Vibration toggle
                        Row(
                            modifier = Modifier
                                .fillMaxWidth()
                                .clip(RoundedCornerShape(10.dp))
                                .background(if (pauseVibrationOn) themeColors.toggleActiveBg else themeColors.toggleInactiveBg)
                                .clickable {
                                    pauseVibrationOn = !pauseVibrationOn
                                    gamePreferences.vibrationEnabled = pauseVibrationOn
                                }
                                .padding(horizontal = 16.dp, vertical = 12.dp),
                            horizontalArrangement = Arrangement.SpaceBetween,
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            Row(verticalAlignment = Alignment.CenterVertically) {
                                Text(
                                    if (pauseVibrationOn) "\uD83D\uDCF3" else "\uD83D\uDCF4",
                                    fontSize = 18.sp
                                )
                                Spacer(Modifier.width(10.dp))
                                Text(
                                    "Vibration",
                                    fontSize = 16.sp, fontWeight = FontWeight.Bold,
                                    color = themeColors.hudTextPrimary
                                )
                            }
                            Text(
                                if (pauseVibrationOn) "ON" else "OFF",
                                fontSize = 14.sp, fontWeight = FontWeight.ExtraBold,
                                color = if (pauseVibrationOn) Color(0xFF2ECC71) else Color(0xFFE74C3C)
                            )
                        }
                    }

                    Spacer(Modifier.height(20.dp))

                    // Resume button
                    Box(
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(54.dp)
                            .clip(RoundedCornerShape(14.dp))
                            .background(
                                Brush.horizontalGradient(listOf(Color(0xFF27AE60), Color(0xFF2ECC71)))
                            )
                            .clickable { showPauseMenu = false },
                        contentAlignment = Alignment.Center
                    ) {
                        Text(
                            "RESUME",
                            fontSize = 20.sp, fontWeight = FontWeight.ExtraBold,
                            color = Color.White, letterSpacing = 3.sp
                        )
                    }

                    Spacer(Modifier.height(10.dp))

                    // Restart button
                    Box(
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(48.dp)
                            .clip(RoundedCornerShape(14.dp))
                            .background(Color(0xFF2980B9))
                            .clickable {
                                showPauseMenu = false
                                onRestart()
                            },
                        contentAlignment = Alignment.Center
                    ) {
                        Text(
                            "RESTART",
                            fontSize = 17.sp, fontWeight = FontWeight.Bold,
                            color = Color.White, letterSpacing = 2.sp
                        )
                    }

                    Spacer(Modifier.height(10.dp))

                    // Quit to menu button
                    Box(
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(48.dp)
                            .clip(RoundedCornerShape(14.dp))
                            .background(themeColors.hudPanelBorder)
                            .clickable(onClick = onBack),
                        contentAlignment = Alignment.Center
                    ) {
                        Text(
                            "QUIT TO MENU",
                            fontSize = 17.sp, fontWeight = FontWeight.Bold,
                            color = themeColors.buttonSecondaryText, letterSpacing = 2.sp
                        )
                    }
                }
            }
        }

        // Level Complete overlay
        if (engine.isLevelComplete) {
            Box(
                modifier = Modifier
                    .fillMaxSize()
                    .background(
                        Brush.verticalGradient(
                            colors = listOf(themeColors.overlayBg, themeColors.overlayBg, themeColors.overlayBg)
                        )
                    ),
                contentAlignment = Alignment.Center
            ) {
                Column(
                    horizontalAlignment = Alignment.CenterHorizontally,
                    verticalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    Text(
                        "LEVEL COMPLETE!",
                        fontSize = 36.sp, fontWeight = FontWeight.ExtraBold,
                        color = themeColors.levelCompleteColor, letterSpacing = 2.sp
                    )
                    Text(
                        "Score: ${engine.score}",
                        fontSize = 26.sp, fontWeight = FontWeight.Bold, color = themeColors.levelCompleteScoreColor
                    )
                }
            }
        }
    }
}

@Composable
private fun OverlayButton(text: String, color: Color, onClick: () -> Unit) {
    Box(
        modifier = Modifier
            .width(200.dp)
            .height(50.dp)
            .clip(RoundedCornerShape(14.dp))
            .background(color)
            .clickable(onClick = onClick),
        contentAlignment = Alignment.Center
    ) {
        Text(text, fontSize = 18.sp, fontWeight = FontWeight.Bold, color = Color.White, letterSpacing = 2.sp)
    }
}

// ==================== Drawing Functions ====================

/**
 * Creates a unique cannon body Path based on the cannon type.
 * All paths are drawn from bodyBottom to bodyTop within the given width constraints.
 */
private fun createCannonBodyPath(
    cannonType: CannonType,
    cx: Float, bodyBottom: Float, bodyTop: Float,
    bodyW: Float, topW: Float
): Path = when (cannonType) {
    CannonType.CLASSIC -> Path().apply {
        // Standard trapezoid
        moveTo(cx - bodyW / 2, bodyBottom)
        lineTo(cx + bodyW / 2, bodyBottom)
        lineTo(cx + topW / 2, bodyTop)
        lineTo(cx - topW / 2, bodyTop)
        close()
    }
    CannonType.BRONZE -> Path().apply {
        // Wide stocky body — wider than standard
        val wideW = bodyW * 1.15f
        moveTo(cx - wideW / 2, bodyBottom)
        lineTo(cx + wideW / 2, bodyBottom)
        lineTo(cx + topW * 0.65f, bodyTop)
        lineTo(cx - topW * 0.65f, bodyTop)
        close()
    }
    CannonType.SILVER -> Path().apply {
        // Sleek narrow with inward curve at mid-height
        val midY = (bodyBottom + bodyTop) / 2f
        val narrowW = bodyW * 0.35f
        moveTo(cx - bodyW / 2, bodyBottom)
        // Curve inward at mid-height
        quadraticTo(cx - narrowW, midY, cx - topW / 2, bodyTop)
        lineTo(cx + topW / 2, bodyTop)
        quadraticTo(cx + narrowW, midY, cx + bodyW / 2, bodyBottom)
        close()
    }
    CannonType.GOLD -> Path().apply {
        // Ornate flared body — stepped flare at mid-height
        val midY = (bodyBottom + bodyTop) / 2f
        val flareW = bodyW * 0.62f
        moveTo(cx - bodyW / 2, bodyBottom)
        lineTo(cx + bodyW / 2, bodyBottom)
        lineTo(cx + bodyW * 0.4f, midY + 4f)
        lineTo(cx + flareW, midY)
        lineTo(cx + topW / 2, bodyTop)
        lineTo(cx - topW / 2, bodyTop)
        lineTo(cx - flareW, midY)
        lineTo(cx - bodyW * 0.4f, midY + 4f)
        close()
    }
    CannonType.RUBY -> Path().apply {
        // Aggressive inverted taper — narrow bottom, wide top
        val wideTop = bodyW * 0.6f
        val narrowBottom = bodyW * 0.35f
        moveTo(cx - narrowBottom, bodyBottom)
        lineTo(cx + narrowBottom, bodyBottom)
        lineTo(cx + wideTop, bodyTop)
        lineTo(cx - wideTop, bodyTop)
        close()
    }
    CannonType.EMERALD -> Path().apply {
        // Rounded organic body with bezier curves
        val midY = (bodyBottom + bodyTop) / 2f
        val bulgeW = bodyW * 0.6f
        moveTo(cx - bodyW * 0.4f, bodyBottom)
        cubicTo(cx - bulgeW, bodyBottom, cx - bulgeW, midY, cx - topW * 0.45f, bodyTop)
        lineTo(cx + topW * 0.45f, bodyTop)
        cubicTo(cx + bulgeW, midY, cx + bulgeW, bodyBottom, cx + bodyW * 0.4f, bodyBottom)
        close()
    }
    CannonType.SAPPHIRE -> Path().apply {
        // Tall narrow body — extends higher with narrow profile
        val narrowW = bodyW * 0.38f
        val tallTop = bodyTop - (bodyBottom - bodyTop) * 0.15f // extends 15% higher
        moveTo(cx - narrowW, bodyBottom)
        lineTo(cx + narrowW, bodyBottom)
        lineTo(cx + topW * 0.35f, tallTop)
        lineTo(cx - topW * 0.35f, tallTop)
        close()
    }
    CannonType.DIAMOND -> Path().apply {
        // Hexagonal crystalline gem shape
        val bodyH = bodyBottom - bodyTop
        val y1 = bodyBottom
        val y2 = bodyBottom - bodyH * 0.25f
        val y3 = bodyBottom - bodyH * 0.5f
        val y4 = bodyBottom - bodyH * 0.75f
        val y5 = bodyTop
        val midW = bodyW * 0.55f
        moveTo(cx - bodyW * 0.35f, y1)
        lineTo(cx + bodyW * 0.35f, y1)
        lineTo(cx + midW, y2)
        lineTo(cx + midW, y4)
        lineTo(cx + topW * 0.4f, y5)
        lineTo(cx - topW * 0.4f, y5)
        lineTo(cx - midW, y4)
        lineTo(cx - midW, y2)
        close()
    }
    CannonType.PLATINUM -> Path().apply {
        // Chrome-finished wide octagonal shape
        val bodyH = bodyBottom - bodyTop
        val w1 = bodyW * 0.45f
        val w2 = bodyW * 0.55f
        moveTo(cx - w1, bodyBottom)
        lineTo(cx + w1, bodyBottom)
        lineTo(cx + w2, bodyBottom - bodyH * 0.3f)
        lineTo(cx + w2, bodyBottom - bodyH * 0.7f)
        lineTo(cx + topW * 0.45f, bodyTop)
        lineTo(cx - topW * 0.45f, bodyTop)
        lineTo(cx - w2, bodyBottom - bodyH * 0.7f)
        lineTo(cx - w2, bodyBottom - bodyH * 0.3f)
        close()
    }
    CannonType.OBSIDIAN -> Path().apply {
        // Jagged dark crystal angular shape
        val bodyH = bodyBottom - bodyTop
        val midY = bodyBottom - bodyH * 0.5f
        moveTo(cx - bodyW * 0.4f, bodyBottom)
        lineTo(cx + bodyW * 0.38f, bodyBottom)
        lineTo(cx + bodyW * 0.52f, midY + bodyH * 0.1f)
        lineTo(cx + bodyW * 0.42f, midY)
        lineTo(cx + bodyW * 0.48f, midY - bodyH * 0.15f)
        lineTo(cx + topW * 0.4f, bodyTop)
        lineTo(cx - topW * 0.38f, bodyTop)
        lineTo(cx - bodyW * 0.46f, midY - bodyH * 0.15f)
        lineTo(cx - bodyW * 0.4f, midY)
        lineTo(cx - bodyW * 0.5f, midY + bodyH * 0.1f)
        close()
    }
    CannonType.PHOENIX -> Path().apply {
        // Flame-shaped upward curves
        val midY = (bodyBottom + bodyTop) / 2f
        val bodyH = bodyBottom - bodyTop
        moveTo(cx - bodyW * 0.42f, bodyBottom)
        cubicTo(cx - bodyW * 0.55f, midY + bodyH * 0.1f, cx - bodyW * 0.3f, midY, cx - topW * 0.5f, bodyTop)
        lineTo(cx, bodyTop - bodyH * 0.08f) // flame tip extends above
        lineTo(cx + topW * 0.5f, bodyTop)
        cubicTo(cx + bodyW * 0.3f, midY, cx + bodyW * 0.55f, midY + bodyH * 0.1f, cx + bodyW * 0.42f, bodyBottom)
        close()
    }
    CannonType.COSMIC -> Path().apply {
        // Double-layered cosmic orb shape with bezier curves
        val midY = (bodyBottom + bodyTop) / 2f
        val bulge = bodyW * 0.58f
        moveTo(cx - bodyW * 0.3f, bodyBottom)
        cubicTo(cx - bulge, bodyBottom - 5f, cx - bulge, midY, cx - bodyW * 0.35f, midY - 5f)
        cubicTo(cx - bulge * 0.8f, midY - 15f, cx - topW * 0.5f, bodyTop + 5f, cx - topW * 0.35f, bodyTop)
        lineTo(cx + topW * 0.35f, bodyTop)
        cubicTo(cx + topW * 0.5f, bodyTop + 5f, cx + bulge * 0.8f, midY - 15f, cx + bodyW * 0.35f, midY - 5f)
        cubicTo(cx + bulge, midY, cx + bulge, bodyBottom - 5f, cx + bodyW * 0.3f, bodyBottom)
        close()
    }
}

/**
 * Draws per-cannon decorations (rivets, crown, facet lines, etc.)
 */
private fun DrawScope.drawCannonDecorations(
    cannonType: CannonType,
    cx: Float, bodyBottom: Float, bodyTop: Float,
    bodyW: Float, topW: Float,
    accentColor: Color, darkColor: Color
) {
    when (cannonType) {
        CannonType.BRONZE -> {
            // Rivet dots
            val rivetColor = Color(0xFFAA8844)
            val rivetR = 3f
            val midY = (bodyBottom + bodyTop) / 2f
            for (dx in listOf(-bodyW * 0.4f, bodyW * 0.4f)) {
                for (dy in listOf(bodyBottom - 10f, midY, bodyTop + 10f)) {
                    drawCircle(Color(0xFF444444), rivetR + 1f, Offset(cx + dx, dy))
                    drawCircle(rivetColor, rivetR, Offset(cx + dx, dy))
                }
            }
        }
        CannonType.GOLD -> {
            // Crown emblem at center
            val crownY = (bodyBottom + bodyTop) / 2f - 4f
            val crownW = 12f
            val crownH = 8f
            val crownPath = Path().apply {
                moveTo(cx - crownW, crownY + crownH)
                lineTo(cx - crownW, crownY)
                lineTo(cx - crownW * 0.5f, crownY + crownH * 0.4f)
                lineTo(cx, crownY - crownH * 0.3f)
                lineTo(cx + crownW * 0.5f, crownY + crownH * 0.4f)
                lineTo(cx + crownW, crownY)
                lineTo(cx + crownW, crownY + crownH)
                close()
            }
            drawPath(crownPath, Color(0xFFFFD700))
            drawPath(crownPath, Color(0x44FFFFFF))
        }
        CannonType.DIAMOND -> {
            // Facet lines
            val bodyH = bodyBottom - bodyTop
            val facetColor = Color.White.copy(alpha = 0.15f)
            // Diagonal facet lines
            drawLine(facetColor, Offset(cx, bodyTop), Offset(cx + bodyW * 0.45f, bodyBottom - bodyH * 0.3f), strokeWidth = 1f)
            drawLine(facetColor, Offset(cx, bodyTop), Offset(cx - bodyW * 0.45f, bodyBottom - bodyH * 0.3f), strokeWidth = 1f)
            drawLine(facetColor, Offset(cx, bodyBottom), Offset(cx + bodyW * 0.4f, bodyTop + bodyH * 0.3f), strokeWidth = 1f)
            drawLine(facetColor, Offset(cx, bodyBottom), Offset(cx - bodyW * 0.4f, bodyTop + bodyH * 0.3f), strokeWidth = 1f)
            // Horizontal center line
            val midY = (bodyBottom + bodyTop) / 2f
            drawLine(facetColor, Offset(cx - bodyW * 0.5f, midY), Offset(cx + bodyW * 0.5f, midY), strokeWidth = 1f)
        }
        CannonType.PLATINUM -> {
            // Chrome horizontal lines
            val lineColor = Color.White.copy(alpha = 0.2f)
            val bodyH = bodyBottom - bodyTop
            for (i in 1..3) {
                val ly = bodyTop + bodyH * (i / 4f)
                drawLine(lineColor, Offset(cx - bodyW * 0.4f, ly), Offset(cx + bodyW * 0.4f, ly), strokeWidth = 1.5f)
            }
        }
        CannonType.OBSIDIAN -> {
            // Purple crystal veins
            val veinColor = Color(0x448844FF)
            val midY = (bodyBottom + bodyTop) / 2f
            drawLine(veinColor, Offset(cx - bodyW * 0.1f, bodyTop + 5f), Offset(cx - bodyW * 0.35f, midY), strokeWidth = 1.5f)
            drawLine(veinColor, Offset(cx + bodyW * 0.15f, bodyTop + 5f), Offset(cx + bodyW * 0.3f, midY + 10f), strokeWidth = 1.5f)
            drawLine(veinColor, Offset(cx, midY - 5f), Offset(cx - bodyW * 0.2f, bodyBottom - 10f), strokeWidth = 1.5f)
        }
        CannonType.PHOENIX -> {
            // Inner flame glow
            val flameColor = Color(0x33FFAB00)
            val midY = (bodyBottom + bodyTop) / 2f
            drawCircle(flameColor, bodyW * 0.25f, Offset(cx, midY))
            drawCircle(Color(0x22FF6F00), bodyW * 0.15f, Offset(cx, midY - 5f))
        }
        CannonType.COSMIC -> {
            // Star sparkles
            val starColor = Color(0x557C4DFF)
            val midY = (bodyBottom + bodyTop) / 2f
            drawCircle(starColor, 3f, Offset(cx - bodyW * 0.2f, midY - 8f))
            drawCircle(starColor, 2f, Offset(cx + bodyW * 0.15f, midY + 5f))
            drawCircle(starColor, 2.5f, Offset(cx + bodyW * 0.25f, midY - 15f))
            drawCircle(Color(0x337C4DFF), bodyW * 0.3f, Offset(cx, midY))
        }
        else -> { /* no extra decorations */ }
    }
}

private fun DrawScope.drawCannon(engine: GameEngine, phase: Float, cannonType: CannonType, theme: GameThemeColors) {
    val cx = engine.cannonX
    val cy = engine.cannonY
    val wr = engine.wheelRadius
    val bodyW = engine.cannonBaseWidth
    val bodyH = engine.cannonBaseHeight
    val topW = engine.cannonTopWidth
    val barrelW = engine.cannonBarrelWidth
    val barrelH = engine.cannonBarrelHeight
    val ws = engine.wheelSpacing

    // Cannon colors from selected type
    val primaryColor = cannonType.primary
    val accentColor = cannonType.accent
    val darkColor = cannonType.dark
    val glowColor = cannonType.glow

    // Shield glow
    if (engine.hasShield) {
        val shieldAlpha = 0.15f + sin(phase * 4f) * 0.08f
        drawCircle(Color(0xFF2ECC71).copy(alpha = shieldAlpha), bodyW * 1.3f, Offset(cx, cy - bodyH / 2))
        drawCircle(Color(0xFF2ECC71).copy(alpha = shieldAlpha * 0.3f), bodyW * 1.8f, Offset(cx, cy - bodyH / 2))
    }

    // Magnet glow
    if (engine.activePowerUp == PowerUpType.MAGNET) {
        val magAlpha = 0.12f + sin(phase * 5f) * 0.06f
        drawCircle(Color(0xFFFF69B4).copy(alpha = magAlpha), bodyW * 1.5f, Offset(cx, cy - bodyH / 2))
        drawCircle(Color(0xFFFF69B4).copy(alpha = magAlpha * 0.3f), bodyW * 2.2f, Offset(cx, cy - bodyH / 2))
    }

    // Mega Blast glow
    if (engine.activePowerUp == PowerUpType.MEGA_BLAST) {
        val megaAlpha = 0.18f + sin(phase * 6f) * 0.08f
        drawCircle(Color(0xFFFF6F00).copy(alpha = megaAlpha), bodyW * 1.4f, Offset(cx, cy - bodyH / 2))
    }

    // ===== WHEELS =====
    val wheelY = cy + wr * 0.2f
    for (wx in listOf(cx - ws, cx + ws)) {
        drawCircle(theme.wheelOuterRing, wr + 3f, Offset(wx, wheelY))
        drawCircle(theme.wheelMain, wr, Offset(wx, wheelY))
        drawCircle(theme.wheelInner, wr * 0.8f, Offset(wx, wheelY))
        drawCircle(theme.wheelMain, wr * 0.65f, Offset(wx, wheelY))

        for (s in 0 until 6) {
            val angle = (phase * 2f) + s * (PI.toFloat() / 3f)
            val sx = wx + cos(angle) * wr * 0.6f
            val sy = wheelY + sin(angle) * wr * 0.6f
            drawLine(theme.wheelSpoke, Offset(wx, wheelY), Offset(sx, sy), strokeWidth = 2.5f)
        }

        drawCircle(darkColor, wr * 0.22f, Offset(wx, wheelY))
        drawCircle(accentColor, wr * 0.14f, Offset(wx, wheelY))
    }

    // Axle bar
    drawRoundRect(
        color = theme.axleColor,
        topLeft = Offset(cx - ws, wheelY - 3f),
        size = Size(ws * 2f, 6f),
        cornerRadius = CornerRadius(3f)
    )

    // ===== BODY (unique per cannon type) =====
    val recoil = engine.recoilOffset
    val bodyBottom = cy + recoil
    val bodyTop = cy - bodyH + recoil

    // Body shadow
    val bodyShadowPath = Path().apply {
        moveTo(cx - bodyW / 2 - 2f, bodyBottom + 3f)
        lineTo(cx + bodyW / 2 + 2f, bodyBottom + 3f)
        lineTo(cx + topW / 2 + 2f, bodyTop + 3f)
        lineTo(cx - topW / 2 - 2f, bodyTop + 3f)
        close()
    }
    drawPath(bodyShadowPath, Color(0x33000000))

    // Main body — unique shape per cannon type
    val bodyPath = createCannonBodyPath(cannonType, cx, bodyBottom, bodyTop, bodyW, topW)
    drawPath(
        bodyPath,
        brush = Brush.verticalGradient(
            colors = listOf(accentColor, primaryColor, darkColor),
            startY = bodyTop,
            endY = bodyBottom
        )
    )

    // Body left highlight
    val hlPath = Path().apply {
        moveTo(cx - bodyW / 2, bodyBottom)
        lineTo(cx - bodyW * 0.1f, bodyBottom)
        lineTo(cx - topW * 0.1f, bodyTop)
        lineTo(cx - topW / 2, bodyTop)
        close()
    }
    drawPath(hlPath, Color.White.copy(alpha = 0.08f))

    // Body right shadow
    val shPath = Path().apply {
        moveTo(cx + bodyW * 0.1f, bodyBottom)
        lineTo(cx + bodyW / 2, bodyBottom)
        lineTo(cx + topW / 2, bodyTop)
        lineTo(cx + topW * 0.1f, bodyTop)
        close()
    }
    drawPath(shPath, Color.Black.copy(alpha = 0.1f))

    // Horizontal detail bands
    for (i in 1..3) {
        val bandY = bodyBottom - (bodyH * i / 4f)
        val frac = i / 4f
        val bw = bodyW / 2 * (1f - frac) + topW / 2 * frac
        drawLine(
            accentColor.copy(alpha = 0.4f),
            Offset(cx - bw + 3f, bandY),
            Offset(cx + bw - 3f, bandY),
            strokeWidth = 1.5f
        )
    }

    // Per-cannon decorations
    drawCannonDecorations(cannonType, cx, bodyBottom, bodyTop, bodyW, topW, accentColor, darkColor)

    // ===== BARREL HEAD =====
    // Customize barrel per cannon type
    val barrelMult = when (cannonType) {
        CannonType.SAPPHIRE -> 1.4f   // longer barrel
        CannonType.RUBY -> 1.15f       // slightly wider
        CannonType.BRONZE -> 1.1f      // slightly wider
        CannonType.PHOENIX -> 1.25f
        CannonType.COSMIC -> 1.3f
        CannonType.PLATINUM -> 1.15f
        CannonType.OBSIDIAN -> 1.2f
        else -> 1.0f
    }
    val barrelWidthMult = when (cannonType) {
        CannonType.SAPPHIRE -> 0.8f    // narrower barrel
        CannonType.RUBY -> 1.2f        // wider barrel
        CannonType.BRONZE -> 1.15f     // wider barrel
        CannonType.PHOENIX -> 1.1f
        CannonType.COSMIC -> 0.85f
        CannonType.PLATINUM -> 1.0f
        CannonType.OBSIDIAN -> 1.15f
        else -> 1.0f
    }

    val actBarrelH = barrelH * barrelMult
    val actBarrelW = barrelW * barrelWidthMult
    val muzzleTop = bodyTop - actBarrelH
    val muzzleW = actBarrelW * 1.8f

    // Barrel neck
    drawRoundRect(
        brush = Brush.horizontalGradient(listOf(darkColor, primaryColor, darkColor)),
        topLeft = Offset(cx - actBarrelW * 0.45f, bodyTop - actBarrelH * 0.6f),
        size = Size(actBarrelW * 0.9f, actBarrelH * 0.7f),
        cornerRadius = CornerRadius(3f)
    )

    // Muzzle flare
    drawRoundRect(
        brush = Brush.verticalGradient(listOf(accentColor, primaryColor, darkColor)),
        topLeft = Offset(cx - muzzleW / 2, muzzleTop),
        size = Size(muzzleW, actBarrelH * 0.55f),
        cornerRadius = CornerRadius(5f)
    )

    // Muzzle ring highlight
    drawRoundRect(
        color = accentColor.copy(alpha = 0.5f),
        topLeft = Offset(cx - muzzleW / 2 + 2f, muzzleTop + 2f),
        size = Size(muzzleW - 4f, actBarrelH * 0.2f),
        cornerRadius = CornerRadius(4f)
    )

    // ===== MUZZLE FLASH =====
    val flashAlpha = (sin(phase * 22f) * 0.35f + 0.3f).coerceIn(0f, 0.65f)
    drawCircle(glowColor.copy(alpha = flashAlpha * 0.3f), muzzleW * 0.9f, Offset(cx, muzzleTop))
    drawCircle(glowColor.copy(alpha = flashAlpha * 0.6f), muzzleW * 0.45f, Offset(cx, muzzleTop))
    drawCircle(glowColor.copy(alpha = flashAlpha), 8f, Offset(cx, muzzleTop))
}

// Creates a regular polygon Path
private fun polygonPath(cx: Float, cy: Float, radius: Float, sides: Int, rotationRad: Float = (-PI / 2).toFloat()): Path {
    val path = Path()
    for (i in 0 until sides) {
        val angle = rotationRad + (2.0 * PI * i / sides).toFloat()
        val px = cx + radius * cos(angle)
        val py = cy + radius * sin(angle)
        if (i == 0) path.moveTo(px, py) else path.lineTo(px, py)
    }
    path.close()
    return path
}

private fun DrawScope.drawBalls(engine: GameEngine, textPaint: Paint, theme: GameThemeColors) {
    for (ball in engine.balls) {
        // Tetris block: render as rounded rectangle
        if (ball.blockWidth > 0f) {
            drawTetrisBlock(ball, textPaint, theme)
            continue
        }

        val cx = ball.x
        val cy = ball.y
        val r = ball.radius
        val sides = ball.sides
        val rot = (-PI / 2).toFloat()

        // Golden aura (pulsing gold glow)
        if (ball.isGolden) {
            val goldPulse = (0.2f + 0.1f * sin(engine.gameTime * 4f)).coerceIn(0f, 0.35f)
            drawCircle(Color(0xFFFFD700).copy(alpha = goldPulse), r * 1.5f, Offset(cx, cy))
            drawCircle(Color(0xFFFFC107).copy(alpha = goldPulse * 0.4f), r * 1.9f, Offset(cx, cy))
        }

        // Boss glow aura
        if (engine.levelConfig.isBoss && ball.radius >= 80f) {
            val pulseAlpha = (0.15f + 0.08f * sin(engine.gameTime * 3f)).coerceIn(0f, 0.3f)
            drawCircle(Color(0xFFFF4444).copy(alpha = pulseAlpha), r * 1.6f, Offset(cx, cy))
            drawCircle(Color(0xFFFF0000).copy(alpha = pulseAlpha * 0.5f), r * 2.0f, Offset(cx, cy))
        }

        // Apply theme tint to ball colors (skip golden/armored - gameplay-meaningful)
        val baseColor = if (ball.isGolden || ball.armorHp > 0)
            ball.color
        else
            ball.color.applyTint(theme.ballTint, theme.ballTintStrength)
        val darkColor = Color(
            red = (baseColor.red * 0.35f).coerceIn(0f, 1f),
            green = (baseColor.green * 0.35f).coerceIn(0f, 1f),
            blue = (baseColor.blue * 0.35f).coerceIn(0f, 1f)
        )
        val lightColor = Color(
            red = (baseColor.red * 1.25f).coerceAtMost(1f),
            green = (baseColor.green * 1.25f).coerceAtMost(1f),
            blue = (baseColor.blue * 1.25f).coerceAtMost(1f)
        )

        val depthOffset = r * 0.14f

        // 1. Drop shadow
        val shadowPath = polygonPath(cx + 2f, cy + depthOffset + 4f, r * 1.03f, sides, rot)
        drawPath(shadowPath, Color(0x28000000))

        // 2. 3D depth extrusion
        val depthPath = polygonPath(cx, cy + depthOffset, r * 1.01f, sides, rot)
        drawPath(depthPath, darkColor)

        // 3. Main face gradient
        val mainPath = polygonPath(cx, cy, r, sides, rot)
        drawPath(
            mainPath,
            brush = Brush.verticalGradient(
                colors = listOf(lightColor, baseColor, baseColor, darkColor.copy(alpha = 0.6f)),
                startY = cy - r,
                endY = cy + r
            )
        )

        // 4. Top highlight
        val hlPath = polygonPath(cx - r * 0.04f, cy - r * 0.14f, r * 0.65f, sides, rot)
        drawPath(hlPath, Color.White.copy(alpha = 0.13f))

        // 5. Edge outline
        val outlinePath = polygonPath(cx, cy, r + 1.5f, sides, rot)
        drawPath(outlinePath, darkColor.copy(alpha = 0.35f))
        drawPath(mainPath, Brush.verticalGradient(
            colors = listOf(lightColor, baseColor, baseColor, darkColor.copy(alpha = 0.6f)),
            startY = cy - r, endY = cy + r
        ))

        // 6. Hit flash
        if (ball.hitFlash > 0f) {
            drawPath(mainPath, Color.White.copy(alpha = ball.hitFlash.coerceIn(0f, 0.55f)))
        }

        // 6a. Freeze tint overlay
        if (engine.activePowerUp == PowerUpType.FREEZE) {
            drawPath(mainPath, Color(0xFF00BCD4).copy(alpha = 0.3f))
        }

        // 6b. Armor ring (hexagonal shield outline)
        if (ball.armorHp > 0) {
            val armorPath = polygonPath(cx, cy, r + 5f, 6, rot)
            drawPath(armorPath, Color(0xFF90A4AE).copy(alpha = 0.7f))
            val innerArmorPath = polygonPath(cx, cy, r + 3f, 6, rot)
            drawPath(innerArmorPath, Color(0xFFB0BEC5).copy(alpha = 0.35f))
        }

        // 7. HP text with drop shadow
        val fontSize = r * 0.6f
        textPaint.textSize = fontSize
        textPaint.typeface = Typeface.DEFAULT_BOLD

        textPaint.color = android.graphics.Color.argb(150, 0, 0, 0)
        drawContext.canvas.nativeCanvas.drawText(
            "${ball.hp}", cx + 2.5f, cy + fontSize * 0.35f + 3f, textPaint
        )
        textPaint.color = android.graphics.Color.WHITE
        drawContext.canvas.nativeCanvas.drawText(
            "${ball.hp}", cx, cy + fontSize * 0.35f, textPaint
        )

        // Armor HP indicator below main HP
        if (ball.armorHp > 0) {
            val armorFontSize = r * 0.35f
            textPaint.textSize = armorFontSize
            textPaint.color = android.graphics.Color.argb(200, 176, 190, 197) // steel gray
            drawContext.canvas.nativeCanvas.drawText(
                "A:${ball.armorHp}", cx, cy + fontSize * 0.35f + armorFontSize + 4f, textPaint
            )
        }
    }
}

private fun DrawScope.drawBullets(engine: GameEngine, theme: GameThemeColors) {
    val ct = engine.cannonType
    val isMega = engine.activePowerUp == PowerUpType.MEGA_BLAST
    for (bullet in engine.bullets) {
        if (bullet.isCritical) {
            // Critical bullet: larger, red-white glow with trail
            val cr = if (isMega) 1.5f else 1f
            drawCircle(theme.bulletCritGlow, GameEngine.BULLET_RADIUS * 4f * cr, Offset(bullet.x, bullet.y))
            drawCircle(theme.bulletCritBody, GameEngine.BULLET_RADIUS * 1.4f * cr, Offset(bullet.x, bullet.y))
            drawCircle(Color(0xFFFFFFFF), GameEngine.BULLET_RADIUS * 0.6f * cr, Offset(bullet.x, bullet.y))
            // Trail
            drawLine(theme.bulletCritTrail, Offset(bullet.x, bullet.y), Offset(bullet.x, bullet.y + 22f * cr), strokeWidth = 4f * cr)
        } else if (isMega) {
            // Mega Blast: big fiery bullets
            drawCircle(theme.bulletMegaGlow, GameEngine.BULLET_RADIUS * 5f, Offset(bullet.x, bullet.y))
            drawCircle(theme.bulletMegaBody, GameEngine.BULLET_RADIUS * 1.8f, Offset(bullet.x, bullet.y))
            drawCircle(theme.bulletMegaCore, GameEngine.BULLET_RADIUS * 0.7f, Offset(bullet.x, bullet.y))
            drawLine(theme.bulletMegaTrail, Offset(bullet.x, bullet.y), Offset(bullet.x, bullet.y + 24f), strokeWidth = 5f)
        } else when {
            ct.hasPiercing -> {
                // Sapphire: blue piercing trail (cannon-specific, not themed)
                drawCircle(Color(0x3344AAFF), GameEngine.BULLET_RADIUS * 3f, Offset(bullet.x, bullet.y))
                drawCircle(Color(0xFF5DADE2), GameEngine.BULLET_RADIUS, Offset(bullet.x, bullet.y))
                drawCircle(Color(0xFFAADDFF), GameEngine.BULLET_RADIUS * 0.45f, Offset(bullet.x, bullet.y))
                drawLine(Color(0x4444AAFF), Offset(bullet.x, bullet.y), Offset(bullet.x, bullet.y + 18f), strokeWidth = 3f)
            }
            ct.hasExplosive -> {
                // Ruby: orange explosive glow (cannon-specific, not themed)
                drawCircle(Color(0x44FF4400), GameEngine.BULLET_RADIUS * 3f, Offset(bullet.x, bullet.y))
                drawCircle(Color(0xFFFF6600), GameEngine.BULLET_RADIUS * 1.1f, Offset(bullet.x, bullet.y))
                drawCircle(Color(0xFFFFAA44), GameEngine.BULLET_RADIUS * 0.5f, Offset(bullet.x, bullet.y))
            }
            else -> {
                val glowColor = ct.glow.copy(alpha = 0.15f)
                val bodyColor = ct.accent
                val coreColor = Color.White
                drawCircle(glowColor, GameEngine.BULLET_RADIUS * 2.5f, Offset(bullet.x, bullet.y))
                drawCircle(bodyColor, GameEngine.BULLET_RADIUS, Offset(bullet.x, bullet.y))
                drawCircle(coreColor, GameEngine.BULLET_RADIUS * 0.45f, Offset(bullet.x, bullet.y))
            }
        }
    }
}

private fun DrawScope.drawCoins(engine: GameEngine, coinBitmap: ImageBitmap, themeColors: GameThemeColors) {
    val coinDrawSize = (GameEngine.COIN_RADIUS * 3.2f).toInt()
    for (coin in engine.coins) {
        val alpha = if (coin.life < 3f) (coin.life / 3f).coerceIn(0f, 1f) else 1f
        // Glow behind coin
        drawCircle(themeColors.coinGlow.copy(alpha = alpha * 0.2f), coinDrawSize * 0.7f, Offset(coin.x, coin.y))
        // Coin drawable
        drawImage(
            image = coinBitmap,
            dstOffset = IntOffset((coin.x - coinDrawSize / 2).toInt(), (coin.y - coinDrawSize / 2).toInt()),
            dstSize = IntSize(coinDrawSize, coinDrawSize),
            alpha = alpha
        )
    }
}

private fun DrawScope.drawPowerUps(engine: GameEngine, phase: Float) {
    for (pu in engine.powerUps) {
        val pulseR = GameEngine.POWERUP_RADIUS + sin(phase * 5f + pu.rotation) * 3f
        drawCircle(pu.type.color.copy(alpha = 0.25f), pulseR * 2.2f, Offset(pu.x, pu.y))
        drawCircle(pu.type.color, pulseR, Offset(pu.x, pu.y))
        drawCircle(Color.White.copy(alpha = 0.35f), pulseR * 0.55f, Offset(pu.x - 2f, pu.y - 2f))
        val paint = Paint().apply {
            color = android.graphics.Color.WHITE
            textSize = pulseR * 0.9f
            textAlign = Paint.Align.CENTER
            typeface = Typeface.DEFAULT_BOLD
            isAntiAlias = true
        }
        drawContext.canvas.nativeCanvas.drawText(
            pu.type.symbol, pu.x, pu.y + paint.textSize * 0.35f, paint
        )
    }
}

private fun DrawScope.drawParticles(engine: GameEngine) {
    for (p in engine.particles) {
        val alpha = (p.life / p.maxLife).coerceIn(0f, 1f)
        val r = p.radius * alpha
        if (r > 0.5f) {
            drawCircle(p.color.copy(alpha = alpha), r, Offset(p.x, p.y))
        }
    }
}

private fun DrawScope.drawTetrisBlock(ball: Ball, textPaint: Paint, theme: GameThemeColors) {
    val cx = ball.x
    val cy = ball.y
    val halfW = ball.blockWidth / 2f
    val halfH = ball.radius
    val cr = if (ball.tetrisRow == -99) 14f else 6f

    // Boss Spawner: pulsing red glow aura
    if (ball.tetrisRow == -99) {
        val glowAlpha = (0.12f + 0.08f * kotlin.math.sin(System.currentTimeMillis() / 300.0).toFloat()).coerceIn(0f, 0.25f)
        drawRoundRect(
            color = Color(0xFFFF0000).copy(alpha = glowAlpha),
            topLeft = Offset(cx - halfW - 8f, cy - halfH - 8f),
            size = Size(ball.blockWidth + 16f, halfH * 2f + 16f),
            cornerRadius = CornerRadius(cr + 6f)
        )
    }

    val baseColor = ball.color.applyTint(theme.ballTint, theme.ballTintStrength)
    val darkColor = Color(
        red = (baseColor.red * 0.4f).coerceIn(0f, 1f),
        green = (baseColor.green * 0.4f).coerceIn(0f, 1f),
        blue = (baseColor.blue * 0.4f).coerceIn(0f, 1f)
    )
    val lightColor = Color(
        red = (baseColor.red * 1.3f).coerceAtMost(1f),
        green = (baseColor.green * 1.3f).coerceAtMost(1f),
        blue = (baseColor.blue * 1.3f).coerceAtMost(1f)
    )

    val left = cx - halfW
    val top = cy - halfH
    val blockSize = Size(ball.blockWidth, halfH * 2f)

    // 1. Drop shadow
    drawRoundRect(
        color = Color(0x28000000),
        topLeft = Offset(left + 2f, top + 4f),
        size = blockSize,
        cornerRadius = CornerRadius(cr)
    )

    // 2. 3D depth (bottom edge)
    drawRoundRect(
        color = darkColor,
        topLeft = Offset(left, top + 4f),
        size = blockSize,
        cornerRadius = CornerRadius(cr)
    )

    // 3. Main face gradient
    drawRoundRect(
        brush = Brush.verticalGradient(
            colors = listOf(lightColor, baseColor, baseColor, darkColor.copy(alpha = 0.6f)),
            startY = top,
            endY = top + halfH * 2f
        ),
        topLeft = Offset(left, top),
        size = blockSize,
        cornerRadius = CornerRadius(cr)
    )

    // 4. Top highlight bevel
    drawRoundRect(
        color = Color.White.copy(alpha = 0.15f),
        topLeft = Offset(left + 3f, top + 2f),
        size = Size(ball.blockWidth - 6f, halfH * 0.6f),
        cornerRadius = CornerRadius(cr - 1f)
    )

    // 5. Grid lines (Tetris-style internal dividers)
    val gridStep = halfH * 2f
    var gridX = left + gridStep
    while (gridX < left + ball.blockWidth - 2f) {
        drawLine(
            color = darkColor.copy(alpha = 0.3f),
            start = Offset(gridX, top + 2f),
            end = Offset(gridX, top + halfH * 2f - 2f),
            strokeWidth = 1.5f
        )
        gridX += gridStep
    }

    // 6. Outline
    drawRoundRect(
        color = darkColor.copy(alpha = 0.5f),
        topLeft = Offset(left - 1f, top - 1f),
        size = Size(ball.blockWidth + 2f, halfH * 2f + 2f),
        cornerRadius = CornerRadius(cr + 1f),
        style = Stroke(width = 2f)
    )

    // 7. Hit flash
    if (ball.hitFlash > 0f) {
        drawRoundRect(
            color = Color.White.copy(alpha = ball.hitFlash.coerceIn(0f, 0.55f)),
            topLeft = Offset(left, top),
            size = blockSize,
            cornerRadius = CornerRadius(cr)
        )
    }

    // 8. HP text (or "BOSS" label for boss spawner)
    if (ball.tetrisRow == -99) {
        // Boss Spawner: show "BOSS" label + HP below
        val bossLabelSize = halfH * 0.65f
        textPaint.textSize = bossLabelSize
        textPaint.typeface = android.graphics.Typeface.DEFAULT_BOLD
        textPaint.letterSpacing = 0.15f
        textPaint.color = android.graphics.Color.argb(150, 0, 0, 0)
        drawContext.canvas.nativeCanvas.drawText("BOSS", cx + 2.5f, cy - halfH * 0.05f + 3f, textPaint)
        textPaint.color = android.graphics.Color.WHITE
        drawContext.canvas.nativeCanvas.drawText("BOSS", cx, cy - halfH * 0.05f, textPaint)
        // HP below BOSS text
        val hpSize = halfH * 0.45f
        textPaint.textSize = hpSize
        textPaint.letterSpacing = 0f
        textPaint.color = android.graphics.Color.argb(180, 255, 200, 200)
        drawContext.canvas.nativeCanvas.drawText("HP: ${ball.hp}", cx, cy + halfH * 0.55f, textPaint)
    } else {
        val fontSize = halfH * 0.7f
        textPaint.textSize = fontSize
        textPaint.typeface = android.graphics.Typeface.DEFAULT_BOLD
        textPaint.color = android.graphics.Color.argb(150, 0, 0, 0)
        drawContext.canvas.nativeCanvas.drawText("${ball.hp}", cx + 2.5f, cy + fontSize * 0.35f + 3f, textPaint)
        textPaint.color = android.graphics.Color.WHITE
        drawContext.canvas.nativeCanvas.drawText("${ball.hp}", cx, cy + fontSize * 0.35f, textPaint)
    }
}

private fun DrawScope.drawFloatingTexts(engine: GameEngine, paint: Paint) {
    for (ft in engine.floatingTexts) {
        val alpha = (ft.life / ft.maxLife).coerceIn(0f, 1f)
        paint.textSize = ft.fontSize
        paint.color = android.graphics.Color.argb(
            (alpha * 255).toInt(),
            (ft.color.red * 255).toInt(),
            (ft.color.green * 255).toInt(),
            (ft.color.blue * 255).toInt()
        )
        drawContext.canvas.nativeCanvas.drawText(ft.text, ft.x, ft.y, paint)
    }
}
