# Omvia 2.0.2 Beta 1 · Verification and release assessment

**Recommendation — limited beta testing on Windows 11 x64.** The installer passed isolated clean-profile and upgrade tests. A general compatibility claim would require testing on independent Windows installations.

## What passed

| Test | Observed result |
| --- | --- |
| Build | Both Release projects compiled with warnings as errors. Self-contained win-x64 publish, private CPython 3.12.16 and .NET Desktop 10.0.16 |
| Empty profile | Windows 11 Pro x64 build 26200. System-only PATH, no detected clients, no development runtime locations, path with spaces and Arabic characters. All 2,453 manifest entries verified. Both bridges and missing-window checks passed |
| Runtime provenance | The wizard and demo loaded coreclr, hostfxr and hostpolicy from the installed engine. Python imported MCP and win32api from its private prefix. Both windows closed without approving input |
| Maintenance | Upgrade from pinned 2.0.1, repair install, rollback to 2.0.1, return to Beta 1, uninstall and fixture data removal. Settings and unrelated registrations survived upgrades |
| Connections | Connect all migrated a disposable Codex development registration and added Claude Code and Claude Desktop. Individual reconnect, wizard, settings, history, update page and Arabic RTL coordinates passed |
| Permissions | 25 synthetic policy blocks, unknown option rejection, review delay, expiry while paused, changed target rejection, Strict review, explicit one-move repeat, revocation and disconnect passed |
| Live control | Two covered fixture windows updated with 101 stable focus and pointer samples during dispatch. Desktop exclusion, watch, fold, pause, resume, stop and guidance passed |
| Browser | Chrome and Edge used temporary profiles and local pages. Minimized delivery, Watch and readback passed. Browser logs also reported unrelated registry and pipe warnings. Simulated menu transport, origin, size and framing checks passed |
| Privacy | History redaction, retention, deletion and off mode passed. Native and Python crash tests checked redaction and rotation |
| Distribution | Extracted portable manifest, local storage, all profiles and extension export passed. Exported MCPB initialized from its manifest. Release MCPB archive contents matched staging |

The first fresh-profile harness checked for removal before the Inno temporary uninstaller exited. The harness now waits for cleanup. The repeated run passed. Tests used disposable inputs and separate client directories.

## Remaining release gates

- No separate clean laptop, Windows Sandbox or virtual machine was available. An empty profile shares the host OS, system DLLs, registry and hardware. Windows 10, Arm emulation, mixed DPI and clean-device shell integration are unverified.
- Real assistant sign-in, browser extension installation, startup at login and physical emergency shortcuts were outside these fixtures. Client policy and permissions vary.
- The installer and extension are unsigned. Update checks require a trusted local installer and an independently obtained hash. No automatic update service is configured.
- Keep broader grants disabled. The local tests do not establish independent safety assurance. Some diagnostics and documentation remain English.

## Independent laptop acceptance check

Use a standard account on a clean Windows 11 x64 device. Verify the installer SHA-256, disconnect networking, install, launch from Start and run Check installation. Try the disposable pad, test Esc, reopen from the tray and verify that startup remains off by default. Reconnect only to test an authorized assistant. Test update and removal in a disposable account and confirm shortcuts, browser host registrations and optional data cleanup. Record Windows build, architecture and any missing runtime prompts.

See Packaging/BUILD.md for the repeatable fixture commands.
