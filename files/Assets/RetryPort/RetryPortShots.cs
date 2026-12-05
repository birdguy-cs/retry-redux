// RETRY port: developer screenshot tour. Does nothing unless the game is started with
//   -retryport-shots <output-dir>
// It then visits the menus and a few stages and saves PNGs, then quits.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public class RetryPortShots : MonoBehaviour
{
    string dir;
    int n;

    public static bool Active;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-retryport-shots");
        if (i < 0 || i + 1 >= args.Length) return;
        Active = true;
        AudioListener.volume = 0f; AudioListener.pause = true; // silent: never play sound on the dev's speakers
        var go = new GameObject("RetryPortShots");
        DontDestroyOnLoad(go);
        go.AddComponent<RetryPortShots>().dir = args[i + 1];
    }

    IEnumerator Shot(string name, float wait)
    {
        yield return new WaitForSecondsRealtime(wait);
        yield return new WaitForEndOfFrame();
        var path = Path.Combine(dir, string.Format("{0:00}-{1}.png", ++n, name));
        // Render every enabled camera (in depth order) into an off-screen texture, so this also works
        // with -batchmode (no window on the user's desktop).
        int w = 1280, h = 720;
        var rt = RenderTexture.GetTemporary(w, h, 24);
        var prevActive = RenderTexture.active;
        RenderTexture.active = rt; GL.Clear(true, true, Color.black); RenderTexture.active = prevActive;
        foreach (var cam in Camera.allCameras.OrderBy(c => c.depth))
        {
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
        }
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = prevActive; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(path, tex.EncodeToPNG()); Destroy(tex);
        DumpRenderers(name, w, h);
        Debug.Log("[RetryPortShots] " + path);
    }

    // Log every visible renderer's on-screen rect (in the 1280x720 shot, origin top-left) for debugging.
    void DumpRenderers(string shot, int w, int h)
    {
        var lines = new System.Collections.Generic.List<string>();
        foreach (var cam in Camera.allCameras)
        {
            foreach (var r in FindObjectsOfType<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || (cam.cullingMask & (1 << r.gameObject.layer)) == 0) continue;
                var b = r.bounds;
                var a = cam.WorldToViewportPoint(b.min); var c = cam.WorldToViewportPoint(b.max);
                if (Mathf.Max(a.x, c.x) < 0 || Mathf.Min(a.x, c.x) > 1 || Mathf.Max(a.y, c.y) < 0 || Mathf.Min(a.y, c.y) > 1) continue;
                string path = r.name; var t = r.transform.parent; for (int k = 0; k < 3 && t != null; k++, t = t.parent) path = t.name + "/" + path;
                string extra = r is SpriteRenderer ? " sprite=" + (((SpriteRenderer)r).sprite ? ((SpriteRenderer)r).sprite.name : "null") : "";
                lines.Add(string.Format("{0}\t{1}\t{2:0},{3:0}-{4:0},{5:0}\tmat={6}{7}\twpos={8} lossy={9}",
                    cam.name, path, Mathf.Min(a.x, c.x) * w, (1 - Mathf.Max(a.y, c.y)) * h, Mathf.Max(a.x, c.x) * w, (1 - Mathf.Min(a.y, c.y)) * h,
                    r.sharedMaterial ? r.sharedMaterial.name + "/" + (r.sharedMaterial.shader ? r.sharedMaterial.shader.name : "?") : "null", extra,
                    r.transform.position, r.transform.lossyScale));
            }
        }
        File.WriteAllLines(Path.Combine(dir, string.Format("{0:00}-{1}.renderers.tsv", n, shot)), lines.ToArray());
    }

    void Try(string what, Action a)
    {
        try { a(); } catch (Exception e) { Debug.LogError("[RetryPortShots] " + what + " failed: " + e); }
    }

    void Update() { AudioListener.volume = 0f; AudioListener.pause = true; }

    IEnumerator Start()
    {
        Directory.CreateDirectory(dir);
        yield return Shot("intro", 3f);
        yield return Shot("start", 9f);
        while (UIController.Instance == null || StageManager.Instance == null) yield return null;
        var ui = UIController.Instance;
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-retryport-unlock-test") >= 0)
        {
            // Developer test of Mods > Unlock all switched while the game runs (compare with a fresh start).
            var bosses = StageManager.Instance.Stages.Values.Where(st => st.LevelType == StageType.Boss)
                .Select(st => st.SceneName + ":" + st.BossMedalLimit).ToArray();
            Debug.Log("[RetryPortShots] stars=" + Statistics.Instance().GetStarCount() + " unlockAll=" + RRMods.UnlockAll
                + " world2=" + HPlayerPrefs.HasKey("World2Unlocked") + " bosses=" + string.Join(",", bosses)
                + " bossOpen=" + string.Join(",", bosses.Where(b => HPlayerPrefs.HasKey("HangarBoss_" + b.Split(':')[0] + "_open")).ToArray()));
            string tag = RRMods.UnlockAll ? "start-on" : "start-off";
            foreach (var round in new[] { tag, "live-1", "live-2" })
            {
                if (round != tag)
                {
                    Try("settings", () => ui.SwitchState(UIController.MenuState.Settings));
                    yield return new WaitForSecondsRealtime(1f);
                    foreach (var b in new[] { "rrButtonMods", "rrButtonUnlockAll", "rrButtonBack" })
                    {
                        Try("click " + b, () => ui.OnItemClicked(GameObject.Find(b).GetComponent<tk2dUIItem>()));
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
                }
                string name = round + (RRMods.UnlockAll ? "-on" : "-off");
                Try("map1", () => ui.SwitchState(UIController.MenuState.WorldMap));
                yield return Shot(name + "-map1", 3f);
                Try("map2", () => ui.SwitchState(UIController.MenuState.WorldMap2));
                yield return Shot(name + "-map2", 3f);
            }
            Debug.Log("[RetryPortShots] done");
            Application.Quit();
            yield break;
        }
        foreach (var st in new[] { UIController.MenuState.WorldMap, UIController.MenuState.WorldMap2,
                                   UIController.MenuState.Settings, UIController.MenuState.Credits,
                                   UIController.MenuState.Shop, UIController.MenuState.PowerUps })
        {
            Try("state " + st, () => ui.SwitchState(st));
            yield return Shot(st.ToString(), 3f);
            if (st == UIController.MenuState.Settings)
            {
                // Mods page: open it, flip "unlock all" off and back, arm (not confirm) the delete button.
                foreach (var b in new[] { "rrButtonMods", "rrButtonUnlockAll", "*", "rrButtonUnlockAll", "rrButtonDeleteSave", "*" })
                {
                    if (b == "*") { yield return Shot("Settings-Mods", 1f); continue; }
                    Try("click " + b, () => ui.OnItemClicked(GameObject.Find(b).GetComponent<tk2dUIItem>()));
                    yield return new WaitForSecondsRealtime(0.5f);
                }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-retryport-delete-save") >= 0)
                {
                    // Developer test of Mods > Delete save: confirm it; the game closes by itself.
                    for (int k = 0; k < 2; k++)
                    {
                        Try("click delete", () => ui.OnItemClicked(GameObject.Find("rrButtonDeleteSave").GetComponent<tk2dUIItem>()));
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
                    yield return Shot("Settings-Mods-deleted", 0.2f);
                    yield break;
                }
                Try("click back", () => ui.OnItemClicked(GameObject.Find("rrButtonBack").GetComponent<tk2dUIItem>()));
            }
        }
        var stages = StageManager.Instance.Stages.Keys.ToList();
        Debug.Log("[RetryPortShots] stages: " + string.Join(",", stages.ToArray()));
        var pick = stages.Where((s, idx) => idx < 2 || idx % 20 == 0).Take(6).ToList();
        foreach (var s in pick)
        {
            Try("stage " + s, () => { ui.SwitchState(UIController.MenuState.Ingame); StageManager.Instance.LoadStage(s); });
            yield return Shot("stage-" + s + "-a", 3f);
            yield return Shot("stage-" + s + "-b", 2f);
        }
        Debug.Log("[RetryPortShots] done");
        Application.Quit();
    }
}
