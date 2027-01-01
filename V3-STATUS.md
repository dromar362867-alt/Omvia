# Omvia 3.0 Beta 3 · Build and verification

The installer, portable archive and standalone Claude Desktop extension are free test builds for Windows x64. The previous public release remains unchanged.

## Milestone 11 · Native interface redesign

Local branch `omvia/m11` started at M10 `3b78e0d`. Implementation `796b67a` identifies as 3.0.0-beta.3. Use **Packaging/work/m11/verified/release** for M11. Earlier release folders are unchanged.

### Local unsigned packages

[Verification steps](Packaging/BUILD.md#milestone-11-verification) cover the isolated build. All 2,490 staged file hashes, three artifact checksums and both archive CRCs passed. Worker and Practice file versions are 3.0.0.3 with .NET and Windows Desktop 10.0.16.

```text
0c22edc212e47e5b623ea8d2ffa0d47751efba5ad538d4bac5fb7a332843f4a8  Omvia-Setup-3.0.0-beta.3-x64.exe
a3f8eb588ca51656dbca2451da756300a78e180ab476715a6ca6d6649a44712f  Omvia-Portable-3.0.0-beta.3-x64.zip
d13c0eb144b5a089f3739058c70214a5935edc259c9fd274de4e8d7b22f3821d  Omvia-3.0.0-beta.3.mcpb
```

### M11 verification

All 21 serial checks and three separate package checks exited zero with disposable profiles. Both bridges exposed 16 tools. Paired denial produced zero completed actions. Handoff, cancellation, Stop all, stale approvals, desktop exclusion and parallel focus and pointer stability passed. Chrome logged missing extension paths and Edge logged a pipe warning. Both passed minimized Watch, field readback and single delivery. The running Claude Desktop case withheld registration.

Installer smoke covered 2.1 upgrade, migration, reinstall, rollback, return to Beta 3 and uninstall. The exported extension initialized. Portable and fresh Unicode-path checks passed, including private runtime use in settings, demo and Practice. No personal installation, live model testing or publication. M12 scope remains open.

The isolated dock preview checked olive for a solo agent, blue for GPT/Codex and orange for Claude together, and a return to olive on pause. Both pointer fixtures invoked their approved control once and refused a changed target. The synthetic motion preview enabled animation only in its own process.

The island pass rebuilt Native, Checks, Practice and the Debug fixture with warnings treated as errors. The assistant and correction runs passed including the Practice island case. The new case checks initial positioning, magnetic center, no Watch on selection alone, session opt-in, click-through edge windows, collapse and resume, Stop revocation and target loss. The fixture uses the logo button to reveal controls in English and Arabic. The host had Windows animations off. A separate preview fixture enabled motion locally for recording against a synthetic background. Physical microphone response, mixed-DPI dragging and live accessibility tools remain unverified.

After the neutral glass pass, Release builds, the Debug fixture, --assistant and --correction --render passed again. On Windows 11 build 26200, an isolated synthetic stage behind the active workspace and Quick Mode showed different colors over blue, orange, white and black, and unchanged sample colors with glass off. The Arabic session switched both open windows from acrylic to solid and back. The test used a temporary harness and captured only its own stage. Ordinary WPF RenderTargetBitmap previews omit the Windows backdrop. Inactive windows may lose translucency.

Native, Checks and Practice Release builds and the Debug fixture passed with warnings treated as errors. Checks --assistant and the isolated --correction --render run passed. Both languages covered direct Quick task launch, draft handoff, navigation, Stop and teaching. Practice covered local proposals, corrections, stale approvals, budget invalidation and a newly approved replacement. Separate synthetic renders covered 520-pixel layouts and the active dashboard. No personal profiles or live audio were needed.

The multi-size ICO and extension PNGs use the same idle artwork as the tray. Package staging references the new assets. Live High Contrast, screen reader use and real client interaction remain unverified.

### What changed

- **Opening and dashboard.** A three-step welcome, then a dashboard led by Quick task and Open workspace. One side navigation, with Pause all and Stop all fixed at the bottom of every page.
- **Quick task.** The Dynamic Island replaces the compact panel. The loop opens controls for target selection, local proposal and review. The island shares one session with the workspace. A session-only opt-in can resume local label observation for one revalidated target. Minimize pauses observation. Stop revokes permission. The microphone stays manual.
- **Motion.** The island uses a rotating ribbon and an independently animated ivory core. The observation aurora travels along four non-activating, click-through monitor edges. Reduced motion keeps static indicators. The native window region narrows to the idle circle so its sides do not take input.
- **Cursors.** Halo and the dock share a folded glass marker. A short-lived trail follows Omvia movement when animations are enabled. App-only checks may show a decorative marker over an exposed control after approval, without moving the system pointer or restoring a hidden window. The dock tracks concurrent activity and updates colors on pause and completion.
- **Workspace.** Task and proposed steps come first. Assistant, app search, budgets and saved steps follow, reached from the side navigation. Status and Stop all stay visible while scrolling.
- **Secondary surfaces.** Settings, activity, local agents, teaching, previews, confirmations, approval panels, the agent dock and Practice share one palette. Confirmations use an Omvia window where No is the default for Enter, Esc and closing.
- **Brand.** The approved sheets in `Brand-M11` are embedded unmodified, then cropped and lifted off their black background at runtime. The pearl is lit only while something is active. Motion follows Reduce motion and the Windows animation setting.
- **Glass.** Windows and the compact view use the Windows 11 Desktop Acrylic backdrop under thin neutral tints. Windows draws the blur. Omvia reads no pixels. Approval panels, the agent dock and the drawing toolbar are layered windows, so they use nearly opaque charcoal without blur. Everything is solid when glass or Windows transparency is off, in High Contrast, or before Windows 11 22H2.

### Interface dependencies

The M10 table still applies, with these additions.

| File in Native | Role and what to keep |
| --- | --- |
| Theme.xaml | Control templates. Colors are dynamic resources, so a new surface must call `Brand.Dress` or `Brand.Paint` first. |
| Brand.cs | Palette, acrylic backdrop, High Contrast mapping, motion, loop and lockup. Ink surfaces keep their own palette in the light theme. Layered windows must use `Float`, because `Scene` and `Pane` are only readable over acrylic. |
| Art.cs | Crop coordinates for the approved sheets. Recheck them if an image is replaced. Also linked into Practice. |
| Studio.cs, Floating.cs | The compact view binds to the workspace draft, window list, status and proposal. It holds no state of its own. `MicState` and `Core` are looked up by name. |

Checks links Art.cs, Brand.cs, Theme.xaml and three images. Keep the links in step with Companion.csproj. An open workspace keeps its language and theme until it is reopened.

## Milestone 10 · Everyday tasks and release readiness

Local branch `omvia/m10` began at clean M9 `93b1e2f`. The first implementation `091e85e` was superseded after reviewing the bilingual renders. The verified build uses `9d1e8ca`. Use only **Packaging/work/m10/verified/release** for this milestone. The top-level release folder is unchanged. Older entries below describe their own builds.

### What changed

[Watch & suggest](USING.md#milestone-10-everyday-tasks) combines two manual operations into one offline preview. The task and review appear before optional features. Shortcuts reach app search, conversation, budgets and reusable steps. Back to task scrolls without re-running anything. Failed reviews clear the plan and return to the task. The workspace, tray, installer, portable archive and extension identify Beta 2.

### Interface dependencies for a future redesign

| Surface | Current files in Native | Behavior to check after changes |
| --- | --- | --- |
| Dashboard, onboarding and settings | SetupWindow.cs, Home.cs, Options.cs, Arabic.cs | English and Arabic navigation, F11 and Esc, opt-in preferences and connection isolation |
| Workspace and compact view | Studio.cs, Floating.cs, LocalPanel.cs | Studio owns proposal state as well as layout. Preserve invalidation on edits, target checks, budget defaults, typed corrections and shared draft state. |
| Review and worker controls | GlassPanel.cs, TaskPanel.cs, AgentDock.cs | Keep target and action visible. Require consent per step. Preserve lane cancellation, emergency stop and desktop exclusion. |
| Teaching and visual review | Teaching.cs, FrameReview.cs | Check bounds, occlusion, snapshot dismissal and preview consent. |

The fixtures use visible labels, automation names, window titles and some control properties. Update selectors alongside redesigned controls and retain the checks for no edits before consent, stale requests, denial and interruption.

### Independent verification

Release Checks, Native and the separate Debug fixture built with warnings as errors. Tests covered synthetic recognition and correction, navigation in both languages, budget defaults, memory protection, editing a quick proposal and Arabic preview without dispatch. Replacing the control before a second shortcut refused the proposal. Replacing it after approval resulted in zero completed actions. A fresh proposal and approval filled the new field. Inspected synthetic workspace and compact renders in both languages.

All 21 serial cases and three separate package cases exited zero with disposable profiles and nine idle seconds between cases. Both bridge labels exposed 16 tools. Discovery measured 12,935 UTF-8 bytes, instructions 1,374 and the sample free-chat prompt 415. The paired denial left both lanes at zero. The two-round scripted goal reported two verified fills and an unverified goal. Parallel requests and receipts totaled 694 and 601 bytes. Same-window, third-slot and desktop conflicts were blocked. Handoff, independent work, lane cancellation and Stop all passed. The running Claude Desktop check withheld registration.

Chrome logged missing extension paths and Edge reported a pipe conflict. Both passed minimized Watch, field readback and single delivery. Setup verified pinned 2.1 upgrade, explicit migration, reinstall, rollback, return to Beta 2 and isolated uninstall. Portable and fresh-profile checks passed, including private runtime use in settings, demo and Practice.

### Usage and limits

One scoped Claude Code guide assignment exceeded the context limit before editing. Its CLI reported 2 input tokens, 548,702 cache creation tokens, zero cache reads, 137 output tokens and a USD 6.3931 estimate. This does not establish actual billing or subscription quota. No retry or paid fallback. Codex implemented and verified locally. Codex usage was not measured. No live provider inference tests, personal chat, microphone, user installation or publication. Real app compatibility, physical pen and mixed-DPI behavior remain unverified. Invoking a button does not establish goal completion.

### Local unsigned packages

All 2,461 staged hashes, three release checksums and both archive CRCs passed. Both included frameworks were 10.0.16. Worker and Practice file versions were 3.0.0.2. See [verification steps](Packaging/BUILD.md#milestone-10-verification).

~~~text
3f1c7a5df7cdd5f4e882eafc63d002ec63c31330665ef5c00d2cc6c349488227  Omvia-Setup-3.0.0-beta.2-x64.exe
56f4c6605f3b40de59b80e278adbb6cfd25a261c482748428a095b703bf88be6  Omvia-Portable-3.0.0-beta.2-x64.zip
b3fcb9c1cbd13118757405bc21a0e8a75e5213f24ef95b9567282b36b237eb14  Omvia-3.0.0-beta.2.mcpb
~~~

## Milestone 9 · Advanced autonomy and efficiency

Local branch `omvia/m9` began at clean M8 `46436c4`. Implementation `2fab8f2` was archived into Packaging/work/m9/final. Follow the [M9 walkthrough](USING.md#milestone-9-planning-and-reusable-steps) and [verification procedure](Packaging/BUILD.md#milestone-9-verification). No published release or in-place upgrade.

### Scope

- Offline English and Arabic suggestions remain available without a model. Optional text planning uses free physical RAM to select one installed Gemma model. A local prompt requires confirmation.
- Manual allocation selects Claude or Codex by session copy allowance. Local only starts on. The separate one-prompt Claude and free ChatGPT path is unchanged.
- Optional paired startup gates both workers on their initial reviews. No extra bridge tool. Existing handoff and independent modes remain available.
- Three reusable session slots accept new values and exact current controls. Explicit Remember protects ordered control names with Windows current-user DPAPI. Recall and Forget are separate. No target, field content, transcript or consent is saved in a slot.
- The Watch vocabulary adds English and Arabic task, note and search labels. This supports more forms with standard named UI Automation controls. No new unrestricted app access.

### Independent verification

Release builds and separate Debug fixture built with warnings as errors. Crash redaction, both bridge guards and 33 policy refusals passed. Both client labels exposed 16 tools. The bilingual assistant retained 25 offline refusals. Tests covered model thresholds, exhausted budgets, task forms, missing or ambiguous workflow controls, invalid values, encrypted recall, modified ciphertext rejection and deletion. The synthetic workspace changed both values, rotated the card and discarded the proposal after a budget edit. Compact views, full screen, installed search, teaching, interruption, stale replacement, progress and ink passed.

Paired Practice completed three actions in the first window and one in the second. Denying the second initial review left both at zero. Extra simulated cases covered denial, missing control, malformed map and timeout before any plan. Visual and V3 checks covered interruption, occupied fields and denied launches. V2 preserved connection settings while Claude Desktop was running. Two-window dispatch preserved focus and pointer in 95 samples. Same window, third slot and overlapping desktop work were blocked. Stale and denied goal tests stopped after the first round.

Handoff, withheld delegation, independent lanes, lane cancellation and Stop all passed. Parallel calls measured 694 request and 601 receipt bytes in total. Chrome reported missing extension paths and Edge reported a pipe conflict. Both passed minimized Watch, field readback and single delivery. Browser menu isolation and Unicode transport passed.

All 21 serial cases and three separate packaging cases exited zero with disposable profiles and nine idle seconds between cases. Installer smoke covered pinned 2.1 upgrade, explicit migration, reinstall, rollback, return and uninstall. Portable checks passed. The clean Unicode-path case verified private runtimes in settings, demo and Practice and removed the fixture. A separate Debug render run checked local-only defaults, zero budgets and clearing values on slot changes. English and Arabic synthetic planning views were inspected. Follow-up tests and documentation do not change the packaged application.

### Usage and limits

One scoped Claude Code attempt returned the five-hour limit. CLI-reported input, cache reads, cache writes, output and cost were all zero. No quota retry or paid fallback. Codex completed implementation and verification locally. Codex usage was not measured. No live model inference, subscription query, personal chat, microphone, external submission or real app integration trial. Memory thresholds are heuristics. Copy balances cannot predict provider quotas. Team success reports steps only and leaves goals unverified.

Protocol sizes in UTF-8 bytes exclude transport framing. Discovery grew from 12,797 to 12,935 with 1,374 instruction bytes. The free-chat sample stayed at 415. One paired call measured 539 request and 251 receipt bytes. One two-round goal measured 361 and 99 respectively.

### Isolated packages

All 2,461 manifest hashes, three release hashes and archive CRCs passed. Both private Windows frameworks were 10.0.16. Portable and MCPB archives contained the tested bridge and excluded fixture files. The unsigned outputs remain in the isolated tree.

| Local artifact | SHA-256 |
| --- | --- |
| Setup | `1396076e75bdfe33efe2d6699cb5d7d155732d223c18f5c358467aeaf17d8951` |
| Portable | `709288ee6ccdbf7c517253f457e3e027fb44b1b4457ed3dd51a26e2fe5cf719d` |
| Claude Desktop extension | `cbd82e70c954681b90f80a07e2961c554c47e462cf21e0c474dd5b76ad4dec0a` |

## Milestone 8 · Local conversation and drawing

Local branch `omvia/m8` starts at clean M7 `e2539d6`. Implementation `268f144` was archived into `Packaging/work/m8/final`. These unsigned packages are for isolated verification only. The main release folder, installed app and real client settings are unchanged. See the [Practice walkthrough](USING.md#milestone-8-local-conversation) and [test procedure](Packaging/BUILD.md#milestone-8-verification).

### Experience

English and Arabic questions use the selected Watch map, current proposal and temporary progress. “Change that to Summer” can replace one proposed fill. During an active review a correction stops work and leaves at most a draft. Inspect partial changes, Watch again and review fresh steps. Each action needs consent. Speech cannot approve or automatically retry. Listening is off by default and can stay on after success. Explicitly saved preferences include short answers. No transcript or new chat tool.

Compact view adds questions, suggestions and drawing shortcuts. **Draw over app** reserves the desktop, checks window identity and bounds and periodically compares supported control identities. Pen and highlighter strokes live in a temporary input layer. Drawing does not save or forward pixels or strokes.

### Verification

- Release Checks, Native and the separate Debug fixture built with warnings as errors. Synthetic callbacks covered both languages, name gating, repeated turns, uncertain and stale recognition, ignored approvals and interruption. The WPF fixture answered a screen question, revised a proposal with a fresh ID, described the plan and cancelled pending review without filling the field. English and Arabic compact renders were inspected. Full screen, installed search, maximized Practice and the blank board passed.
- Initial progress testing exposed a race in the older stale-control fixture. An empty replacement alone could mask a successful write before Reset. The test now resolves Reset before consent, uses Slow in a disposable profile and requires a zero-completed stale receipt. A new suggestion and approval verified Blue in Notes. Progress reported one completed action. Overlay bounds matched Practice. Highlighter mode, desktop exclusion and dismissal on replacement passed.
- The build passed crash log redaction, offline validation, bridge guards and 33 worker policy blocks. Both client labels passed discovery and rejection checks. The offline planner retained its 25 refusal cases.

- Visual and V3 cases covered occupied drafts, slow interruption, stale targets, denied desktop, Windows apps and Paint launches, and separate paste and review. V2 preserved registrations with Claude Desktop running. Two supported windows passed with stable focus and pointer in 106 samples. Same-window conflict, a third slot and desktop overlap were blocked.
- A scripted app_goal completed four actions across two rounds with two verified fills. The goal remained unverified. Request and receipt measured 361 and 99 bytes. Stale and denied runs stopped after round one. Parallel work measured 694 request and 601 receipt bytes over three calls. Handoff, withheld labels, independent lanes, lane cancellation and Stop all passed.
- Chrome and Edge passed minimized Watch, readback and one button delivery on local pages. Chrome logged missing extension registry paths and Edge a pipe conflict. Browser menu isolation and Unicode transport passed.
- Isolated installer smoke passed upgrade from pinned 2.1, manifest checks, extension initialization, migration, reinstall, rollback, return and removal. Portable isolation and export passed. A fresh Unicode path verified 2,461 files and private runtimes in settings, demo and Practice without clients or developer PATH, then uninstalled. All 22 serial cases exited zero with separate profiles and nine idle seconds between cases.

### Usage and protocol size

Two scoped Claude Code assignments wrote code before both ended at the five-hour usage limit. No further provider requests or paid fallback. Codex integrated, reviewed, corrected and tested the changes. CLI totals exclude Codex and do not establish charges or remaining allowance.

| Assignment | Input | Cache creation | Cache read | Output | Seconds | CLI estimate USD |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Dialogue | 10 | 43,396 | 90,882 | 13,959 | 119.974 | 0.6445644 |
| Drawing | 10 | 40,855 | 87,924 | 11,524 | 98.779 | 0.5749448 |
| Total | 20 | 84,251 | 178,806 | 25,483 | 218.753 | 1.2195092 |

Durations sum individual runs. The same synthetic manual chat prompt measured 415 UTF-8 bytes. Discovery measured 16 tools, 12,797 bytes and 1,374 instruction bytes. These protocol sizes exclude framing. Local dialogue sends no provider requests.

### Package evidence

Both private frameworks were 10.0.16. All 2,461 manifest hashes, three package hashes and both archive CRC checks passed. Both archives contained the tested bridge and excluded the checked fixture, source and log filenames. Bundled Security.txt and Guide.html match the implementation archive. The subsequent M8 documentation updates are in the repository.

| Local artifact | SHA-256 |
| --- | --- |
| Setup | `62f0cfdd6a4cfefd1b436bcbf288093648e8c30bd3494de469b86911d1a8caa7` |
| Portable | `1cfde2515cc948f9cbdb620780517dfa48580ca221ecff03a24ca83533b4ca04` |
| Claude Desktop extension | `21744db8c7611c8db6cbebbf1eba27882c26e05d7498306d5c8ecabaef269a3a` |

### Limits

Local rules cover specific phrases and up to twelve supported labels. Recognition may miss speech. Visibility sampling can miss small obstructions and control identities can survive content changes. Button invocation still requires visual confirmation. Physical pen input, mixed-DPI displays, live microphone and speakers, free or connected chat behavior, real apps and normal user installation remain unverified. No live model task, personal chat, recording, sending, contact selection, publishing or push.


## Milestone 7 · Intelligent desktop agent

Local development branch `omvia/m7` starts at clean M6 `7f6c756`. Implementation `4d36fd1` was staged in `Packaging/work/m7/final`. Keep this unsigned build internal. The main release folder and user installations are unchanged. See [Practice](USING.md#milestone-7-offline-suggestions) and [verification](Packaging/BUILD.md#milestone-7-verification).

### What changed

**Suggest steps** interprets a limited set of English and Arabic requests locally. It uses the selected window's Watch map and prefers exact names before trying related names. The same task can select Title or Subject depending on the available controls. An ambiguous match stops the suggestion. A valid card displays the proposed fields, values and final button in order. Ordinary Claude and ChatGPT chat still work through one manually copied task card and reply per supported screen. No hosted model or new MCP tool is required.

Workspace plans and direct app actions now carry the local window and control identities into the same hub that checks connected rounds. Each action needs separate consent. A detected change invalidates the card. Check earlier edits and request new steps for remaining work only. Recovery distinguishes a stale map, occupied or unavailable field, busy window and stopped review when the worker reports those conditions. No retry, automatic remapping of an approved action or voice approval. Stop cannot undo delivered input.

### Independent checks

- Release Checks and Native plus the separate Debug fixture built with warnings treated as errors. Offline checks covered bilingual requests, alternative layouts, a four-step plan and 25 refusals. The initial review caught acceptance of a trailing control character. The planner now rejects control and format characters before parsing, bounds complex regex matches and filters quoted values for private content.
- The synthetic WPF test checked both dashboard languages, glass controls, app search, maximized Practice, task edits and a correction while awaiting permission. The first version of the new test read a static Notes label. Restricting the lookup to the edit control fixed the harness. Recreating Notes after approval left the new field empty. A new Watch, suggestion and permission filled it with Blue and the test read it back.
- The packaged build passed 33 worker policy blocks, both bridge rejection suites, redacted crash log rotation, stale and denied visual cases, a synthetic occupied draft and a slow interrupted action. Show desktop, Windows apps and Paint were denied. The wrapped Practice workflow used synthetic inputs only.
- Both client labels passed scripted rejections. The running Claude Desktop registration was withheld and its fixture profile stayed unchanged. V2 navigation, Arabic controls and V3 denial passed. The packaged app fixture observed stable focus and pointer position across 95 samples, rejected a third slot and enforced desktop exclusion.
- One scripted app_goal completed four actions across two rounds, with two verified fills and one observed transition. The goal remained unverified. Request and receipt measured 361 and 99 compact UTF-8 bytes. The stale case stopped after round one. Denial withheld labels. The peer run measured 694 and 601 bytes across three calls. Both handoff outcomes, independent team work, lane cancellation and Stop all passed. Denied handoff left the second lane unstarted.
- Local HTML and disposable Chrome and Edge profiles passed minimized Watch, field readback and single button delivery. Chrome logged missing extension registry paths and Edge logged a pipe-name conflict. Browser menu isolation and Unicode host transport passed. These results cover the test pages only.
- Separate installer smoke used the pinned 2.1 baseline and a disposable user. Upgrade, installed manifest, extension initialization, client migration and preservation, reinstall, rollback, return to the M7 package and uninstallation passed.
- Portable checks covered profiles, retention off, isolated history and extension export. The fresh Unicode installation verified all 2,461 files and private runtime loading in settings, demo and Practice, then uninstalled without clients or a developer PATH. All 22 serial cases exited successfully with separate profiles and at least nine idle seconds between them.

### Usage and protocol size

One scoped Claude Code implementation assignment produced the planner with file tools only. The CLI reported 6 input, 36,099 cache creation, 27,843 cache read and 27,104 output tokens, 245.694 seconds and an estimate of USD 0.8364646. These figures exclude Codex integration, review and testing. They do not measure actual charges or remaining allowance. No paid fallback or live model test was used.

For the same synthetic three-control example the manual prompt fell from 546 to 415 UTF-8 bytes. A corresponding plain reply was 34 bytes. Tool discovery remained 16 tools, 12,797 compact UTF-8 bytes and 1,374 instruction bytes. These numbers exclude framing and do not establish provider usage. Offline suggestions send zero provider requests.

### Package evidence

Both private frameworks were 10.0.16. All 2,461 manifest hashes, three artifact hashes and both archive CRC checks passed. Both archives included the tested bridge and excluded fixture filenames, source files and logs checked by name. The packaged security and guide files matched the implementation commit.

| Local artifact | SHA-256 |
| --- | --- |
| Setup | `696facdc28223866eab22a9c6c0f4c173910ff125d08563f425a3fb96cb3e837` |
| Portable | `4af1612aeca4197770b6b545e5e54647f25baf2a06dfd6c6b3fcd36faac65b83` |
| Claude Desktop extension | `2071060f928b1353104214cc44191dd3c8594a3be5c123ee0e29e55682cecf72` |

### Limits

Watch covers up to twelve supported unique labels. A content change that preserves identities can be missed. A verified fill checks readback. An invoked button still requires a human result check. No general visual understanding, arbitrary app support or guaranteed task completion is claimed. M6's single live Pro card covered generation and parsing only. The shortened card, live connected control, free-account availability, live chat composers, microphone recognition, physical mixed-DPI monitors and normal user installation remain unverified. No contact selection, sending, personal chats, audio capture, settings changes, publishing or push.


## Milestone 6 release readiness

**Keep this unsigned build internal.** Branch `omvia/m6` started from clean M5 `9afd226`. The tested implementation is `9b535ae`. Isolated outputs and logs are under `Packaging/work/m6/final`. The main release directory and real installations were left alone. Nothing was published. See [Windows usage](USING.md#milestone-6-desktop-and-app-search) and [verification](Packaging/BUILD.md#milestone-6-verification).

### Desktop and compatibility

- Search does not require an open window. This host resolved five of seven supported launch targets without arguments. The initial system executable check missed Store Paint. Adding the installed package family and its fixed app ID brought the count from four to five. The Windows Applications folder returned names locally. No installed app inventory was sent to a model or written to the results.
- The English and Arabic WPF fixture checked primary-screen coverage, restore, Calculator filtering, manual Windows suggestions with synthetic names, no automatic selection and clearing a stale selection. Maximized Practice survived Watch and a synthetic correction cancelled review without filling the target. The compact editor, teaching controls and Stop passed in both languages.
- Show desktop, All Windows apps and Paint reached separate approval panels and were denied in the packaged worker. Actual desktop minimization and launching personal apps were deliberately left untested. Showing the desktop does not authorize clicking arbitrary icons. Other Windows matches require manual launch. A requested launch is never proof of a specific resulting window.
- The baseline run passed 18 serial cases, including Chrome and Edge with isolated profiles and local HTML. Watch restored browser and WPF windows, verified both fields and delivered each button once after minimization. Browser diagnostics included extension registry warnings and a pipe conflict. The tests established fixture behavior only.
- The disposable Message editor stayed empty after denial, accepted one reviewed draft, refused an occupied field and kept draft content out of history. No WhatsApp package was registered. This does not validate a live chat composer. No contacts, chats, microphones, speakers or recordings were used.

### Live account evidence and usage

One authorized Claude Pro turn used Claude Code with tools disabled and a synthetic three-control free-chat card. The model returned exactly the two requested English and Arabic fills in a fenced reply. An isolated harness restored the fixture card ID and passed the original reply unchanged through `TaskCard.DecodeReply` from the compiled Checks assembly. It verified both values and no button. The plan was never executed. This measures generation and parsing, without a connected model controlling Windows.

| Claude Code scope | Input | Cache creation | Cache read | Output | CLI estimate in USD |
| --- | ---: | ---: | ---: | ---: | ---: |
| One Pro card, 2.002 s reported | 2 | 5,887 | 649 | 32 | 0.047874 |
| Four scoped implementation jobs | 22 | 55,324 | 97,401 | 20,216 | 0.866480 |

The CLI reported no remaining allowance or quota delta. These are token counts and estimates, excluding Codex management. They do not establish charges, Free-plan access or savings. No paid fallback or free test account was used. Claude Code implemented the denial test, launch catalog, dashboard and workspace changes. Codex reviewed, integrated, corrected Store detection and compilation, added worker checks and local Windows suggestions and independently tested the builds.

### Scripted protocol evidence

The real local Codex app-server discovered and invoked the staged tool in a disposable home with no model turn. Its unauthenticated model WebSocket failed. The scripted request still completed four actions in two rounds. The original goal stayed unverified. Both client labels passed transport rejection checks. Discovery on the new build measured 16 tools, 12,797 compact UTF-8 bytes and 1,374 instruction bytes. Expanding open_app added 110 tool-list bytes over M5.

Baseline calls used the M5 compact byte method. One goal measured 361 request and 99 receipt bytes. A stale goal stopped at 361 and 98. Three calls with a peer totaled 694 and 601. Team work measured 525 and 251, handoff 524 and 251, denied handoff 524 and 261 and single-lane cancellation 525 and 250. Stop all cancelled both pending reviews. These exclude transport framing, discovery, rejection probes and peer traffic.

### Defensive review

Reviewed worker input validation, desktop leases, cancellation and preference checks, the fixed launcher, Watch identities, draft readback, voice interruption, activity retention and packaging. Launches cannot be sequenced, use no client paths or command arguments and require fresh local consent. Desktop mode holds both panel slots. Approval is checked again before dispatch. Search results remain in the workspace. Voice can interrupt or stage a correction. It cannot grant permission. The user must verify any restored work or partial result. Stop cannot undo a completed action.

The staged build passed 33 policy blocks plus invalid launch keys, extra fields and bundled launch rejections. Crash tests verified redaction and 20-file retention. Both private runtimes were 10.0.16. All 2,461 manifest hashes matched. Both archives passed CRC checks, contained the tested bridge, and omitted fixture flags, test sources, preferences, activity and log files checked by name. The review covered the stated controls and fixtures.

### Final package regression and resource measurements

All ten serial checks in the final copy exited successfully. Both client labels, command handling, visual help, the bilingual fixture and maximized Practice, connection safety, manual cards, app concurrency, handoff, Unicode browser transport and idle sampling passed. Connection tests left running Claude Desktop unchanged. Focus and pointer checks held for 99 samples. The worker refused the same window and a third slot, and desktop and app mode excluded each other in both directions. The interrupted slow action still left both fields empty at 1.8 seconds. The scripted handoff repeated at 524 and 251 bytes.

| Staged Omvia process | Sample span | CPU seconds | One logical core | Peak working set | Peak private bytes |
| --- | ---: | ---: | ---: | ---: | ---: |
| Idle worker after warmup | 15.87 s | 0 measured | 0% measured | 49.7 MiB | 18.7 MiB at end |
| Visual help and OCR | 36.01 s | 8.781 | 24.4% | 215.4 MiB | 122.9 MiB |
| App concurrency, busiest process | 26.98 s | 7.625 | 28.3% | 214.4 MiB | 128.2 MiB |
| Handoff, busiest process | 26.02 s | 6.578 | 25.3% | 208.1 MiB | 128.6 MiB |

These short samples describe individual PIDs on one host. The idle worker waited on a pipe after rejecting a dummy request. Its average and peak working set were identical. A zero CPU delta is limited by counter resolution. Active samples use first-to-last observed CPU time, include UI waits and can miss short peaks. They exclude other workers, browsers, clients and the harness. No laptop battery or sustained-load claim follows from these numbers.

### Installation lifecycle

The isolated smoke run installed the hash-pinned 2.1 Beta 1 baseline, upgraded it, checked the installed manifest, both bridges, manual mode, browser transport, crash redaction and extension initialization. It launched and closed the settings and demo windows without granting actions. Disposable registration and migration preserved unrelated entries. Reinstall, rollback to 2.1 and return to 3.0 passed with the Arabic preference intact. Removal cleared the fixture and owned registrations. These tests use fixture mode, so normal user shell registration and shortcuts remain outside the result.

Portable hashes, profiles, disabled retention, isolated history and extension export passed. The fresh Unicode-path install verified 2,461 files and both bridges without clients or a developer PATH. Settings, demo and Practice loaded their private runtime components and closed without a crash report. Uninstall passed. This was an empty profile on the same host.

### Unsigned local artifacts

All three SHA-256 values matched the generated list under `Packaging/work/m6/final/release`. These files have the same version names as earlier builds. Use the hashes to distinguish them.

| File | SHA-256 |
| --- | --- |
| Omvia-Setup-3.0.0-beta.1-x64.exe | `6ca0a20394e7d8dea64eed0e31b6ff99b7eb05d2b1cd0ab835b5d55e9d4ae5f7` |
| Omvia-Portable-3.0.0-beta.1-x64.zip | `b480c072ef5d59be4ecc99b9370db330e1285cf4678edc5233baf0195c073291` |
| Omvia-3.0.0-beta.1.mcpb | `1bb975df275492e36af6cc01d644592334d90af640626f5f3f204bbc04ac732d` |

### Remaining release checks

Before public distribution, test actual approved launches and desktop minimization on a disposable Windows desktop. Repeat on a second laptop with different display scaling. Use a dedicated free account to measure any visible quota change and a disposable WhatsApp environment to test the composer without selecting a contact or sending. Check actual speech hardware and Arabic recognition only after separate opt-in. Use a distinct release version and signed artifacts for distribution and repeat package checks against those exact files.

## Milestone 5 development branch

Local branch omvia/m5 starts at M4 commit 76d796e. The [assistant](OMVIA-3.md#conversational-workspace-milestone-5-development-build) lives in the Windows workspace. See [usage](USING.md#milestone-5-assistant) and [isolated checks](Packaging/BUILD.md#milestone-5-development-checks). The unsigned builds stay inside Packaging/work/m5. No distribution files in the original release folder changed.

### Reference and implementation

The installed REA instructions guided a read-only inspection of shipped Skydive.xaml. Lines 3–17 describe the composer surface, lines 40–47 the task editor, lines 70–72 the saved draft and lines 94 and 141 the stop hint and control. The local REA CLI and MCP provider were unavailable. This was a static UI reference only. Omvia keeps its own English and Arabic WPF controls and glass palette. No source, assets, personal tasks or recordings were imported.

Four scoped Claude Code jobs implemented recognition and speech, the teaching board, the floating editor and workspace integration. Codex reviewed, corrected and integrated the changes, connected preference storage and timing, and wrote and ran the fixtures. Claude Code reported 28 uncached input tokens, 106,712 cache creation tokens, 196,146 cache read tokens and 45,268 output tokens. The CLI cost estimate summed to USD 1.7984. These numbers describe the implementation jobs, not billing, remaining subscription quota or Codex management usage. No paid fallback or model-based test was used.

### Payloads

The assistant adds no connected tool or discovery bytes. Voice, local progress, teaching and draft edits make no model requests. Discovery remained at 16 tools, 12,687 compact UTF-8 bytes and 1,374 instruction bytes. The table uses the M4 measurement method and excludes discovery, transport, rejected probes and separate peer calls.

| Practice scenario | Request bytes | Receipt bytes |
| --- | ---: | ---: |
| Two windows | 525 | 251 |
| Approved handoff | 524 | 251 |
| Denied handoff | 524 | 261 |
| Cancel one lane | 525 | 250 |
| Single-window goal | 361 | 99 |
| Stale goal | 361 | 98 |
| Three calls alongside a peer | 694 | 601 |

### Regression evidence

All 13 serial checks exited successfully. The command tests covered English and Arabic, name gating, low confidence, stale callbacks, literal draft text and preference validation. After approval, a slow Practice action was stopped at 1.8 seconds with both fields still empty. The separate WPF fixture checked compact editing and return, drawing, pointer mode, undo and clear in both languages. A synthetic correction during an actual Practice review discarded the old Watch map and staged a replacement. Approval words, an absent required name and a stale callback had no effect. The target stayed empty.

The staged build passed 33 policy blocks, both client rejection suites, all five team cases, stale-control refusal, local OCR and mask checks, manual plan denial, parallel work, Arabic navigation and isolated client migration. The two-window test verified both targets after handoff. The app fixture sampled stable focus and pointer position 95 times, rejected a third window and enforced desktop exclusion. With Claude Desktop open, the registration remained unchanged. The Unicode browser-host fixture passed.

Both bundled runtimes reported 10.0.16. The three isolated artifact hashes matched. The first bridge test was invoked before staging and lacked its runtime. Both bridge labels passed after staging.

Installer smoke passed the 2.1 upgrade, manifest checks, extension initialization, client migration, reinstall, rollback, return and removal. Portable profile isolation and export passed. An empty Unicode-path fixture verified 2,461 files, private runtimes, launch and uninstall without developer tools on PATH. The first synthetic image export clipped the WPF content and mirrored Arabic. Rendering the root visual corrected both exports. The English light and Arabic dark previews were inspected.

### Verification limits

Tests feed synthetic words and confidence values to the local callback. They do not test live audio, installed language packs, activation-name accuracy, speech timing or physical multi-monitor scaling. A microphone is never enabled by a saved preference. Spoken progress covers workspace direct actions and plans. A correction stops active workers and stages a draft only in the workspace. It cannot change an external conversation or roll back input. Teaching uses a separate blank board. The selected shortcut works while the workspace or compact editor has focus.

## Milestone 4 development branch

Local branch omvia/m4 starts at M3 commit 529ee20. Implementation c452c51 adds [two coordinated windows](OMVIA-3.md#two-coordinated-windows-milestone-4-development-build). The [fixture commands](Packaging/BUILD.md#milestone-4-development-checks) use unsigned copies in Packaging/work/m4. No public release changed.

### What the team fixture established

Two uniquely titled Practice windows took four actions in one connected request. The first worker filled Notes on two pages and chose Next. The second filled a separate field while the first was paused. The final receipt counted three verified fills, one observed transition and two unverified goals. Independent UI Automation checks read the final value in each window.

| Scenario | Request bytes | Receipt bytes | Outcome |
| --- | ---: | ---: | --- |
| Parallel work | 525 | 251 | Both finished after pause and resume |
| Approved handoff | 524 | 251 | Worker 2 reviewed a count of two verified fields |
| Denied handoff | 524 | 261 | Earlier edits remained and worker 2 never started its review |
| Cancel paused worker | 525 | 250 | Worker 1 completed no actions and worker 2 finished |

The Stop all test cancelled both initial reviews. A duplicate window selected with different title fragments, an over-budget assignment and a blocked second task failed before any review. Scripted tests covered cancellation of both workers, bridge exclusivity, malformed replies, guidance, withheld labels and cleanup.

One early handoff run returned finished but failed the combined final field assertion. Separate field assertions passed on the repeat and on the final build. The original mismatch was not isolated. Always verify the windows independently.

The byte counts use compact UTF-8 tool name and arguments plus receipt text. They exclude transport, negative probes, local reviews and discovery. Discovery changed from 15 to 16 tools and 11,218 to 12,687 bytes. Instructions stayed at 1,374 bytes. The coordinator runs locally without polling or model calls. These measurements do not predict hosted quota.

### Regression checks

All 11 serial desktop runs passed on the final local package. Alongside the five team scenarios, the single-window goal retained its 361-byte request and 99-byte receipt. A stale control stopped the second fill. The app suite sampled stable focus and pointer position 97 times, rejected a third slot and simultaneous desktop control, and covered denial, retargeting and disconnect. Visual checks exercised scroll, zoom, local OCR, masking and drafts. Workspace checks covered Arabic navigation, manual cards, history and connection safeguards with Claude Desktop open.

The build passed 33 policy blocks, discovery and rejection checks for both client labels. Both bundled .NET runtimes reported 10.0.16. All three artifact hashes matched. The isolated installer upgraded from 2.1, verified file contents, initialized the exported extension, migrated disposable client profiles, reinstalled, rolled back, returned to the new build and uninstalled. Portable hashes, profile isolation, Unicode browser handoff and a clean Unicode-path install and removal with private runtimes passed.

### Boundaries

The calling client supplies known steps and lane numbers. Omvia groups and splits them into pages. Budgets cap actions, not tokens or time. Handoff is one-way and count-only. There is no free-form planner, cross-client synchronization or durable queue. The existing visual tools still reserve the desktop. Real provider accounts, unrelated applications and mixed-DPI hardware were outside this run.


## Milestone 3 development branch

Local branch `omvia/m3` starts at M2 commit `261f1dd`. Implementation `4062425` adds two connected tools. See [usage](OMVIA-3.md#milestone-3-development-tools) and [reproduction steps](Packaging/BUILD.md#milestone-3-development-checks). The builds in Packaging/work/m3 are unsigned local test copies. The release directory is unchanged.

### What the fixtures established

- Windows accessibility moved a named Zoom slider and scrolled a native list both ways. Denial, an unsupported slider and changing the value during review prevented dispatch. The controlled drag sets one slider value. Arbitrary drag and drop, browser sliders and raw input are excluded.
- A selected crop produced a count and no image. A synthetic pixel test verified the 12-level per-channel threshold, excluded changes outside the region and decoded the exported PNG to check blackout boundaries. A rendered English label passed local Windows OCR. Cancellation withheld the text. Explicit approval returned text without pixels. The image-block preference rejected all three capture modes.
- The packaged visual fixture also checked the marker, approved and cancelled image review, an empty named draft, occupied-field refusal and private history. Geometry tests covered a virtual monitor to the left and above the primary display.
- The packaged two-page Practice goal retained its 361-byte request and 99-byte receipt. The adaptive run retained 694 and 601 bytes across three calls. Withheld labels and stale controls stopped each goal after two actions. Another window progressed during review. Tests rejected a third app slot and simultaneous desktop control. Pause, denial, stop, retargeting and disconnect checks passed.
- The English and Arabic workspace checks, connection safeguards with Claude Desktop open, manual cards and sixteen invalid replies passed. Packaged policy checks included 33 blocks. Both bundled .NET runtimes remained at 10.0.16. The three artifact checksums, all 2,461 portable manifest entries and extracted MCPB discovery passed.

### Packaged regressions

Both bridge identities passed discovery and rejection checks. The real local Codex app-server completed a scripted Practice tool call in an ephemeral profile. Its model WebSocket failed to connect, so this provides no evidence of hosted plan availability. Chrome and Edge passed minimized Watch with separate disposable profiles. Browser menu isolation and Unicode handoff passed.

The isolated setup passed upgrade from 2.1, client migration, reinstall, rollback to 2.1 and return, then removal. Portable settings and history stayed isolated. A fresh Unicode-path fixture with no developer PATH or assistant configuration verified the private runtimes, opened settings, demo and Practice, and uninstalled successfully.

### Usage and limits

Offline discovery grew from 13 to 15 tools, from 10,125 to 11,218 UTF-8 bytes of definitions and from 1,315 to 1,374 bytes of instructions. The visual fixture measured 114 characters for a comparison response and 147 for approved English OCR including native envelopes. Actual counts depend on the crop and recognized text. No hosted vision request or model-based product test was used.

Physical mixed-DPI displays, Windows 10, Arabic OCR accuracy, real Free accounts, private apps and live hosted vision remain unverified. The tests used computed blackout rectangles and the Bottom strip shortcut. Manual freehand blackout usability still needs a device check. Local recognition requires a supported installed Windows language. A change count does not establish application success.

## Milestone 2 development branch

Local branch `omvia/m2` starts at `14d4ab8`. The original beta and M1 branches remain recoverable. Test builds are unsigned and isolated from release. See [the example](OMVIA-3.md) and [reproduction steps](Packaging/BUILD.md).

### Connected requests

A connected assistant can send up to three known pages as one app_goal. The bridge validates the whole sequence, preflights each page against native policy, then uses the existing consent and snapshot protocol internally. A changed map between pages is required. The response includes verified progress and leaves the goal unverified. Unknown pages still use the adaptive Watch and plan workflow.

| Synthetic two-page Practice run | Tool calls | Request bytes | Receipt bytes |
| --- | ---: | ---: | ---: |
| Watch and two plans | 3 | 694 | 601 |
| One goal | 1 | 361 | 99 |

Both ran four actions, with two verified fills and one observed transition. The fixture separately checked the exact preview. Counts exclude test-only rejection probes, the second worker, protocol wrappers and model context. The local goal uses two policy preflights, Watch, two plans and final cleanup. It sends no page labels, snapshot IDs or draft copies back in its receipt. All seven local action and map reviews remain.

Compact tool definitions grew from 10,105 to 10,125 UTF-8 bytes. Instructions shrank from 1,538 to 1,315. Clients may defer or cache tools. One tool call can still require several hosted turns. No quota percentage, billing reduction or live model success rate is established.

### Client coverage

- The installed Codex CLI app-server used an ephemeral thread and disposable configuration for discovery and a scripted Practice call. No model request was submitted. The available signed-in plan was not Free. OpenAI documents Free eligibility for local Codex. End-to-end Free behavior remains unverified.
- Claude Code reported a connected stdio server with temporary settings. The Claude bridge ran the packaged Practice fixture. Claude Desktop was open, so its registration was left alone. An isolated extension initialized through its manifest. No hosted Claude conversation was used to exercise Practice.
- Ordinary ChatGPT Free uses a manually copied workspace card and a short numbered reply. The parser accepted plain, fenced, Arabic and legacy JSON samples and rejected sixteen invalid replies. No chat scraping, posting, clipboard watcher or automatic return path.
- Refusal of a page review and replacement of identical controls each stopped before the second fill. The packaged tests also checked two simultaneous windows, action denial, disconnect, pause, stop, Arabic navigation and the three-round cap. Existing glass components were retained.

### Packaging and remaining uncertainty

The first isolated M2 package passed upgrade from the pinned 2.1 installer, reinstall, rollback and return, removal, portable data isolation and a fresh Unicode-path installation without developer tools. Subsequent edits shortened tool descriptions, removed duplicate structured output for app_goal, tightened paste handling and updated security text. The final build passed warnings-as-errors compilation, policy tests, artifact checksums, all 2,459 portable manifest hashes, Claude Code connection and discovery of 13 tools from the extracted MCPB. The installer cycle ran on the earlier M2 package.

The first back-to-back Chrome and Edge fixtures both lost the WPF panel when requesting Watch during work. Both passed on the final build with a fresh profile and idle hub. The cause is unresolved. Keep the tests serial. No real assistant registration or release folder was changed.

## Milestone 1 development branch

Local checkpoint `3eead15` preserves the prior work. The changes are on `omvia/m1-verified`. The development packages retain the beta version for isolated testing and are unsigned. No distribution or change to the existing release folder.

- The packaged Claude protocol fixture used one approved observation and two plans. It checked both preview values independently. A second worker wrote a different Practice field while the first worker held its window for label review. The approval driver activated the panel. With a separate foreground window in place, focus and pointer stayed unchanged across 79 dispatch samples. Initial Watch still requires exclusive access.
- The Codex fixture split the second page into two plans to exercise round three. The final receipt contained no continuation. Both bridges rejected a fifth action. Both original three-action single-plan checks passed.
- Refusals covered replaced controls with identical labels before approval, during approval and before dispatch, wrong and replayed references, another client, a new worker and 121 seconds of inactivity. Both a denied label review and a replacement during review withheld labels and ended continuation. The tests checked the returned values and local test history for disclosure.
- Builds passed with warnings as errors. The regression suite covered existing safety, stop, pause, disconnect, approval expiry, local cards, images, glass panel behavior, minimized Chrome and Edge, connection preservation and Arabic navigation. With Claude Desktop running, the UI correctly declined to change its registration. Separate smoke tests used disposable client profiles.
- Isolated setup, upgrade from 2.1, reinstall, rollback and return, removal, portable verification and extension initialization passed. A fresh profile without developer tools on PATH verified 2,459 files and the private runtimes.
- These were scripted tool calls. They establish no live model success rate, provider quota savings, ordinary ChatGPT integration or automatic delegation. See the Milestone 1 section of Packaging/BUILD.md for reproduction.

## Passed on the Windows build host

- Native and test projects built in Release with warnings treated as errors. Both x64 runtimes were staged. The Practice window shares the packaged .NET runtime.
- Connected tool discovery found 12 tools for each bridge. A local protocol client requested Title, Draft and Preview in one app_plan call using the shipped Claude bridge, then repeated the test with the Codex bridge. Both returned three completed actions and displayed the exact expected practice preview. No provider account was used. The first trial found a focus problem in Practice. The final build starts with the background focused.
- Workspace opened in isolated settings and found all three disposable controls. The free-chat parser round-tripped a valid plan and refused six malformed or unsafe replies. Rejection of the second step left its field empty after the first completed. No sample title or draft was present in activity history.
- Text-only settings blocked connected image requests. Label review, cropped PNG and cancellation, marker placement, draft readback and occupied-field rejection passed. The worker rejected 30 policy cases plus additional invalid plans, unsupported launches and sensitive window requests.
- Two covered windows worked together without moving the pointer or taking focus during dispatch. Same-window conflict, third-slot refusal, desktop exclusion, pause, resume, stop, denial, retarget and disconnect checks passed.
- Isolated installation, manifest verification, launch, removal and portable data checks were exercised. The installer upgrade suite used the pinned 2.1 Beta 1 package, preserved settings and unrelated client entries, tested reinstall, rollback and return to 3.0, and initialized the Claude extension. The full upgrade cycle preceded the Practice focus fix. The corrected package was rebuilt and the practice client tests rerun.

## Earlier beta limits before M1–M6

- Live free-account behavior and usage cost depend on each provider. No provider signup, billing, client registration or personal conversation was used in these tests. No benchmark of credit savings.
- A second physical laptop, Windows 10, ARM, multi-monitor layouts, actual WhatsApp and other installed app launches, microphone and speaker output, and real local model inference need device testing.
- Current scope is one selected window for a plan and two simultaneous supported app slots. Broader grants, autonomous retries, unrestricted inputs, contact selection, outgoing messages, cross-client conversation sync, automatic agent coordination and virtual desktops remain outside this beta. M5 later added opt-in local interruption. No always-on wake phrase or continuous hosted video. No signing identity was supplied.
