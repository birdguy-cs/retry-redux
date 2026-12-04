// RETRY Redux: switches for the re-RETRY modifications (Settings > Mods), and "delete save data".
// Every mod defaults to ON, which is how re-RETRY plays. Turning one off gives the normal game's rule back.
using System;
using UnityEngine;

public static class RRMods
{
    // PlayerPrefs keys. They are kept when the save data is deleted.
    const string KeyUnlockAll = "RRMod_UnlockAll";       // re-RETRY 0004/0005/0006: every stage, boss and world open
    const string KeyFreeCoins = "RRMod_FreeCoins";       // re-RETRY 0008: coins are never used up
    const string KeyFreeRetries = "RRMod_FreeRetries";   // re-RETRY 0007: challenge tries are never used up
    const string KeyWipePending = "RRWipePending";

    // Settings that survive "delete save data": audio, language, mod switches.
    static readonly string[] KeptStringKeys = { "SettingSfxEnabled", "SettingMusicEnabled", "Locale" };
    static readonly string[] KeptIntKeys = { "SETTINGS_VERSION", KeyUnlockAll, KeyFreeCoins, KeyFreeRetries };

    public static bool UnlockAll { get { return Get(KeyUnlockAll); } set { Set(KeyUnlockAll, value); ApplyUnlocks(); } }
    public static bool FreeCoins { get { return Get(KeyFreeCoins); } set { Set(KeyFreeCoins, value); } }
    public static bool FreeRetries { get { return Get(KeyFreeRetries); } set { Set(KeyFreeRetries, value); } }

    static bool Get(string key) { return PlayerPrefs.GetInt(key, 1) == 1; }

    static void Set(string key, bool on)
    {
        PlayerPrefs.SetInt(key, on ? 1 : 0);
        PlayerPrefs.Save();
    }

    // While "unlock all" is on, StageManager doesn't write the all-unlocked view to the save. Stages the
    // player really opens are written here one by one, so turning the mod off shows real progress.
    public static void KeepStageUnlock(Hangar hangar)
    {
        if (!UnlockAll || hangar == null || hangar.StageInfo == null) return;
        HPlayerPrefs.SetInt(string.Format("StageUnlock_{0}", hangar.StageInfo.StageName), (int)hangar.LevelState);
        HPlayerPrefs.Save();
    }

    // Re-read stage unlocks so a change shows on the world maps straight away.
    static void ApplyUnlocks()
    {
        if (StageManager.Instance == null) return;
        StageManager.Instance.SendMessage("LoadUnlocks", SendMessageOptions.DontRequireReceiver);
        foreach (Hangar h in Resources.FindObjectsOfTypeAll<Hangar>())
        {
            if (!h.gameObject.scene.IsValid()) continue;   // skip prefabs
            try { h.UpdateLevelState(); } catch (Exception e) { Debug.LogWarning("RRMods: " + e.Message); }
        }
    }

    // Deleting has to happen before the game reads its save, and after the running game stops writing
    // it (it saves when paused). So: mark it, restart, and delete at the next start before any scene loads.
    public static void DeleteSaveAndRestart()
    {
        PlayerPrefs.SetInt(KeyWipePending, 1);
        PlayerPrefs.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var pm = activity.Call<AndroidJavaObject>("getPackageManager"))
            using (var intent = pm.Call<AndroidJavaObject>("getLaunchIntentForPackage", activity.Call<string>("getPackageName")))
            {
                intent.Call<AndroidJavaObject>("addFlags", 0x10000000 | 0x00008000);   // NEW_TASK | CLEAR_TASK
                activity.Call("startActivity", intent);
            }
            using (var process = new AndroidJavaClass("android.os.Process"))
                process.CallStatic("killProcess", process.CallStatic<int>("myPid"));
        }
        catch (Exception e) { Debug.LogWarning("RRMods: restart failed: " + e.Message); }
#endif
        Application.Quit();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void WipeIfPending()
    {
        if (PlayerPrefs.GetInt(KeyWipePending, 0) != 1) return;
        var strings = new string[KeptStringKeys.Length];
        var ints = new int?[KeptIntKeys.Length];
        for (int i = 0; i < KeptStringKeys.Length; i++)
            strings[i] = PlayerPrefs.HasKey(KeptStringKeys[i]) ? PlayerPrefs.GetString(KeptStringKeys[i]) : null;
        for (int i = 0; i < KeptIntKeys.Length; i++)
            ints[i] = PlayerPrefs.HasKey(KeptIntKeys[i]) ? PlayerPrefs.GetInt(KeptIntKeys[i]) : (int?)null;
        PlayerPrefs.DeleteAll();
        for (int i = 0; i < KeptStringKeys.Length; i++)
            if (strings[i] != null) PlayerPrefs.SetString(KeptStringKeys[i], strings[i]);
        for (int i = 0; i < KeptIntKeys.Length; i++)
            if (ints[i].HasValue) PlayerPrefs.SetInt(KeptIntKeys[i], ints[i].Value);
        PlayerPrefs.Save();
        Debug.Log("RRMods: save data deleted (settings kept)");
    }
}
