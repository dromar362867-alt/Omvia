<img src="Brand-V3/Omvia.png" width="270" alt="Omvia">

# Omvia for Windows · 2.0.2 Beta 1

Omvia lets you review local Windows actions requested by Codex, Claude Code and Claude Desktop. Watch two supported windows work independently or give one assistant exclusive desktop control. Pause, guide or stop work from a shared panel.

![Omvia showing separate Codex and Claude requests](Agent%20panel.png)

## Try the beta

1. Open the **Releases** section and choose **v2.0.2-beta.1**. Download **Omvia-Setup-2.0.2-beta.1-x64.exe** and compare its SHA-256 with the trusted release checksum. The build is unsigned.
2. Run Setup as a regular user. Both runtimes are included. Open Omvia and choose **Find assistants**. You can try the disposable greeting without a client.
3. Choose **Connect** on a single row or **Connect all** for all ready clients. These replace recognized development links. Quit Claude Desktop first. If using the standalone Claude extension, skip its direct connection.
4. Restart connected clients and ask for the Omvia demo. Check the actual window and action before allowing anything. Press **Esc** to stop.

Use Codex with your ChatGPT account. Web chats use manual or browser handoff. Assistant apps, sign-in, plan eligibility and model access are separate.

## Compatibility

The beta was tested on Windows 11 x64. The installer permits Windows 10 build 17763 onward on x64-compatible systems. Earlier Windows builds, Windows on Arm and a separate clean laptop have not been verified. The installed payload is about 251 MB. Allow extra room for setup. The portable ZIP needs a writable folder.

## Permissions

Balanced asks before each action. Strict adds Review. Trusted Session can repeat one identical pointer move in the same window and sequence within 20 seconds when explicitly selected. All hard blocks remain. Never approve credentials, payments, submissions or destructive actions. Stop cannot reverse input already delivered.

[First run and updates](OMVIA-2.md) · [Detailed controls](USING.md) · [Safety and recovery](SECURITY.md) · [Test report](RESULTS.md) · [Build from source](Packaging/BUILD.md)

## Project layout

| Location | Purpose |
| --- | --- |
| Native | .NET 10 WPF client, tray, permissions and Windows worker |
| companion.py and crashlog.py | Python MCP bridge and local crash reporting |
| Browser | Chrome and Edge handoff |
| Checks and check_*.py | Disposable UI and integration fixtures |
| Packaging | Build scripts, installer, test harnesses and notices |
| Brand-V3 | Current artwork |

Omvia runs independently of Freefall. The Drop and halo adapt Freefall v0.6.0 under the [included MIT license](Native/Freefall-LICENSE.txt). See [third-party credits](Packaging/Credits.txt). That license applies to the attributed work. No project-wide license is declared.
