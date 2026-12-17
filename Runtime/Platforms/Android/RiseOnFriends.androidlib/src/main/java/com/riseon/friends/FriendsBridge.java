package com.riseon.friend;

import android.app.Activity;
import android.app.Fragment;
import android.content.Intent;
import android.os.Bundle;
import com.google.android.gms.common.api.ApiException;
import com.google.android.gms.games.PlayGames;
import com.google.android.gms.games.PlayerBuffer;
import com.google.android.gms.games.FriendsResolutionRequiredException;
import org.json.JSONArray;
import org.json.JSONObject;

/** Copies cumulative PGS buffers before releasing them. No native token leaves this bridge. */
public final class FriendsBridge {
    public interface Callback { void complete(String json); }
    private final Activity activity;
    private int seen, lastCount;
    private volatile long epoch;
    private volatile boolean disposed;
    public FriendsBridge(Activity activity) { this.activity = activity; }
    public void invalidate() { ++epoch; seen = 0; }
    public void dispose() { disposed = true; invalidate(); }
    public void check(boolean resume, Callback callback) {
        if (!resume || lastCount == 0) { success(callback, 0); return; }
        probe(false, callback);
    }
    public void request(Callback callback) { probe(true, callback); }
    private void probe(boolean prompt, Callback callback) {
        final long owner = epoch;
        activity.runOnUiThread(() -> {
            try {
                // One entry is the vendor Unity plugin's consent probe, not a list page limit.
                PlayGames.getPlayersClient(activity).loadFriends(prompt ? 1 : Math.max(1, lastCount), true).addOnCompleteListener(task -> {
                    if (task.isCanceled()) { failure(callback, "Canceled", null); return; }
                    if (!task.isSuccessful()) {
                        if (disposed || owner != epoch) { failure(callback, "StaleSession", null); return; }
                        Exception error = task.getException();
                        if (prompt && error instanceof FriendsResolutionRequiredException) {
                            try {
                                ResultFragment fragment = ResultFragment.attach(activity, callback);
                                if (fragment == null) return;
                                fragment.consent = true;
                                fragment.retry = () -> { if (disposed || owner != epoch) failure(callback, "StaleSession", null); else probe(false, callback); };
                                fragment.startIntentSenderForResult(((FriendsResolutionRequiredException)error).getResolution().getIntentSender(), 1, null, 0, 0, 0, null);
                            } catch (Exception launchError) { ResultFragment.abort(activity); failure(callback, "Unavailable", launchError); }
                        } else failure(callback, error instanceof FriendsResolutionRequiredException ? "ConsentRequired" : "Unavailable", error);
                        return;
                    }
                    PlayerBuffer buffer = task.getResult().get();
                    try { if (disposed || owner != epoch) failure(callback, "StaleSession", null); else success(callback, 2); } finally { if (buffer != null) buffer.release(); }
                });
            } catch (Exception error) { failure(callback, "Unavailable", error); }
        });
    }
    public void load(int count, boolean first, boolean force, Callback callback) {
        final long owner = epoch; lastCount = count;
        activity.runOnUiThread(() -> {
            try {
                var client = PlayGames.getPlayersClient(activity);
                var request = first ? client.loadFriends(count, force) : client.loadMoreFriends(count);
                request.addOnCompleteListener(task -> {
                    if (task.isCanceled()) { failure(callback, "Canceled", null); return; }
                    if (!task.isSuccessful()) { Exception error = task.getException(); failure(callback, error instanceof FriendsResolutionRequiredException ? "ConsentRequired" : "Unavailable", error); return; }
                    PlayerBuffer buffer = task.getResult().get();
                    try {
                        if (disposed || owner != epoch) { failure(callback, "StaleSession", null); return; }
                        if (buffer == null) { failure(callback, "Configuration", null); return; }
                        JSONArray players = new JSONArray();
                        int start = first ? 0 : seen;
                        if (start > buffer.getCount()) { failure(callback, "StaleCursor", null); return; }
                        for (int i = start; i < buffer.getCount(); ++i) {
                            var player = buffer.get(i); JSONObject row = new JSONObject();
                            row.put("id", player.getPlayerId()); row.put("name", player.getDisplayName());
                            var image = player.getHiResImageUri(); row.put("photo", image == null ? null : image.toString()); players.put(row);
                        }
                        seen = buffer.getCount(); Bundle metadata = buffer.getMetadata();
                        JSONObject reply = new JSONObject(); reply.put("players", players);
                        reply.put("more", metadata != null && metadata.getString("next_page_token") != null);
                        reply.put("fresh", !task.getResult().isStale()); callback.complete(reply.toString());
                    } catch (Exception error) { failure(callback, "Configuration", error); }
                    finally { if (buffer != null) buffer.release(); }
                });
            } catch (Exception error) { failure(callback, "Unavailable", error); }
        });
    }
    public void show(String target, Callback callback) {
        final long owner = epoch;
        activity.runOnUiThread(() -> {
            try {
                var client = PlayGames.getPlayersClient(activity);
                var task = target == null ? client.getPlayerSearchIntent() : client.getCompareProfileIntent(target);
                task.addOnCompleteListener(result -> {
                    if (result.isCanceled()) { failure(callback, "Canceled", null); return; }
                    if (!result.isSuccessful()) { failure(callback, "Unavailable", result.getException()); return; }
                    if (disposed || owner != epoch) { failure(callback, "StaleSession", null); return; }
                    try {
                        ResultFragment fragment = ResultFragment.attach(activity, callback);
                        if (fragment != null) fragment.startActivityForResult(result.getResult(), 1);
                    } catch (Exception error) { ResultFragment.abort(activity); failure(callback, "Unavailable", error); }
                });
            } catch (Exception error) { failure(callback, "Unavailable", error); }
        });
    }
    private static void success(Callback callback, int access) { callback.complete("{\"access\":" + access + "}"); }
    private static void failure(Callback callback, String code, Exception error) {
        try {
            JSONObject value = new JSONObject(); value.put("code", code);
            if (error != null) { value.put("domain", error.getClass().getName()); value.put("message", error.getMessage()); if (error instanceof ApiException) value.put("nativeCode", Integer.toString(((ApiException)error).getStatusCode())); }
            callback.complete(value.toString());
        } catch (org.json.JSONException impossible) { throw new IllegalStateException(impossible); }
    }
    public static final class ResultFragment extends Fragment {
        private static final String Tag = "RiseOn.Friend.Result";
        private Callback callback;
        private Runnable retry;
        private boolean consent;
        public ResultFragment() {}
        static ResultFragment attach(Activity activity, Callback callback) {
            if (activity.getFragmentManager().findFragmentByTag(Tag) != null) { failure(callback, "Busy", null); return null; }
            ResultFragment fragment = new ResultFragment(); fragment.callback = callback;
            activity.getFragmentManager().beginTransaction().add(fragment, Tag).commit(); activity.getFragmentManager().executePendingTransactions(); return fragment;
        }
        static void abort(Activity activity) {
            Fragment fragment = activity.getFragmentManager().findFragmentByTag(Tag);
            if (fragment instanceof ResultFragment) { ((ResultFragment)fragment).callback = null; activity.getFragmentManager().beginTransaction().remove(fragment).commitAllowingStateLoss(); }
        }
        @Override public void onActivityResult(int request, int result, Intent data) {
            if (request != 1) return;
            Callback completed = callback; callback = null; Runnable again = retry; retry = null;
            getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
            if (completed == null) return;
            if (consent) {
                if (result == Activity.RESULT_OK) again.run(); else failure(completed, "Denied", null);
            } else if (result == Activity.RESULT_CANCELED) failure(completed, "Canceled", null);
            else completed.complete("{\"presentation\":1}");
        }
        @Override public void onDestroy() {
            Callback pending = callback; callback = null; retry = null;
            if (pending != null) failure(pending, "Canceled", null);
            super.onDestroy();
        }
    }
}
