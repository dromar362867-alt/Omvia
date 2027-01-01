# Omvia 3.0 Beta 1 · Build and verification

The installer, portable archive and standalone Claude Desktop extension are free test builds for Windows x64. The previous public release remains unchanged.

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

## Unverified and remaining

- Live free-account behavior and usage cost depend on each provider. No provider signup, billing, client registration or personal conversation was used in these tests. No benchmark of credit savings.
- A second physical laptop, Windows 10, ARM, multi-monitor layouts, actual WhatsApp and other installed app launches, microphone and speaker output, and real local model inference need device testing.
- Current scope is one selected window for a plan and two simultaneous supported app slots. Broader grants, autonomous retries, unrestricted inputs, contact selection, outgoing messages, cross-client conversation sync, automatic agent coordination and virtual desktops remain outside this beta. No wake phrase, conversational interruption or continuous hosted video. No signing identity was supplied.
