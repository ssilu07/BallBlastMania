package com.royals.cannonballcrusher.ads

import android.app.Activity
import android.content.Context
import com.google.android.gms.ads.AdError
import com.google.android.gms.ads.AdRequest
import com.google.android.gms.ads.FullScreenContentCallback
import com.google.android.gms.ads.LoadAdError
import com.google.android.gms.ads.interstitial.InterstitialAd
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback
import com.royals.cannonballcrusher.BuildConfig

class InterstitialAdManager(context: Context) {

    private var interstitialAd: InterstitialAd? = null
    private var isLoading = false
    private var showCount = 0

    init {
        loadAd(context)
    }

    private fun loadAd(context: Context) {
        if (isLoading || interstitialAd != null) return
        isLoading = true

        InterstitialAd.load(
            context,
            BuildConfig.INTERSTITIAL_AD_UNIT_ID,
            AdRequest.Builder().build(),
            object : InterstitialAdLoadCallback() {
                override fun onAdLoaded(ad: InterstitialAd) {
                    interstitialAd = ad
                    isLoading = false
                }

                override fun onAdFailedToLoad(error: LoadAdError) {
                    interstitialAd = null
                    isLoading = false
                }
            }
        )
    }

    /**
     * Shows interstitial ad every 3rd call (to avoid annoying the user).
     * onDismissed is always called so navigation continues regardless.
     */
    fun showAdIfReady(activity: Activity, onDismissed: () -> Unit) {
        showCount++
        // Show ad every 3rd trigger
        if (showCount % 3 != 0) {
            onDismissed()
            return
        }

        val ad = interstitialAd
        if (ad == null) {
            onDismissed()
            loadAd(activity)
            return
        }

        ad.fullScreenContentCallback = object : FullScreenContentCallback() {
            override fun onAdDismissedFullScreenContent() {
                interstitialAd = null
                loadAd(activity)
                onDismissed()
            }

            override fun onAdFailedToShowFullScreenContent(error: AdError) {
                interstitialAd = null
                loadAd(activity)
                onDismissed()
            }
        }

        ad.show(activity)
    }
}
