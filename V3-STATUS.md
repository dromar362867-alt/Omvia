# Omvia 3.0 Beta 1 · Build and verification

The installer, portable archive and standalone Claude Desktop extension are free test builds for Windows x64. The previous public release remains unchanged.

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
