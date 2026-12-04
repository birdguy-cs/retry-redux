# Fidelity: how close is it to the original?

The goal is a game that plays and looks exactly like RETRY 1.5.0. This page says what is the same,
what differs, and how it was checked.

## Same as the original

- **All game logic.** Every change to the game's code is listed in [What the port changes](changes.md).
  Apart from the deliberate ones (ads, dead online services, re-RETRY's patches, PC input and video),
  each is a mechanical rename to the Unity 2022 equivalent of the same call.
- **Levels, art, sound and music** come straight from your APK, and so does the **app icon**.
- **Physics settings:** gravity (0, −9.81), velocity/position iterations (8/3), every 2D solver
  setting, the layer collision matrix, the fixed timestep (0.02 s = 50 physics steps per second) and
  the maximum timestep (0.06 s) are the original's values.
- **Frame rate:** the game sets it itself (30 fps during loading, 60 in play), as before. The plane's
  thrust and lift are applied in `FixedUpdate`, so flight behaves the same at any frame rate. This
  matters on PCs with 120/144 Hz monitors.
- **Quality settings**, including the per-platform defaults (Android "Simple", PC "Fantastic"), are the
  original's.
- **Rewards:** the instant reward sends the same signals as a fully watched ad, so the game reacts
  exactly as after a real one.

## Physics

Unity 2022 has 2D-physics options that didn't exist in Unity 4. Their defaults are not necessarily
Unity 4's behaviour, so the port sets them explicitly:

| Option | Set to | Why (Unity 4 behaviour) |
|---|---|---|
| `Physics2D.queriesStartInColliders` | on | raycasts hit the collider they start inside |
| `Physics2D.autoSyncTransforms` (and 3D) | on | moving a transform updated physics immediately |
| `Physics2D.reuseCollisionCallbacks` (and 3D) | off | each collision callback got a fresh object |
| `Physics2D.simulationMode` | FixedUpdate | physics stepped in the fixed update |

**The one known limit:** Unity 2022 uses a newer version of the Box2D physics engine than Unity 4.5.
The algorithms and settings are the same, but internal numeric details changed between versions, so
tiny differences in how a crash or a bounce plays out are possible. That can't be avoided without
Unity 4's 32-bit engine, which is the thing being replaced.

## Differences you can see

- **"Made with Unity" splash at startup.** Unity 2022's free Personal license always shows it. Rovio's
  paid license didn't. See the [FAQ](faq.md#can-the-made-with-unity-splash-be-removed).
- **App name** "RETRY Redux" and package `com.rovio.retry_mod`, so it doesn't replace the original.
- **No ads**, and reward buttons work instantly.
- **Everything unlocked, retries and coins never run out** (re-RETRY's patches). Each can be switched
  off in **Settings → Mods**, which gives the original game's rules back.
- **Settings:** the SOCIAL section (Facebook, Google Play) is replaced by **RETRY REDUX → MODS**.
- **Online features are gone**: leaderboards, friends, cloud saves, purchases, Facebook. Their
  servers don't exist any more, so they'd fail in the original too.

## How it was checked

- **Code review against the untouched export:** every non-mechanical change was read and compared
  with the original code path, including the reward flow, the startup config path, and every removed
  branch. That's how two problems were caught: an unnecessary edit was reverted to the original code,
  and the "removed GUITexture branches" change was confirmed harmless (no GUITexture/GUIText exists in
  any scene or prefab).
- **Settings diff:** physics, time and quality settings were compared field by field with the
  original's.
- **Rendering:** an automatic, off-screen screenshot tour (see [Building](building.md#developer-screenshot-tour))
  covers the intro, start screen, world maps, settings, credits, shop, power-ups and a sample of stages
  across the worlds. It's used to find and fix rendering bugs (invisible sprites, black boxes, a
  misplaced plane). The kit-built game's screenshots match the development build's, apart from frame
  timing of animated clouds and water.
- **On a phone:** the arm64 APK was installed on a 64-bit-only phone (Fairphone 6, Android 16). It
  starts, plays the intro video and draws the menus and stages correctly, with no crashes in the
  system log.
- **Reproducibility:** two independent runs of `make-project.sh` gave byte-identical projects (6,485
  files).
