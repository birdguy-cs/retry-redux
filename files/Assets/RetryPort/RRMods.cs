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
        HPlayerPrefs.SetInt(string.Format("StageUnlock_{0}", hangar.StageInfo.SceneName), (int)hangar.LevelState);
        HPlayerPrefs.Save();
    }

    // Switching "unlock all" while the game runs: re-read the stage unlocks, apply the real rules again if
    // it was switched off, and redraw the world maps the way a fresh start would draw them.
    static void ApplyUnlocks()
    {
        if (StageManager.Instance == null) return;
        StageManager.Instance.SendMessage("LoadUnlocks", SendMessageOptions.DontRequireReceiver);
        EnforceRealRules();
        RefreshHangars();
        RefreshWorldButtons();
    }

    // Bosses and world 2 stay open once opened; the game remembers that in the save. If "unlock all" (or
    // re-RETRY before it) opened one without the stars it needs, it would stay open after the mod is off.
    // Stars never go down, so with the mod off, anything open without enough stars was opened by the cheat:
    // lock it again. Called after the game loads the save (StageManager.LoadStages) and when the mod is
    // switched off.
    public static void EnforceRealRules()
    {
        if (UnlockAll || Statistics.Instance() == null || StageManager.Instance == null) return;
        RepairStageUnlocks();
        int stars = Statistics.Instance().GetStarCount();
        int relocked = 0;
        foreach (var stage in StageManager.Instance.Stages.Values)
        {
            if (stage.LevelType != StageType.Boss) continue;
            string key = string.Format("HangarBoss_{0}_open", stage.SceneName);
            if (HPlayerPrefs.HasKey(key) && stars < stage.BossMedalLimit) { HPlayerPrefs.DeleteKey(key); relocked++; }
        }
        foreach (var button in SceneObjects<WorldChangeButton>())
        {
            if (HPlayerPrefs.HasKey("World2Unlocked") && stars < button.StarbaCount) { HPlayerPrefs.DeleteKey("World2Unlocked"); relocked++; }
        }
        if (relocked > 0)
        {
            HPlayerPrefs.Save(true);
            Debug.Log("RRMods: locked " + relocked + " boss/world lock(s) opened without enough stars");
            // The world 2 button reads its lock once, when it starts; fix it up once everything has started.
            Runner.Instance.StartCoroutine(Runner.AfterFrames(2, RefreshWorldButtons));
        }
    }

    // Builds before the Mods page (and re-RETRY) saved every stage as unlocked. With "unlock all" off, such
    // a save would still show everything open. If every stage is saved as unlocked, rebuild the unlocks the
    // way the game grants them: the first stage of each world, every stage passed (its record has a
    // distance, which is only written when a stage is finished) and the stages each passed stage opens.
    // A save that really finished everything rebuilds to the same result.
    static void RepairStageUnlocks()
    {
        var sm = StageManager.Instance;
        if (sm.Stages.Count == 0) return;
        foreach (string key in sm.Stages.Keys)
            if (HPlayerPrefs.GetInt(string.Format("StageUnlock_{0}", key)) != (int)Hangar.State.Unlocked) return;

        var open = new System.Collections.Generic.HashSet<string> { sm.FirstStage, sm.FirstStage2 };
        var stats = Statistics.Instance();
        foreach (string key in sm.Stages.Keys)
        {
            if (!stats.StageRecordExists(key) || !(stats.GetStageRecord(key).distance > 0f)) continue;
            open.Add(key);
            Hangar h = sm.GetStageHangar(key);
            if (h == null || h.connectedHangars == null) continue;
            foreach (Hangar next in h.connectedHangars)
                if (next != null && next.StageInfo != null) open.Add(next.StageInfo.SceneName);
        }
        foreach (string key in sm.Stages.Keys)
        {
            var state = open.Contains(key) ? Hangar.State.Unlocked : Hangar.State.Locked;
            HPlayerPrefs.SetInt(string.Format("StageUnlock_{0}", key), (int)state);
            Hangar h = sm.GetStageHangar(key);
            if (h != null) h.LevelState = state;
        }
        HPlayerPrefs.Save(true);
        Debug.Log("RRMods: repaired stage unlocks from progress: " + open.Count + " of " + sm.Stages.Count + " open");
        sm.SendMessage("LoadUnlocks", SendMessageOptions.DontRequireReceiver);
        Runner.Instance.StartCoroutine(Runner.AfterFrames(1, RefreshHangars));
    }

    static readonly System.Reflection.BindingFlags Private =
        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

    // What each hangar's state machine leaves behind differs by the way it got to a state, so reset the
    // pieces first, then draw the current state.
    static void RefreshHangars()
    {
        var bossLockField = typeof(Hangar).GetField("BossLock", Private);
        foreach (Hangar h in SceneObjects<Hangar>())
        {
            try
            {
                if (h.InfoBox != null) h.InfoBox.SetActive(false);
                if (h.Stars != null) h.Stars.gameObject.SetActive(false);
                var bossLock = bossLockField != null ? bossLockField.GetValue(h) as GameObject : null;
                if (bossLock != null) bossLock.SetActive(false);
                h.UpdateLevelState();
                if (h.LevelState != Hangar.State.Locked) h.UpdateStage();
                h.SetConnectionLines(h.LevelState != Hangar.State.Locked);
            }
            catch (Exception e) { Debug.LogWarning("RRMods: hangar " + h.name + ": " + e.Message); }
        }
    }

    static void RefreshWorldButtons()
    {
        var start = typeof(WorldChangeButton).GetMethod("Start", Private);
        foreach (var button in SceneObjects<WorldChangeButton>())
        {
            try
            {
                if (!button.locked && !HPlayerPrefs.HasKey("World2Unlocked") && start != null) start.Invoke(button, null);
                button.UpdateButton();
            }
            catch (Exception e) { Debug.LogWarning("RRMods: world button: " + e.Message); }
        }
    }

    static System.Collections.Generic.IEnumerable<T> SceneObjects<T>() where T : Component
    {
        foreach (T o in Resources.FindObjectsOfTypeAll<T>())
            if (o.gameObject.scene.IsValid()) yield return o;   // skip prefabs
    }

    class Runner : MonoBehaviour
    {
        static Runner instance;
        public static Runner Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("RRMods");
                    Object.DontDestroyOnLoad(go);
                    instance = go.AddComponent<Runner>();
                }
                return instance;
            }
        }

        public static System.Collections.IEnumerator AfterFrames(int frames, Action action)
        {
            for (int i = 0; i < frames; i++) yield return null;
            action();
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
