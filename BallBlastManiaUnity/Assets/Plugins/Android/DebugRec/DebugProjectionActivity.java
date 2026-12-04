package com.royals.cannonballcrusher.debugrec;

import android.Manifest;
import android.app.Activity;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.media.projection.MediaProjectionManager;
import android.os.Build;
import android.os.Bundle;

public class DebugProjectionActivity extends Activity {
    private static final int REQ_NOTIF = 7101;
    private static final int REQ_CAPTURE = 7102;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);

        if (Build.VERSION.SDK_INT >= 33) {
            if (checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED) {
                requestPermissions(new String[]{Manifest.permission.POST_NOTIFICATIONS}, REQ_NOTIF);
                return;
            }
        }
        launchCapturePrompt();
    }

    @Override
    public void onRequestPermissionsResult(int requestCode, String[] permissions, int[] grantResults) {
        super.onRequestPermissionsResult(requestCode, permissions, grantResults);
        launchCapturePrompt();
    }

    private void launchCapturePrompt() {
        try {
            MediaProjectionManager mgr = (MediaProjectionManager) getSystemService(MEDIA_PROJECTION_SERVICE);
            if (mgr == null) {
                DebugRecorderBridge.postEvent("MediaProjection unavailable");
                finish();
                return;
            }
            startActivityForResult(mgr.createScreenCaptureIntent(), REQ_CAPTURE);
        } catch (Throwable t) {
            DebugRecorderBridge.postEvent("Capture prompt error: " + t.getMessage());
            finish();
        }
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode == REQ_CAPTURE) {
            if (resultCode == RESULT_OK && data != null) {
                DebugScreenRecordService.start(this, resultCode, data);
            } else {
                DebugRecorderBridge.postEvent("Screen capture cancelled");
            }
            finish();
        }
    }
}
