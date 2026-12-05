# FAQ

## Is this a fork of re-RETRY?

No. It's a separate project that credits re-RETRY. re-RETRY is a Makefile and patches that
disassemble the original 32-bit APK, patch its manifest and its compiled .NET code (IL), and reassemble it. RETRY Redux shares none of those files: it re-does the same
eight changes in the recovered C# source of a Unity 2022 project. Keeping it separate also keeps
re-RETRY's own (non-free) patch license with re-RETRY, while its purchase condition is still honoured
here (see the [license](../LICENSE)).

## Why can't I just install the original or re-RETRY's APK?

On phones without 32-bit support, you can't. Their CPUs can't run the 32-bit code that Unity 4 produced,
and Android rejects the APK. See [How it works → why a port is needed](how-it-works.md#background-why-a-port-is-needed).

## Can the "Made with Unity" splash be removed?

Not with Unity 2022.3 and a free Personal license: Unity shows it, and the setting to hide it only works
with a paid Pro/Enterprise license. Patching it out of the built game would break Unity's license terms,
so the kit doesn't. Unity 6 lets Personal users turn it off, so moving the port to Unity 6 would allow
it. That's possible future work, with its own API changes to port and test.

## Does it need the internet?

No. The Android build doesn't even have the INTERNET permission. Building does need internet: for the
AssetRipper download, and for Gradle's first Android build.

## Does it send any data anywhere?

No. The game's online services are stubbed, Flurry and TestFlight are disabled, Unity's analytics,
crash reporting, performance reporting and hardware statistics are off, and the Android app can't open
network connections at all.

## Do purchases, leaderboards and cloud saves work?

No. Their servers are gone. Coins still come from playing and from the reward buttons (which pay out
instantly, with no ad); for unlimited coins, turn on *Free coins* in **Settings → Mods**.

## Where's my progress saved? Can I move it from the original game?

On Android, in the app's own private storage (standard Unity player prefs). It's separate from the
original `com.rovio.retry`, so progress doesn't carry over. To skip ahead, turn on *Unlock all* in
**Settings → Mods**, which also has a *Delete save* button. On PC, see
[Building → Running the PC versions](building.md#running-the-pc-versions).

## Can I keep the original RETRY installed too?

Yes. RETRY Redux uses the package name `com.rovio.retry_mod`, so it installs alongside
`com.rovio.retry`. It *does* share that package name with re-RETRY's build, so only one of those two
can be installed.

## Does it work on Windows/macOS hosts (for building)?

The scripts are written and tested for Linux. The Unity project itself is ordinary: on any OS you can
open it in Unity 2022.3.62f3 and use the **RETRY Redux** menu to build. Making the project on another OS
would need a port of `make-project.sh`.

## Why Unity 2022.3 and not Unity 6?

2022.3 is a long-term-support release closer to Unity 4's APIs, which kept the port smaller. Unity 6 is
a possible next step (it would also allow removing the splash).

## Why does building need my Unity account?

Unity's editor checks for a license on every start, including headless runs. A free Personal license
is enough.

## Who made this?

RETRY is by Rovio Entertainment (2014). The gameplay patches come from
[re-RETRY](https://github.com/dancek/re-retry). RETRY Redux was made by
[birdguy-cs](https://github.com/birdguy-cs) with [Claude](https://claude.com/claude-code) (Anthropic).
