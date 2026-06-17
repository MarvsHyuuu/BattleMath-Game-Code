package com.unity3d.player;

import android.app.Application;
import android.content.Context;
import android.util.Log;

public class UnityMultiDexApplication extends Application {
    private static final String TAG = "UnityMultiDexApp";

    @Override
    protected void attachBaseContext(Context base) {
        super.attachBaseContext(base);
        try {
            // Use reflection to call MultiDex.install if present to avoid compile/runtime linking issues
            Class<?> multiDexClass = Class.forName("androidx.multidex.MultiDex");
            java.lang.reflect.Method install = multiDexClass.getMethod("install", Context.class);
            install.invoke(null, this);
            Log.i(TAG, "MultiDex.install invoked via reflection");
        } catch (ClassNotFoundException e) {
            Log.w(TAG, "androidx.multidex.MultiDex not found, skipping install");
        } catch (Throwable t) {
            Log.w(TAG, "Failed to invoke MultiDex.install: " + t.getMessage());
        }
    }
}
