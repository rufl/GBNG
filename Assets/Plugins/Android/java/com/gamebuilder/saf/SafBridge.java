package com.gamebuilder.saf;

import android.app.Activity;
import android.content.Intent;
import android.util.Log;
import android.content.Context;
import android.net.wifi.WifiManager;

/**
 * Entry point called from managed code through JNI. Launches the transparent
 * SafBridgeActivity trampoline, which runs the Storage Access Framework
 * document picker and copies the chosen files into the app storage.
 */
public class SafBridge {
    private static final String TAG = "GameBuilderSaf";
    private static WifiManager.MulticastLock sMulticastLock;

    public static void openDocuments(Activity activity, String[] mimeTypes, boolean allowMultiple) {
        try {
            Intent intent = new Intent(activity, SafBridgeActivity.class);
            intent.putExtra("mimes", mimeTypes);
            intent.putExtra("multi", allowMultiple);
            activity.startActivity(intent);
        } catch (Exception e) {
            Log.e(TAG, "launch failed", e);
            throw new IllegalStateException("Could not launch document picker.", e);
        }
    }

    public static void openDirectory(Activity activity, String mode, String sourcePath) {
        try {
            Intent intent = new Intent(activity, SafBridgeActivity.class);
            intent.putExtra("mode", mode);
            intent.putExtra("sourcePath", sourcePath);
            activity.startActivity(intent);
        } catch (Exception e) {
            Log.e(TAG, "directory picker launch failed", e);
            throw new IllegalStateException("Could not launch directory picker.", e);
        }
    }

    public static void acquireMulticastLock(Activity activity) {
        try {
            if (sMulticastLock != null && sMulticastLock.isHeld()) return;
            WifiManager wifi = (WifiManager) activity.getApplicationContext()
                .getSystemService(Context.WIFI_SERVICE);
            if (wifi == null) return;
            sMulticastLock = wifi.createMulticastLock("GameBuilderDiscovery");
            sMulticastLock.setReferenceCounted(false);
            sMulticastLock.acquire();
        } catch (Exception e) {
            Log.e(TAG, "multicast lock acquire failed", e);
        }
    }

    public static void releaseMulticastLock() {
        try {
            if (sMulticastLock != null && sMulticastLock.isHeld()) {
                sMulticastLock.release();
            }
        } catch (Exception e) {
            Log.e(TAG, "multicast lock release failed", e);
        }
    }
}
