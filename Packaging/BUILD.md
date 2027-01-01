# Building Omvia for Windows

The per-user EXE, portable ZIP, Claude Desktop MCPB and versioned checksum list go to release. Neither the application nor its installer needs a Freefall checkout, service or client connection.

## Build machine

Use Windows x64, PowerShell 7, Windows tar, the .NET 10 SDK, uv and a clean uv-managed x64 CPython 3.12 environment. Beta 3 uses Python 3.12.16. Restore access to NuGet, npm and Python packages is required on the build machine. The smoke test additionally needs the Codex and Claude native CLI executables on PATH. End users only need the CLI for the client they choose to connect.

From the project root in PowerShell, close open worker sessions, then run

~~~powershell
uv python install 3.12.16
uv venv --managed-python --python 3.12.16 .venv
uv pip sync requirements.txt
.\Packaging\build.ps1 -Smoke
~~~

Omit the first three lines when the existing project environment already matches requirements.txt. Use a clean checkout for distribution. The build replaces generated staging directories under Packaging\work. No installer compiler needs to be installed globally. The script checks the pinned compiler archive hash and ISCC signature before compilation. Pass -SigningThumbprint with a real CurrentUser My certificate thumbprint to sign the worker before staging and the installer before hashing. Invalid signatures fail the build. No timestamp service or identity is provided.

## Contents and tests

- The worker is published self-contained for win-x64. Its private .NET and Windows Desktop runtime version is pinned in build.ps1. The bridge runs with an isolated Python search path. The package stages a copy of the managed Python base distribution and the locked dependency set. Use an unmodified Python environment.
- The installer is compiled from Omvia.iss. The smoke test and portable check use disposable profiles. The clean-profile check requires no assistant client. Its stable AppId is used for updates. Keep the same AppId across versions. Update the version in both packaging and application metadata for a new release.
- The smoke test runs setup repeatedly and the uninstaller in a temporary directory. The fixture flag suppresses shortcut and Installed Apps registration. It checks installed file hashes, both local bridges, demo launch, client registration and explicit migration with separate CLI configuration directories. No user model requests are made.
- The crash test exercises the WPF dispatcher and an unhandled Python exception in child processes. It checks report rotation and omission of a sentinel message.
- To exercise the packaged worker on a quiet interactive desktop, run the following from the project root. These checks use disposable windows and move focus to their own test controls. They do not approve any real user request.

~~~powershell
Checks\bin\Release\net10.0-windows\Checks.exe --apps --packaged
Checks\bin\Release\net10.0-windows\Checks.exe --minimized --watch --packaged
Checks\bin\Release\net10.0-windows\Checks.exe --minimized --watch --edge --packaged
~~~

Regenerate the icon with node Packaging/brand-v3.cjs using @resvg/resvg-js 2.6.2 in Packaging/work/brand. The --dock-preview option regenerates the shared panel image used in the offline guide.

## Claude Desktop export

Choose Claude Desktop extension in the installed Omvia app to create a standalone bundle. For an automated build, set LOCALAPPDATA in the child process to a temporary build folder and run Packaging/work/app/runtime/python.exe -I -B Packaging/work/app/connect.py extension. The output is Omvia/Extensions/Omvia.mcpb under that folder. Export after every release. Only manifest-listed runtime files, the bridge, artwork and notices are copied. The smoke test starts the extracted binary from its manifest.

## Milestone 11 verification

The M11 build is 3.0.0-beta.3 from `796b67a`. Keep the verified copy in `Packaging/work/m11/verified` intact. For a repeat, export the implementation into a fresh isolated tree, then follow the M10 procedure below with the Beta 3 filenames and worker and Practice file version 3.0.0.3. Preserve Brand-M11 in the export and use the same pinned compiler, Python, frameworks and 2.1 rollback baseline.

In the correction case check the Dynamic Island, Watch opt-in, click-through edges, minimize and resume, target loss and emergency stop. For the cursor checks, create Checks/bin in the disposable working directory and run Checks with --dock-preview, then with no arguments. Check solo olive, paired blue and orange, the return to olive on pause and refusal when a control changes. Respect Windows animation preferences during normal testing.

## Milestone 10 verification

Use the isolated tree Packaging/work/m10/verified. Archive implementation 9d1e8ca there and follow the M9 preparation instructions, including the pinned 2.1 baseline. Version 3.0.0-beta.2 is the first M10 build line. Keep older packages separate. Do not identify a Beta 1 milestone by its filename alone.

1. Build the Debug fixture as shown below and run the package build without -Smoke. The staged app must exist before bridge testing.
2. Run `.venv/Scripts/python.exe -X utf8 Packaging/test_release.py` in that copy. This compares the version from the project with release filenames, checksums, the extension manifest, credits, guide and crash reporter. It verifies staged hashes, archive CRCs and packaged worker and bridge bytes. Independently compare the checksums to V3-STATUS.md. Check worker and Practice file version 3.0.0.2 and both included framework versions 10.0.16.
3. Repeat the M9 serial suite with separate disposable profiles, idle checks and nine seconds between cases. The updated correction fixture renders task-en.png and task-ar.png, checks navigation and a local Arabic proposal, replaces controls before planning and after permission, and requires a fresh proposal for the successful fill. Review these and the compact views from the fixture directory only.
4. After GUI testing, run smoke.py, test_portable.py and test_fresh.py separately with the same isolation. Use the Beta 2 checksum list and leave the top-level release directory intact.

## Milestone 9 verification

Use the M8 procedure in Packaging/work/m9/final with the M9 implementation archive. Keep .venv, the compiler archive, release baseline, outputs and test profiles isolated. Run Python with -X utf8. Preserve at least nine idle seconds between GUI profiles. Check for active action and team stop handles before each case. The correction fixture refuses to broadcast if work is in progress.

- Run Checks with `--assistant` in a disposable profile. Expect routing boundaries at 3 and 6 GiB, exact bindings, bilingual task labels, DPAPI recall and tamper rejection, removal, and the M8 checks. No model service, account or audio device is needed.
- Build the separate Debug fixture as below. Run `--correction --render` against the staged Practice. Verify Keep steps, fresh values, ID rotation and budget edit invalidation. Inspect only the synthetic en.png, ar.png and planning-*.png renders. The additional render-only checks can run separately with `--render`.
- Run `check_mcp.py --offline` for simulated paired failure and timeout checks, then the staged bridge test. Add `--practice-client --rounds --team --paired --packaged` and the same flags plus `--deny` to the M8 suite. Require peer_unready and zero edits on paired denial. Run handoff, cancellation, stop, goal, browser, V2, V3 and visual regressions separately.
- After GUI checks finish, run installer, portable and fresh-profile verification as in M6. Verify SHA256SUMS, staged manifest, included frameworks and archive CRCs. Do not distribute local builds.

## Milestone 8 verification

Use the M7 procedure below with the M8 implementation archive under Packaging/work/m8/final. Copy the environment, pinned installer and compiler archive there. Use a separate profile per case and nine idle seconds between profiles. Run the installer cycle only after GUI cases finish.

The separate Debug fixture exercises the actual recognition callback with synthetic phrases and no device. It checks a screen question, single-field proposal, contextual revision and plan question without dispatch. It interrupts a pending review, checks for an empty field and requires an explicit zero-completed stale receipt after control replacement. The disposable profile uses Slow pace and resolves the Reset button before consent to avoid racing the test itself. Only a fresh suggestion and permission can fill the replacement. The fixture checks progress, overlay bounds, highlighter mode, desktop exclusion and dismissal when Practice replaces controls.

Run Checks with --assistant for bilingual parser, late callback, confidence and preference checks. Inspect only the rendered synthetic compact views. Do not use live microphone, chat or personal windows. Verify SHA256SUMS, manifest, ZIP integrity, private frameworks and exclusion of the Debug fixture.

## Milestone 7 verification

Archive the implementation commit into a separate Packaging/work/m7/final tree. Follow the M6 staging instructions below with that path, including the pinned 2.1 installer, copied virtual environment, compiler archive and isolated output. Run the package build before the bridge checks. Use Python with `-X utf8`. Build the M5 Debug fixture separately in the staged copy. Never include that fixture in the package.

Run each case on an idle desktop, with a new temporary LOCALAPPDATA and at least nine seconds of idle time between profiles. The fixture interacts only with its own generated Practice windows. Keep other workers closed because the correction test calls Stop all.

1. Run `Packaging/work/fixture/Omvia.exe --correction --render`. Check both dashboard languages, maximized Practice, invalidation on task edit and synthetic interruption. The second Practice window uses the rounds layout. The test replaces Notes after Allow once, checks the replacement is empty, requests new steps and verifies the new fill. It does not open an audio device.
2. Run `Checks/bin/Release/net10.0-windows/Checks.exe --assistant`. Check English and Arabic, exact and related names, four steps, refusal cases, synthetic prompt byte length and voice boundaries. Then run `Packaging/test_v3_bridge.py` with the staged environment.
3. Use the packaged V3, visual, V2 connection, app, goal, parallel, team and minimized browser checks below. When Claude Desktop is already open use `--v2 --connections --desktop-running`. Run `node Packaging/test_browser.cjs` separately.
4. Finish GUI checks before running the isolated lifecycle, portable and fresh-profile scripts listed under M6. Validate SHA256SUMS, manifest, runtimes and both ZIP containers. Do not change a real installation.

The free-chat byte sample uses Preview, Draft and Title in that order, with their Watch type prefixes, and the exact English task in Checks/IntentChecks.cs. Count the UTF-8 bytes of TaskCard.ChatPrompt including the random ten-character ID and LF separators. Compare against the same input at M6. Measure assistant usage separately.

## Milestone 6 verification

Use a fresh archive of the implementation commit under Packaging/work/m6/final. Copy a clean .venv, Packaging/work/inno.tgz and the pinned 2.1 installer into their corresponding paths there. Use PowerShell 7 and set `$env:PYTHONUTF8=1`. Run `./Packaging/build.ps1` first. Keep unsigned output inside the isolated copy. Compare the three files against release/SHA256SUMS-3.0.0-beta.1.txt and check both included frameworks in Packaging/work/native/Omvia.runtimeconfig.json.

Use a separate temporary LOCALAPPDATA per profile. Run checks serially with at least nine seconds between profiles. Keep the desktop idle. Start with the M5 fixture below and the M3 visual checks. The dashboard must cover the primary screen and restore in English and Arabic. The launcher test searches for Calculator, verifies that nothing was preselected, filters synthetic Windows names and rejects stale selection. Practice is maximized when supported. Visual tests deny Show desktop, Windows apps and Paint. Never grant a real launch in these checks.

Run M4, M2, the two browser Watch cases and the packaged app fixture. Run `--v2 --connections --desktop-running` when Claude Desktop is open. Finish GUI tests before running the three scripts separately with `.venv/Scripts/python.exe -X utf8` in this order, one disposable profile at a time.

1. Packaging/smoke.py with the pinned baseline present
2. Packaging/test_portable.py
3. Packaging/test_fresh.py

For a repeatable idle sample, start only the staged engine with `--worker` and redirected pipes in a disposable profile. Send one invalid key for open, verify rejection and wait two seconds. Keep stdin open. Record the change in TotalProcessorTime over 60 samples of WorkingSet64 taken 250 ms apart. Close stdin and wait for exit. For active runs, sample only processes matching the staged engine path every 200 ms. Compare per-PID CPU deltas and working sets. Keep browser, harness, provider and Python usage separate. See [M6 evidence](../V3-STATUS.md#milestone-6-release-readiness).

## Milestone 5 development checks

Stage the M2 layout in Packaging/work/m5. From that copy, run the following serially on an idle desktop. The fixture target builds a separate Debug executable. Never publish it. It opens only a generated Practice target, feeds text into the recognition callback and exercises Stop all. Keep other work idle. No microphone, audio output, live account or model turn is needed.

~~~powershell
$check = "Checks/bin/Release/net10.0-windows/Checks.exe"
& $check --assistant
dotnet build Native -c Debug -warnaserror "-p:CustomAfterMicrosoftCommonTargets=$pwd/Packaging/AssistantFixture.targets" -o Packaging/work/fixture
Start-Sleep -Seconds 9
& ./Packaging/work/fixture/Omvia.exe --correction --render
Start-Sleep -Seconds 9
& $check --v3 --packaged
~~~

The correction run also writes English and Arabic synthetic composer images beside the fixture. Use --render alone for UI checks without a worker. The V3 case also checks a slow approved step interrupted after 1.8 seconds. Run the M4 checks and packaged regressions with nine idle seconds between profiles. Run installer smoke separately. Check real language packs, speech accuracy, device failures and monitor scaling separately before distribution.

## Milestone 4 development checks

Use the isolated M2 build layout below. Run these from that copy after staging. The fixture checks process paths and randomized titles, then uses UI Automation on two disposable Practice windows. Keep the desktop idle and run the installer smoke suite separately.

~~~powershell
.venv/Scripts/python.exe check_mcp.py --offline
.venv/Scripts/python.exe Packaging/test_v3_bridge.py
$check = "Checks/bin/Release/net10.0-windows/Checks.exe"
foreach ($mode in @("parallel","cancel","stop-team","handoff","deny")) {
    Start-Sleep -Seconds 9
    $flags = @(switch ($mode) {
        "cancel" { "--cancel" }
        "stop-team" { "--stop-team" }
        "handoff" { "--handoff"; "--codex" }
        "deny" { "--handoff"; "--deny" }
    })
    & $check --practice-client --rounds --team --packaged @flags
    if ($LASTEXITCODE) { throw $mode }
}
~~~

All team runs first reject an insufficient action budget, two different title fragments for one window and a blocked second assignment. The parallel case pauses the first worker until the second finishes. The handoff case requires a visible authorization prompt and count. The denial case verifies the dependent field stays empty. The stop case cancels both initial reviews. Byte totals exclude rejection probes and MCP framing.

## Milestone 3 development checks

Use the same disposable package layout as M2. The native project targets Windows SDK 10.0.19041 for local OCR. Build with the pinned .NET and Windows Desktop runtime versions from build.ps1. Verify both entries in Packaging/work/native/Omvia.runtimeconfig.json. The Windows SDK reference pack has its own version. The visual fixture needs an installed Windows OCR language able to read the English word Fixture.

After building, use a separate temporary LOCALAPPDATA for the shell running the checks. Run serially and leave the app hub idle for at least eight seconds between profiles.

~~~powershell
$check = "Checks/bin/Release/net10.0-windows/Checks.exe"
& $check --visual-help --packaged
.venv/Scripts/python.exe Packaging/test_v3_bridge.py
~~~

Run the M2 cases below as regression checks. Run setup tests separately. The visual fixture checks a negative-origin display in memory. For hardware validation, move a synthetic window between monitors with different scaling, request a marker and preview on each, and verify that moving the window during approval stops the request. Test drag masking with private-looking synthetic labels only.

## Milestone 2 development checks

Use a separate working copy with its own release folder, .venv, Packaging/work/inno.tgz and pinned 2.1 baseline. Stage it as above. Run only one interactive test at a time. Finish installer tests separately. After changing fixture profiles let the previous app hub exit (at least eight idle seconds). Avoid running other desktop actions during measurements.

~~~powershell
$check = "Checks/bin/Release/net10.0-windows/Checks.exe"
.venv/Scripts/python.exe check_mcp.py --offline
.venv/Scripts/python.exe Packaging/test_v3_bridge.py
& $check --practice-client --rounds --goal --packaged
& $check --practice-client --rounds --goal --codex --packaged
& $check --practice-client --rounds --goal --codex --codex-client --packaged
& $check --practice-client --rounds --goal --deny --packaged
& $check --practice-client --rounds --goal --stale --packaged
& $check --practice-client --rounds --parallel --packaged
& $check --v3 --packaged
~~~

The Codex client flag runs a scripted tool call through the installed Codex app-server with a temporary CODEX_HOME, ephemeral thread and no model turn. Requires mcpServerStatus/list and mcpServer/tool/call. Discovery alone uses `.venv/Scripts/python.exe Packaging/test_codex_client.py --discover`. A disconnected model WebSocket in this unauthenticated fixture does not establish plan availability. For Claude Code check `claude mcp get omvia` after registering only the staged bridge in a disposable CLAUDE_CONFIG_DIR. Keep actual assistant settings unchanged.

Compare the last cumulative line of the goal and parallel runs. Count UTF-8 bytes of compact name and arguments plus the exact receipt text. Exclude protocol framing, discovery, negative probes and the separate peer worker. The offline script separately measures compact JSON for the tool list and server instructions. Clients can cache, defer, wrap or duplicate tool data. These sizes do not measure billing.

## Milestone 1 development checks

After staging, run these in a quiet Windows desktop session. Run one suite at a time. The installer smoke test also opens panels and takes desktop leases. Use only the disposable Practice windows. The tests check the packaged worker path and randomized window titles before allowing actions.

~~~powershell
$check = "Checks/bin/Release/net10.0-windows/Checks.exe"
& $check --practice-client --rounds --packaged --parallel
& $check --practice-client --rounds --codex --cap
& $check --practice-client --rounds --swap
& $check --practice-client --rounds --stale
& $check --practice-client --rounds --stale --late
& $check --practice-client --rounds --deny
& $check --practice-client --rounds --change
& $check --practice-client --rounds --restart
& $check --practice-client --rounds --expire
.venv/Scripts/python.exe Packaging/test_v3_bridge.py
~~~

When Claude Desktop is open, use `--v2 --connections --desktop-running` to assert that the app leaves its registration alone. Otherwise use the normal connections test. The expiry case waits 121 seconds. The three-round case separates the last field edit from Preview. The parallel case uses a second worker during label review and a third disposable foreground window. All calls use scripted protocol clients. No live model or account is required.

## Distribution

Upload all four files from a clean release directory as GitHub prerelease assets. Use the versioned SHA256SUMS file. No client configuration files, credentials, test profiles, personal documents, code signing keys or crash logs are part of the installer. The app includes Credits.txt, Guide.html, a licenses directory and an installed-file checksum manifest. Keep those notices with the product. See [the project guide](../USING.md) for operation and troubleshooting.


## 2.0 verification

Native builds use Packaging/work/compile to avoid replacing a running development worker. Run the following after staging in a disposable shell. The profile check moves the pointer to its own pad.

~~~powershell
$env:LOCALAPPDATA = Join-Path $PWD ("Packaging\work\qa-"+[guid]::NewGuid())
New-Item -ItemType Directory $env:LOCALAPPDATA
$check = "Checks\bin\Release\net10.0-windows\Checks.exe"
& $check --v3 --packaged
& $check --visual-help --packaged
& $check --practice-client
& $check --practice-client --codex
.venv\Scripts\python.exe Packaging/test_v3_bridge.py
& $check --v2 --connections
& $check --profiles --packaged
& $check --apps --packaged --expiry
& $check --minimized --watch --packaged
& $check --minimized --watch --edge --packaged
node Packaging/test_browser.cjs
.venv\Scripts\python.exe Packaging/test_portable.py
~~~

For the optional upgrade and rollback cycle put the pinned Omvia-Setup-2.1.0-beta.1-x64.exe in release before running -Smoke. Run .venv/Scripts/python.exe Packaging/test_fresh.py separately to exercise an empty Unicode profile with system-only PATH and no detected clients. Silent fixtures suppress shell integration. See OMVIA-2.md for the update workflow.
