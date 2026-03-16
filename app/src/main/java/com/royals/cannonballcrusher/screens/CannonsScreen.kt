package com.royals.cannonballcrusher.screens

import androidx.activity.compose.BackHandler
import androidx.compose.animation.core.*
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.grid.GridCells
import androidx.compose.foundation.lazy.grid.LazyVerticalGrid
import androidx.compose.foundation.lazy.grid.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.royals.cannonballcrusher.game.*
import com.royals.cannonballcrusher.ui.theme.GameThemeColors
import com.royals.cannonballcrusher.ui.theme.LocalGameTheme
import kotlin.math.PI
import kotlin.math.cos
import kotlin.math.sin

@Composable
fun CannonsScreen(
    gamePreferences: GamePreferences,
    onBack: () -> Unit
) {
    BackHandler { onBack() }

    val themeColors = LocalGameTheme.current
    var selectedCannon by remember { mutableStateOf(gamePreferences.selectedCannon) }
    var totalStars by remember { mutableIntStateOf(gamePreferences.totalStars) }
    var totalCoins by remember { mutableIntStateOf(gamePreferences.totalCoins) }
    var showUpgradePanel by remember { mutableStateOf(false) }
    var upgradeCannon by remember { mutableStateOf(selectedCannon) }
    var currentUpgrades by remember { mutableStateOf(gamePreferences.getCannonUpgrades(selectedCannon)) }

    val transition = rememberInfiniteTransition(label = "cannons")
    val glowPhase by transition.animateFloat(
        0f, 6.28f,
        infiniteRepeatable(tween(3000, easing = LinearEasing)),
        label = "glow"
    )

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
                .padding(16.dp)
        ) {
            // Header
            Row(
                modifier = Modifier.fillMaxWidth().padding(bottom = 8.dp),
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
                    "CANNONS",
                    fontSize = 28.sp,
                    fontWeight = FontWeight.ExtraBold,
                    color = themeColors.hudTextPrimary,
                    letterSpacing = 4.sp
                )

                // Stars + Coins display
                Column(horizontalAlignment = Alignment.End) {
                    Row(
                        verticalAlignment = Alignment.CenterVertically,
                        modifier = Modifier
                            .background(themeColors.hudPanelBorder, RoundedCornerShape(12.dp))
                            .padding(horizontal = 12.dp, vertical = 4.dp)
                    ) {
                        Text("\u2B50", fontSize = 14.sp)
                        Spacer(Modifier.width(4.dp))
                        Text(
                            "$totalStars",
                            fontSize = 16.sp,
                            fontWeight = FontWeight.Bold,
                            color = Color(0xFFFFD700)
                        )
                    }
                    Spacer(Modifier.height(4.dp))
                    Row(
                        verticalAlignment = Alignment.CenterVertically,
                        modifier = Modifier
                            .background(themeColors.hudPanelBorder, RoundedCornerShape(12.dp))
                            .padding(horizontal = 12.dp, vertical = 4.dp)
                    ) {
                        Text("\uD83E\uDE99", fontSize = 14.sp)
                        Spacer(Modifier.width(4.dp))
                        Text(
                            "$totalCoins",
                            fontSize = 16.sp,
                            fontWeight = FontWeight.Bold,
                            color = Color(0xFFFFD700)
                        )
                    }
                }
            }

            Spacer(Modifier.height(12.dp))

            // Cannon grid
            LazyVerticalGrid(
                columns = GridCells.Fixed(2),
                horizontalArrangement = Arrangement.spacedBy(12.dp),
                verticalArrangement = Arrangement.spacedBy(12.dp),
                contentPadding = PaddingValues(bottom = 16.dp)
            ) {
                items(CannonType.entries.toList()) { cannon ->
                    val isUnlocked = gamePreferences.isCannonUnlocked(cannon)
                    val isSelected = selectedCannon == cannon
                    val canAfford = totalStars >= cannon.starCost

                    CannonCard(
                        cannon = cannon,
                        isUnlocked = isUnlocked,
                        isSelected = isSelected,
                        canAfford = canAfford,
                        glowPhase = glowPhase,
                        onClick = {
                            if (isUnlocked) {
                                gamePreferences.selectedCannon = cannon
                                selectedCannon = cannon
                                // Open upgrade panel for selected cannon
                                upgradeCannon = cannon
                                currentUpgrades = gamePreferences.getCannonUpgrades(cannon)
                                showUpgradePanel = true
                            } else if (canAfford) {
                                if (gamePreferences.unlockCannon(cannon)) {
                                    totalStars = gamePreferences.totalStars
                                    gamePreferences.selectedCannon = cannon
                                    selectedCannon = cannon
                                }
                            }
                        }
                    )
                }
            }
        }

        // Upgrade Panel Overlay
        if (showUpgradePanel) {
            UpgradePanel(
                cannon = upgradeCannon,
                upgrades = currentUpgrades,
                totalCoins = totalCoins,
                onPurchase = { category ->
                    val result = gamePreferences.purchaseUpgrade(upgradeCannon, category)
                    if (result != null) {
                        currentUpgrades = result
                        totalCoins = gamePreferences.totalCoins
                    }
                },
                onClose = { showUpgradePanel = false }
            )
        }
    }
}

@Composable
private fun UpgradePanel(
    cannon: CannonType,
    upgrades: CannonUpgrades,
    totalCoins: Int,
    onPurchase: (UpgradeCategory) -> Unit,
    onClose: () -> Unit
) {
    BackHandler { onClose() }

    val themeColors = LocalGameTheme.current
    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(themeColors.overlayBg)
            .clickable(enabled = false, onClick = {}),
        contentAlignment = Alignment.Center
    ) {
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .padding(24.dp)
                .background(themeColors.hudPanelBg, RoundedCornerShape(20.dp))
                .padding(20.dp)
                .verticalScroll(rememberScrollState()),
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.spacedBy(16.dp)
        ) {
            // Title
            Text(
                "${cannon.displayName} Upgrades",
                fontSize = 24.sp,
                fontWeight = FontWeight.ExtraBold,
                color = themeColors.hudTextPrimary,
                letterSpacing = 2.sp
            )

            // Total cannon level with progress bar
            val totalLevel = upgrades.dpsLevel + upgrades.fireRateLevel + upgrades.bulletStreamsLevel + upgrades.critChanceLevel + upgrades.bulletSpeedLevel
            val maxTotalLevel = UpgradeCategory.entries.sumOf { it.maxLevel }
            val progress = totalLevel.toFloat() / maxTotalLevel

            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(themeColors.hudPanelDark, RoundedCornerShape(12.dp))
                    .padding(12.dp),
                horizontalAlignment = Alignment.CenterHorizontally
            ) {
                Text(
                    "CANNON LEVEL $totalLevel / $maxTotalLevel",
                    fontSize = 16.sp,
                    fontWeight = FontWeight.ExtraBold,
                    color = if (totalLevel >= maxTotalLevel) Color(0xFFFFD700) else themeColors.hudTextPrimary,
                    letterSpacing = 1.sp
                )
                Spacer(Modifier.height(8.dp))
                // Progress bar
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(10.dp)
                        .clip(RoundedCornerShape(5.dp))
                        .background(themeColors.progressTrack)
                ) {
                    Box(
                        modifier = Modifier
                            .fillMaxWidth(progress)
                            .fillMaxHeight()
                            .clip(RoundedCornerShape(5.dp))
                            .background(
                                Brush.horizontalGradient(
                                    listOf(Color(0xFF2ECC71), Color(0xFF27AE60))
                                )
                            )
                    )
                }
                if (totalLevel >= maxTotalLevel) {
                    Spacer(Modifier.height(4.dp))
                    Text("MAX LEVEL!", fontSize = 12.sp, fontWeight = FontWeight.Bold, color = Color(0xFFFFD700))
                }
            }

            // Passive bonus
            if (cannon != CannonType.CLASSIC) {
                Text(
                    "Passive: ${cannon.bonusDescription}",
                    fontSize = 13.sp,
                    fontWeight = FontWeight.Bold,
                    color = Color(0xFFFFD700)
                )
            }

            // Coin balance
            Row(
                verticalAlignment = Alignment.CenterVertically,
                modifier = Modifier
                    .background(themeColors.hudPanelBorder, RoundedCornerShape(12.dp))
                    .padding(horizontal = 16.dp, vertical = 8.dp)
            ) {
                Text("\uD83E\uDE99", fontSize = 18.sp)
                Spacer(Modifier.width(8.dp))
                Text(
                    "$totalCoins coins",
                    fontSize = 20.sp,
                    fontWeight = FontWeight.Bold,
                    color = Color(0xFFFFD700)
                )
            }

            Spacer(Modifier.height(4.dp))

            // Upgrade rows — DPS & BULLET_SPEED unlocked first, rest unlock when both are maxed
            val dpsMaxed = upgrades.dpsLevel >= UpgradeCategory.DPS.maxLevel
            val bulletSpeedMaxed = upgrades.bulletSpeedLevel >= UpgradeCategory.BULLET_SPEED.maxLevel
            val bothMaxed = dpsMaxed && bulletSpeedMaxed
            val upgradeOrder = listOf(
                UpgradeCategory.DPS,
                UpgradeCategory.BULLET_SPEED,
                UpgradeCategory.FIRE_RATE,
                UpgradeCategory.CRIT_CHANCE,
                UpgradeCategory.BULLET_STREAMS
            )
            for (category in upgradeOrder) {
                val isLocked = when (category) {
                    UpgradeCategory.DPS -> false
                    UpgradeCategory.BULLET_SPEED -> false
                    UpgradeCategory.FIRE_RATE -> !bothMaxed
                    UpgradeCategory.BULLET_STREAMS -> !bothMaxed
                    UpgradeCategory.CRIT_CHANCE -> !bothMaxed
                }
                val prerequisite = when (category) {
                    UpgradeCategory.DPS -> ""
                    UpgradeCategory.BULLET_SPEED -> ""
                    UpgradeCategory.FIRE_RATE -> "Max DAMAGE & BULLET SPEED first"
                    UpgradeCategory.BULLET_STREAMS -> "Max DAMAGE & BULLET SPEED first"
                    UpgradeCategory.CRIT_CHANCE -> "Max DAMAGE & BULLET SPEED first"
                }
                UpgradeRow(
                    category = category,
                    currentLevel = upgrades.getLevelFor(category),
                    statText = upgrades.getStatText(category),
                    cost = CannonUpgrades.getCost(category, upgrades.getLevelFor(category)),
                    canAfford = CannonUpgrades.getCost(category, upgrades.getLevelFor(category))?.let { totalCoins >= it } ?: false,
                    isLocked = isLocked,
                    lockMessage = prerequisite,
                    onBuy = { onPurchase(category) }
                )
            }

            Spacer(Modifier.height(8.dp))

            // Close button
            Box(
                modifier = Modifier
                    .fillMaxWidth()
                    .height(48.dp)
                    .clip(RoundedCornerShape(14.dp))
                    .background(themeColors.hudPanelBorder)
                    .clickable(onClick = onClose),
                contentAlignment = Alignment.Center
            ) {
                Text("CLOSE", fontSize = 17.sp, fontWeight = FontWeight.Bold, color = themeColors.buttonSecondaryText, letterSpacing = 2.sp)
            }
        }
    }
}

@Composable
private fun UpgradeRow(
    category: UpgradeCategory,
    currentLevel: Int,
    statText: String,
    cost: Int?,
    canAfford: Boolean,
    isLocked: Boolean = false,
    lockMessage: String = "",
    onBuy: () -> Unit
) {
    val themeColors = LocalGameTheme.current
    val isMaxed = currentLevel >= category.maxLevel
    val iconText = when (category) {
        UpgradeCategory.DPS -> "\uD83D\uDCA5"
        UpgradeCategory.FIRE_RATE -> "\u26A1"
        UpgradeCategory.BULLET_STREAMS -> "\uD83D\uDD2B"
        UpgradeCategory.CRIT_CHANCE -> "\uD83C\uDFAF"
        UpgradeCategory.BULLET_SPEED -> "\uD83D\uDE80"
    }

    val rowAlpha = if (isLocked) 0.4f else 1f

    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(
                if (isLocked) themeColors.hudPanelBg else themeColors.hudPanelDark,
                RoundedCornerShape(12.dp)
            )
            .padding(12.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.SpaceBetween
    ) {
        // Left: icon + label + level + stat
        Column(modifier = Modifier.weight(1f)) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Text(if (isLocked) "\uD83D\uDD12" else iconText, fontSize = 16.sp)
                Spacer(Modifier.width(6.dp))
                Text(
                    category.displayName,
                    fontSize = 14.sp,
                    fontWeight = FontWeight.Bold,
                    color = if (isLocked) themeColors.textDim else themeColors.hudTextPrimary,
                    letterSpacing = 1.sp
                )
                Spacer(Modifier.width(8.dp))
                Text(
                    "$currentLevel/${category.maxLevel}",
                    fontSize = 13.sp,
                    fontWeight = FontWeight.Bold,
                    color = if (isLocked) themeColors.textDim else if (isMaxed) Color(0xFF2ECC71) else themeColors.hudTextAccent
                )
            }
            Spacer(Modifier.height(4.dp))
            if (isLocked) {
                Text(
                    lockMessage,
                    fontSize = 13.sp,
                    fontWeight = FontWeight.Bold,
                    color = Color(0xFFE74C3C)
                )
            } else {
                Text(
                    statText,
                    fontSize = 13.sp,
                    fontWeight = FontWeight.Medium,
                    color = themeColors.hudTextAccent
                )
            }
            Spacer(Modifier.height(6.dp))
            // Level pips
            Row(horizontalArrangement = Arrangement.spacedBy(3.dp)) {
                for (i in 0 until category.maxLevel) {
                    Box(
                        modifier = Modifier
                            .size(width = 14.dp, height = 6.dp)
                            .background(
                                when {
                                    isLocked -> themeColors.hudPanelDark
                                    i < currentLevel -> Color(0xFF2ECC71)
                                    else -> themeColors.progressTrack
                                },
                                RoundedCornerShape(3.dp)
                            )
                    )
                }
            }
        }

        // Right: buy button, MAX, or LOCKED
        when {
            isLocked -> {
                Box(
                    modifier = Modifier
                        .background(themeColors.hudPanelDark, RoundedCornerShape(8.dp))
                        .padding(horizontal = 14.dp, vertical = 8.dp),
                    contentAlignment = Alignment.Center
                ) {
                    Text("LOCKED", fontSize = 11.sp, fontWeight = FontWeight.ExtraBold, color = themeColors.textDim, letterSpacing = 1.sp)
                }
            }
            isMaxed -> {
                Box(
                    modifier = Modifier
                        .background(Color(0xFF27AE60), RoundedCornerShape(8.dp))
                        .padding(horizontal = 14.dp, vertical = 8.dp),
                    contentAlignment = Alignment.Center
                ) {
                    Text("MAX", fontSize = 13.sp, fontWeight = FontWeight.ExtraBold, color = Color.White)
                }
            }
            else -> {
                Box(
                    modifier = Modifier
                        .clip(RoundedCornerShape(8.dp))
                        .background(if (canAfford) Color(0xFF3498DB) else themeColors.progressTrack)
                        .clickable(enabled = canAfford, onClick = onBuy)
                        .padding(horizontal = 14.dp, vertical = 8.dp),
                    contentAlignment = Alignment.Center
                ) {
                    Column(horizontalAlignment = Alignment.CenterHorizontally) {
                        Text("BUY", fontSize = 11.sp, fontWeight = FontWeight.Bold, color = Color.White)
                        Text(
                            "${cost ?: ""}",
                            fontSize = 13.sp,
                            fontWeight = FontWeight.ExtraBold,
                            color = if (canAfford) Color(0xFFFFD700) else themeColors.hudTextMuted
                        )
                    }
                }
            }
        }
    }
}

@Composable
private fun CannonCard(
    cannon: CannonType,
    isUnlocked: Boolean,
    isSelected: Boolean,
    canAfford: Boolean,
    glowPhase: Float,
    onClick: () -> Unit
) {
    val themeColors = LocalGameTheme.current
    val borderColor = when {
        isSelected -> Color(0xFFFFD700)
        isUnlocked -> Color(0xFF2ECC71)
        canAfford -> Color(0xFF3498DB)
        else -> themeColors.hudPanelBorder
    }

    val bgColor = when {
        isSelected -> themeColors.toggleActiveBg
        isUnlocked -> themeColors.hudPanelBg
        else -> themeColors.hudPanelDark
    }

    Column(
        modifier = Modifier
            .fillMaxWidth()
            .clip(RoundedCornerShape(16.dp))
            .background(bgColor)
            .then(
                if (isSelected) {
                    Modifier.background(
                        Brush.verticalGradient(
                            listOf(Color(0x22FFD700), Color.Transparent)
                        ),
                        RoundedCornerShape(16.dp)
                    )
                } else Modifier
            )
            .clickable(onClick = onClick)
            .padding(2.dp),
        horizontalAlignment = Alignment.CenterHorizontally
    ) {
        // Cannon preview
        Canvas(
            modifier = Modifier
                .fillMaxWidth()
                .height(100.dp)
                .padding(8.dp)
        ) {
            drawCannonPreview(cannon, glowPhase, !isUnlocked, themeColors)
        }

        // Name
        Text(
            cannon.displayName,
            fontSize = 16.sp,
            fontWeight = FontWeight.Bold,
            color = if (isUnlocked) themeColors.hudTextPrimary else themeColors.hudTextMuted,
            textAlign = TextAlign.Center
        )

        // Passive bonus description
        if (cannon != CannonType.CLASSIC) {
            Text(
                cannon.bonusDescription,
                fontSize = 10.sp,
                fontWeight = FontWeight.Medium,
                color = if (isUnlocked) Color(0xFFFFD700) else themeColors.textDim,
                textAlign = TextAlign.Center
            )
        }

        // Stat bars (only for unlocked)
        if (isUnlocked && cannon != CannonType.CLASSIC) {
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(horizontal = 12.dp, vertical = 4.dp),
                verticalArrangement = Arrangement.spacedBy(3.dp)
            ) {
                StatBar("DMG", cannon.damageBonus, 0.50f, Color(0xFFE74C3C))
                StatBar("FIRE", cannon.fireRateBonus, 0.35f, Color(0xFF3498DB))
                StatBar("COIN", cannon.coinBonus, 0.35f, Color(0xFFFFD700))
            }
        }

        Spacer(Modifier.height(4.dp))

        // Status
        when {
            isSelected -> {
                Box(
                    modifier = Modifier
                        .padding(horizontal = 16.dp, vertical = 4.dp)
                        .background(Color(0xFF27AE60), RoundedCornerShape(8.dp))
                        .padding(horizontal = 12.dp, vertical = 4.dp),
                    contentAlignment = Alignment.Center
                ) {
                    Text("TAP TO UPGRADE", fontSize = 10.sp, fontWeight = FontWeight.Bold, color = Color.White, letterSpacing = 1.sp)
                }
            }
            isUnlocked -> {
                Text(
                    "SELECT",
                    fontSize = 12.sp,
                    fontWeight = FontWeight.Bold,
                    color = Color(0xFF3498DB),
                    letterSpacing = 1.sp
                )
            }
            else -> {
                Row(
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.Center
                ) {
                    Text("\u2B50", fontSize = 12.sp)
                    Spacer(Modifier.width(4.dp))
                    Text(
                        "${cannon.starCost}",
                        fontSize = 14.sp,
                        fontWeight = FontWeight.Bold,
                        color = if (canAfford) Color(0xFFFFD700) else themeColors.hudTextMuted
                    )
                }
            }
        }

        Spacer(Modifier.height(8.dp))

        // Border line at bottom
        Box(
            modifier = Modifier
                .fillMaxWidth()
                .height(3.dp)
                .background(borderColor, RoundedCornerShape(bottomStart = 16.dp, bottomEnd = 16.dp))
        )
    }
}

@Composable
private fun StatBar(label: String, value: Float, maxValue: Float, color: Color) {
    Row(
        verticalAlignment = Alignment.CenterVertically,
        modifier = Modifier.fillMaxWidth()
    ) {
        Text(label, fontSize = 8.sp, fontWeight = FontWeight.Bold, color = Color.White.copy(alpha = 0.6f),
            modifier = Modifier.width(28.dp))
        Box(
            modifier = Modifier
                .weight(1f)
                .height(4.dp)
                .clip(RoundedCornerShape(2.dp))
                .background(Color.White.copy(alpha = 0.1f))
        ) {
            Box(
                modifier = Modifier
                    .fillMaxWidth(fraction = (value / maxValue).coerceIn(0f, 1f))
                    .fillMaxHeight()
                    .background(color, RoundedCornerShape(2.dp))
            )
        }
    }
}

private fun DrawScope.drawCannonPreview(cannon: CannonType, phase: Float, locked: Boolean, theme: GameThemeColors) {
    val cx = size.width / 2f
    val cy = size.height * 0.65f
    val scale = 1.2f

    val bodyW = 50f * scale
    val bodyH = 60f * scale
    val topW = 36f * scale
    val barrelW = 20f * scale
    val barrelH = 18f * scale
    val wr = 18f * scale
    val ws = 38f * scale

    val primaryColor = if (locked) Color(0xFF3D4F5F) else cannon.primary
    val accentColor = if (locked) Color(0xFF5D6D7E) else cannon.accent
    val darkColor = if (locked) Color(0xFF1A2535) else cannon.dark
    val glowColor = if (locked) Color(0xFF444444) else cannon.glow

    // Wheels
    val wheelY = cy + wr * 0.2f
    for (wx in listOf(cx - ws, cx + ws)) {
        drawCircle(theme.wheelOuterRing, wr + 2f, Offset(wx, wheelY))
        drawCircle(theme.wheelMain, wr, Offset(wx, wheelY))
        drawCircle(theme.wheelInner, wr * 0.8f, Offset(wx, wheelY))
        drawCircle(theme.wheelMain, wr * 0.65f, Offset(wx, wheelY))
        for (s in 0 until 6) {
            val angle = (phase * 2f) + s * (PI.toFloat() / 3f)
            val sx = wx + cos(angle) * wr * 0.6f
            val sy = wheelY + sin(angle) * wr * 0.6f
            drawLine(theme.wheelSpoke, Offset(wx, wheelY), Offset(sx, sy), strokeWidth = 2f)
        }
        drawCircle(darkColor, wr * 0.22f, Offset(wx, wheelY))
        drawCircle(accentColor, wr * 0.14f, Offset(wx, wheelY))
    }

    // Axle
    drawRoundRect(
        color = theme.axleColor,
        topLeft = Offset(cx - ws, wheelY - 2f),
        size = Size(ws * 2f, 4f),
        cornerRadius = CornerRadius(2f)
    )

    // Body — unique shape per cannon type
    val bodyBottom = cy
    val bodyTop = cy - bodyH
    val bodyPath = createCannonBodyPathPreview(cannon, cx, bodyBottom, bodyTop, bodyW, topW)
    drawPath(
        bodyPath,
        brush = Brush.verticalGradient(
            colors = listOf(accentColor, primaryColor, darkColor),
            startY = bodyTop,
            endY = bodyBottom
        )
    )

    // Highlight
    val hlPath = Path().apply {
        moveTo(cx - bodyW / 2, bodyBottom)
        lineTo(cx - bodyW * 0.1f, bodyBottom)
        lineTo(cx - topW * 0.1f, bodyTop)
        lineTo(cx - topW / 2, bodyTop)
        close()
    }
    drawPath(hlPath, Color.White.copy(alpha = 0.1f))

    // Per-cannon decorations in preview
    if (!locked) {
        drawCannonPreviewDecorations(cannon, cx, bodyBottom, bodyTop, bodyW, topW, accentColor, darkColor)
    }

    // Barrel (customized per cannon)
    val barrelMult = when (cannon) {
        CannonType.SAPPHIRE -> 1.4f
        CannonType.RUBY -> 1.15f
        CannonType.BRONZE -> 1.1f
        CannonType.PHOENIX -> 1.25f
        CannonType.COSMIC -> 1.3f
        CannonType.PLATINUM -> 1.15f
        CannonType.OBSIDIAN -> 1.2f
        else -> 1.0f
    }
    val barrelWidthMult = when (cannon) {
        CannonType.SAPPHIRE -> 0.8f
        CannonType.RUBY -> 1.2f
        CannonType.BRONZE -> 1.15f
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

    drawRoundRect(
        brush = Brush.horizontalGradient(listOf(darkColor, primaryColor, darkColor)),
        topLeft = Offset(cx - actBarrelW * 0.45f, bodyTop - actBarrelH * 0.6f),
        size = Size(actBarrelW * 0.9f, actBarrelH * 0.7f),
        cornerRadius = CornerRadius(3f)
    )
    drawRoundRect(
        brush = Brush.verticalGradient(listOf(accentColor, primaryColor, darkColor)),
        topLeft = Offset(cx - muzzleW / 2, muzzleTop),
        size = Size(muzzleW, actBarrelH * 0.55f),
        cornerRadius = CornerRadius(4f)
    )

    // Muzzle glow
    if (!locked) {
        val flashAlpha = (sin(phase * 4f) * 0.2f + 0.3f).coerceIn(0f, 0.5f)
        drawCircle(glowColor.copy(alpha = flashAlpha * 0.4f), muzzleW * 0.7f, Offset(cx, muzzleTop))
        drawCircle(glowColor.copy(alpha = flashAlpha), 6f, Offset(cx, muzzleTop))
    }

    // Lock overlay
    if (locked) {
        drawCircle(Color(0x44000000), bodyW * 0.6f, Offset(cx, cy - bodyH / 2))
    }
}

/** Creates cannon body path for preview — mirrors createCannonBodyPath from GameScreen */
private fun createCannonBodyPathPreview(
    cannon: CannonType,
    cx: Float, bodyBottom: Float, bodyTop: Float,
    bodyW: Float, topW: Float
): Path = when (cannon) {
    CannonType.CLASSIC -> Path().apply {
        moveTo(cx - bodyW / 2, bodyBottom)
        lineTo(cx + bodyW / 2, bodyBottom)
        lineTo(cx + topW / 2, bodyTop)
        lineTo(cx - topW / 2, bodyTop)
        close()
    }
    CannonType.BRONZE -> Path().apply {
        val wideW = bodyW * 1.15f
        moveTo(cx - wideW / 2, bodyBottom)
        lineTo(cx + wideW / 2, bodyBottom)
        lineTo(cx + topW * 0.65f, bodyTop)
        lineTo(cx - topW * 0.65f, bodyTop)
        close()
    }
    CannonType.SILVER -> Path().apply {
        val midY = (bodyBottom + bodyTop) / 2f
        val narrowW = bodyW * 0.35f
        moveTo(cx - bodyW / 2, bodyBottom)
        quadraticTo(cx - narrowW, midY, cx - topW / 2, bodyTop)
        lineTo(cx + topW / 2, bodyTop)
        quadraticTo(cx + narrowW, midY, cx + bodyW / 2, bodyBottom)
        close()
    }
    CannonType.GOLD -> Path().apply {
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
        val wideTop = bodyW * 0.6f
        val narrowBottom = bodyW * 0.35f
        moveTo(cx - narrowBottom, bodyBottom)
        lineTo(cx + narrowBottom, bodyBottom)
        lineTo(cx + wideTop, bodyTop)
        lineTo(cx - wideTop, bodyTop)
        close()
    }
    CannonType.EMERALD -> Path().apply {
        val midY = (bodyBottom + bodyTop) / 2f
        val bulgeW = bodyW * 0.6f
        moveTo(cx - bodyW * 0.4f, bodyBottom)
        cubicTo(cx - bulgeW, bodyBottom, cx - bulgeW, midY, cx - topW * 0.45f, bodyTop)
        lineTo(cx + topW * 0.45f, bodyTop)
        cubicTo(cx + bulgeW, midY, cx + bulgeW, bodyBottom, cx + bodyW * 0.4f, bodyBottom)
        close()
    }
    CannonType.SAPPHIRE -> Path().apply {
        val narrowW = bodyW * 0.38f
        val tallTop = bodyTop - (bodyBottom - bodyTop) * 0.15f
        moveTo(cx - narrowW, bodyBottom)
        lineTo(cx + narrowW, bodyBottom)
        lineTo(cx + topW * 0.35f, tallTop)
        lineTo(cx - topW * 0.35f, tallTop)
        close()
    }
    CannonType.DIAMOND -> Path().apply {
        val bodyH = bodyBottom - bodyTop
        val y2 = bodyBottom - bodyH * 0.25f
        val y4 = bodyBottom - bodyH * 0.75f
        val midW = bodyW * 0.55f
        moveTo(cx - bodyW * 0.35f, bodyBottom)
        lineTo(cx + bodyW * 0.35f, bodyBottom)
        lineTo(cx + midW, y2)
        lineTo(cx + midW, y4)
        lineTo(cx + topW * 0.4f, bodyTop)
        lineTo(cx - topW * 0.4f, bodyTop)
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

/** Draws per-cannon decorations in preview — mirrors drawCannonDecorations from GameScreen */
private fun DrawScope.drawCannonPreviewDecorations(
    cannon: CannonType,
    cx: Float, bodyBottom: Float, bodyTop: Float,
    bodyW: Float, topW: Float,
    accentColor: Color, darkColor: Color
) {
    when (cannon) {
        CannonType.BRONZE -> {
            val rivetColor = Color(0xFFAA8844)
            val rivetR = 2.5f
            val midY = (bodyBottom + bodyTop) / 2f
            for (dx in listOf(-bodyW * 0.4f, bodyW * 0.4f)) {
                for (dy in listOf(bodyBottom - 8f, midY, bodyTop + 8f)) {
                    drawCircle(Color(0xFF444444), rivetR + 1f, Offset(cx + dx, dy))
                    drawCircle(rivetColor, rivetR, Offset(cx + dx, dy))
                }
            }
        }
        CannonType.GOLD -> {
            val crownY = (bodyBottom + bodyTop) / 2f - 3f
            val crownW = 10f
            val crownH = 7f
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
        }
        CannonType.DIAMOND -> {
            val bodyH = bodyBottom - bodyTop
            val facetColor = Color.White.copy(alpha = 0.15f)
            drawLine(facetColor, Offset(cx, bodyTop), Offset(cx + bodyW * 0.45f, bodyBottom - bodyH * 0.3f), strokeWidth = 1f)
            drawLine(facetColor, Offset(cx, bodyTop), Offset(cx - bodyW * 0.45f, bodyBottom - bodyH * 0.3f), strokeWidth = 1f)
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
        else -> { }
    }
}
