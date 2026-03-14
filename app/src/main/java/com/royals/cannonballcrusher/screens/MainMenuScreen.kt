package com.royals.cannonballcrusher.screens

import androidx.compose.animation.core.*
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.scale
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Shadow
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.royals.cannonballcrusher.BuildConfig
import com.royals.cannonballcrusher.ads.BannerAd
import com.royals.cannonballcrusher.game.GamePreferences
import com.royals.cannonballcrusher.ui.theme.LocalGameTheme
import kotlin.math.sin

@Composable
fun MainMenuScreen(
    totalStars: Int,
    currentLevel: Int,
    gamePreferences: GamePreferences? = null,
    onPlayClick: () -> Unit,
    onLevelsClick: () -> Unit = {},
    onCannonsClick: () -> Unit,
    onSettingsClick: () -> Unit
) {
    val themeColors = LocalGameTheme.current
    // Daily reward state
    var showDailyReward by remember { mutableStateOf(false) }
    var dailyRewardAmount by remember { mutableIntStateOf(0) }
    var dailyIsBonusStar by remember { mutableStateOf(false) }
    var dailyStreakDay by remember { mutableIntStateOf(0) }
    var claimedCoins by remember { mutableIntStateOf(0) }
    var showClaimed by remember { mutableStateOf(false) }
    var displayStars by remember { mutableIntStateOf(totalStars) }

    LaunchedEffect(Unit) {
        gamePreferences?.let { gp ->
            val reward = gp.getDailyRewardAmount()
            if (reward > 0) {
                dailyRewardAmount = reward
                dailyIsBonusStar = gp.isDailyBonusStarDay()
                dailyStreakDay = (gp.dailyStreak % 7) + 1
                showDailyReward = true
            }
        }
    }
    val transition = rememberInfiniteTransition(label = "menu")
    val titlePulse by transition.animateFloat(
        initialValue = 0.97f, targetValue = 1.03f,
        animationSpec = infiniteRepeatable(
            tween(1500, easing = FastOutSlowInEasing),
            RepeatMode.Reverse
        ), label = "pulse"
    )
    val glowPhase by transition.animateFloat(
        initialValue = 0f, targetValue = 6.28f,
        animationSpec = infiniteRepeatable(
            tween(3000, easing = LinearEasing)
        ), label = "glow"
    )

    // Entry animations
    val enterAnim = remember { Animatable(0f) }
    LaunchedEffect(Unit) {
        enterAnim.animateTo(1f, tween(800, easing = FastOutSlowInEasing))
    }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(
                Brush.verticalGradient(
                    colors = themeColors.bgGradient
                )
            )
    ) {
        AnimatedBackground()

        // Decorative floating balls
        Canvas(modifier = Modifier.fillMaxSize()) {
            drawMenuDecor(glowPhase)
        }

        // Stars display (top right)
        Row(
            verticalAlignment = Alignment.CenterVertically,
            modifier = Modifier
                .align(Alignment.TopEnd)
                .statusBarsPadding()
                .padding(top = 12.dp, end = 16.dp)
                .background(themeColors.hudPanelBorder, RoundedCornerShape(12.dp))
                .padding(horizontal = 12.dp, vertical = 8.dp)
        ) {
            Text("\u2B50", fontSize = 16.sp)
            Spacer(Modifier.width(6.dp))
            Text(
                "$totalStars",
                fontSize = 18.sp,
                fontWeight = FontWeight.Bold,
                color = Color(0xFFFFD700)
            )
        }

        Column(
            modifier = Modifier
                .fillMaxSize()
                .statusBarsPadding()
                .navigationBarsPadding()
                .padding(32.dp),
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.Center
        ) {
            Spacer(modifier = Modifier.weight(0.8f))

            // Title
            Column(
                horizontalAlignment = Alignment.CenterHorizontally,
                modifier = Modifier.scale(titlePulse * enterAnim.value)
            ) {
                Text(
                    text = "CANNON BALL",
                    style = TextStyle(
                        fontSize = 44.sp,
                        fontWeight = FontWeight.ExtraBold,
                        color = themeColors.hudTextPrimary,
                        letterSpacing = 2.sp,
                        shadow = Shadow(
                            color = Color(0xFFFF6B35),
                            offset = Offset(0f, 4f),
                            blurRadius = 20f
                        )
                    )
                )
                val glowAlpha = (sin(glowPhase) * 0.3f + 0.7f)
                Text(
                    text = "C R U S H E R",
                    style = TextStyle(
                        fontSize = 22.sp,
                        fontWeight = FontWeight.Bold,
                        color = Color(0xFFFF6B35).copy(alpha = glowAlpha),
                        letterSpacing = 8.sp,
                        shadow = Shadow(
                            color = Color(0xFFFF6B35).copy(alpha = glowAlpha * 0.5f),
                            offset = Offset(0f, 2f),
                            blurRadius = 16f
                        )
                    )
                )
            }

            Spacer(modifier = Modifier.height(16.dp))

            // Current level indicator
            Text(
                text = "Level $currentLevel",
                fontSize = 14.sp,
                fontWeight = FontWeight.Medium,
                color = themeColors.hudTextMuted,
                letterSpacing = 1.sp
            )

            Spacer(modifier = Modifier.height(50.dp))

            // Play button
            MenuButton(
                text = "P L A Y",
                gradient = listOf(Color(0xFFFF6B35), Color(0xFFFF8F5E)),
                textColor = Color.White,
                offsetY = ((1f - enterAnim.value) * 100).dp,
                onClick = onPlayClick
            )

            Spacer(modifier = Modifier.height(14.dp))

            // Cannons button
            MenuButton(
                text = "CANNONS",
                gradient = listOf(Color(0xFF2980B9), Color(0xFF3498DB)),
                textColor = Color.White,
                offsetY = ((1f - enterAnim.value) * 115).dp,
                onClick = onCannonsClick
            )

            Spacer(modifier = Modifier.height(14.dp))

            // Settings button
            MenuButton(
                text = "SETTINGS",
                gradient = listOf(themeColors.hudPanelBorder, themeColors.hudPanelBg),
                textColor = themeColors.buttonSecondaryText,
                offsetY = ((1f - enterAnim.value) * 145).dp,
                onClick = onSettingsClick
            )

            // Levels button - debug only
            if (BuildConfig.DEBUG) {
                Spacer(modifier = Modifier.height(14.dp))

                MenuButton(
                    text = "LEVELS",
                    gradient = listOf(Color(0xFF8E44AD), Color(0xFF9B59B6)),
                    textColor = Color.White,
                    offsetY = ((1f - enterAnim.value) * 160).dp,
                    onClick = onLevelsClick
                )
            }

            Spacer(modifier = Modifier.weight(1.2f))

            Text(
                text = "v3.0",
                fontSize = 12.sp,
                color = themeColors.textDim
            )

            Spacer(modifier = Modifier.height(8.dp))
        }

        // Banner Ad at bottom
        BannerAd(
            modifier = Modifier
                .align(Alignment.BottomCenter)
                .navigationBarsPadding()
        )

        // ============ DAILY REWARD POPUP ============
        if (showDailyReward) {
            Box(
                modifier = Modifier
                    .fillMaxSize()
                    .background(themeColors.overlayBg),
                contentAlignment = Alignment.Center
            ) {
                Column(
                    horizontalAlignment = Alignment.CenterHorizontally,
                    verticalArrangement = Arrangement.spacedBy(12.dp),
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(36.dp)
                        .background(themeColors.hudPanelBg, RoundedCornerShape(20.dp))
                        .padding(24.dp)
                ) {
                    Text(
                        "DAILY REWARD",
                        fontSize = 28.sp,
                        fontWeight = FontWeight.ExtraBold,
                        color = Color(0xFFFFD700),
                        letterSpacing = 3.sp
                    )

                    Text(
                        "Day $dailyStreakDay of 7",
                        fontSize = 14.sp,
                        fontWeight = FontWeight.Bold,
                        color = themeColors.hudTextAccent
                    )

                    // Streak dots
                    Row(
                        horizontalArrangement = Arrangement.spacedBy(6.dp)
                    ) {
                        for (i in 1..7) {
                            Box(
                                modifier = Modifier
                                    .size(if (i == dailyStreakDay) 14.dp else 10.dp)
                                    .background(
                                        when {
                                            i < dailyStreakDay -> Color(0xFF2ECC71)
                                            i == dailyStreakDay -> Color(0xFFFFD700)
                                            else -> themeColors.hudPanelBorder
                                        },
                                        RoundedCornerShape(50)
                                    )
                            )
                        }
                    }

                    Spacer(Modifier.height(8.dp))

                    if (!showClaimed) {
                        // Reward display
                        Column(
                            horizontalAlignment = Alignment.CenterHorizontally,
                            modifier = Modifier
                                .background(themeColors.hudPanelDark, RoundedCornerShape(16.dp))
                                .padding(horizontal = 32.dp, vertical = 20.dp)
                        ) {
                            Text(
                                "\uD83E\uDE99",
                                fontSize = 40.sp
                            )
                            Spacer(Modifier.height(4.dp))
                            Text(
                                "+$dailyRewardAmount",
                                fontSize = 36.sp,
                                fontWeight = FontWeight.ExtraBold,
                                color = Color(0xFFFFD700)
                            )
                            Text(
                                "COINS",
                                fontSize = 14.sp,
                                fontWeight = FontWeight.Bold,
                                color = themeColors.hudTextAccent,
                                letterSpacing = 2.sp
                            )
                            if (dailyIsBonusStar) {
                                Spacer(Modifier.height(8.dp))
                                Row(verticalAlignment = Alignment.CenterVertically) {
                                    Text("\u2B50", fontSize = 18.sp)
                                    Spacer(Modifier.width(4.dp))
                                    Text(
                                        "+1 BONUS STAR",
                                        fontSize = 14.sp,
                                        fontWeight = FontWeight.Bold,
                                        color = Color(0xFFFFD700)
                                    )
                                }
                            }
                        }

                        Spacer(Modifier.height(8.dp))

                        // Claim button
                        Box(
                            modifier = Modifier
                                .fillMaxWidth()
                                .height(54.dp)
                                .background(
                                    Brush.horizontalGradient(
                                        listOf(Color(0xFFFF6B35), Color(0xFFFF8F5E))
                                    ),
                                    RoundedCornerShape(14.dp)
                                )
                                .clickable {
                                    gamePreferences?.let { gp ->
                                        claimedCoins = gp.claimDailyReward()
                                        displayStars = gp.totalStars
                                        showClaimed = true
                                    }
                                },
                            contentAlignment = Alignment.Center
                        ) {
                            Text(
                                "CLAIM",
                                fontSize = 22.sp,
                                fontWeight = FontWeight.ExtraBold,
                                color = Color.White,
                                letterSpacing = 3.sp
                            )
                        }
                    } else {
                        // Claimed confirmation
                        Column(
                            horizontalAlignment = Alignment.CenterHorizontally,
                            modifier = Modifier
                                .background(themeColors.hudPanelDark, RoundedCornerShape(16.dp))
                                .padding(horizontal = 32.dp, vertical = 20.dp)
                        ) {
                            Text(
                                "CLAIMED!",
                                fontSize = 28.sp,
                                fontWeight = FontWeight.ExtraBold,
                                color = Color(0xFF2ECC71),
                                letterSpacing = 2.sp
                            )
                            Spacer(Modifier.height(4.dp))
                            Text(
                                "+$claimedCoins coins added",
                                fontSize = 16.sp,
                                fontWeight = FontWeight.Bold,
                                color = Color(0xFFFFD700)
                            )
                            if (dailyIsBonusStar) {
                                Text(
                                    "+1 star added",
                                    fontSize = 14.sp,
                                    fontWeight = FontWeight.Bold,
                                    color = Color(0xFFFFD700)
                                )
                            }
                        }

                        Spacer(Modifier.height(8.dp))

                        Box(
                            modifier = Modifier
                                .fillMaxWidth()
                                .height(48.dp)
                                .background(themeColors.hudPanelBorder, RoundedCornerShape(14.dp))
                                .clickable { showDailyReward = false },
                            contentAlignment = Alignment.Center
                        ) {
                            Text(
                                "CONTINUE",
                                fontSize = 18.sp,
                                fontWeight = FontWeight.Bold,
                                color = themeColors.buttonSecondaryText,
                                letterSpacing = 2.sp
                            )
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun MenuButton(
    text: String,
    gradient: List<Color>,
    textColor: Color,
    offsetY: androidx.compose.ui.unit.Dp,
    onClick: () -> Unit
) {
    var pressed by remember { mutableStateOf(false) }
    val scale by animateFloatAsState(
        if (pressed) 0.95f else 1f,
        tween(100), label = "btnScale"
    )

    Box(
        modifier = Modifier
            .fillMaxWidth(0.72f)
            .height(58.dp)
            .offset(y = offsetY)
            .scale(scale)
            .background(
                Brush.horizontalGradient(gradient),
                RoundedCornerShape(16.dp)
            )
            .clickable(
                interactionSource = remember { MutableInteractionSource() },
                indication = null
            ) {
                pressed = true
                onClick()
            },
        contentAlignment = Alignment.Center
    ) {
        Text(
            text = text,
            fontSize = 20.sp,
            fontWeight = FontWeight.Bold,
            color = textColor,
            letterSpacing = 3.sp,
            textAlign = TextAlign.Center
        )
    }

    // Reset press state
    LaunchedEffect(pressed) {
        if (pressed) {
            kotlinx.coroutines.delay(200)
            pressed = false
        }
    }
}

private fun DrawScope.drawMenuDecor(phase: Float) {
    val colors = listOf(
        Color(0x30E74C3C), Color(0x303498DB), Color(0x302ECC71),
        Color(0x30F1C40F), Color(0x309B59B6), Color(0x30E91E63)
    )
    for (i in 0 until 6) {
        val angle = phase + i * 1.1f
        val cx = size.width * (0.15f + 0.7f * ((i % 3) / 2f))
        val cy = size.height * (0.1f + 0.15f * (i % 4)) + sin(angle) * 30f
        val r = 18f + (i % 3) * 14f

        drawCircle(colors[i], r * 1.8f, Offset(cx, cy))
        drawCircle(colors[i].copy(alpha = 0.5f), r, Offset(cx, cy))
    }
}
