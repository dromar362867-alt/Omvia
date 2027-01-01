![Omvia for Windows. Two assistants, one panel. Codex asks to fill a draft while Claude checks a second window.](docs/media/omvia.png)

# Omvia for Windows

**Development preview · 3.0 Beta 1** — [Workspace, practice walkthrough and free chat](OMVIA-3.md). The published downloads below are for 2.0.2 Beta 1. The new local build includes Watch, Guide, Do, optional voice, reviewed plans and two local panels.

**[Download the x64 installer](https://github.com/dromar362867-alt/Omvia/releases/download/v2.0.2-beta.1/Omvia-Setup-2.0.2-beta.1-x64.exe)** · [27-second demo (MP4)](https://github.com/dromar362867-alt/Omvia/releases/download/v2.0.2-beta.1/Omvia-demo.mp4) · [Six-slide walkthrough (PDF)](https://github.com/dromar362867-alt/Omvia/releases/download/v2.0.2-beta.1/Omvia-carousel.pdf)

Omvia puts requests from **Codex, Claude Code and Claude Desktop** in one Windows panel. Review what each assistant wants to do, follow its progress and pause either one independently. Two supported app windows can work at the same time. Only one assistant can control the full desktop at a time.

> **2.0.2 Beta 1** is unsigned. Before running Setup, compare its SHA-256 with a trusted copy of the [checksums](https://github.com/dromar362867-alt/Omvia/releases/download/v2.0.2-beta.1/SHA256SUMS-2.0.2-beta.1.txt). See [all downloads and known limits](https://github.com/dromar362867-alt/Omvia/releases/tag/v2.0.2-beta.1) for the portable ZIP and optional Claude extension.

## Pause Claude while Codex finishes a draft

![Sample workflow showing Claude paused, the exact Codex draft reviewed and allowed once, and new guidance sent to Claude.](docs/media/walkthrough.gif)

*Scripted example using Omvia’s Windows controls and sample data.*

1. **Pause Claude** in Studio. The Codex request stays open in Notes.
2. **Review the draft.** Check the window, field and text, then choose **Allow once** to enter “Friday at 10 works for me.”
3. **Change direction.** Open Claude’s pencil control, enter “Use the blue layout instead” and choose **Send & stop**. Omvia stops that action and returns your note to Claude.

## Try it without an assistant

Run Setup as a regular Windows user. The installer includes .NET and Python. Open Omvia and try the disposable greeting in the first-run wizard. You can do this before connecting any client.

### Connect your first assistant

1. Choose **Find assistants**. Quit Claude Desktop first if you plan to connect it.
2. Choose **Connect** beside one client or **Connect all** for every ready client. Both replace recognized development links. If you use the standalone Claude extension, skip its direct connection and connect other clients individually.
3. Restart the connected client and ask it to run the Omvia demo. Check the target and action before approving. Press **Esc** to stop.

Use Codex with your ChatGPT account. Web chats use manual or browser handoff. Assistant apps, sign-in, plan eligibility and model access are separate.

## Choose how to review actions

| Profile | What happens |
| --- | --- |
| Balanced (default) | Omvia asks before each action. |
| Strict | An extra review step comes before approval. |
| Trusted Session | You can explicitly allow one identical pointer move to repeat in the same window and sequence within 20 seconds. |

Hard blocks apply in every profile. Never approve credentials, payments, submissions or destructive actions. Stopping cannot undo input already delivered.

## Compatibility

The beta was tested on Windows 11 x64. The installer permits Windows 10 build 17763 onward on x64-compatible systems. Earlier Windows builds, Windows on Arm and a separate clean laptop have not been verified. The installed payload is about 251 MB. Allow extra room for setup. The portable ZIP needs a writable folder.

## Documentation

[First run and updates](OMVIA-2.md) · [Detailed controls](USING.md) · [Safety and recovery](SECURITY.md) · [Test report](RESULTS.md) · [Build from source](Packaging/BUILD.md)

<details>
<summary>Project layout</summary>

| Location | Purpose |
| --- | --- |
| Native | .NET 10 WPF client, tray, permissions and Windows worker |
| companion.py and crashlog.py | Python MCP bridge and local crash reporting |
| Browser | Chrome and Edge handoff |
| Checks and check_*.py | Disposable UI and integration fixtures |
| Packaging | Build scripts, installer, test harnesses and notices |
| Brand-V3 | Current artwork |

</details>

## Credits

Omvia runs independently of Freefall. The Drop and halo adapt Freefall v0.6.0 under the [included MIT license](Native/Freefall-LICENSE.txt). See [third-party credits](Packaging/Credits.txt). That license applies to the attributed work. No project-wide license is declared.
