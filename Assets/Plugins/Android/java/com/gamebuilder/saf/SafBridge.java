package com.gamebuilder.saf;

import android.app.Activity;
import android.content.Intent;
import android.util.Log;

/**
 * Entry point called from managed code through JNI. Launches the transparent
 * SafBridgeActivity trampoline, which runs the Storage Access Framework
 * document picker and copies the chosen files into the app storage.
 */
public class SafBridge {
    private static final String TAG = "GameBuilderSaf";

    public static void openDocuments(Activity activity, String[] mimeTypes, boolean allowMultiple) {
        try {
            Intent intent = new Intent(activity, SafBridgeActivity.class);
            intent.putExtra("mimes", mimeTypes);
            intent.putExtra("multi", allowMultiple);
            activity.startActivity(intent);
        } catch (Exception e) {
            Log.e(TAG, "launch failed", e);
        }
    }
}
