# Omvia 2.0.2 Beta 1 · Windows x64

**Prerelease for testing.** Start with the disposable demo. The Windows installer includes the .NET desktop runtime and Python bridge. No developer tools or administrator access are needed for normal per-user setup.

**[Download Setup for Windows x64](https://github.com/dromar362867-alt/Omvia/releases/download/v2.0.2-beta.1/Omvia-Setup-2.0.2-beta.1-x64.exe)** · [27-second demo (MP4)](https://github.com/dromar362867-alt/Omvia/releases/download/v2.0.2-beta.1/Omvia-demo.mp4) · [Six-slide walkthrough (PDF)](https://github.com/dromar362867-alt/Omvia/releases/download/v2.0.2-beta.1/Omvia-carousel.pdf)

This beta is unsigned. Compare the installer’s SHA-256 with a trusted copy of the [checksums](https://github.com/dromar362867-alt/Omvia/releases/download/v2.0.2-beta.1/SHA256SUMS-2.0.2-beta.1.txt) before running it.

## Downloads

| File | Use |
| --- | --- |
| Omvia-Setup-2.0.2-beta.1-x64.exe | Recommended per-user installer |
| Omvia-Portable-2.0.2-beta.1-x64.zip | Extract fully, then run Open Omvia.cmd |
| Omvia-2.0.2-beta.1.mcpb | Optional standalone Claude Desktop extension. Use instead of the direct Claude Desktop connection |
| SHA256SUMS-2.0.2-beta.1.txt | SHA-256 for all three downloads |

## See the panel in action

![Pause Claude, check a Codex draft, approve it once and send Claude a revised instruction.](https://raw.githubusercontent.com/dromar362867-alt/Omvia/main/docs/media/walkthrough.gif)

The animation and presentation use Omvia’s Windows controls with a scripted example and sample data.

## What to try

- Connect one assistant or every ready client. Restart connected clients. Connections replace recognized development links.
- Watch two app windows, pause a request, return guidance, or stop with Esc.
- Compare Strict and Balanced. Trusted Session is limited to one explicitly selected identical pointer move within 20 seconds.
- Try the Arabic interface, reduced motion, dark mode and local history retention.

## Before upgrading

Exit Omvia from the tray and close assistant sessions. Install over the existing folder. Keep a verified prior installer for rollback. Portable users should extract into a separate folder. Remove or update standalone extensions separately.

## Known limits

Unsigned beta. Windows may show an unknown publisher warning. Verify hashes against a trusted copy before running. The tests covered Windows 11 x64 on one PC, including an empty profile without clients or developer tools on PATH. Windows 10, ARM devices and a separate clean laptop remain unverified. Some diagnostics remain English. Standard web chats require handoff. Sign-in and model access are separate.

Report beta issues with your Windows build, client version, expected behavior and steps using a disposable example. Exclude personal text, credentials, window titles, URLs and screenshots of private work.
