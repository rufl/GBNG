package com.gamebuilder.saf;

import android.app.Activity;
import android.content.ContentResolver;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.provider.OpenableColumns;
import android.util.Log;

import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;

/**
 * Transparent trampoline activity: shows the system document picker
 * (ACTION_OPEN_DOCUMENT), copies every picked document into the app
 * external-files directory under SafImports, writes a saf-result.txt
 * state file the managed picker polls, then finishes.
 *
 * Line 1 of saf-result.txt is the state (done/cancelled/error), line 2 is
 * an error message, remaining lines are imported absolute file paths.
 */
public class SafBridgeActivity extends Activity {
    private static final String TAG = "GameBuilderSaf";
    private static final int REQ_OPEN = 0x5341;
    private static final String RESULT_FILE = "saf-result.txt";
    private static final String IMPORT_DIR = "SafImports";

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        if (savedInstanceState != null) return;
        String[] mimes = getIntent().getStringArrayExtra("mimes");
        boolean multi = getIntent().getBooleanExtra("multi", false);
        Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        if (mimes == null || mimes.length == 0) {
            intent.setType("*/*");
        } else {
            intent.setType(mimes[0]);
            if (mimes.length > 1) {
                intent.putExtra(Intent.EXTRA_MIME_TYPES, mimes);
            }
        }
        intent.putExtra(Intent.EXTRA_ALLOW_MULTIPLE, multi);
        try {
            startActivityForResult(intent, REQ_OPEN);
        } catch (Exception e) {
            fail(e);
        }
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode != REQ_OPEN) return;
        if (resultCode != RESULT_OK || data == null) {
            finishWith("cancelled", new ArrayList(), "");
            return;
        }
        try {
            ArrayList uris = new ArrayList();
            Uri single = data.getData();
            if (single != null) uris.add(single);
            if (data.getClipData() != null) {
                int count = data.getClipData().getItemCount();
                for (int i = 0; count > i; i++) {
                    Uri item = data.getClipData().getItemAt(i).getUri();
                    if (item != null && !uris.contains(item)) uris.add(item);
                }
            }
            ArrayList paths = new ArrayList();
            for (int i = 0; uris.size() > i; i++) {
                String copied = copyToImports((Uri) uris.get(i));
                if (copied != null) paths.add(copied);
            }
            if (paths.isEmpty()) {
                finishWith("error", paths, "No files could be imported.");
            } else {
                finishWith("done", paths, "");
            }
        } catch (Exception e) {
            fail(e);
        }
    }

    private String copyToImports(Uri uri) throws Exception {
        File dir = importDir();
        String name = queryDisplayName(uri);
        if (name == null || name.length() == 0) {
            name = "imported-file";
        }
        name = name.replaceAll("[^A-Za-z0-9._-]", "_");
        if (name.equals(".") || name.equals("..") || name.length() == 0) {
            name = "imported-file";
        }
        File out = new File(dir, name);
        int suffix = 1;
        while (out.exists()) {
            String base = name;
            String ext = "";
            int dot = name.lastIndexOf('.');
            if (dot > 0) {
                base = name.substring(0, dot);
                ext = name.substring(dot);
            }
            out = new File(dir, base + "-" + suffix + ext);
            suffix++;
        }
        ContentResolver resolver = getContentResolver();
        InputStream in = resolver.openInputStream(uri);
        if (in == null) return null;
        OutputStream os = new FileOutputStream(out);
        byte[] buf = new byte[8192];
        int read;
        while ((read = in.read(buf)) != -1) {
            os.write(buf, 0, read);
        }
        os.flush();
        os.close();
        in.close();
        return out.getAbsolutePath();
    }

    private String queryDisplayName(Uri uri) {
        Cursor cursor = null;
        try {
            cursor = getContentResolver().query(uri, null, null, null, null);
            if (cursor != null && cursor.moveToFirst()) {
                int index = cursor.getColumnIndex(OpenableColumns.DISPLAY_NAME);
                if (index >= 0) return cursor.getString(index);
            }
        } catch (Exception e) {
            Log.w(TAG, "display name query failed", e);
        } finally {
            if (cursor != null) cursor.close();
        }
        return uri.getLastPathSegment();
    }

    private File importDir() {
        File dir = new File(getExternalFilesDir(null), IMPORT_DIR);
        if (!dir.exists()) dir.mkdirs();
        return dir;
    }

    private void finishWith(String state, ArrayList paths, String error) {
        try {
            File dir = importDir();
            StringBuilder sb = new StringBuilder();
            sb.append(state).append("\n");
            sb.append(error == null ? "" : error.replace("\n", " ")).append("\n");
            for (int i = 0; paths.size() > i; i++) {
                sb.append((String) paths.get(i)).append("\n");
            }
            File tmp = new File(dir, RESULT_FILE + ".tmp");
            FileOutputStream fos = new FileOutputStream(tmp);
            fos.write(sb.toString().getBytes(StandardCharsets.UTF_8));
            fos.flush();
            fos.close();
            File dest = new File(dir, RESULT_FILE);
            if (dest.exists()) dest.delete();
            if (!tmp.renameTo(dest)) {
                Log.w(TAG, "rename result file failed");
            }
        } catch (Exception e) {
            Log.e(TAG, "write result file failed", e);
        }
        finish();
    }

    private void fail(Exception e) {
        Log.e(TAG, "SAF pick failed", e);
        finishWith("error", new ArrayList(), String.valueOf(e.getMessage()));
    }
}
