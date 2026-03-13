package com.royals.cannonballcrusher.screens

import androidx.activity.compose.BackHandler
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.grid.GridCells
import androidx.compose.foundation.lazy.grid.LazyVerticalGrid
import androidx.compose.foundation.lazy.grid.items
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.royals.cannonballcrusher.ads.BannerAd
import com.royals.cannonballcrusher.game.GamePreferences
import com.royals.cannonballcrusher.game.Levels
import com.royals.cannonballcrusher.game.LevelType
import com.royals.cannonballcrusher.ui.theme.LocalGameTheme

@Composable
fun LevelSelectScreen(
    gamePreferences: GamePreferences,
    onLevelSelected: (Int) -> Unit,
    onBack: () -> Unit
) {
    BackHandler { onBack() }

    val themeColors = LocalGameTheme.current
    val maxUnlocked = gamePreferences.currentLevel
    val totalLevels = maxOf(maxUnlocked + 5, 30) // show a few locked levels ahead

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(
                Brush.verticalGradient(themeColors.bgGradient)
            )
    ) {
        AnimatedBackground()

        Column(
            modifier = Modifier
                .fillMaxSize()
                .statusBarsPadding()
                .navigationBarsPadding()
                .padding(start = 16.dp, end = 16.dp, top = 16.dp, bottom = 0.dp)
        ) {
            // Header
            Row(
                modifier = Modifier.fillMaxWidth().padding(bottom = 12.dp),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.CenterVertically
            ) {
                Box(
                    modifier = Modifier
                        .size(42.dp)
                        .clip(RoundedCornerShape(12.dp))
                        .background(themeColors.hudPanelBorder)
                        .clickable(onClick = onBack),
                    contentAlignment = Alignment.Center
                ) {
                    Text("<", fontSize = 20.sp, fontWeight = FontWeight.Bold, color = themeColors.hudTextPrimary)
                }

                Text(
                    "SELECT LEVEL",
                    fontSize = 24.sp,
                    fontWeight = FontWeight.ExtraBold,
                    color = themeColors.hudTextPrimary,
                    letterSpacing = 3.sp
                )

                // Stars display
                Row(
                    verticalAlignment = Alignment.CenterVertically,
                    modifier = Modifier
                        .background(themeColors.hudPanelBorder, RoundedCornerShape(12.dp))
                        .padding(horizontal = 12.dp, vertical = 6.dp)
                ) {
                    Text("\u2B50", fontSize = 14.sp)
                    Spacer(Modifier.width(4.dp))
                    Text(
                        "${gamePreferences.totalStars}",
                        fontSize = 16.sp,
                        fontWeight = FontWeight.Bold,
                        color = Color(0xFFFFD700)
                    )
                }
            }

            // Level grid
            LazyVerticalGrid(
                columns = GridCells.Fixed(5),
                horizontalArrangement = Arrangement.spacedBy(8.dp),
                verticalArrangement = Arrangement.spacedBy(8.dp),
                contentPadding = PaddingValues(bottom = 60.dp),
                modifier = Modifier.weight(1f)
            ) {
                items((1..totalLevels).toList()) { level ->
                    val isUnlocked = level <= maxUnlocked
                    val isCurrent = level == maxUnlocked
                    val highScore = gamePreferences.getHighScore(level)
                    val stars = if (highScore > 0) Levels.calculateStars(level, highScore) else 0
                    val levelConfig = Levels.getLevel(level)

                    LevelCell(
                        level = level,
                        isUnlocked = isUnlocked,
                        isCurrent = isCurrent,
                        stars = stars,
                        levelType = levelConfig.levelType,
                        isBoss = levelConfig.isBoss,
                        onClick = { if (isUnlocked) onLevelSelected(level) }
                    )
                }
            }

            // Banner Ad at bottom
            BannerAd()
        }
    }
}

@Composable
private fun LevelCell(
    level: Int,
    isUnlocked: Boolean,
    isCurrent: Boolean,
    stars: Int,
    levelType: LevelType,
    isBoss: Boolean,
    onClick: () -> Unit
) {
    val themeColors = LocalGameTheme.current
    val bgColor = when {
        isCurrent -> themeColors.toggleActiveBg
        isBoss && isUnlocked -> themeColors.toggleInactiveBg
        isUnlocked -> themeColors.hudPanelDark
        else -> themeColors.hudPanelBg
    }
    val borderColor = when {
        isCurrent -> Color(0xFF2ECC71)
        isBoss && isUnlocked -> Color(0xFFFF4444)
        isUnlocked -> themeColors.hudPanelBorder
        else -> themeColors.hudPanelDark
    }

    // Level type indicator color
    val typeColor = when (levelType) {
        LevelType.BOSS -> Color(0xFFFF4444)
        LevelType.MINI_BOSS_DUO -> Color(0xFFFF8800)
        LevelType.RAIN -> Color(0xFF00BCD4)
        LevelType.GOLDEN_WAVE -> Color(0xFFFFD700)
        LevelType.ARMORED -> Color(0xFF78909C)
        LevelType.SPEED_RUSH -> Color(0xFFFF5722)
        LevelType.SNAKE_CHAIN -> Color(0xFF1ABC9C)
        LevelType.TETRIS_DROP -> Color(0xFF00BCD4)
        LevelType.BOUNCY_CHAOS -> Color(0xFFFF1744)
        LevelType.GROWING -> Color(0xFF76FF03)
        LevelType.ZIGZAG -> Color(0xFF536DFE)
        LevelType.METEOR_SHOWER -> Color(0xFFFF6600)
        LevelType.TITAN -> Color(0xFF6A1B9A)
        LevelType.GRAVITY_PULSE -> Color(0xFF00E5FF)
        LevelType.PINBALL -> Color(0xFFFFD600)
        LevelType.DUEL -> Color(0xFFC0392B)
        LevelType.BOSS_SPAWNER -> Color(0xFFB71C1C)
        else -> null
    }

    Column(
        modifier = Modifier
            .fillMaxWidth()
            .clip(RoundedCornerShape(10.dp))
            .background(bgColor)
            .clickable(enabled = isUnlocked, onClick = onClick)
            .padding(vertical = 8.dp, horizontal = 4.dp),
        horizontalAlignment = Alignment.CenterHorizontally
    ) {
        // Level number or lock
        if (isUnlocked) {
            Text(
                "$level",
                fontSize = 18.sp,
                fontWeight = FontWeight.ExtraBold,
                color = if (isCurrent) Color(0xFF2ECC71) else themeColors.hudTextPrimary
            )
        } else {
            Text(
                "\uD83D\uDD12",
                fontSize = 14.sp
            )
            Text(
                "$level",
                fontSize = 11.sp,
                fontWeight = FontWeight.Bold,
                color = themeColors.textDim
            )
        }

        // Stars
        if (isUnlocked) {
            Row {
                for (i in 1..3) {
                    Text(
                        if (i <= stars) "\u2B50" else "\u2606",
                        fontSize = 8.sp,
                        color = if (i <= stars) Color.Unspecified else themeColors.textDim
                    )
                }
            }
        }

        // Type indicator dot
        if (typeColor != null && isUnlocked) {
            Box(
                modifier = Modifier
                    .padding(top = 2.dp)
                    .size(width = 16.dp, height = 3.dp)
                    .background(typeColor, RoundedCornerShape(2.dp))
            )
        }

        // Bottom border
        Box(
            modifier = Modifier
                .padding(top = 4.dp)
                .fillMaxWidth()
                .height(2.dp)
                .background(borderColor, RoundedCornerShape(1.dp))
        )
    }
}
