package com.gamebuilder.saf;

import android.app.Activity;
import android.content.ContentResolver;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.provider.DocumentsContract;
import android.provider.OpenableColumns;
import android.util.Log;

import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.io.IOException;
import java.net.URLConnection;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.Set;

/**
 * Transparent trampoline activity for the system file and directory pickers.
 * Imports selected content into the app external-files directory under
 * SafImports, writes a saf-result.txt state file the managed picker polls,
 * then finishes.
 *
 * Line 1 of saf-result.txt is the state (done/cancelled/error), line 2 is
 * an error message, remaining lines are imported absolute file paths.
 */
public class SafBridgeActivity extends Activity {
    private static final String TAG = "GameBuilderSaf";
    private static final int REQ_OPEN = 0x5341;
    private static final int REQ_DIRECTORY = 0x5342;
    private static final String RESULT_FILE = "saf-result.txt";
    private static final String IMPORT_DIR = "SafImports";
    private static final String DIRECTORY_MIME = "vnd.android.document/directory";
    private static final String[] CHILD_COLUMNS = new String[] {
        DocumentsContract.Document.COLUMN_DOCUMENT_ID,
        DocumentsContract.Document.COLUMN_DISPLAY_NAME,
        DocumentsContract.Document.COLUMN_MIME_TYPE
    };

    private String operation;
    private String sourcePath;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        operation = savedInstanceState != null
            ? savedInstanceState.getString("operation")
            : getIntent().getStringExtra("mode");
        sourcePath = savedInstanceState != null
            ? savedInstanceState.getString("sourcePath")
            : getIntent().getStringExtra("sourcePath");
        if (savedInstanceState != null) return;
        cleanupStaleImports();
        if ("import".equals(operation) || "export".equals(operation)) {
            Intent treeIntent = new Intent(Intent.ACTION_OPEN_DOCUMENT_TREE);
            treeIntent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION |
                Intent.FLAG_GRANT_WRITE_URI_PERMISSION |
                Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION |
                Intent.FLAG_GRANT_PREFIX_URI_PERMISSION);
            try {
                startActivityForResult(treeIntent, REQ_DIRECTORY);
            } catch (Exception e) {
                fail(e);
            }
            return;
        }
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
    protected void onSaveInstanceState(Bundle outState) {
        outState.putString("operation", operation);
        outState.putString("sourcePath", sourcePath);
        super.onSaveInstanceState(outState);
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode == REQ_DIRECTORY) {
            onDirectoryResult(resultCode, data);
            return;
        }
        if (requestCode != REQ_OPEN) return;
        if (resultCode != RESULT_OK || data == null) {
            finishWith("cancelled", new ArrayList<String>(), "");
            return;
        }
        try {
            ArrayList<Uri> uris = new ArrayList<>();
            Uri single = data.getData();
            if (single != null) uris.add(single);
            if (data.getClipData() != null) {
                int count = data.getClipData().getItemCount();
                for (int i = 0; count > i; i++) {
                    Uri item = data.getClipData().getItemAt(i).getUri();
                    if (item != null && !uris.contains(item)) uris.add(item);
                }
            }
            ArrayList<String> paths = new ArrayList<>();
            for (int i = 0; uris.size() > i; i++) {
                String copied = copyToImports(uris.get(i));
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

    private void onDirectoryResult(int resultCode, Intent data) {
        if (resultCode != RESULT_OK || data == null || data.getData() == null) {
            finishWith("cancelled", new ArrayList<String>(), "");
            return;
        }
        Uri treeUri = data.getData();
        File importedDirectory = null;
        ArrayList<Uri> createdDocuments = new ArrayList<>();
        try {
            ArrayList<String> paths = new ArrayList<>();
            String rootDocumentId = DocumentsContract.getTreeDocumentId(treeUri);
            Uri rootDocumentUri = DocumentsContract.buildDocumentUriUsingTree(treeUri, rootDocumentId);
            if ("import".equals(operation)) {
                String name = queryDocumentName(treeUri, rootDocumentUri);
                importedDirectory = uniqueImportDirectory(name);
                copySafDirectoryToLocal(treeUri, rootDocumentUri, importedDirectory);
                paths.add(importedDirectory.getAbsolutePath());
            } else if ("export".equals(operation)) {
                File source = new File(sourcePath == null ? "" : sourcePath);
                File[] sourceEntries = source.listFiles();
                if (!source.isDirectory() || sourceEntries == null || sourceEntries.length == 0) {
                    throw new IOException("Export source folder is empty or unavailable.");
                }
                copyLocalDirectoryToSaf(treeUri, source, rootDocumentUri, createdDocuments);
            } else {
                throw new IOException("Unknown directory operation.");
            }
            finishWith("done", paths, "");
        } catch (Exception e) {
            if (importedDirectory != null && importedDirectory.exists()) deleteRecursively(importedDirectory);
            for (int i = createdDocuments.size() - 1; i >= 0; i--) {
                try {
                    DocumentsContract.deleteDocument(getContentResolver(), createdDocuments.get(i));
                } catch (Exception deleteError) {
                    Log.w(TAG, "could not roll back partial SAF export", deleteError);
                }
            }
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
        if (RESULT_FILE.equals(name) || (RESULT_FILE + ".tmp").equals(name)) {
            name = "imported-" + name;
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
        try (InputStream input = in; OutputStream output = new FileOutputStream(out)) {
            copyStream(input, output);
        } catch (Exception e) {
            if (out.exists()) out.delete();
            throw e;
        }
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

    private String queryDocumentName(Uri treeUri, Uri documentUri) {
        Cursor cursor = null;
        try {
            cursor = getContentResolver().query(documentUri,
                new String[] { DocumentsContract.Document.COLUMN_DISPLAY_NAME }, null, null, null);
            if (cursor != null && cursor.moveToFirst()) {
                int index = cursor.getColumnIndex(DocumentsContract.Document.COLUMN_DISPLAY_NAME);
                if (index >= 0) return cursor.getString(index);
            }
        } catch (Exception e) {
            Log.w(TAG, "directory display name query failed", e);
        } finally {
            if (cursor != null) cursor.close();
        }
        return "Imported folder";
    }

    private File uniqueImportDirectory(String requestedName) throws IOException {
        File parent = importDir();
        String name = sanitizeName(requestedName);
        if (name.length() == 0) name = "Imported folder";
        if (RESULT_FILE.equals(name) || (RESULT_FILE + ".tmp").equals(name)) {
            name = "Imported-" + name;
        }
        File candidate = new File(parent, name);
        int suffix = 1;
        while (candidate.exists()) {
            candidate = new File(parent, name + "-" + suffix++);
        }
        if (!candidate.mkdirs()) throw new IOException("Could not create import folder.");
        return candidate;
    }

    private void copySafDirectoryToLocal(Uri treeUri, Uri parentDocumentUri, File localDirectory)
            throws Exception {
        String parentId = DocumentsContract.getDocumentId(parentDocumentUri);
        Uri childrenUri = DocumentsContract.buildChildDocumentsUriUsingTree(treeUri, parentId);
        Cursor cursor = getContentResolver().query(childrenUri, CHILD_COLUMNS, null, null, null);
        if (cursor == null) throw new IOException("Could not read the selected folder.");
        try {
            while (cursor.moveToNext()) {
                String documentId = cursor.getString(0);
                String displayName = sanitizeName(cursor.getString(1));
                String mimeType = cursor.getString(2);
                if (displayName.length() == 0) continue;
                Uri childUri = DocumentsContract.buildDocumentUriUsingTree(treeUri, documentId);
                if (DIRECTORY_MIME.equals(mimeType)) {
                    File childDirectory = uniqueLocalChild(localDirectory, displayName);
                    if (!childDirectory.mkdir()) throw new IOException("Could not create imported subfolder.");
                    copySafDirectoryToLocal(treeUri, childUri, childDirectory);
                } else {
                    File childFile = uniqueLocalChild(localDirectory, displayName);
                    InputStream input = getContentResolver().openInputStream(childUri);
                    if (input == null) continue;
                    try (InputStream in = input; OutputStream out = new FileOutputStream(childFile)) {
                        copyStream(in, out);
                    } catch (Exception e) {
                        if (childFile.exists()) childFile.delete();
                        throw e;
                    }
                }
            }
        } finally {
            cursor.close();
        }
    }

    private File uniqueLocalChild(File parent, String requestedName) {
        String name = sanitizeName(requestedName);
        if (name.length() == 0) name = "Imported file";
        File candidate = new File(parent, name);
        int suffix = 1;
        while (candidate.exists()) {
            int dot = name.lastIndexOf('.');
            String base = dot > 0 ? name.substring(0, dot) : name;
            String extension = dot > 0 ? name.substring(dot) : "";
            candidate = new File(parent, base + "-" + suffix++ + extension);
        }
        return candidate;
    }

    private void copyLocalDirectoryToSaf(Uri treeUri, File sourceDirectory, Uri targetDocumentUri,
            ArrayList<Uri> createdDocuments) throws Exception {
        File[] children = sourceDirectory.listFiles();
        if (children == null) throw new IOException("Could not read export folder.");
        for (File child : children) {
            String name = uniqueSafChildName(treeUri, targetDocumentUri, child.getName());
            Uri childUri;
            if (child.isDirectory()) {
                childUri = DocumentsContract.createDocument(getContentResolver(), targetDocumentUri,
                    DIRECTORY_MIME, name);
                if (childUri == null) throw new IOException("Could not create export subfolder: " + name);
                createdDocuments.add(childUri);
                copyLocalDirectoryToSaf(treeUri, child, childUri, createdDocuments);
            } else if (child.isFile()) {
                String mimeType = URLConnection.guessContentTypeFromName(name);
                if (mimeType == null) mimeType = "application/octet-stream";
                childUri = DocumentsContract.createDocument(getContentResolver(), targetDocumentUri,
                    mimeType, name);
                if (childUri == null) throw new IOException("Could not create export file: " + name);
                createdDocuments.add(childUri);
                try (InputStream in = new java.io.FileInputStream(child)) {
                    OutputStream output = getContentResolver().openOutputStream(childUri);
                    if (output == null) {
                        throw new IOException("Could not write export file: " + name);
                    }
                    try (OutputStream out = output) {
                        copyStream(in, out);
                    }
                }
            }
        }
    }

    private String uniqueSafChildName(Uri treeUri, Uri parentDocumentUri, String requestedName)
            throws IOException {
        Set<String> names = new HashSet<>();
        String parentId = DocumentsContract.getDocumentId(parentDocumentUri);
        Uri childrenUri = DocumentsContract.buildChildDocumentsUriUsingTree(treeUri, parentId);
        Cursor cursor = getContentResolver().query(childrenUri,
            new String[] { DocumentsContract.Document.COLUMN_DISPLAY_NAME }, null, null, null);
        if (cursor == null) throw new IOException("Could not inspect destination folder.");
        try {
            int nameIndex = cursor.getColumnIndex(DocumentsContract.Document.COLUMN_DISPLAY_NAME);
            while (cursor.moveToNext()) {
                if (nameIndex >= 0) names.add(cursor.getString(nameIndex));
            }
        } finally {
            cursor.close();
        }
        String safeName = sanitizeName(requestedName);
        if (safeName.length() == 0) safeName = "Exported file";
        if (!names.contains(safeName)) return safeName;
        int dot = safeName.lastIndexOf('.');
        String base = dot > 0 ? safeName.substring(0, dot) : safeName;
        String extension = dot > 0 ? safeName.substring(dot) : "";
        int suffix = 1;
        String candidate;
        do {
            candidate = base + "-" + suffix++ + extension;
        } while (names.contains(candidate));
        return candidate;
    }

    private String sanitizeName(String name) {
        if (name == null) return "";
        StringBuilder safe = new StringBuilder();
        for (int i = 0; i < name.length(); i++) {
            char c = name.charAt(i);
            if (c == '/' || c == '\\' || Character.isISOControl(c)) safe.append('_');
            else safe.append(c);
        }
        String result = safe.toString().trim();
        return ".".equals(result) || "..".equals(result) ? "" : result;
    }

    private void copyStream(InputStream input, OutputStream output) throws IOException {
        byte[] buffer = new byte[8192];
        int read;
        while ((read = input.read(buffer)) != -1) output.write(buffer, 0, read);
        output.flush();
    }

    private void cleanupStaleImports() {
        File[] children = importDir().listFiles();
        if (children == null) return;
        long cutoff = System.currentTimeMillis() - 14L * 24L * 60L * 60L * 1000L;
        for (File child : children) {
            String name = child.getName();
            if (RESULT_FILE.equals(name) || (RESULT_FILE + ".tmp").equals(name)) continue;
            if (child.lastModified() > 0 && child.lastModified() < cutoff) deleteRecursively(child);
        }
    }

    private void deleteRecursively(File file) {
        if (file.isDirectory()) {
            File[] children = file.listFiles();
            if (children != null) {
                for (File child : children) deleteRecursively(child);
            }
        }
        if (!file.delete()) Log.w(TAG, "could not delete stale import: " + file);
    }

    private File importDir() {
        File base = getExternalFilesDir(null);
        File dir = new File(base == null ? getFilesDir() : base, IMPORT_DIR);
        if (!dir.exists() && !dir.mkdirs()) Log.w(TAG, "could not create import directory");
        return dir;
    }

    private void finishWith(String state, ArrayList<String> paths, String error) {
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
        finishWith("error", new ArrayList<String>(), String.valueOf(e.getMessage()));
    }
}
