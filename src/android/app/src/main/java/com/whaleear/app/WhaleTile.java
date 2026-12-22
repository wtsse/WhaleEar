package com.whaleear.app;

import android.app.PendingIntent;
import android.content.Intent;
import android.os.Build;
import android.service.quicksettings.Tile;
import android.service.quicksettings.TileService;

/** Quick-settings tile: tap to open WhaleEar and start listening right away. */
public class WhaleTile extends TileService {
    @Override
    public void onStartListening() {
        Tile t = getQsTile();
        if (t != null) {
            t.setState(Engine.systemRunning ? Tile.STATE_ACTIVE : Tile.STATE_INACTIVE);
            t.setLabel("鲸耳");
            t.updateTile();
        }
    }

    @Override
    public void onClick() {
        super.onClick();
        Intent open = new Intent(this, MainActivity.class)
                .setAction(MainActivity.ACTION_LISTEN)
                .setFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_SINGLE_TOP | Intent.FLAG_ACTIVITY_CLEAR_TOP);
        try {
            if (Build.VERSION.SDK_INT >= 34) {
                startActivityAndCollapse(PendingIntent.getActivity(this, 9, open,
                        PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_UPDATE_CURRENT));
            } else {
                startActivityAndCollapse(open);
            }
        } catch (Exception e) {
            try { startActivity(open); } catch (Exception ignored) {}
        }
    }
}
