#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections;

/// <summary>Captures a game-view screenshot during play mode via coroutine on EditorApplication.update.</summary>
public static class ScreenshotHelper
{
    private static int frameDelay = 0;
    private static string pendingPath = null;

    [MenuItem("CyberSpace/Screenshot/Map Mode")]
    public static void TakeMapScreenshot()
    {
        pendingPath = "/tmp/game_map.png";
        frameDelay  = 5;
        EditorApplication.update += WaitAndShoot;
        if (!EditorApplication.isPlaying)
            EditorApplication.EnterPlaymode();
    }

    [MenuItem("CyberSpace/Screenshot/Now")]
    public static void TakeNow()
    {
        ScreenCapture.CaptureScreenshot("/tmp/game_now.png", 1);
        Debug.Log("[Screenshot] Saved to /tmp/game_now.png");
    }

    private static void WaitAndShoot()
    {
        if (--frameDelay > 0) return;
        EditorApplication.update -= WaitAndShoot;
        ScreenCapture.CaptureScreenshot(pendingPath, 1);
        Debug.Log($"[Screenshot] Saved to {pendingPath}");
    }
}
#endif
