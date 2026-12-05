// RETRY Redux: switches for the re-RETRY modifications (Settings > Mods), and "delete save data".
// Every mod defaults to OFF (the normal game's rules). Turning one on gives re-RETRY's cheat.
using System;
using Object = UnityEngine.Object;
using System.IO;
using UnityEngine;

public static class RRMods
{
    // PlayerPrefs keys. They are kept when the save data is deleted.
    const string KeyUnlockAll = "RRMod_UnlockAll";       // re-RETRY 0004/0005/0006: every stage, boss and world open
    const string KeyFreeCoins = "RRMod_FreeCoins";       // re-RETRY 0008: coins are never used up
    const string KeyFreeRetries = "RRMod_FreeRetries";   // re-RETRY 0007: challenge tries are never used up

    // Settings that survive "delete save data": audio, language, mod switches.
    static readonly string[] KeptStringKeys = { "SettingSfxEnabled", "SettingMusicEnabled", "Locale" };
    static readonly string[] KeptIntKeys = { "SETTINGS_VERSION", KeyUnlockAll, KeyFreeCoins, KeyFreeRetries };

    public static bool UnlockAll { get { return Get(KeyUnlockAll); } set { Set(KeyUnlockAll, value); ApplyUnlocks(); } }
    public static bool FreeCoins { get { return Get(KeyFreeCoins); } set { Set(KeyFreeCoins, value); } }
    public static bool FreeRetries { get { return Get(KeyFreeRetries); } set { Set(KeyFreeRetries, value); } }

    static bool Get(string key) { return PlayerPrefs.GetInt(key, 0) == 1; }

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
    // it (it saves when paused or closed). So: leave a marker file, close the game, and delete at the next
    // start before any scene loads. The marker is a plain file written straight to disk: on Android,
    // PlayerPrefs.Save() may not reach the disk before the app closes.
    static string WipeMarker { get { return Path.Combine(Application.persistentDataPath, "rr-delete-save"); } }

    public static void MarkSaveForDeletion()
    {
        using (var f = new FileStream(WipeMarker, FileMode.Create, FileAccess.Write))
        {
            f.WriteByte(1);
            f.Flush(true);
        }
    }

    // Close the game after a short delay (real time, so it also works while the game is paused).
    public static void QuitSoon(float seconds)
    {
        var go = new GameObject("RRModsQuit");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<QuitTimer>().at = Time.realtimeSinceStartup + seconds;
    }

    class QuitTimer : MonoBehaviour
    {
        public float at;
        void Update() { if (Time.realtimeSinceStartup >= at) { enabled = false; Application.Quit(); } }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void WipeIfPending()
    {
        if (!File.Exists(WipeMarker)) return;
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
        File.Delete(WipeMarker);
        Debug.Log("RRMods: save data deleted (settings kept)");
    }
}
