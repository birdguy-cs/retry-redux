// RETRY Redux: the "Mods" page of the Settings screen. Built at run time from the Settings screen's own
// pieces (its box, section headers, yellow buttons and font), so it looks like part of the game.
//
// Main page: the SOCIAL section (Facebook / Google Play, which don't work in the port) becomes
// "RETRY REDUX" with a MODS button.
// Mods page: the same box, with UNLOCKS / FREEBIES / SAVE DATA sections and a BACK button.
using System.Collections.Generic;
using UnityEngine;

public class RRModsMenu : MonoBehaviour
{
    const string BtnMods = "rrButtonMods";
    const string BtnBack = "rrButtonBack";
    const string BtnUnlockAll = "rrButtonUnlockAll";
    const string BtnFreeCoins = "rrButtonFreeCoins";
    const string BtnFreeRetries = "rrButtonFreeRetries";
    const string BtnDelete = "rrButtonDeleteSave";

    static readonly Color Off = new Color(0.55f, 0.55f, 0.55f, 1f);
    static readonly Color Danger = new Color(1f, 0.45f, 0.4f, 1f);
    const float ConfirmSeconds = 3f;

    ScreenSettings screen;
    Transform box, credits;
    GameObject mainPage, modsPage;
    readonly List<GameObject> hiddenForMods = new List<GameObject>();
    readonly List<GameObject> socialObjects = new List<GameObject>();
    bool onModsPage;
    float deleteArmedUntil = -1f;
    bool deleting;


    // Called from ScreenSettings.Awake (after the menu registered its buttons with UIController, so
    // cloned buttons keep the same click routing).
    public static void Setup(ScreenSettings screen)
    {
        var menu = screen.gameObject.AddComponent<RRModsMenu>();
        menu.screen = screen;
        menu.Build();
    }

    public static void Show(ScreenSettings screen)
    {
        var menu = screen.GetComponent<RRModsMenu>();
        if (menu != null) menu.ShowMain();
    }

    public static bool Click(ScreenSettings screen, tk2dUIItem item)
    {
        var menu = screen.GetComponent<RRModsMenu>();
        return menu != null && menu.OnClick(item.name);
    }

    void Build()
    {
        credits = Find(screen.transform, "buttonCredits");
        Transform social = Find(screen.transform, "textSocial");
        Transform audio = Find(screen.transform, "textAudio");
        Transform lang = Find(screen.transform, "textLang");
        if (credits == null || social == null || audio == null || lang == null)
        {
            Debug.LogWarning("RRModsMenu: Settings screen layout not found; mods page disabled");
            return;
        }
        box = credits.parent;

        socialObjects.Add(social.gameObject);
        socialObjects.Add(screen.socialButtonConnect.transform.parent.gameObject);
        socialObjects.Add(screen.socialButtonDisconnect.transform.parent.gameObject);
        socialObjects.Add(screen.googleConnect);
        socialObjects.Add(screen.googleDisconnect);

        // Positions are the Settings box's own slots: left column = AUDIO/SOCIAL sections, right
        // column = LANGUAGE section and the CREDITS box.
        float left = audio.localPosition.x, right = credits.localPosition.x;
        float headerTop = audio.localPosition.y, headerMid = social.localPosition.y;
        float rowTop = screen.musicButton.transform.parent.localPosition.y;
        float rowMid1 = screen.socialButtonConnect.transform.parent.localPosition.y;
        float rowMid2 = screen.googleConnect.transform.localPosition.y;
        float rowRight = Find(screen.transform, "buttonLang").localPosition.y;

        mainPage = Page("rrMainPage");
        Header(social, mainPage, social.localPosition, "RETRY REDUX");
        Button(credits, mainPage, BtnMods, new Vector3(left, (rowMid1 + rowMid2) / 2f, 0f), "MODS");

        modsPage = Page("rrModsPage");
        Header(audio, modsPage, audio.localPosition, "UNLOCKS");
        Button(credits, modsPage, BtnUnlockAll, new Vector3(left, rowTop, 0f), "");
        Header(social, modsPage, new Vector3(social.localPosition.x, headerMid, social.localPosition.z), "FREEBIES");
        Button(credits, modsPage, BtnFreeCoins, new Vector3(left, rowMid1, 0f), "");
        Button(credits, modsPage, BtnFreeRetries, new Vector3(left, rowMid2, 0f), "");
        Header(lang, modsPage, new Vector3(lang.localPosition.x, headerTop, lang.localPosition.z), "SAVE DATA");
        Button(credits, modsPage, BtnDelete, new Vector3(right, rowRight, 0f), "");
        Button(credits, modsPage, BtnBack, credits.localPosition, "BACK");
        modsPage.SetActive(false);
    }

    GameObject Page(string name)
    {
        var go = new GameObject(name);
        go.transform.parent = box;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        go.layer = box.gameObject.layer;
        return go;
    }

    // A copy of one of the screen's own header texts, with a fixed English label.
    void Header(Transform source, GameObject page, Vector3 pos, string text)
    {
        var go = Clone(source, page, "rrHeader", pos);
        SetText(go.transform, text);
    }

    // A copy of the CREDITS button (yellow button + its click sound), renamed so ScreenSettings can
    // tell it apart.
    void Button(Transform source, GameObject page, string name, Vector3 pos, string text)
    {
        var go = Clone(source, page, name, pos);
        SetText(go.transform, text);
    }

    static GameObject Clone(Transform source, GameObject page, string name, Vector3 pos)
    {
        var go = Object.Instantiate(source.gameObject);
        go.name = name;
        go.transform.parent = page.transform;
        go.transform.localPosition = pos;
        go.transform.localRotation = source.localRotation;
        go.transform.localScale = source.localScale;
        // The clone shows our own text, so the game's translation component must not overwrite it.
        foreach (var loc in go.GetComponentsInChildren<TextMeshLocale>(true)) Object.DestroyImmediate(loc);
        go.SetActive(true);
        return go;
    }

    // Give our buttons the same click routing as the CREDITS button (UIController sets it on the
    // screen's buttons; it may do so after Awake, and it skips inactive ones).
    void Wire()
    {
        var src = credits.GetComponent<tk2dUIItem>();
        foreach (var page in new[] { mainPage, modsPage })
            foreach (var item in page.GetComponentsInChildren<tk2dUIItem>(true))
            {
                item.sendMessageTarget = src.sendMessageTarget;
                item.SendMessageOnClickMethodName = src.SendMessageOnClickMethodName;
                item.SendMessageOnDownMethodName = src.SendMessageOnDownMethodName;
                item.SendMessageOnReleaseMethodName = src.SendMessageOnReleaseMethodName;
                item.SendMessageOnUpMethodName = src.SendMessageOnUpMethodName;
            }
    }

    void ShowMain()
    {
        if (mainPage == null) return;
        Wire();
        if (onModsPage) LeaveMods();
        foreach (var go in socialObjects) go.SetActive(false);
        mainPage.SetActive(true);
    }

    void EnterMods()
    {
        hiddenForMods.Clear();
        foreach (Transform child in box)
        {
            if (child.gameObject == modsPage || !child.gameObject.activeSelf) continue;
            hiddenForMods.Add(child.gameObject);
            child.gameObject.SetActive(false);
        }
        modsPage.SetActive(true);
        onModsPage = true;
        deleteArmedUntil = -1f;
        Refresh();
    }

    void LeaveMods()
    {
        modsPage.SetActive(false);
        foreach (var go in hiddenForMods) if (go != null) go.SetActive(true);
        hiddenForMods.Clear();
        onModsPage = false;
    }

    void OnDisable()
    {
        // Settings closed (X, side menu): next time it opens on the main page.
        if (onModsPage) LeaveMods();
    }

    void Update()
    {
        if (onModsPage && !deleting && deleteArmedUntil > 0f && Time.unscaledTime > deleteArmedUntil)
        {
            deleteArmedUntil = -1f;
            Refresh();
        }
    }

    bool OnClick(string name)
    {
        switch (name)
        {
            case BtnMods: EnterMods(); return true;
            case BtnBack: LeaveMods(); ShowMain(); return true;
            case BtnUnlockAll: RRMods.UnlockAll = !RRMods.UnlockAll; break;
            case BtnFreeCoins: RRMods.FreeCoins = !RRMods.FreeCoins; break;
            case BtnFreeRetries: RRMods.FreeRetries = !RRMods.FreeRetries; break;
            case BtnDelete:
                if (deleting) return true;
                if (deleteArmedUntil > 0f)
                {
                    RRMods.MarkSaveForDeletion();
                    deleting = true;
                    SetButton(BtnDelete, "SAVE DELETED", Danger);
                    RRMods.QuitSoon(2f);
                    return true;
                }
                deleteArmedUntil = Time.unscaledTime + ConfirmSeconds;
                break;
            default: return false;
        }
        Refresh();
        return true;
    }

    void Refresh()
    {
        Toggle(BtnUnlockAll, "UNLOCK ALL", RRMods.UnlockAll);
        Toggle(BtnFreeCoins, "FREE COINS", RRMods.FreeCoins);
        Toggle(BtnFreeRetries, "FREE RETRIES", RRMods.FreeRetries);
        if (deleting) SetButton(BtnDelete, "SAVE DELETED", Danger);
        else if (deleteArmedUntil > 0f) SetButton(BtnDelete, "TAP TO CONFIRM", Danger);
        else SetButton(BtnDelete, "DELETE SAVE", Color.white);
    }

    void Toggle(string name, string label, bool on)
    {
        SetButton(name, label + (on ? ": ON" : ": OFF"), on ? Color.white : Off);
    }

    void SetButton(string name, string text, Color tint)
    {
        Transform t = modsPage.transform.Find(name);
        if (t == null) return;
        SetText(t, text);
        foreach (var s in t.GetComponentsInChildren<tk2dBaseSprite>(true)) s.color = tint;
    }

    static void SetText(Transform t, string text)
    {
        foreach (var tm in t.GetComponentsInChildren<TextMesh>(true)) tm.text = text;
    }

    static Transform Find(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            Transform hit = Find(child, name);
            if (hit != null) return hit;
        }
        return null;
    }
}
