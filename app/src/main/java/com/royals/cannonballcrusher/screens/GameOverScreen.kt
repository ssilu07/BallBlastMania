package com.royals.cannonballcrusher.screens

import androidx.compose.animation.core.*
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
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.royals.cannonballcrusher.game.GameStats
import com.royals.cannonballcrusher.game.Levels
import com.royals.cannonballcrusher.ui.theme.LocalGameTheme

@Composable
fun GameOverScreen(
    score: Int,
    level: Int,
    coinsEarned: Int = 0,
    stats: GameStats = GameStats(),
    onWatchAdForExtraCoins: ((onRewarded: () -> Unit) -> Unit)? = null,
    onRetry: () -> Unit,
    onMenu: () -> Unit
) {
    val themeColors = LocalGameTheme.current
    val difficulty = Levels.getDifficulty(level)

    val enterAnim = remember { Animatable(0f) }
    LaunchedEffect(Unit) {
        enterAnim.animateTo(1f, tween(600, easing = FastOutSlowInEasing))
    }

    val transition = rememberInfiniteTransition(label = "go")
    val pulse by transition.animateFloat(
        0.95f, 1.05f,
        infiniteRepeatable(tween(800), RepeatMode.Reverse),
        label = "pulse"
    )

    // Animate score counting
    var displayScore by remember { mutableIntStateOf(0) }
    LaunchedEffect(score) {
        val steps = 40
        for (i in 1..steps) {
            displayScore = (score * i) / steps
            kotlinx.coroutines.delay(15)
        }
        displayScore = score
    }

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

        Column(
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.spacedBy(12.dp),
            modifier = Modifier
                .fillMaxSize()
                .statusBarsPadding()
                .navigationBarsPadding()
                .verticalScroll(rememberScrollState())
                .padding(vertical = 24.dp)
                .scale(enterAnim.value)
        ) {
            Text(
                text = "GAME OVER",
                fontSize = 42.sp,
                fontWeight = FontWeight.ExtraBold,
                color = Color(0xFFE74C3C),
                letterSpacing = 4.sp,
                textAlign = TextAlign.Center,
                modifier = Modifier.scale(pulse)
            )

            Spacer(Modifier.height(4.dp))

            Text(
                text = "Level $level \u2022 ${difficulty.label}",
                fontSize = 16.sp,
                fontWeight = FontWeight.Medium,
                color = themeColors.hudTextAccent
            )

            Spacer(Modifier.height(16.dp))

            // Score card
            Column(
                modifier = Modifier
                    .background(themeColors.hudPanelBg, RoundedCornerShape(18.dp))
                    .padding(horizontal = 56.dp, vertical = 28.dp),
                horizontalAlignment = Alignment.CenterHorizontally
            ) {
                Text("SCORE", fontSize = 13.sp, fontWeight = FontWeight.Bold, color = themeColors.hudTextMuted, letterSpacing = 3.sp)
                Spacer(Modifier.height(4.dp))
                Text(
                    "$displayScore",
                    fontSize = 52.sp, fontWeight = FontWeight.ExtraBold, color = themeColors.hudTextPrimary
                )
            }

            // Coins earned (half on game over)
            var bonusClaimed by remember { mutableStateOf(false) }
            var displayCoins by remember { mutableIntStateOf(coinsEarned) }

            if (displayCoins > 0) {
                Row(
                    verticalAlignment = Alignment.CenterVertically,
                    modifier = Modifier
                        .background(themeColors.hudPanelDark, RoundedCornerShape(12.dp))
                        .padding(horizontal = 16.dp, vertical = 8.dp)
                ) {
                    Text("\uD83E\uDE99", fontSize = 14.sp)
                    Spacer(Modifier.width(6.dp))
                    Text(
                        "+$displayCoins coins saved",
                        fontSize = 15.sp,
                        fontWeight = FontWeight.Bold,
                        color = Color(0xFFFFD700)
                    )
                }
            }

            // Watch Ad for extra coins
            if (coinsEarned > 0 && !bonusClaimed) {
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
                            if (onWatchAdForExtraCoins != null) {
                                onWatchAdForExtraCoins {
                                    displayCoins = coinsEarned * 2
                                    bonusClaimed = true
                                }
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
            } else if (bonusClaimed) {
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

            // Stats breakdown
            Column(
                modifier = Modifier
                    .fillMaxWidth(0.75f)
                    .background(themeColors.hudPanelBg, RoundedCornerShape(14.dp))
                    .padding(14.dp),
                verticalArrangement = Arrangement.spacedBy(6.dp)
            ) {
                Text("STATS", fontSize = 11.sp, fontWeight = FontWeight.Bold, color = themeColors.hudTextMuted, letterSpacing = 2.sp)
                StatsRow("Time", stats.timeFormatted)
                StatsRow("Destroyed", "${stats.ballsDestroyed} balls")
                StatsRow("Max Combo", "x${stats.maxCombo}")
                StatsRow("Accuracy", "${stats.accuracy}%")
                StatsRow("Shots Fired", "${stats.bulletsFired}")
            }

            Spacer(Modifier.height(20.dp))

            // Retry
            Box(
                modifier = Modifier
                    .width(220.dp).height(54.dp)
                    .clip(RoundedCornerShape(14.dp))
                    .background(Brush.horizontalGradient(listOf(Color(0xFFFF6B35), Color(0xFFFF8F5E))))
                    .clickable(onClick = onRetry),
                contentAlignment = Alignment.Center
            ) {
                Text("RETRY", fontSize = 20.sp, fontWeight = FontWeight.Bold, color = Color.White, letterSpacing = 3.sp)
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
        }
    }
}

@Composable
private fun StatsRow(label: String, value: String) {
    val themeColors = LocalGameTheme.current
    Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.SpaceBetween
    ) {
        Text(label, fontSize = 13.sp, fontWeight = FontWeight.Medium, color = themeColors.hudTextAccent)
        Text(value, fontSize = 13.sp, fontWeight = FontWeight.Bold, color = themeColors.hudTextPrimary)
    }
}
