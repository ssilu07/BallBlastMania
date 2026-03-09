package com.royals.cannonballcrusher

import android.app.Activity
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.BackHandler
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.runtime.*
import androidx.compose.ui.platform.LocalContext
import com.google.android.gms.ads.MobileAds
import androidx.compose.runtime.CompositionLocalProvider
import com.royals.cannonballcrusher.ads.InterstitialAdManager
import com.royals.cannonballcrusher.ads.RewardedAdManager
import com.royals.cannonballcrusher.game.*
import com.royals.cannonballcrusher.screens.*
import com.royals.cannonballcrusher.ui.theme.CannonBallCrusherTheme
import com.royals.cannonballcrusher.ui.theme.GameTheme
import com.royals.cannonballcrusher.ui.theme.LocalGameTheme

class MainActivity : ComponentActivity() {

    private lateinit var rewardedAdManager: RewardedAdManager
    private lateinit var interstitialAdManager: InterstitialAdManager

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        MobileAds.initialize(this)
        rewardedAdManager = RewardedAdManager(this)
        interstitialAdManager = InterstitialAdManager(this)
        enableEdgeToEdge()
        setContent {
            CannonBallCrusherTheme {
                CannonBallCrusherApp(rewardedAdManager, interstitialAdManager)
            }
        }
    }
}

sealed class AppScreen {
    data object MainMenu : AppScreen()
    data object LevelSelect : AppScreen()
    data object Cannons : AppScreen()
    data object Settings : AppScreen()
    data class Game(val level: Int, val cannon: CannonType, val restartKey: Int = 0) : AppScreen()
    data class GameOver(val level: Int, val score: Int, val coinsEarned: Int, val stats: GameStats = GameStats()) : AppScreen()
    data class LevelComplete(val level: Int, val score: Int, val starsEarned: Int, val coinsEarned: Int, val stats: GameStats = GameStats()) : AppScreen()
}

@Composable
fun CannonBallCrusherApp(rewardedAdManager: RewardedAdManager, interstitialAdManager: InterstitialAdManager) {
    val context = LocalContext.current
    val activity = context as Activity
    val gamePreferences = remember { GamePreferences(context) }
    var currentScreen by remember { mutableStateOf<AppScreen>(AppScreen.MainMenu) }
    var gameTheme by remember { mutableStateOf(GameTheme.fromName(gamePreferences.selectedTheme)) }

    // Global back handler - navigate to menu instead of closing app
    BackHandler(enabled = currentScreen !is AppScreen.MainMenu) {
        currentScreen = AppScreen.MainMenu
    }

    CompositionLocalProvider(LocalGameTheme provides gameTheme.colors) {
    when (val screen = currentScreen) {
        is AppScreen.MainMenu -> {
            MainMenuScreen(
                totalStars = gamePreferences.totalStars,
                currentLevel = gamePreferences.currentLevel,
                gamePreferences = gamePreferences,
                onPlayClick = {
                    val level = gamePreferences.currentLevel
                    val cannon = gamePreferences.selectedCannon
                    currentScreen = AppScreen.Game(level, cannon)
                },
                onLevelsClick = { currentScreen = AppScreen.LevelSelect },
                onCannonsClick = { currentScreen = AppScreen.Cannons },
                onSettingsClick = { currentScreen = AppScreen.Settings }
            )
        }

        is AppScreen.Cannons -> {
            CannonsScreen(
                gamePreferences = gamePreferences,
                onBack = { currentScreen = AppScreen.MainMenu }
            )
        }

        is AppScreen.Settings -> {
            SettingsScreen(
                gamePreferences = gamePreferences,
                currentTheme = gameTheme,
                onThemeChanged = { newTheme ->
                    gamePreferences.selectedTheme = newTheme.name
                    gameTheme = newTheme
                },
                onBack = { currentScreen = AppScreen.MainMenu }
            )
        }

        is AppScreen.LevelSelect -> {
            LevelSelectScreen(
                gamePreferences = gamePreferences,
                onLevelSelected = { level ->
                    val cannon = gamePreferences.selectedCannon
                    currentScreen = AppScreen.Game(level, cannon)
                },
                onBack = { currentScreen = AppScreen.MainMenu }
            )
        }

        is AppScreen.Game -> {
            GameScreen(
                level = screen.level,
                cannonType = screen.cannon,
                gamePreferences = gamePreferences,
                onGameOver = { score, coinsEarned, stats ->
                    gamePreferences.saveHighScore(screen.level, score)
                    gamePreferences.addCoins(coinsEarned / 2) // half coins on game over
                    interstitialAdManager.showAdIfReady(activity) {
                        currentScreen = AppScreen.GameOver(screen.level, score, coinsEarned / 2, stats)
                    }
                },
                onLevelComplete = { score, coinsEarned, stats ->
                    gamePreferences.saveHighScore(screen.level, score)
                    gamePreferences.addCoins(coinsEarned) // full coins on level complete
                    val starsEarned = Levels.calculateStars(screen.level, score)
                    gamePreferences.addStars(starsEarned)
                    gamePreferences.currentLevel = screen.level + 1
                    interstitialAdManager.showAdIfReady(activity) {
                        currentScreen = AppScreen.LevelComplete(screen.level, score, starsEarned, coinsEarned, stats)
                    }
                },
                onRestart = {
                    val cannon = gamePreferences.selectedCannon
                    currentScreen = AppScreen.Game(screen.level, cannon, screen.restartKey + 1)
                },
                onBack = { currentScreen = AppScreen.MainMenu }
            )
        }

        is AppScreen.GameOver -> {
            GameOverScreen(
                score = screen.score,
                level = screen.level,
                coinsEarned = screen.coinsEarned,
                stats = screen.stats,
                onWatchAdForExtraCoins = { onRewarded ->
                    rewardedAdManager.showAd(activity) {
                        gamePreferences.addCoins(screen.coinsEarned) // double coins bonus
                        onRewarded()
                    }
                },
                onRetry = {
                    val cannon = gamePreferences.selectedCannon
                    currentScreen = AppScreen.Game(screen.level, cannon)
                },
                onMenu = { currentScreen = AppScreen.MainMenu }
            )
        }

        is AppScreen.LevelComplete -> {
            LevelCompleteScreen(
                score = screen.score,
                level = screen.level,
                starsEarned = screen.starsEarned,
                coinsEarned = screen.coinsEarned,
                stats = screen.stats,
                gamePreferences = gamePreferences,
                onWatchAdForReward = { onRewarded ->
                    rewardedAdManager.showAd(activity, onRewarded)
                },
                onNextLevel = {
                    val nextLevel = screen.level + 1
                    val cannon = gamePreferences.selectedCannon
                    currentScreen = AppScreen.Game(nextLevel, cannon)
                },
                onMenu = { currentScreen = AppScreen.MainMenu }
            )
        }
    }
    }
}
