package com.royals.cannonballcrusher.screens

import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Switch
import androidx.compose.material3.SwitchDefaults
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
import com.royals.cannonballcrusher.game.GamePreferences
import com.royals.cannonballcrusher.ui.theme.GameTheme
import com.royals.cannonballcrusher.ui.theme.LocalGameTheme

@Composable
fun SettingsScreen(
    gamePreferences: GamePreferences,
    currentTheme: GameTheme,
    onThemeChanged: (GameTheme) -> Unit,
    onBack: () -> Unit
) {
    val themeColors = LocalGameTheme.current
    var soundEnabled by remember { mutableStateOf(gamePreferences.soundEnabled) }
    var vibrationEnabled by remember { mutableStateOf(gamePreferences.vibrationEnabled) }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(
                Brush.verticalGradient(themeColors.bgGradient.take(3))
            )
    ) {
        AnimatedBackground()

        Column(
            modifier = Modifier
                .fillMaxSize()
                .statusBarsPadding()
                .navigationBarsPadding()
                .padding(28.dp),
            horizontalAlignment = Alignment.CenterHorizontally
        ) {
            Spacer(modifier = Modifier.height(16.dp))

            Text(
                text = "SETTINGS",
                fontSize = 28.sp,
                fontWeight = FontWeight.ExtraBold,
                color = themeColors.hudTextPrimary,
                letterSpacing = 4.sp
            )

            Spacer(modifier = Modifier.height(40.dp))

            SettingsCard(
                icon = "\uD83D\uDD0A",
                label = "Sound Effects",
                checked = soundEnabled,
                onCheckedChange = {
                    soundEnabled = it
                    gamePreferences.soundEnabled = it
                }
            )

            Spacer(modifier = Modifier.height(14.dp))

            SettingsCard(
                icon = "\uD83D\uDCF3",
                label = "Vibration",
                checked = vibrationEnabled,
                onCheckedChange = {
                    vibrationEnabled = it
                    gamePreferences.vibrationEnabled = it
                }
            )

            Spacer(modifier = Modifier.height(24.dp))

            // Theme selector
            Text(
                text = "THEME",
                fontSize = 14.sp,
                fontWeight = FontWeight.Bold,
                color = themeColors.hudTextMuted,
                letterSpacing = 3.sp,
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(start = 4.dp, bottom = 8.dp)
            )

            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                GameTheme.entries.forEach { theme ->
                    val isSelected = theme == currentTheme
                    Column(
                        modifier = Modifier
                            .weight(1f)
                            .clip(RoundedCornerShape(10.dp))
                            .background(themeColors.hudPanelBg)
                            .border(
                                width = if (isSelected) 2.dp else 1.dp,
                                color = if (isSelected) Color(0xFFFFD700) else themeColors.hudPanelBorder,
                                shape = RoundedCornerShape(10.dp)
                            )
                            .clickable { onThemeChanged(theme) }
                            .padding(8.dp),
                        horizontalAlignment = Alignment.CenterHorizontally
                    ) {
                        Box(
                            modifier = Modifier
                                .fillMaxWidth()
                                .height(28.dp)
                                .clip(RoundedCornerShape(6.dp))
                                .background(
                                    Brush.horizontalGradient(theme.previewColors)
                                )
                        )
                        Spacer(Modifier.height(4.dp))
                        Text(
                            text = theme.displayName,
                            fontSize = 9.sp,
                            fontWeight = if (isSelected) FontWeight.Bold else FontWeight.Medium,
                            color = if (isSelected) Color(0xFFFFD700) else themeColors.buttonSecondaryText,
                            maxLines = 1
                        )
                    }
                }
            }

            Spacer(modifier = Modifier.height(24.dp))

            // Credits / info
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(themeColors.hudPanelBg, RoundedCornerShape(14.dp))
                    .border(1.dp, themeColors.hudPanelBorder, RoundedCornerShape(14.dp))
                    .padding(20.dp),
                horizontalAlignment = Alignment.CenterHorizontally
            ) {
                Text(
                    text = "Cannon Ball Crusher",
                    fontSize = 16.sp,
                    fontWeight = FontWeight.Bold,
                    color = Color(0xFFFF6B35)
                )
                Text(
                    text = "Version 3.0",
                    fontSize = 13.sp,
                    color = themeColors.hudTextMuted
                )
                Spacer(modifier = Modifier.height(6.dp))
                Text(
                    text = "by Royals Studio",
                    fontSize = 12.sp,
                    color = themeColors.textDim
                )
            }

            Spacer(modifier = Modifier.weight(1f))

            // Back button
            Box(
                modifier = Modifier
                    .fillMaxWidth(0.45f)
                    .height(48.dp)
                    .clip(RoundedCornerShape(12.dp))
                    .background(themeColors.hudPanelBorder)
                    .border(1.dp, themeColors.hudPanelDark, RoundedCornerShape(12.dp))
                    .clickable { onBack() },
                contentAlignment = Alignment.Center
            ) {
                Text(
                    text = "BACK",
                    fontSize = 15.sp,
                    fontWeight = FontWeight.Bold,
                    color = themeColors.buttonSecondaryText,
                    letterSpacing = 2.sp
                )
            }

            Spacer(modifier = Modifier.height(16.dp))
        }
    }
}

@Composable
private fun SettingsCard(
    icon: String,
    label: String,
    checked: Boolean,
    onCheckedChange: (Boolean) -> Unit
) {
    val themeColors = LocalGameTheme.current
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(themeColors.hudPanelBg, RoundedCornerShape(14.dp))
            .border(1.dp, themeColors.hudPanelBorder, RoundedCornerShape(14.dp))
            .padding(horizontal = 20.dp, vertical = 16.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.SpaceBetween
    ) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            Text(text = icon, fontSize = 22.sp)
            Spacer(modifier = Modifier.width(14.dp))
            Text(
                text = label,
                fontSize = 17.sp,
                fontWeight = FontWeight.Medium,
                color = themeColors.hudTextPrimary
            )
        }
        Switch(
            checked = checked,
            onCheckedChange = onCheckedChange,
            colors = SwitchDefaults.colors(
                checkedThumbColor = Color.White,
                checkedTrackColor = Color(0xFF2ECC71),
                uncheckedThumbColor = themeColors.hudTextMuted,
                uncheckedTrackColor = themeColors.hudPanelBorder
            )
        )
    }
}
