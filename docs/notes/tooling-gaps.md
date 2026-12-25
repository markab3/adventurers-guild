# Tooling gaps for Godot 4 mobile development

Audited 2026-12-25 on the dev host (Linux Mint 21.3, x86_64, 8 cores, 29 GB RAM, ~135 GB free).
Nothing was installed or changed on the host. A throwaway probe project in a scratch dir was used to test `godot --headless`.

Evidence labels: **[HOST]** checked on this host, **[DOCS]** from official Godot 4.3 docs (URL given), **UNVERIFIED** not checkable from this host or the docs I fetched. Treat UNVERIFIED items as leads, not facts.

Docs used:
- Android: https://docs.godotengine.org/en/4.3/tutorials/export/exporting_for_android.html
- C#: https://docs.godotengine.org/en/4.3/tutorials/scripting/c_sharp/c_sharp_basics.html
- iOS: https://docs.godotengine.org/en/4.3/tutorials/export/exporting_for_ios.html

## 0. Corrections to the earlier host report

- **Export templates are in the wrong place [HOST].** Files exist at `~/.local/share/godot/export_templates/4.3.stable.mono/templates/android_debug.apk` etc. (plus `version.txt` = `4.3.stable.mono`). Godot looks for `~/.local/share/godot/export_templates/4.3.stable.mono/android_debug.apk` and failed with "No export template found at the expected path". They were extracted one directory too deep. Fix: move the contents of `templates/` up one level (no sudo, no download). The Android, iOS and Linux templates are all present in the zip.
- **The user has passwordless sudo [HOST]** (`sudo -n true` returned 0), so "needs sudo" items below are installable without a password prompt. Items needing an account or hardware still need the owner.
- `/dev/kvm` is readable and writable by `mark` through an ACL entry [HOST]. `mark` is not in the `kvm` group, but access works.
- The probe export (`godot --headless --export-debug Android`) listed exactly what is missing: templates (wrong path), debug keystore, Java SDK path, Android SDK path [HOST].

## 1. Android

| Item | Status | Required by Godot 4.3 [DOCS] | Install step | Owner needed? |
|---|---|---|---|---|
| JDK | **Wrong version**: OpenJDK 11 JRE only, no `javac` [HOST] | OpenJDK 17 | `sudo apt install openjdk-17-jdk-headless` (candidate 17.0.21 available in apt [HOST]) | No (passwordless sudo) |
| Android cmdline-tools | Missing | "Command-line Tools (latest)" | Download from Google, unpack to `~/Android/Sdk/cmdline-tools/latest` (script below) | No |
| platform-tools (adb) | Missing | 34.0.0 or later | `sdkmanager "platform-tools"` | No |
| build-tools | Missing | 34.0.0 | `sdkmanager "build-tools;34.0.0"` | No |
| platform | Missing | android-34 | `sdkmanager "platforms;android-34"` | No |
| NDK / CMake | Missing | NDK r23c (23.2.8568313), CMake 3.10.2.4988404 listed by the docs | `sdkmanager "ndk;23.2.8568313" "cmake;3.10.2.4988404"` | No. Likely only needed for GDExtension or custom builds; with the prebuilt templates it may be unnecessary. UNVERIFIED |
| SDK licences | Not accepted | n/a | `yes \| sdkmanager --licenses` | Owner should read and accept the licence terms |
| Android build template | Not installed (no project yet) | Only needed for "Use Gradle Build" (plugins, custom manifest). UNVERIFIED whether C# needs it | In the editor: Project > Install Android Build Template, or the CLI flag `--install-android-build-template` [HOST: flag exists in `godot --help`] | No |
| Debug keystore | Missing [HOST: "Debug keystore not configured"] | Editor setting or preset | `keytool -genkeypair -v -keystore ~/.android/debug.keystore -storepass android -alias androiddebugkey -keypass android -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=Android Debug,O=Android,C=US"` (the docs show a similar `keytool -v -genkey` form). Never commit it. | No |
| Release keystore | Missing | Needed for Play Store; docs say keystore and key password must currently be the same [DOCS] | Same `keytool` with a real alias and a strong password. Back it up: losing it matters for updates (Play App Signing can mitigate, UNVERIFIED) | **Owner**: password and backup are the owner's |
| Godot editor settings | Missing: no `~/.config/godot/` [HOST] | Java SDK Path and Android Sdk Path (Editor Settings > Export > Android) | Open the editor once, or write `~/.config/godot/editor_settings-4.3.tres` by hand. Keys: `export/android/java_sdk_path`, `export/android/android_sdk_path`, `export/android/debug_keystore`, `..._user`, `..._pass` (key names UNVERIFIED, confirm in the editor) | No |
| Env var alternative | n/a | `GODOT_ANDROID_KEYSTORE_DEBUG_PATH/_USER/_PASSWORD` and `..._RELEASE_...` override preset values [DOCS]. Good for CI | Set in shell or CI secrets | No |
| Emulator | Missing; KVM works [HOST] | Not required by Godot | `sdkmanager "emulator" "system-images;android-34;google_apis;x86_64"` then `avdmanager create avd`. ~10 GB disk. The x86_64 emulator needs an x86_64 export; see C# note below | No |
| Physical device | Not attached; `lsusb` shows only root hubs [HOST] | Developer options + USB debugging on | Needs a phone and cable | **Owner (hardware)** |
| adb over USB | Missing (adb) | | `sudo apt install adb` is old (10.0.0 in apt [HOST]); prefer the SDK platform-tools. `mark` is in `plugdev`, so udev rules should apply (UNVERIFIED) | Owner for the phone |
| adb over wifi | n/a | Android 11+ "Wireless debugging" pairing | `adb pair <ip:port>` then `adb connect <ip:port>` | **Owner** (pairing code on the phone) |
| scrcpy | Missing | Optional | `sudo apt install scrcpy` (1.21 in apt [HOST], old but works with adb). Newer from GitHub releases, UNVERIFIED | No |
| Gradle / `gradle` CLI | Missing | Not needed: Godot uses the Gradle wrapper in the build template. UNVERIFIED | none | n/a |

The Godot docs say not to use an Android SDK from distro repositories [DOCS]. Use Google's cmdline-tools download, not `apt install android-sdk` (28.0.2 in apt, too old).

## 2. C# on mobile

- Godot 4.3 mono on this host reports `4.3.stable.mono.official.77dcf97d8` [HOST]. The .NET SDK is 8.0.128 [HOST], single SDK. Workloads installed: `wasm-tools` only [HOST].
- Docs: "Android and iOS platform support is available as of Godot 4.2, but is experimental and some limitations apply." [DOCS C# page]. The Android export check in the probe also printed "Exporting to Android when using C#/.NET is experimental." [HOST]. The C# page also still says "implemented with .NET 6.0" and "exporting .NET projects is supported for desktop platforms" (stale wording, internally inconsistent with the line above).
- iOS: "Projects written in C# can be exported to iOS as of Godot 4.2, but support is experimental and some limitations apply." [DOCS iOS page].
- No separate .NET `android` workload is mentioned in the Godot docs [DOCS]. Godot supplies its own runtime for exports. First Android C# export probably downloads runtime packs from NuGet, so it needs network access: UNVERIFIED. Do not install `dotnet workload install android` unless an export error asks for it.
- Known limits, from memory of Godot release notes, all UNVERIFIED here: the project needs `net8.0` target framework for mobile (the default 4.3 template is net6.0/net8.0, check `.csproj`); Android C# builds target arm64 and x64 and not x86/arm32; iOS C# uses NativeAOT-style ahead-of-time compilation and cannot use runtime reflection emit, so avoid libraries that need it; no C# on web. Verify each before relying on it.
- Risk to flag to the owner: C# mobile export is documented as experimental. A tiny "hello world" Android export of a C# project is the cheapest way to retire this risk (it needs the Android setup above, so it is a blocker before first device test).

## 3. iOS

Impossible on this host [DOCS: "You must export for iOS from a computer running macOS with Xcode installed"]:
- Xcode, `xcodebuild`, the iOS SDK, code signing with Apple certificates, provisioning, the iOS Simulator, and TestFlight upload (`xcrun altool`/Transporter/Xcode). All are macOS-only.
- Godot can run on Linux and can produce an iOS export only on macOS per the docs. An export from Linux has not been tested and is not claimed to work. The exported Xcode project still has to be built on a Mac.

Options (listed, not chosen). Prices are from memory and UNVERIFIED unless noted; confirm on the vendor pages.

| Option | What it gives | Rough cost | Needs the owner |
|---|---|---|---|
| A. Apple Developer Program | Required for device install beyond 7-day free-provisioning, TestFlight and App Store | US$99/year (UNVERIFIED, stable for years) | Yes: Apple ID, payment, identity checks, 2FA |
| B. Own Mac (e.g. Mac mini) | Full Xcode, simulator, device testing, signing, upload | Hardware purchase, new Apple-silicon Mac mini is roughly US$600+ (UNVERIFIED) | Yes: purchase and setup. Remote access (SSH/VNC) could let a worker drive it |
| C. GitHub Actions `macos-*` hosted runners | Build the Xcode project, archive, sign (with certs in secrets), upload to TestFlight; no simulator-UI interactive testing | The repo is private [HOST]. Free-plan minutes are limited and macOS minutes count at a multiplier (UNVERIFIED, check current GitHub billing docs). Also still needs option A | Yes: signing certs and App Store Connect API key as secrets |
| D. Rented cloud Mac (e.g. MacStadium, AWS EC2 Mac, MacInCloud) | Interactive Mac without buying hardware | Typically tens of US$ per month to a few $ per hour with minimum billing (UNVERIFIED) | Yes: account and payment |
| E. Export to Xcode project here, build elsewhere | Linux worker does game work; a Mac (B, C or D) only does the final build | Same as chosen Mac path | Same |

Note: the Godot iOS export needs the iOS export template (`ios.zip` is present in the installed templates [HOST]) and the Apple Team ID (10-char code) [DOCS]. No iOS build can be claimed verified from this host.

## 4. Headless and CI

- **Can `godot --headless --export-debug Android` run here?** Not yet. The CLI runs [HOST] and fails with an explicit list of missing pieces (section 0). Once templates are moved, JDK 17 is installed, SDK paths and debug keystore are configured, it should work. That end state is UNVERIFIED, since I did not install anything.
- Related flags present in `godot --help` [HOST]: `--import`, `--export-debug`, `--export-release`, `--export-pack`, `--install-android-build-template`, `--check-only`, `--write-movie`.
- `export_presets.cfg` must be committed (without secrets) so CLI export has presets. Credentials come from `GODOT_ANDROID_KEYSTORE_*` env vars [DOCS].
- **GitHub Actions: no workflow exists.** `hermes` has no `.github/` directory [HOST], so there is no CI yet. This PR is docs-only and has no checks to wait for.
- A future Android workflow needs (UNVERIFIED as a combined recipe): `ubuntu-latest` runner, `actions/setup-dotnet` with 8.0, `actions/setup-java` with temurin 17, Android SDK (GitHub Ubuntu images ship one, but pin the packages in section 1), Godot 4.3 mono binary and mono export templates downloaded from godotengine.org or GitHub releases and cached, `godot --headless --import` then `--export-debug`, keystore from secrets decoded to a temp file, job `timeout-minutes` and a per-step timeout (required by the project rules).
- **Unit tests for C#:**
  - Plain `dotnet test` (xUnit/NUnit/MSTest) on a separate logic assembly with no Godot types. Runs on this host with the installed SDK. Simplest and most reliable for an agent worker. Recommended structure is game rules in a plain class library, Godot scenes as thin glue. This is design advice, not a verified fact.
  - GdUnit4 (GdUnit4Net) runs tests inside Godot, so it can test nodes and scenes. Needs the editor/runtime and in my understanding a display or `--headless`; compatibility with 4.3 and CLI behaviour are UNVERIFIED. Check its docs before adopting. Under project rules, flaky or hanging tests may be removed.
- **Lint/format:** `dotnet format` ships with the .NET 8 SDK (installed, [HOST] SDK 8.0.128). Use `dotnet format --verify-no-changes` in CI. Needs an `.editorconfig` in the repo (none yet).

## 5. Agent workflow: what a worker can and cannot verify

| Capability | Status |
|---|---|
| `dotnet build` / `dotnet test` on logic code | Possible [HOST: SDK present] |
| `godot --headless --import`, `--check-only --script`, run scenes headless | Possible [HOST: headless starts; probe printed "no main scene defined"] |
| Godot loads and a scene script runs under `--headless --quit-after N` | Possible; headless uses a dummy renderer, so no frames are rendered |
| Screenshots / video | Needs a rendered frame. `--write-movie` is present in the CLI [HOST] but needs a real renderer, so it does not work under `--headless` (UNVERIFIED here, not run). Not run because it opens a window on the owner's desktop |
| Xvfb | **Missing** (`xvfb-run`, `Xvfb` not on PATH [HOST]). `sudo apt install xvfb` (candidate available [HOST]) |
| Software GL rendering | The only GPU is an AMD Radeon HD 6850 (TeraScale, no Vulkan) [HOST], and Mesa `lvp` (llvmpipe) Vulkan ICD is present [HOST]. For Xvfb the project should use the Compatibility (OpenGL) renderer, which also suits mobile; a headless screenshot via Xvfb + llvmpipe is plausible but UNVERIFIED |
| A live X session exists (`DISPLAY=:0`) [HOST] | A worker can open a window on the owner's desktop. Avoid that for unattended runs |
| ffmpeg | Present [HOST] (useful to convert `--write-movie` output) |
| Run on Android device/emulator, touch input, performance, battery, store behaviour | **Cannot**, until adb, emulator or phone exist |
| Anything iOS | **Cannot**, ever, on this host |

Per project rules: anything needing a phone, emulator or iOS is reported "not executed, blocked by environment", never "passed".

## 6. Version control

- Current `hermes` `.gitignore` contains only `.worktrees/` [HOST]. Add before the first Godot commit (standard Godot 4 + .NET ignores; the Godot docs list `.godot/` and `*.translation` as non-versioned, UNVERIFIED which docs page):
  ```
  .godot/
  .mono/
  bin/
  obj/
  *.translation
  export_credentials.cfg
  *.keystore
  *.jks
  *.mobileprovision
  *.p12
  /android/build/
  .worktrees/
  ```
  Keep `export_presets.cfg` committed but make sure it holds no passwords (use env vars). `android/build/` is the generated build template: either ignore it and reinstall in CI with `--install-android-build-template`, or commit it if customised (decision for the owner).
- **Git LFS: not installed** (`git-lfs` missing [HOST]; apt candidate 3.0.2 available). Needed only if large binary art/audio is committed: `sudo apt install git-lfs && git lfs install`, then `.gitattributes` patterns for `*.png *.psd *.wav *.ogg *.mp3 *.ttf *.glb`, etc. GitHub LFS has a free quota (1 GiB storage and 1 GiB/month bandwidth per account, UNVERIFIED) that CI checkouts consume; if the art stays small (a few hundred MB), plain git is simpler. Decide when assets appear. Do not add LFS now.
- Repo size: currently tiny (seed commit only [HOST]). Biggest later risks are source art (PSD/Aseprite/Blender files), audio WAVs and checked-in exported builds. Do not commit APK/AAB/PCK files or `.godot/`.
- Worktrees: each Kanban worktree will need its own `.godot/` import cache and `.mono` build outputs, so first run in each worktree does a re-import. This is a time cost, not a blocker.

## Owner-review install script (NOT executed; read before running)

Review every line. It installs packages with `sudo`, downloads Google's command-line tools and accepts SDK licences on your behalf. Run section by section by hand. The cmdline-tools download URL and version number are UNVERIFIED (Google changes them); get the current link from https://developer.android.com/studio#command-line-tools-only and edit `CMDLINE_ZIP` first.

```bash
#!/usr/bin/env bash
# Adventurer's Guild: Android toolchain setup for Godot 4.3 on Linux Mint 21.3.
# NOT run by the agent. Review, then run by hand.
set -euo pipefail

# --- 0. Fix export template location (no sudo) ---
T="$HOME/.local/share/godot/export_templates/4.3.stable.mono"
if [ -d "$T/templates" ]; then
  mv "$T"/templates/* "$T"/ && rmdir "$T/templates"
fi
ls "$T/android_debug.apk" "$T/version.txt"

# --- 1. Packages (sudo) ---
sudo apt update
sudo apt install -y openjdk-17-jdk-headless xvfb git-lfs scrcpy adb unzip
# Make Java 17 the default for this shell and Godot:
export JAVA_HOME=/usr/lib/jvm/java-17-openjdk-amd64
git lfs install   # only if you decide to use LFS

# --- 2. Android SDK command-line tools (no sudo) ---
export ANDROID_HOME="$HOME/Android/Sdk"
mkdir -p "$ANDROID_HOME/cmdline-tools"
CMDLINE_ZIP="commandlinetools-linux-11076708_latest.zip"   # EDIT: current filename from the Android download page
cd "$(mktemp -d)"
curl -fLO "https://dl.google.com/android/repository/$CMDLINE_ZIP"
unzip -q "$CMDLINE_ZIP"
rm -rf "$ANDROID_HOME/cmdline-tools/latest"
mv cmdline-tools "$ANDROID_HOME/cmdline-tools/latest"
export PATH="$ANDROID_HOME/cmdline-tools/latest/bin:$ANDROID_HOME/platform-tools:$PATH"

# --- 3. SDK packages exactly as the Godot 4.3 docs list ---
yes | sdkmanager --sdk_root="$ANDROID_HOME" --licenses      # YOU are accepting Google's licences
sdkmanager --sdk_root="$ANDROID_HOME" \
  "platform-tools" "build-tools;34.0.0" "platforms;android-34" \
  "cmdline-tools;latest" "cmake;3.10.2.4988404" "ndk;23.2.8568313"

# Optional emulator (large download, KVM is available):
# sdkmanager --sdk_root="$ANDROID_HOME" "emulator" "system-images;android-34;google_apis;x86_64"
# avdmanager create avd -n ag_test -k "system-images;android-34;google_apis;x86_64" -d pixel_6

# --- 4. Debug keystore (kept outside the repo) ---
mkdir -p "$HOME/.android"
[ -f "$HOME/.android/debug.keystore" ] || keytool -genkeypair -v \
  -keystore "$HOME/.android/debug.keystore" -storepass android \
  -alias androiddebugkey -keypass android -keyalg RSA -keysize 2048 -validity 10000 \
  -dname "CN=Android Debug,O=Android,C=US"

# --- 5. Persist environment ---
cat >> "$HOME/.profile" <<'EOF'
export JAVA_HOME=/usr/lib/jvm/java-17-openjdk-amd64
export ANDROID_HOME="$HOME/Android/Sdk"
export ANDROID_SDK_ROOT="$ANDROID_HOME"
export PATH="$ANDROID_HOME/cmdline-tools/latest/bin:$ANDROID_HOME/platform-tools:$PATH"
EOF

# --- 6. Godot editor settings: set once in the editor (Editor > Editor Settings > Export > Android):
#   Java SDK Path       = /usr/lib/jvm/java-17-openjdk-amd64
#   Android Sdk Path    = ~/Android/Sdk
#   Debug Keystore      = ~/.android/debug.keystore, user androiddebugkey, password android

# --- 7. Phone (owner): enable Developer options > USB debugging, plug in, then:
#   adb devices            # accept the RSA prompt on the phone
#   adb pair HOST:PORT && adb connect HOST:PORT    # wireless alternative (Android 11+)
```

Caveats: `JAVA_HOME` set in `~/.profile` affects all Java tools for `mark`; `update-alternatives` (`sudo update-alternatives --config java`) is the system-wide route. Installing JDK 17 does not remove JDK 11. Kanban workers started before these edits will not see the new environment variables; restart them.

## Prioritised gap list

### Blocking now (before any Godot project work can be verified by a worker)
1. No Godot project, `.gitignore`, `.editorconfig`, `export_presets.cfg` (repo has only README and `.worktrees/`): created by implementation cards, not tooling. Listed so the gap is not forgotten.
2. Export templates installed one directory too deep: Android/iOS/desktop exports all fail on the template check. Fix is a local `mv` (script step 0).
3. `.gitignore` lacks Godot/.NET/secret patterns: risk of committing `.godot/`, `bin/`, `obj/`, keystores. Fix with the first Godot commit.
4. Decision for the owner: whether to keep game logic in a plain .NET class library so `dotnet test` can verify it headless. Without that, workers can verify very little.

### Blocking before first device test
5. JDK 17 (JDK, not JRE) missing; host has JRE 11.
6. Android SDK (cmdline-tools, platform-tools, build-tools 34.0.0, platform 34, NDK/CMake per docs) missing; no `ANDROID_HOME`.
7. Debug keystore and Godot editor settings missing.
8. No phone attached and no emulator: owner must supply a device (hardware) or accept the emulator install (KVM works).
9. adb missing; wireless pairing needs the owner at the phone.
10. C# Android export is experimental in 4.3 [DOCS]: do a minimal C# export-and-run spike early.
11. Xvfb missing (needed only for worker screenshots or GdUnit4 UI runs): optional but cheap.

### Blocking before store release
12. Release keystore (Android) with a backed-up password: owner.
13. Google Play developer account (fee, identity checks; fee amount UNVERIFIED, I recall US$25 one-time): owner. Play requires AAB [DOCS].
14. iOS: Mac access (own, rented or hosted CI), Apple Developer Program (US$99/year, UNVERIFIED), certificates, provisioning, App Store Connect API key: owner. iOS C# export is experimental [DOCS].
15. CI workflow (none exists today; there is no `.github/`) with job timeouts and secrets for keystores.
16. Git LFS decision once binary assets grow.
17. Store assets and metadata: adaptive and monochrome icons are required by Godot's Android export docs [DOCS].
