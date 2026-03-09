package com.royals.cannonballcrusher.screens

import androidx.compose.animation.core.*
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.scale
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.royals.cannonballcrusher.game.GamePreferences
import com.royals.cannonballcrusher.game.GameStats
import com.royals.cannonballcrusher.game.Levels
import com.royals.cannonballcrusher.ui.theme.LocalGameTheme
import kotlin.math.sin
import kotlin.random.Random

@Composable
fun LevelCompleteScreen(
    score: Int,
    level: Int,
    starsEarned: Int,
    coinsEarned: Int = 0,
    stats: GameStats = GameStats(),
    gamePreferences: GamePreferences? = null,
    onWatchAdForReward: ((onRewarded: () -> Unit) -> Unit)? = null,
    onNextLevel: () -> Unit,
    onMenu: () -> Unit
) {
    val themeColors = LocalGameTheme.current
    val difficulty = Levels.getDifficulty(level)

    val enterAnim = remember { Animatable(0f) }
    LaunchedEffect(Unit) {
        enterAnim.animateTo(1f, tween(700, easing = FastOutSlowInEasing))
    }

    // Delayed star animations
    val star1 = remember { Animatable(0f) }
    val star2 = remember { Animatable(0f) }
    val star3 = remember { Animatable(0f) }
    LaunchedEffect(Unit) {
        kotlinx.coroutines.delay(400)
        star1.animateTo(1f, tween(300, easing = FastOutSlowInEasing))
        if (starsEarned >= 2) {
            kotlinx.coroutines.delay(200)
            star2.animateTo(1f, tween(300, easing = FastOutSlowInEasing))
        }
        if (starsEarned >= 3) {
            kotlinx.coroutines.delay(200)
            star3.animateTo(1f, tween(300, easing = FastOutSlowInEasing))
        }
    }

    // Score counter animation
    var displayScore by remember { mutableIntStateOf(0) }
    LaunchedEffect(score) {
        val steps = 40
        for (i in 1..steps) {
            displayScore = (score * i) / steps
            kotlinx.coroutines.delay(15)
        }
        displayScore = score
    }

    // Confetti
    val confettiParticles = remember {
        val r = Random(score)
        val colors = listOf(Color(0xFFFFD700), Color(0xFF2ECC71), Color(0xFF3498DB), Color(0xFFE74C3C), Color(0xFF9B59B6))
        List(40) {
            Triple(
                r.nextFloat(),
                r.nextFloat() * 0.3f,
                colors[it % colors.size]
            )
        }
    }

    val transition = rememberInfiniteTransition(label = "lc")
    val confettiPhase by transition.animateFloat(
        0f, 1f,
        infiniteRepeatable(tween(5000, easing = LinearEasing)),
        label = "confetti"
    )

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(
                Brush.verticalGradient(
                    colors = themeColors.bgGradient.take(3)
                )
            ),
        contentAlignment = Alignment.Center
    ) {
        AnimatedBackground()

        // Confetti overlay
        Canvas(modifier = Modifier.fillMaxSize()) {
            confettiParticles.forEachIndexed { i, (xFrac, yStart, color) ->
                val progress = (confettiPhase + yStart + i * 0.02f) % 1f
                val x = xFrac * size.width + sin(progress * 10f + i) * 30f
                val y = progress * size.height * 1.2f - size.height * 0.1f
                val alpha = if (progress < 0.1f) progress * 10f else if (progress > 0.8f) (1f - progress) * 5f else 1f
                drawCircle(color.copy(alpha = alpha.coerceIn(0f, 0.7f)), 4f + (i % 3) * 2f, Offset(x, y))
            }
        }

        Column(
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.spacedBy(10.dp),
            modifier = Modifier
                .fillMaxSize()
                .statusBarsPadding()
                .navigationBarsPadding()
                .verticalScroll(rememberScrollState())
                .padding(vertical = 16.dp)
                .scale(enterAnim.value)
        ) {
            Text(
                text = "LEVEL\nCOMPLETE!",
                fontSize = 38.sp,
                fontWeight = FontWeight.ExtraBold,
                color = Color(0xFF2ECC71),
                letterSpacing = 3.sp,
                textAlign = TextAlign.Center,
                lineHeight = 50.sp
            )

            Spacer(Modifier.height(4.dp))

            // Stars
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                val starAnims = listOf(star1, star2, star3)
                for (i in 0 until 3) {
                    val active = i < starsEarned
                    val animScale = starAnims[i].value
                    Text(
                        text = if (active) "\u2B50" else "\u2606",
                        fontSize = 38.sp,
                        modifier = Modifier.scale(if (active) animScale else 0.7f),
                        color = if (active) Color.Unspecified else themeColors.textDim
                    )
                }
            }

            Text(
                "Level $level \u2022 ${difficulty.label}",
                fontSize = 16.sp, fontWeight = FontWeight.Medium, color = themeColors.hudTextAccent
            )

            // Stars earned badge
            if (starsEarned > 0) {
                Row(
                    verticalAlignment = Alignment.CenterVertically,
                    modifier = Modifier
                        .background(themeColors.hudPanelDark, RoundedCornerShape(12.dp))
                        .padding(horizontal = 16.dp, vertical = 8.dp)
                ) {
                    Text("\u2B50", fontSize = 14.sp)
                    Spacer(Modifier.width(6.dp))
                    Text(
                        "+$starsEarned earned",
                        fontSize = 15.sp,
                        fontWeight = FontWeight.Bold,
                        color = Color(0xFFFFD700)
                    )
                }
            }

            // Coins earned badge
            var doubledCoins by remember { mutableStateOf(false) }
            var displayCoins by remember { mutableIntStateOf(coinsEarned) }

            if (coinsEarned > 0) {
                Row(
                    verticalAlignment = Alignment.CenterVertically,
                    modifier = Modifier
                        .background(themeColors.hudPanelDark, RoundedCornerShape(12.dp))
                        .padding(horizontal = 16.dp, vertical = 8.dp)
                ) {
                    Text("\uD83E\uDE99", fontSize = 14.sp)
                    Spacer(Modifier.width(6.dp))
                    Text(
                        "+$displayCoins coins",
                        fontSize = 15.sp,
                        fontWeight = FontWeight.Bold,
                        color = Color(0xFFFFD700)
                    )
                }
            }

            // Double Coins Button
            if (coinsEarned > 0 && !doubledCoins) {
                Box(
                    modifier = Modifier
                        .width(200.dp)
                        .height(44.dp)
                        .clip(RoundedCornerShape(12.dp))
                        .background(
                            Brush.horizontalGradient(
                                listOf(Color(0xFFFF8F00), Color(0xFFFFB300))
                            )
                        )
                        .clickable {
                            if (onWatchAdForReward != null) {
                                onWatchAdForReward {
                                    gamePreferences?.addCoins(coinsEarned)
                                    displayCoins = coinsEarned * 2
                                    doubledCoins = true
                                }
                            } else {
                                gamePreferences?.addCoins(coinsEarned)
                                displayCoins = coinsEarned * 2
                                doubledCoins = true
                            }
                        },
                    contentAlignment = Alignment.Center
                ) {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Text("\uD83C\uDFAC ", fontSize = 16.sp)
                        Spacer(Modifier.width(4.dp))
                        Text(
                            "AD \u2192 2x COINS",
                            fontSize = 17.sp,
                            fontWeight = FontWeight.ExtraBold,
                            color = Color.White,
                            letterSpacing = 2.sp
                        )
                    }
                }
            } else if (doubledCoins) {
                Row(
                    verticalAlignment = Alignment.CenterVertically,
                    modifier = Modifier
                        .background(themeColors.hudPanelDark, RoundedCornerShape(12.dp))
                        .padding(horizontal = 16.dp, vertical = 8.dp)
                ) {
                    Text("\u2705", fontSize = 14.sp)
                    Spacer(Modifier.width(6.dp))
                    Text(
                        "COINS DOUBLED!",
                        fontSize = 14.sp,
                        fontWeight = FontWeight.Bold,
                        color = Color(0xFF2ECC71)
                    )
                }
            }

            // Score card
            Column(
                modifier = Modifier
                    .background(themeColors.hudPanelBg, RoundedCornerShape(16.dp))
                    .padding(horizontal = 48.dp, vertical = 18.dp),
                horizontalAlignment = Alignment.CenterHorizontally
            ) {
                Text("SCORE", fontSize = 12.sp, fontWeight = FontWeight.Bold, color = themeColors.hudTextMuted, letterSpacing = 3.sp)
                Text(
                    "$displayScore",
                    fontSize = 44.sp, fontWeight = FontWeight.ExtraBold, color = Color(0xFFFFD700)
                )
            }

            Spacer(Modifier.height(6.dp))

            // Next Level
            Box(
                modifier = Modifier
                    .width(220.dp).height(54.dp)
                    .clip(RoundedCornerShape(14.dp))
                    .background(Brush.horizontalGradient(listOf(Color(0xFF27AE60), Color(0xFF2ECC71))))
                    .clickable(onClick = onNextLevel),
                contentAlignment = Alignment.Center
            ) {
                Text("NEXT LEVEL", fontSize = 19.sp, fontWeight = FontWeight.Bold, color = Color.White, letterSpacing = 2.sp)
            }

            // Menu
            Box(
                modifier = Modifier
                    .width(220.dp).height(48.dp)
                    .clip(RoundedCornerShape(14.dp))
                    .background(themeColors.hudPanelBorder)
                    .clickable(onClick = onMenu),
                contentAlignment = Alignment.Center
            ) {
                Text("MENU", fontSize = 17.sp, fontWeight = FontWeight.Bold, color = themeColors.buttonSecondaryText, letterSpacing = 2.sp)
            }

            Spacer(Modifier.height(6.dp))

            // Stats breakdown
            Column(
                modifier = Modifier
                    .fillMaxWidth(0.75f)
                    .background(themeColors.hudPanelBg, RoundedCornerShape(14.dp))
                    .padding(14.dp),
                verticalArrangement = Arrangement.spacedBy(6.dp)
            ) {
                Text("STATS", fontSize = 11.sp, fontWeight = FontWeight.Bold, color = themeColors.hudTextMuted, letterSpacing = 2.sp)
                LcStatsRow("Time", stats.timeFormatted)
                LcStatsRow("Destroyed", "${stats.ballsDestroyed} balls")
                LcStatsRow("Max Combo", "x${stats.maxCombo}")
                LcStatsRow("Accuracy", "${stats.accuracy}%")
                LcStatsRow("Shots Fired", "${stats.bulletsFired}")
            }
        }
    }
}

@Composable
private fun LcStatsRow(label: String, value: String) {
    val themeColors = LocalGameTheme.current
    Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.SpaceBetween
    ) {
        Text(label, fontSize = 13.sp, fontWeight = FontWeight.Medium, color = themeColors.hudTextAccent)
        Text(value, fontSize = 13.sp, fontWeight = FontWeight.Bold, color = themeColors.hudTextPrimary)
    }
}
