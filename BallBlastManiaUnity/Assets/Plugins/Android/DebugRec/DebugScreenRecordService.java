package com.royals.cannonballcrusher.debugrec;

import android.app.Activity;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.app.Service;
import android.content.ContentValues;
import android.content.Context;
import android.content.Intent;
import android.content.pm.ServiceInfo;
import android.hardware.display.DisplayManager;
import android.hardware.display.VirtualDisplay;
import android.media.MediaRecorder;
import android.media.MediaScannerConnection;
import android.media.projection.MediaProjection;
import android.media.projection.MediaProjectionManager;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.os.Handler;
import android.os.IBinder;
import android.os.Looper;
import android.os.ParcelFileDescriptor;
import android.provider.MediaStore;
import android.util.DisplayMetrics;
import android.view.Surface;
import android.view.WindowManager;

import java.io.File;
import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.Locale;

public class DebugScreenRecordService extends Service {
    public static final String ACTION_START = "com.royals.cannonballcrusher.debugrec.START";
    public static final String ACTION_STOP = "com.royals.cannonballcrusher.debugrec.STOP";
    public static final String EXTRA_CODE = "result_code";
    public static final String EXTRA_DATA = "result_data";

    private static final String CHANNEL_ID = "bb_debug_recorder";
    private static final int NOTIF_ID = 4199;

    private final Handler mainHandler = new Handler(Looper.getMainLooper());
    private MediaProjection mediaProjection;
    private VirtualDisplay virtualDisplay;
    private MediaRecorder mediaRecorder;
    private ParcelFileDescriptor outputPfd;
    private Uri pendingUri;
    private File legacyFile;
    private String currentFileName = "";
    private long startTimeMs = 0L;
    private boolean isStopping = false;

    public static void start(Context context, int resultCode, Intent data) {
        Intent intent = new Intent(context, DebugScreenRecordService.class);
        intent.setAction(ACTION_START);
        intent.putExtra(EXTRA_CODE, resultCode);
        intent.putExtra(EXTRA_DATA, data);
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            context.startForegroundService(intent);
        } else {
            context.startService(intent);
        }
    }

    public static void stop(Context context) {
        Intent intent = new Intent(context, DebugScreenRecordService.class);
        intent.setAction(ACTION_STOP);
        context.startService(intent);
    }

    private final Runnable ticker = new Runnable() {
        @Override
        public void run() {
            if (mediaRecorder != null && !isStopping) {
                DebugRecorderBridge.sElapsedSeconds = (int) ((System.currentTimeMillis() - startTimeMs) / 1000L);
                mainHandler.postDelayed(this, 500L);
            }
        }
    };

    private final MediaProjection.Callback projectionCallback = new MediaProjection.Callback() {
        @Override
        public void onStop() {
            mainHandler.post(new Runnable() {
                @Override
                public void run() {
                    stopAndSave(true);
                }
            });
        }
    };

    @Override
    public IBinder onBind(Intent intent) {
        return null;
    }

    @Override
    @SuppressWarnings("deprecation")
    public int onStartCommand(Intent intent, int flags, int startId) {
        if (intent == null) return START_NOT_STICKY;
        String action = intent.getAction();
        if (ACTION_START.equals(action)) {
            int code = intent.getIntExtra(EXTRA_CODE, Activity.RESULT_CANCELED);
            Intent data = Build.VERSION.SDK_INT >= 33
                    ? intent.getParcelableExtra(EXTRA_DATA, Intent.class)
                    : intent.getParcelableExtra(EXTRA_DATA);
            if (code == Activity.RESULT_OK && data != null) {
                beginForeground();
                startRecording(code, data);
            } else {
                DebugRecorderBridge.postEvent("Screen capture denied");
                stopSelf();
            }
        } else if (ACTION_STOP.equals(action)) {
            stopAndSave(false);
        }
        return START_NOT_STICKY;
    }

    @SuppressWarnings("deprecation")
    private void beginForeground() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            NotificationManager mgr = (NotificationManager) getSystemService(NOTIFICATION_SERVICE);
            if (mgr != null && mgr.getNotificationChannel(CHANNEL_ID) == null) {
                NotificationChannel ch = new NotificationChannel(
                        CHANNEL_ID, "Ball Blast Auto Recorder", NotificationManager.IMPORTANCE_LOW);
                mgr.createNotificationChannel(ch);
            }
        }

        Intent stopIntent = new Intent(this, DebugScreenRecordService.class);
        stopIntent.setAction(ACTION_STOP);
        int pendingFlags = PendingIntent.FLAG_UPDATE_CURRENT;
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.M) {
            pendingFlags |= PendingIntent.FLAG_IMMUTABLE;
        }
        PendingIntent stopPending = PendingIntent.getService(this, 1, stopIntent, pendingFlags);

        Notification.Builder builder = Build.VERSION.SDK_INT >= Build.VERSION_CODES.O
                ? new Notification.Builder(this, CHANNEL_ID)
                : new Notification.Builder(this);

        Notification notification = builder
                .setContentTitle("Ball Blast 3D Auto-Recorder")
                .setContentText("Recording gameplay MP4...")
                .setSmallIcon(android.R.drawable.presence_video_online)
                .setOngoing(true)
                .addAction(android.R.drawable.ic_media_pause, "Stop & Save", stopPending)
                .build();

        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
            startForeground(NOTIF_ID, notification, ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PROJECTION);
        } else {
            startForeground(NOTIF_ID, notification);
        }
    }

    @SuppressWarnings("deprecation")
    private void startRecording(int resultCode, Intent data) {
        if (mediaRecorder != null) return;
        isStopping = false;

        try {
            MediaProjectionManager mgr = (MediaProjectionManager) getSystemService(MEDIA_PROJECTION_SERVICE);
            mediaProjection = mgr.getMediaProjection(resultCode, data);
            if (mediaProjection == null) {
                DebugRecorderBridge.postEvent("MediaProjection failed");
                stopSelf();
                return;
            }
            mediaProjection.registerCallback(projectionCallback, mainHandler);

            int[] metrics = resolveVideoMetrics();
            int recW = metrics[0];
            int recH = metrics[1];
            int dpi = metrics[2];

            String ts = new SimpleDateFormat("yyyyMMdd_HHmmss", Locale.US).format(new Date());
            currentFileName = "BallBlast3D_" + ts + ".mp4";

            MediaRecorder rec = Build.VERSION.SDK_INT >= Build.VERSION_CODES.S
                    ? new MediaRecorder(this)
                    : new MediaRecorder();

            rec.setVideoSource(MediaRecorder.VideoSource.SURFACE);
            rec.setOutputFormat(MediaRecorder.OutputFormat.MPEG_4);
            rec.setVideoEncoder(MediaRecorder.VideoEncoder.H264);
            rec.setVideoEncodingBitRate(8000000);
            rec.setVideoFrameRate(30);
            rec.setVideoSize(recW, recH);

            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                ContentValues cv = new ContentValues();
                cv.put(MediaStore.Video.Media.DISPLAY_NAME, currentFileName);
                cv.put(MediaStore.Video.Media.MIME_TYPE, "video/mp4");
                cv.put(MediaStore.Video.Media.RELATIVE_PATH, Environment.DIRECTORY_MOVIES + "/BallBlastMania");
                cv.put(MediaStore.Video.Media.IS_PENDING, 1);

                pendingUri = getContentResolver().insert(MediaStore.Video.Media.EXTERNAL_CONTENT_URI, cv);
                if (pendingUri == null) throw new IllegalStateException("MediaStore insert failed");
                outputPfd = getContentResolver().openFileDescriptor(pendingUri, "w");
                if (outputPfd == null) throw new IllegalStateException("Failed to open video descriptor");
                rec.setOutputFile(outputPfd.getFileDescriptor());
            } else {
                File dir = new File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_MOVIES), "BallBlastMania");
                if (!dir.exists()) dir.mkdirs();
                legacyFile = new File(dir, currentFileName);
                rec.setOutputFile(legacyFile.getAbsolutePath());
            }

            rec.prepare();
            Surface surface = rec.getSurface();
            virtualDisplay = mediaProjection.createVirtualDisplay(
                    "BallBlast3DRec",
                    recW, recH, dpi,
                    DisplayManager.VIRTUAL_DISPLAY_FLAG_AUTO_MIRROR,
                    surface, null, mainHandler
            );

            rec.start();
            mediaRecorder = rec;
            startTimeMs = System.currentTimeMillis();
            DebugRecorderBridge.sIsRecording = true;
            DebugRecorderBridge.sElapsedSeconds = 0;
            DebugRecorderBridge.postEvent("Recording started...");
            mainHandler.post(ticker);
        } catch (Throwable t) {
            cleanup(false, true);
            DebugRecorderBridge.sIsRecording = false;
            DebugRecorderBridge.postEvent("Rec error: " + t.getMessage());
            stopForegroundCompat();
            stopSelf();
        }
    }

    private void stopAndSave(boolean fromCallback) {
        if (isStopping) return;
        isStopping = true;
        mainHandler.removeCallbacks(ticker);

        boolean savedOk = false;
        try {
            if (mediaRecorder != null) {
                try {
                    mediaRecorder.stop();
                    savedOk = true;
                } catch (RuntimeException ignored) {
                    savedOk = false;
                }
            }
        } finally {
            cleanup(savedOk, !fromCallback);
            DebugRecorderBridge.sIsRecording = false;
            DebugRecorderBridge.sElapsedSeconds = 0;
            if (savedOk) {
                DebugRecorderBridge.postEvent("Saved: Movies/BallBlastMania/" + currentFileName);
            } else {
                DebugRecorderBridge.postEvent("Recording too short / cancelled");
            }
            stopForegroundCompat();
            stopSelf();
        }
    }

    private void cleanup(boolean savePending, boolean unregisterCb) {
        try { if (virtualDisplay != null) virtualDisplay.release(); } catch (Throwable ignored) {}
        virtualDisplay = null;

        try {
            if (mediaRecorder != null) {
                mediaRecorder.reset();
                mediaRecorder.release();
            }
        } catch (Throwable ignored) {}
        mediaRecorder = null;

        try { if (outputPfd != null) outputPfd.close(); } catch (Throwable ignored) {}
        outputPfd = null;

        if (pendingUri != null) {
            try {
                if (savePending && Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                    ContentValues cv = new ContentValues();
                    cv.put(MediaStore.Video.Media.IS_PENDING, 0);
                    getContentResolver().update(pendingUri, cv, null, null);
                } else if (!savePending) {
                    getContentResolver().delete(pendingUri, null, null);
                }
            } catch (Throwable ignored) {}
        }
        pendingUri = null;

        if (legacyFile != null) {
            if (savePending) {
                MediaScannerConnection.scanFile(this, new String[]{legacyFile.getAbsolutePath()}, new String[]{"video/mp4"}, null);
            } else {
                legacyFile.delete();
            }
        }
        legacyFile = null;

        if (mediaProjection != null) {
            try {
                if (unregisterCb) mediaProjection.unregisterCallback(projectionCallback);
                mediaProjection.stop();
            } catch (Throwable ignored) {}
        }
        mediaProjection = null;
    }

    @SuppressWarnings("deprecation")
    private void stopForegroundCompat() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.N) {
            stopForeground(STOP_FOREGROUND_REMOVE);
        } else {
            stopForeground(true);
        }
    }

    @SuppressWarnings("deprecation")
    private int[] resolveVideoMetrics() {
        WindowManager wm = (WindowManager) getSystemService(WINDOW_SERVICE);
        int rawW, rawH, dpi;
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
            android.graphics.Rect b = wm.getCurrentWindowMetrics().getBounds();
            rawW = b.width();
            rawH = b.height();
            dpi = getResources().getConfiguration().densityDpi;
        } else {
            DisplayMetrics dm = new DisplayMetrics();
            wm.getDefaultDisplay().getRealMetrics(dm);
            rawW = dm.widthPixels;
            rawH = dm.heightPixels;
            dpi = dm.densityDpi;
        }
        float scale = rawW > 1080 ? (1080f / rawW) : 1f;
        int targetW = Math.max(320, (((int) (rawW * scale)) / 16) * 16);
        int targetH = Math.max(480, (((int) (rawH * scale)) / 16) * 16);
        return new int[]{targetW, targetH, dpi};
    }

    @Override
    public void onDestroy() {
        mainHandler.removeCallbacks(ticker);
        cleanup(false, true);
        super.onDestroy();
    }
}
