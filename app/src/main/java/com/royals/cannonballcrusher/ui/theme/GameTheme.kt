package com.royals.cannonballcrusher.ui.theme

import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.graphics.Color

data class GameThemeColors(
    // Background
    val bgPrimary: Color,
    val bgGradient: List<Color>,
    val starColor: Color,
    val orbColors: List<Color>,

    // Ground
    val groundTop: Color,
    val groundBottom: Color,
    val groundLine: Color,

    // HUD
    val hudPanelBg: Color,
    val hudPanelBorder: Color,
    val hudPanelDark: Color,
    val hudTextPrimary: Color,
    val hudTextMuted: Color,
    val hudTextAccent: Color,
    val overlayBg: Color,
    val toggleActiveBg: Color,
    val toggleInactiveBg: Color,

    // Progress bars
    val progressTrack: Color,
    val progressNormal: List<Color>,
    val progressBoss: List<Color>,
    val progressTetris: List<Color>,
    val progressSplitFrenzy: List<Color>,
    val progressMiniBoss: List<Color>,

    // Bullets - standard
    val bulletStdGlow: Color,
    val bulletStdBody: Color,
    val bulletStdCore: Color,
    // Bullets - critical
    val bulletCritGlow: Color,
    val bulletCritBody: Color,
    val bulletCritTrail: Color,
    // Bullets - mega blast
    val bulletMegaGlow: Color,
    val bulletMegaBody: Color,
    val bulletMegaCore: Color,
    val bulletMegaTrail: Color,

    // Ball tint
    val ballTint: Color,
    val ballTintStrength: Float,

    // Cannon wheels
    val wheelOuterRing: Color,
    val wheelMain: Color,
    val wheelInner: Color,
    val wheelSpoke: Color,
    val axleColor: Color,

    // Text variants
    val buttonSecondaryText: Color,
    val textDim: Color,

    // Effects
    val speedRushLines: Color,
    val coinGlow: Color,
    val warningColor: Color,
    val levelCompleteColor: Color,
    val levelCompleteScoreColor: Color,
)

fun Color.applyTint(tint: Color, strength: Float): Color {
    if (strength <= 0f) return this
    val s = strength.coerceIn(0f, 1f)
    return Color(
        red = red * (1f - s) + tint.red * s,
        green = green * (1f - s) + tint.green * s,
        blue = blue * (1f - s) + tint.blue * s,
        alpha = alpha
    )
}

enum class GameTheme(
    val displayName: String,
    val previewColors: List<Color>,
    val colors: GameThemeColors
) {
    SPACE_DARK(
        displayName = "Space",
        previewColors = listOf(Color(0xFF060D18), Color(0xFF0D1B30), Color(0xFF1E3A5F)),
        colors = GameThemeColors(
            bgPrimary = Color(0xFF060D18),
            bgGradient = listOf(Color(0xFF060D18), Color(0xFF0D1B30), Color(0xFF0A1525), Color(0xFF060D18)),
            starColor = Color.White,
            orbColors = listOf(
                Color(0x18E74C3C), Color(0x183498DB), Color(0x182ECC71),
                Color(0x18F1C40F), Color(0x189B59B6), Color(0x18E91E63),
                Color(0x1800BCD4), Color(0x18FF5722)
            ),
            groundTop = Color(0xFF0A1628),
            groundBottom = Color(0xFF060E1A),
            groundLine = Color(0xFF1E3A5F),
            hudPanelBg = Color(0xFF0E1620),
            hudPanelBorder = Color(0xFF1A2535),
            hudPanelDark = Color(0xFF0D1520),
            hudTextPrimary = Color.White,
            hudTextMuted = Color(0xFF5D7A9A),
            hudTextAccent = Color(0xFF7D8A9A),
            overlayBg = Color(0xEE000000),
            toggleActiveBg = Color(0xFF1A2A20),
            toggleInactiveBg = Color(0xFF1A1A20),
            progressTrack = Color(0xFF1A2332),
            progressNormal = listOf(Color(0xFF3498DB), Color(0xFF2ECC71)),
            progressBoss = listOf(Color(0xFFFF4444), Color(0xFFFF8800)),
            progressTetris = listOf(Color(0xFF00BCD4), Color(0xFF26C6DA)),
            progressSplitFrenzy = listOf(Color(0xFFFF1744), Color(0xFFFF5252)),
            progressMiniBoss = listOf(Color(0xFFFF8800), Color(0xFFFFAA33)),
            bulletStdGlow = Color(0x33FFAA00),
            bulletStdBody = Color(0xFFFFCC00),
            bulletStdCore = Color(0xFFFFFFA0),
            bulletCritGlow = Color(0x44FF2222),
            bulletCritBody = Color(0xFFFF4444),
            bulletCritTrail = Color(0x55FF4444),
            bulletMegaGlow = Color(0x44FF6F00),
            bulletMegaBody = Color(0xFFFF8F00),
            bulletMegaCore = Color(0xFFFFCC80),
            bulletMegaTrail = Color(0x55FF6F00),
            ballTint = Color.White,
            ballTintStrength = 0f,
            wheelOuterRing = Color(0xFF1A1A1A),
            wheelMain = Color(0xFF333333),
            wheelInner = Color(0xFF444444),
            wheelSpoke = Color(0xFF666666),
            axleColor = Color(0xFF444444),
            buttonSecondaryText = Color(0xFFBDC3C7),
            textDim = Color(0xFF3D5066),
            speedRushLines = Color(0xFFFF5722),
            coinGlow = Color(0xFFFFD700),
            warningColor = Color(0xFFFF2222),
            levelCompleteColor = Color(0xFF2ECC71),
            levelCompleteScoreColor = Color(0xFFFFD700),
        )
    ),

    CANDY(
        displayName = "Candy",
        previewColors = listOf(Color(0xFFFFE0F0), Color(0xFFFF69B4), Color(0xFFAA66CC)),
        colors = GameThemeColors(
            // Light pink/lavender sky
            bgPrimary = Color(0xFFFFF0F5),
            bgGradient = listOf(Color(0xFFFFF0F5), Color(0xFFFFE0EC), Color(0xFFF0D0FF), Color(0xFFFFE8F0)),
            starColor = Color(0xFFFF69B4),
            orbColors = listOf(
                Color(0x25FF69B4), Color(0x25AA66CC), Color(0x25FF6B9D),
                Color(0x25FFB347), Color(0x25FF6EB4), Color(0x2587CEEB),
                Color(0x25DDA0DD), Color(0x25FF9999)
            ),
            groundTop = Color(0xFFFFD6E8),
            groundBottom = Color(0xFFFFC0D8),
            groundLine = Color(0xFFFF69B4),
            hudPanelBg = Color(0xDDFFFFFF),
            hudPanelBorder = Color(0xFFFFB6D3),
            hudPanelDark = Color(0xCCFFE8F0),
            hudTextPrimary = Color(0xFF2D1B30),
            hudTextMuted = Color(0xFF996688),
            hudTextAccent = Color(0xFFAA4488),
            overlayBg = Color(0xDD442233),
            toggleActiveBg = Color(0xFFE8FFE8),
            toggleInactiveBg = Color(0xFFFFE8EE),
            progressTrack = Color(0xFFFFD0E0),
            progressNormal = listOf(Color(0xFFFF69B4), Color(0xFFAA66CC)),
            progressBoss = listOf(Color(0xFFFF4444), Color(0xFFFF6B6B)),
            progressTetris = listOf(Color(0xFF87CEEB), Color(0xFFADD8E6)),
            progressSplitFrenzy = listOf(Color(0xFFFF1493), Color(0xFFFF69B4)),
            progressMiniBoss = listOf(Color(0xFFFF8C00), Color(0xFFFFAA44)),
            bulletStdGlow = Color(0x33FF69B4),
            bulletStdBody = Color(0xFFFF1493),
            bulletStdCore = Color(0xFFFFFFFF),
            bulletCritGlow = Color(0x44FF0066),
            bulletCritBody = Color(0xFFFF0066),
            bulletCritTrail = Color(0x55FF0066),
            bulletMegaGlow = Color(0x44AA00FF),
            bulletMegaBody = Color(0xFFAA00FF),
            bulletMegaCore = Color(0xFFE0BBFF),
            bulletMegaTrail = Color(0x55AA00FF),
            ballTint = Color(0xFFFFCCEE),
            ballTintStrength = 0.08f,
            wheelOuterRing = Color(0xFFAA6688),
            wheelMain = Color(0xFFCC88AA),
            wheelInner = Color(0xFFDD99BB),
            wheelSpoke = Color(0xFFBB7799),
            axleColor = Color(0xFFCC88AA),
            buttonSecondaryText = Color(0xFF663355),
            textDim = Color(0xFFBB99AA),
            speedRushLines = Color(0xFFFF1493),
            coinGlow = Color(0xFFFFD700),
            warningColor = Color(0xFFFF0055),
            levelCompleteColor = Color(0xFFAA66CC),
            levelCompleteScoreColor = Color(0xFFFFD700),
        )
    ),

    SUNSET(
        displayName = "Sunset",
        previewColors = listOf(Color(0xFFFFF3E0), Color(0xFFFF9800), Color(0xFFFF5722)),
        colors = GameThemeColors(
            // Warm peach/golden sky
            bgPrimary = Color(0xFFFFF8E8),
            bgGradient = listOf(Color(0xFFFFF8E8), Color(0xFFFFE8CC), Color(0xFFFFD8B0), Color(0xFFFFE0C0)),
            starColor = Color(0xFFFF8C00),
            orbColors = listOf(
                Color(0x22FF6B35), Color(0x22FF9800), Color(0x22FFD54F),
                Color(0x22FF5722), Color(0x22FF7043), Color(0x22FFAB40),
                Color(0x22FF8A65), Color(0x22FFB74D)
            ),
            groundTop = Color(0xFFFFDDBB),
            groundBottom = Color(0xFFFFCC99),
            groundLine = Color(0xFFFF9800),
            hudPanelBg = Color(0xDDFFFFFF),
            hudPanelBorder = Color(0xFFFFCC80),
            hudPanelDark = Color(0xCCFFF0DD),
            hudTextPrimary = Color(0xFF3E2723),
            hudTextMuted = Color(0xFF997744),
            hudTextAccent = Color(0xFFBB6600),
            overlayBg = Color(0xDD332200),
            toggleActiveBg = Color(0xFFE8FFE8),
            toggleInactiveBg = Color(0xFFFFEEDD),
            progressTrack = Color(0xFFFFDDBB),
            progressNormal = listOf(Color(0xFFFF9800), Color(0xFFFF5722)),
            progressBoss = listOf(Color(0xFFFF3D00), Color(0xFFFF6E40)),
            progressTetris = listOf(Color(0xFFFFB300), Color(0xFFFFCA28)),
            progressSplitFrenzy = listOf(Color(0xFFFF5722), Color(0xFFFF8A65)),
            progressMiniBoss = listOf(Color(0xFFFF6D00), Color(0xFFFF9100)),
            bulletStdGlow = Color(0x33FF6D00),
            bulletStdBody = Color(0xFFFF6D00),
            bulletStdCore = Color(0xFFFFFFFF),
            bulletCritGlow = Color(0x44FF3D00),
            bulletCritBody = Color(0xFFFF3D00),
            bulletCritTrail = Color(0x55FF3D00),
            bulletMegaGlow = Color(0x44DD2C00),
            bulletMegaBody = Color(0xFFDD2C00),
            bulletMegaCore = Color(0xFFFFAB91),
            bulletMegaTrail = Color(0x55DD2C00),
            ballTint = Color(0xFFFFE0B2),
            ballTintStrength = 0.1f,
            wheelOuterRing = Color(0xFF8D6E4A),
            wheelMain = Color(0xFFAA8855),
            wheelInner = Color(0xFFBB9966),
            wheelSpoke = Color(0xFF997744),
            axleColor = Color(0xFFAA8855),
            buttonSecondaryText = Color(0xFF664422),
            textDim = Color(0xFFBB9977),
            speedRushLines = Color(0xFFFF5722),
            coinGlow = Color(0xFFFFD700),
            warningColor = Color(0xFFFF1744),
            levelCompleteColor = Color(0xFFFF9800),
            levelCompleteScoreColor = Color(0xFFFFD700),
        )
    ),

    ARCTIC(
        displayName = "Arctic",
        previewColors = listOf(Color(0xFFE8F4FD), Color(0xFF81D4FA), Color(0xFF4FC3F7)),
        colors = GameThemeColors(
            // Light icy blue sky
            bgPrimary = Color(0xFFE8F4FD),
            bgGradient = listOf(Color(0xFFE8F4FD), Color(0xFFD0EAFF), Color(0xFFBBDEFF), Color(0xFFD8EFFF)),
            starColor = Color(0xFF4FC3F7),
            orbColors = listOf(
                Color(0x2281D4FA), Color(0x224FC3F7), Color(0x2229B6F6),
                Color(0x2280DEEA), Color(0x2226C6DA), Color(0x2200BCD4),
                Color(0x22B3E5FC), Color(0x2240C4FF)
            ),
            groundTop = Color(0xFFC8E6FF),
            groundBottom = Color(0xFFB0D8F0),
            groundLine = Color(0xFF4FC3F7),
            hudPanelBg = Color(0xDDFFFFFF),
            hudPanelBorder = Color(0xFF90CAF9),
            hudPanelDark = Color(0xCCE3F2FD),
            hudTextPrimary = Color(0xFF0D2137),
            hudTextMuted = Color(0xFF5588AA),
            hudTextAccent = Color(0xFF1976D2),
            overlayBg = Color(0xDD112233),
            toggleActiveBg = Color(0xFFE0F7FA),
            toggleInactiveBg = Color(0xFFE3F2FD),
            progressTrack = Color(0xFFBBDEFF),
            progressNormal = listOf(Color(0xFF29B6F6), Color(0xFF26C6DA)),
            progressBoss = listOf(Color(0xFFEF5350), Color(0xFFFF7043)),
            progressTetris = listOf(Color(0xFF26C6DA), Color(0xFF4DD0E1)),
            progressSplitFrenzy = listOf(Color(0xFFEF5350), Color(0xFFE57373)),
            progressMiniBoss = listOf(Color(0xFFFF9800), Color(0xFFFFB74D)),
            bulletStdGlow = Color(0x3329B6F6),
            bulletStdBody = Color(0xFF29B6F6),
            bulletStdCore = Color(0xFFFFFFFF),
            bulletCritGlow = Color(0x440091EA),
            bulletCritBody = Color(0xFF0091EA),
            bulletCritTrail = Color(0x550091EA),
            bulletMegaGlow = Color(0x4400B8D4),
            bulletMegaBody = Color(0xFF00B8D4),
            bulletMegaCore = Color(0xFFB2EBF2),
            bulletMegaTrail = Color(0x5500B8D4),
            ballTint = Color(0xFFBBDEFF),
            ballTintStrength = 0.1f,
            wheelOuterRing = Color(0xFF5588AA),
            wheelMain = Color(0xFF6699BB),
            wheelInner = Color(0xFF77AACC),
            wheelSpoke = Color(0xFF5588AA),
            axleColor = Color(0xFF6699BB),
            buttonSecondaryText = Color(0xFF335566),
            textDim = Color(0xFF99BBCC),
            speedRushLines = Color(0xFF29B6F6),
            coinGlow = Color(0xFFFFD700),
            warningColor = Color(0xFFEF5350),
            levelCompleteColor = Color(0xFF29B6F6),
            levelCompleteScoreColor = Color(0xFFFFD700),
        )
    );

    companion object {
        fun fromName(name: String): GameTheme =
            entries.find { it.name == name } ?: SPACE_DARK
    }
}

val LocalGameTheme = staticCompositionLocalOf { GameTheme.SPACE_DARK.colors }
