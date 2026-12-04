package com.royals.cannonballcrusher.debugrec;

import android.app.Activity;
import android.content.Intent;

public final class DebugRecorderBridge {
    static volatile boolean sIsRecording = false;
    static volatile int sElapsedSeconds = 0;
    private static volatile String sLastEvent = "";

    private DebugRecorderBridge() {}

    public static void startRecording(final Activity activity) {
        if (activity == null) return;
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                Intent intent = new Intent(activity, DebugProjectionActivity.class);
                activity.startActivity(intent);
            }
        });
    }

    public static void stopRecording(final Activity activity) {
        if (activity == null) return;
        DebugScreenRecordService.stop(activity);
    }

    public static boolean isRecording() {
        return sIsRecording;
    }

    public static int getElapsedSeconds() {
        return sElapsedSeconds;
    }

    public static synchronized void postEvent(String msg) {
        sLastEvent = msg != null ? msg : "";
    }

    public static synchronized String consumeLastEvent() {
        String out = sLastEvent;
        sLastEvent = "";
        return out;
    }
}
