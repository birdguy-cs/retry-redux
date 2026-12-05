# What the port changes

The rule for every change: **the game must play exactly like the original**, except where it can't
(dead online services), where you asked it not to (ads), or where re-RETRY deliberately changed it.
Everything below is one of:

- **[compat]** needed for Unity 2022; no change in behaviour
- **[online]** a dead online service removed or stubbed
- **[ads]** ads removed, rewards granted instantly
- **[telemetry]** tracking or reporting disabled
- **[re-RETRY]** one of re-RETRY's eight patches
- **[PC]** only affects the PC builds

The complete per-file list is in the [appendix](#appendix-every-edited-source-file).

## Game code (C#)

### [compat] Unity 4 → Unity 2022 API changes

Unity removed or renamed these between 4.5 and 2022.3. The replacements do exactly the same thing.

| Unity 4 | Unity 2022 | Notes |
|---|---|---|
| `x.renderer`, `.collider`, `.collider2D`, `.rigidbody`, `.rigidbody2D`, `.audio`, `.camera`, `.light`, … | `x.GetComponent<Renderer>()` etc. | The shortcut properties were removed in Unity 5. They were lookups of the same component. About 400 sites. |
| `transform.FindChild("x")` | `transform.Find("x")` | Renamed. |
| `camera.isOrthoGraphic` | `camera.orthographic` | Renamed. |
| `boxCollider2D.center` | `boxCollider2D.offset` | Renamed. |
| `gameObject.AddComponent("Name")` | `AddComponent<Name>()`, or `AddComponent(Type.GetType(name))` for names known only at runtime | The string overload was removed. |
| `RuntimePlatform.WindowsWebPlayer` | removed from a platform check | The Web Player no longer exists. |
| `meshCollider.smoothSphereCollisions` | line removed | Had no effect since Unity 5. |
| GUITexture / GUIText branches in iTween's colour/fade code | removed | Unity removed these components in 2019. No scene or prefab in RETRY uses them (checked: zero GUITexture/GUIText components in the export). iTween's renderer and light branches, which RETRY uses, are unchanged. |

Other compatibility fixes:

- **`tk2dUITouch`**: the decompiler garbled two field assignments into `deltaPosition = deltaPosition`.
  They're restored to `touch.deltaPosition` / `touch.deltaTime`, matching 2D Toolkit's published source.
- **`Polygon2D`**: one field is explicitly initialised to `null`, because modern C# requires struct
  constructors to assign every field. The value is what the original got implicitly.
- **`ScreenPowerUps`**: a missing `using UnityEngine;`.
- **Google Play Games plugin**: a `using Logger = …` alias, because Unity 2022 also has a `Logger`
  class, and two `Authenticate(…, Action<bool, string>)` overloads that the newer social API requires.
- **Plugin DLLs** (Vectrosity, P2D.Runtime, IFacebook): the same shortcut properties, inside compiled
  code, are rewritten by `tools/DllFix.cs`. Unity's API updater then renames `center`→`offset` and
  `hdr`→`allowHDR` during the upgrade.

### [online] Rovio's Skynest SDK

RETRY's online features (Rovio accounts, cloud saves, leaderboards, friends, push notifications, the
shop backend, ads and analytics) ran through Rovio's **Skynest SDK**. It's a native library
(`libSkynestSDK.so`) that exists only for 32-bit ARM and x86, and its servers are long gone.

- All **148** native functions (`[DllImport("SkynestSDK")] extern`) are replaced by small C# stubs.
  They return "nothing/false/empty" and never call back, which is what an unreachable server looks like
  to the game.
- The game's own code around them is unchanged, so every online feature behaves as it would offline.

### [online] Remote config

At startup the original asked Rovio's config server for settings and fell back to its built-in
defaults when that failed. With Skynest stubbed, the request never answers, so the game would wait
forever at the intro. `GameConfig.TryDownloadConfig` now marks the download as finished and uses the
built-in defaults straight away: the same outcome as the original when the server is unreachable.

### [online] Other services

- **Google Play Games**: the client factory always returns the plugin's own dummy client, as re-RETRY
  does (0003). Login was the original's startup crash.
- **Facebook**: the web-player SDK loader (which downloads and loads an assembly) returns nothing.
- **Game Center** (Apple only): its calls are compiled only for Apple platforms (`#if UNITY_IOS …`).

### [ads] Ads

`Advertisement` and `SkynestAds`:

- Interstitials, banners, branded-level ads and native ads always report "not ready", so they never
  show.
- **Rewarded ads** ("watch an ad for a free checkpoint" in the in-game shop): the reward always reports
  "available". Showing it plays no ad. It sends the same two signals the real ad sent when watched to
  the end, `RewardVideoEnded` then `RewardVideoCompleted`. The shop grants the checkpoint on
  `RewardVideoEnded`, exactly as before. Only analytics listened to the second signal.

### [telemetry] Analytics and tracking

- **Flurry**: platform checks in `FlurryBinding` are fixed to "not Android/iOS", so it never calls its
  Java/Objective-C code.
- **TestFlight**: its calls return immediately.
- Skynest analytics and app tracking are stubbed (above).

### [re-RETRY] re-RETRY's patches

| re-RETRY | Change here |
|---|---|
| 0001 package and app name | `com.rovio.retry_mod`, "RETRY Redux" (build settings) |
| 0002 debuggable | `debuggable true` on Android release builds (build script) |
| 0003 dummy Play Games client | `PlayGamesClientFactory` always uses `DummyClient` |
| 0004 unlock all levels | `StageManager.LoadUnlocks`: every stage's state is "unlocked" *(Mods → Unlock all)* |
| 0005 boss levels always open | `WorldMap`: the boss star requirement is 0 *(Mods → Unlock all)* |
| 0006 worlds always unlockable | `WorldMap`: the "can be opened" check always passes *(Mods → Unlock all)* |
| 0007 challenge retries not used up | `Statistics.ReduceStageTry` does nothing *(Mods → Free retries)* |
| 0008 coins not used up | `PlayerData.CoinsUsed` returns early *(Mods → Free coins)* |

Patches 0004–0008 are switches in the game: **Settings → Mods** (see below). They're all **off** by
default, so the game plays by the original rules until you turn them on.

### [mods] Settings → Mods

`ScreenSettings` gets three one-line hooks into `Assets/RetryPort/RRModsMenu.cs`, which builds the page at
run time out of the Settings screen's own box, section headers, yellow buttons and font:

- **Main page:** the SOCIAL section (Facebook and Google Play, which can't work in the port) becomes
  **RETRY REDUX** with a **MODS** button.
- **Mods page:** UNLOCKS → *Unlock all* (0004 + 0005 + 0006); FREEBIES → *Free coins* (0008) and *Free
  retries* (0007); SAVE DATA → *Delete save* (tap twice); BACK. An *off* switch is drawn greyed out.
- Switches are stored in player prefs (`RRMod_UnlockAll`, `RRMod_FreeCoins`, `RRMod_FreeRetries`; default 0 = off)
  and take effect immediately. Switching *Unlock all* reloads the stage unlocks and redraws both world maps the way a
  fresh start draws them: each hangar's info box, stars, boss lock and path lines, and the world 2 lock.
- **Real progress is kept while *Unlock all* is on:** `StageManager.SaveUnlocks` doesn't write the
  all-unlocked view to the save. The stages you really open are recorded one by one
  (`RRMods.KeepStageUnlock`), so switching it off shows your real progress.
- **Bosses and world 2 follow the real rules when *Unlock all* is off.** The game remembers an opened boss or world 2
  in the save, so one opened by the cheat (or by re-RETRY) would stay open. Stars never go down, so with the mod off,
  `RRMods.EnforceRealRules` locks again any boss or world 2 that is open without the stars it needs. It runs after the
  save is loaded (one added line at the end of `StageManager.LoadStages`) and when the mod is switched off. Boss and
  world locks opened with enough stars are kept.
- **Old all-unlocked saves are repaired.** Builds before the Mods page (and re-RETRY) saved every stage as
  unlocked, so such a save stayed fully open with the mod off. If every stage is saved as unlocked while the mod is
  off, `RRMods.RepairStageUnlocks` rebuilds the unlocks the way the game grants them: the first stage of each world,
  every stage passed (its record has a distance, which the game only writes when a stage is finished) and the stages
  each passed stage opens. A save that really finished everything rebuilds to the same result.
- **Delete save** writes a marker file (`rr-delete-save` in the app's data folder, flushed to disk), shows
  "SAVE DELETED" and closes the game after 2 seconds. At the next start, before any scene loads, `RRMods`
  deletes all player prefs except the settings (sound, music, language, the mod switches) and removes the
  marker. Deleting straight away would not work: the running game writes its save again when it's paused
  or closed. A file is used because on Android `PlayerPrefs.Save()` may not reach the disk before the app
  closes.

### [PC] PC-only changes

- **Space** works as the tap, alongside the mouse button: `FlyController`, one condition.
- **Intro video**: phones keep using `Handheld.PlayFullScreenMovie`, which exists only on mobile. On
  PC the same video plays through `RetryPortVideo` (Unity's VideoPlayer, skippable with a click/key).
  The calls in `ScreenIntro`, `ScreenIOS8Reward` and `ConfigInitializer` choose with
  `#if UNITY_ANDROID || UNITY_IOS`.

## Assets

`tools/fix_assets.py` changes references only. It adds no content.

- **[compat] Built-in sprite material and shader.** Unity 4 referenced its default sprite material
  and shader (file IDs 10754 / 10753) from the built-in resources file `…e000…`. Unity 2022 serves them
  from `…f000…`. Old references load nothing, and the sprites using them (the plane, hangars, flag poles,
  …) were invisible. About 7,000 references are remapped.
- **[compat] Sprites.** AssetRipper exports Unity 4 sprites as standalone `.asset` files with Unity 4's
  render data, which Unity 5+ ignores, so those sprites draw nothing. Each of the 294 sprites belongs to
  its own texture, whose importer (spriteMode *Single*, same pixels-per-unit) produces the equivalent
  modern sprite. About 7,200 references are pointed at those. Each sprite's pivot was checked against its
  texture's: 293 already matched, and one (`StageMap_Clouds2_Cover`) is set to the original pivot.

## Shaders

AssetRipper can't recover compiled shaders (the APK holds only GPU bytecode), so it writes placeholders
that keep only the property lists. Ten shaders are re-implemented in `files/`:

| Shader | Source |
|---|---|
| `Unlit-Normal`, `Unlit-Alpha`, `Unlit-AlphaTest`, `Particle Add`, `Particle Alpha Blend` | **Unity 4.5.4's own built-in shader source**, with only the changes Unity's upgrade guides require: `mul(UNITY_MATRIX_MVP, v)` → `UnityObjectToClipPos(v)`, and the legacy `Fog {}` / `AlphaTest` commands (no effect on programmable shaders since Unity 5) removed |
| `tk2d/BlendVertexColor` (`Resources/`) | 2D Toolkit's standard sprite shader, re-implemented: texture × vertex colour, alpha blending, no depth write, no culling. It draws most of the game. |
| `AlphaUnlit` | texture × colour, alpha blended |
| `BackdropShader` | scrolling background texture (`_Speed` × time) |
| `FlightPathShader` | the scrolling flight-path trail, faded by distance from the plane |
| `TintShader` | texture blended towards a tint colour by the tint's alpha, × vertex colour |

The last four are written from what the game does with them (their property names, the materials'
values, and how the scripts drive them). The `DepthMask` and `FontShader` shaders exported correctly
and are unchanged.

## Project settings and packages

- **Unity version:** `ProjectSettings/ProjectVersion.txt` = 2022.3.62f3.
- **Packages (`Packages/manifest.json`):** Unity 2022's standard set (2D Sprite, Tilemap, uGUI, …)
  **without** Unity Ads, Analytics, In-App Purchasing, Collaborate or the test framework. The
  original's `com.unity.modules.unityanalytics` is left out.
- **[telemetry]** hardware statistics, analytics, crash reporting and performance reporting are off.
  The Android build has no INTERNET permission.
- **Physics:** see [Fidelity](fidelity.md#physics).
- **Two polyfill DLLs** added by AssetRipper are deleted (they clash with Unity's own).

## New files

| File | Purpose |
|---|---|
| `Assets/Editor/RetryPortBuild.cs` | settings, the **RETRY Redux** menu, headless entry points (`RetryPortCli.Setup` / `.Build`), the Android manifest/gradle post-processing |
| `Assets/RetryPort/RetryPortVideo.cs` | PC intro-video playback |
| `Assets/RetryPort/RetryPortShots.cs` | developer screenshot tour, inactive unless started with `-retryport-shots` |
| `Assets/RetryPort/RRMods.cs` | the mod switches and "delete save data" |
| `Assets/RetryPort/RRModsMenu.cs` | the Settings → Mods page |
| `Assets/StreamingAssets/retry_intro.mp4` | copied from your APK at build time (not in this repository) |
| `Assets/RetryPort/app_icon.png` | RETRY's original app icon, copied from your APK at build time (not in this repository); its `.meta` (import settings) is in `files/` |

## Appendix: every edited source file

Generated from `edits.json`: 129 files. "Edits" is the number of separate changes in the file.

| File | Edits | Change |
|---|---:|---|
| `AchievementNotification.cs` | 2 | [compat] Unity 4 shortcuts |
| `Advertisement.cs` | 47 | [ads] ads never ready; reward granted instantly, same signals as a watched ad |
| `BrandedCollectable.cs` | 6 | [compat] Unity 4 shortcuts |
| `CameraMovement.cs` | 6 | [compat] Unity 4 shortcuts |
| `CheckpointLast.cs` | 1 | [compat] FindChild → Find |
| `CheckpointList.cs` | 3 | [compat] FindChild → Find |
| `CoinPowerUp.cs` | 11 | [compat] Unity 4 shortcuts |
| `CoinProgressBar.cs` | 2 | [compat] Unity 4 shortcuts |
| `CoinsUI.cs` | 10 | [compat] Unity 4 shortcuts |
| `Collectables.cs` | 26 | [compat] Unity 4 shortcuts |
| `ConfigInitializer.cs` | 2 | [PC] intro video via RetryPortVideo on PC |
| `Credits.cs` | 2 | [compat] Unity 4 shortcuts |
| `EasyFontTextMesh.cs` | 6 | [compat] Unity 4 shortcuts |
| `F11/Primitives/Polygon2D.cs` | 1 | [compat] struct field initialised (C# rule) |
| `FB.cs` | 8 | [online] Facebook web-player loader returns nothing |
| `FlightInstructor.cs` | 6 | [compat] Unity 4 shortcuts |
| `FlightPath.cs` | 8 | [compat] Unity 4 shortcuts |
| `FlyController.cs` | 60 | [compat] shortcuts, FindChild; [PC] Space = tap |
| `GameCenter.cs` | 4 | [compat] Apple-only Game Center calls compiled only for Apple platforms |
| `GameConfig.cs` | 1 | [online] use built-in config instead of waiting for the dead server |
| `GooglePlayGames/Android/AchievementBank.cs` | 1 | [compat] `Logger` name-clash alias |
| `GooglePlayGames/Android/AndroidClient.cs` | 1 | [compat] `Logger` name-clash alias |
| `GooglePlayGames/Android/AndroidRtmpClient.cs` | 1 | [compat] `Logger` name-clash alias |
| `GooglePlayGames/Android/AndroidTbmpClient.cs` | 1 | [compat] `Logger` name-clash alias |
| `GooglePlayGames/Android/GameHelperManager.cs` | 1 | [compat] `Logger` name-clash alias |
| `GooglePlayGames/Android/JavaUtil.cs` | 1 | [compat] `Logger` name-clash alias |
| `GooglePlayGames/Android/NoopProxy.cs` | 1 | [compat] `Logger` name-clash alias |
| `GooglePlayGames/Android/OnStateResultProxy.cs` | 1 | [compat] `Logger` name-clash alias |
| `GooglePlayGames/PlayGamesClientFactory.cs` | 9 | [re-RETRY 0003] always the dummy Play Games client |
| `GooglePlayGames/PlayGamesLocalUser.cs` | 1 | [compat] Authenticate overload for the newer social API |
| `GooglePlayGames/PlayGamesPlatform.cs` | 2 | [compat] Authenticate overload for the newer social API |
| `Hangar.cs` | 14 | [compat] Unity 4 shortcuts, FindChild |
| `IngameShop.cs` | 12 | [compat] Unity 4 shortcuts |
| `iTween.cs` | 120 | [compat] shortcuts; removed GUITexture/GUIText branches |
| `Localizer.cs` | 6 | [compat] Unity 4 shortcuts |
| `LockTile.cs` | 4 | [compat] Unity 4 shortcuts |
| `MenuBackDropTile.cs` | 2 | [compat] Unity 4 shortcuts |
| `MenuBase.cs` | 4 | [compat] Unity 4 shortcuts |
| `MenuButtons.cs` | 8 | [compat] Unity 4 shortcuts |
| `mistAnimation.cs` | 2 | [compat] FindChild → Find |
| `NumberText.cs` | 8 | [compat] Unity 4 shortcuts |
| `PixelFader.cs` | 8 | [compat] Unity 4 shortcuts |
| `PlayerData.cs` | 1 | [re-RETRY 0008] coins not used up (Mods switch) |
| `Plugins/FlurryBinding.cs` | 105 | [telemetry] Flurry platform checks fixed to "not mobile" |
| `Plugins/TestFlightUnity/TestFlight.cs` | 2 | [telemetry] TestFlight calls return immediately |
| `PowerUpButton.cs` | 6 | [compat] Unity 4 shortcuts |
| `RainSoundTrigget.cs` | 14 | [compat] Unity 4 shortcuts |
| `RetryButton.cs` | 4 | [compat] Unity 4 shortcuts |
| `RubberPlanePowerUp.cs` | 4 | [compat] Unity 4 shortcuts, FindChild |
| `safezone.cs` | 24 | [compat] Unity 4 shortcuts, FindChild |
| `ScienceHud.cs` | 2 | [compat] Unity 4 shortcuts |
| `ScreenCredits.cs` | 2 | [compat] Unity 4 shortcuts |
| `ScreenIntro.cs` | 2 | [PC] intro video via RetryPortVideo on PC |
| `ScreenIOS8Reward.cs` | 2 | [PC] video via RetryPortVideo on PC |
| `ScreenPause.cs` | 2 | [compat] Unity 4 shortcuts |
| `ScreenSettings.cs` | 3 | [mods] Mods page hooks (RRModsMenu) |
| `ScreenPopupShopIngame.cs` | 30 | [compat] Unity 4 shortcuts |
| `ScreenPowerUps.cs` | 5 | [compat] shortcuts; missing using |
| `ScreenPowerUpsUnlocked.cs` | 2 | [compat] Unity 4 shortcuts |
| `ScreenShop.cs` | 64 | [compat] Unity 4 shortcuts |
| `ScreenStageFinished.cs` | 10 | [compat] Unity 4 shortcuts |
| `ScreenWheelOfFortune.cs` | 10 | [compat] Unity 4 shortcuts |
| `Skynest/SkynestFriendsStoreImpl.cs` | 15 | [online] Skynest native calls replaced with stubs |
| `Skynest/SkynestLeaderboardImpl.cs` | 33 | [online] Skynest native calls replaced with stubs |
| `Skynest/SkynestSocialManagerImpl.cs` | 9 | [online] Skynest native calls replaced with stubs |
| `Skynest/StorageImpl.cs` | 15 | [online] Skynest native calls replaced with stubs |
| `SkynestActorMailbox.cs` | 20 | [online] Skynest native calls replaced with stubs |
| `SkynestActorMessageAskRequest.cs` | 6 | [online] Skynest native calls replaced with stubs |
| `SkynestActorMessageFetchRequest.cs` | 6 | [online] Skynest native calls replaced with stubs |
| `SkynestActorMessageTellRequest.cs` | 6 | [online] Skynest native calls replaced with stubs |
| `SkynestActorProxy.cs` | 10 | [online] Skynest native calls replaced with stubs |
| `SkynestActorQueryRequest.cs` | 6 | [online] Skynest native calls replaced with stubs |
| `SkynestAds.cs` | 47 | [online][ads] Skynest stubs; ad placements never shown |
| `SkynestAgeGenderQuery.cs` | 6 | [online] Skynest native calls replaced with stubs |
| `SkynestAnalytics.cs` | 6 | [online] Skynest native calls replaced with stubs |
| `SkynestAppTrack.cs` | 30 | [online] Skynest native calls replaced with stubs |
| `SkynestAssets.cs` | 26 | [online] Skynest native calls replaced with stubs |
| `SkynestChannel.cs` | 24 | [online] Skynest native calls replaced with stubs |
| `SkynestConfig.cs` | 2 | [online] Skynest native calls replaced with stubs |
| `SkynestCreateActorRequest.cs` | 3 | [online] Skynest native calls replaced with stubs |
| `SkynestDeleteActorRequest.cs` | 3 | [online] Skynest native calls replaced with stubs |
| `SkynestFriends.cs` | 21 | [online] Skynest native calls replaced with stubs |
| `SkynestIdentity.cs` | 51 | [online] Skynest native calls replaced with stubs |
| `SkynestInitialization.cs` | 2 | [online] Skynest native calls replaced with stubs |
| `SkynestMailbox.cs` | 32 | [online] Skynest native calls replaced with stubs |
| `SkynestManager.cs` | 16 | [online] Skynest stubs; [compat] AddComponent by name |
| `SkynestNotificationService.cs` | 15 | [online] Skynest native calls replaced with stubs |
| `SkynestPayment.cs` | 77 | [online] Skynest native calls replaced with stubs |
| `SkynestUser.cs` | 6 | [online] Skynest native calls replaced with stubs |
| `SkynestUtils.cs` | 3 | [online] Skynest native calls replaced with stubs |
| `SlowMotionOverlay.cs` | 12 | [compat] Unity 4 shortcuts |
| `SlowMotionPowerUp.cs` | 3 | [compat] FindChild → Find |
| `StageManager.cs` | 92 | [compat] shortcuts, FindChild; [re-RETRY 0004] all stages unlocked (Mods switch; real unlocks kept) |
| `Statistics.cs` | 1 | [re-RETRY 0007] challenge retries not used up (Mods switch) |
| `TestingFlyController.cs` | 51 | [compat] Unity 4 shortcuts, FindChild |
| `TextMeshLocale.cs` | 6 | [compat] Unity 4 shortcuts |
| `tk2dBaseSprite.cs` | 14 | [compat] shortcuts; BoxCollider2D.center; smoothSphereCollisions |
| `tk2dButton.cs` | 22 | [compat] Unity 4 shortcuts |
| `tk2dCamera.cs` | 9 | [compat] shortcuts; isOrthoGraphic; Web Player platform check |
| `tk2dCameraAnchor.cs` | 2 | [compat] Unity 4 shortcuts |
| `tk2dClippedSprite.cs` | 7 | [compat] Unity 4 shortcuts, FindChild |
| `tk2dPixelPerfectHelper.cs` | 8 | [compat] Unity 4 shortcuts |
| `tk2dRuntime/TileMap/RenderMeshBuilder.cs` | 4 | [compat] Unity 4 shortcuts |
| `tk2dSlicedSprite.cs` | 7 | [compat] Unity 4 shortcuts, FindChild |
| `tk2dSprite.cs` | 4 | [compat] Unity 4 shortcuts |
| `tk2dSpriteFromTexture.cs` | 4 | [compat] Unity 4 shortcuts |
| `tk2dStaticSpriteBatcher.cs` | 4 | [compat] Unity 4 shortcuts |
| `tk2dTextMesh.cs` | 8 | [compat] Unity 4 shortcuts |
| `tk2dTiledSprite.cs` | 7 | [compat] Unity 4 shortcuts, FindChild |
| `tk2dUICamera.cs` | 6 | [compat] Unity 4 shortcuts |
| `tk2dUILayout.cs` | 4 | [compat] Unity 4 shortcuts |
| `tk2dUIManager.cs` | 6 | [compat] Unity 4 shortcuts |
| `tk2dUITextInput.cs` | 4 | [compat] Unity 4 shortcuts |
| `tk2dUITouch.cs` | 2 | [compat] decompiler-garbled assignments restored |
| `TutorialArrowFade.cs` | 4 | [compat] Unity 4 shortcuts |
| `UIController.cs` | 8 | [compat] Unity 4 shortcuts |
| `UIPowerUpLevel.cs` | 6 | [compat] Unity 4 shortcuts |
| `UVScroller.cs` | 6 | [compat] Unity 4 shortcuts |
| `UVScrollerLED.cs` | 16 | [compat] Unity 4 shortcuts |
| `UVScrollerLEDLightEffect.cs` | 12 | [compat] Unity 4 shortcuts |
| `UVScrollerWorldMapEffects.cs` | 2 | [compat] Unity 4 shortcuts |
| `WaterEffect.cs` | 30 | [compat] Unity 4 shortcuts |
| `WaterFallSoundTrigger.cs` | 14 | [compat] Unity 4 shortcuts |
| `WaterSplash.cs` | 4 | [compat] Unity 4 shortcuts |
| `windSoundTrigger.cs` | 14 | [compat] Unity 4 shortcuts |
| `WorldChangeButton.cs` | 4 | [compat] Unity 4 shortcuts |
| `WorldMap.cs` | 20 | [compat] shortcuts; [re-RETRY 0005/0006] bosses open, worlds unlockable (Mods switch) |
| `WorldMapEffects.cs` | 2 | [compat] Unity 4 shortcuts |
| `WorldMapFutureLight.cs` | 8 | [compat] Unity 4 shortcuts |
