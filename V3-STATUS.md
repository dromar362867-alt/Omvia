# Omvia 3.0 Beta 1 · Build and verification

The installer, portable archive and standalone Claude Desktop extension are free test builds for Windows x64. The previous public release remains unchanged.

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
