package com.royals.cannonballcrusher.screens

import androidx.compose.animation.core.*
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import com.royals.cannonballcrusher.ui.theme.LocalGameTheme
import kotlin.math.sin
import kotlin.random.Random

private data class StarData(val xFrac: Float, val yFrac: Float, val size: Float, val speed: Float)
private data class OrbData(
    val xFrac: Float, val yFrac: Float, val radius: Float,
    val color: Color, val phaseX: Float, val phaseY: Float
)

@Composable
fun AnimatedBackground(modifier: Modifier = Modifier) {
    val themeColors = LocalGameTheme.current

    val stars = remember {
        val r = Random(42)
        List(100) {
            StarData(r.nextFloat(), r.nextFloat(), r.nextFloat() * 1.8f + 0.5f, r.nextFloat() * 0.8f + 0.3f)
        }
    }

    val orbColors = remember(themeColors) { themeColors.orbColors }

    val orbs = remember(themeColors) {
        val r = Random(99)
        List(8) { i ->
            OrbData(
                r.nextFloat(), r.nextFloat(),
                25f + r.nextFloat() * 50f,
                orbColors[i % orbColors.size],
                r.nextFloat() * 6.28f, r.nextFloat() * 6.28f
            )
        }
    }

    val transition = rememberInfiniteTransition(label = "bg")
    val phase by transition.animateFloat(
        initialValue = 0f,
        targetValue = 6.2832f,
        animationSpec = infiniteRepeatable(
            animation = tween(10000, easing = LinearEasing),
            repeatMode = RepeatMode.Restart
        ),
        label = "phase"
    )

    Canvas(modifier = modifier.fillMaxSize()) {
        // Stars
        stars.forEachIndexed { i, star ->
            val twinkle = (sin(phase * star.speed + i * 0.7f) * 0.5f + 0.5f)
            drawCircle(
                color = themeColors.starColor.copy(alpha = twinkle * 0.55f),
                radius = star.size,
                center = Offset(star.xFrac * size.width, star.yFrac * size.height)
            )
        }

        // Floating orbs
        orbs.forEach { orb ->
            val ox = sin(phase + orb.phaseX) * 35f
            val oy = sin(phase * 0.7f + orb.phaseY) * 25f
            drawCircle(
                color = orb.color,
                radius = orb.radius,
                center = Offset(orb.xFrac * size.width + ox, orb.yFrac * size.height + oy)
            )
        }
    }
}
