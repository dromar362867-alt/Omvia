# Omvia 2.1 Beta 1 · Windows x64

## Start with the installer

This is an unsigned test build. Verify the installer against a trusted copy of SHA256SUMS-2.1.0-beta.1.txt. Fully quit Claude Desktop and exit Omvia from the tray. Run Omvia-Setup-2.1.0-beta.1-x64.exe as your normal user. Keep the old verified installer for rollback. You can finish the wizard without connecting a client.

## Try the free path first

1. Open the dashboard and choose **Local agents**. Bring a disposable app window into view first. Refresh windows if you opened the app later. Refresh stops both local tasks.
2. Select the app in Local 1 and choose **Find fields**. Choose a unique field, then **Show** to highlight it. The label search stays on this computer. The selected window must remain visible and unchanged.
3. To try a draft, use a harmless empty named text field. Enter a single short line and choose **Fill draft**. Verify the real field before allowing. Some apps sync drafts immediately. A focused, unsupported or occupied field can be refused. Stop after a failure.
4. Local 2 can prepare a separate draft in a different app window. Visual tools use the exclusive desktop slot. Press Esc to stop a worker. Use Stop all for both panels and outstanding local model requests. Stopping cannot undo delivered input.
5. Type or use Windows voice typing with Win + H in the draft box. In a connected request, choose the pencil and **Dictate** for one phrase with the installed Windows speech recognizer. Review before **Send & stop**. The instruction returns to the initiating client, not to the app's message recipient.

The above local controls need no account, model or API key. Optional **Ask locally** and **Ask about window** use a trusted local Ollama service with gemma3:4b installed separately. See https://ollama.com/library/gemma3:4b. Only use local weights and disable cloud features. Omvia targets 127.0.0.1 port 11434. If unavailable, model questions stop. Answers are advisory and never run automatically. Hardware needs depend on the model.

## Keep hosted usage low

- **Claude Desktop**. Prefer the installer and direct Claude Desktop connection. Choose Connect, restart Claude Desktop and start a new chat. If you use the standalone extension instead, replace the old extension with Omvia-2.1.0-beta.1.mcpb and skip the direct connection. An older standalone copy will not receive installer updates. Availability depends on the client, account and settings.
- **ChatGPT**. Connect Codex signed in with your ChatGPT account. For ordinary web chat use manual Web chat handoff with supported named app actions. Remote chat limits still apply. Omvia does not charge an API key, check your remaining balance or override provider usage limits.
- **Test prompt**. “Use Omvia find_field once in the visible WhatsApp window with the field hint message. Only show me where it is. No screenshots, typing, sending or retries.” The app must expose a matching named Edit. For a localized interface give the hint in its language. A different process name, duplicate matches or a custom editor may prevent lookup. No actual WhatsApp compatibility test has been performed.
- **Images**. Only ask for window_view when needed. Review the window, allow the local preview, drag over a safe area and verify the final crop before sharing. Cancel if the picture is blank, wrong or contains anything private. It goes to the requesting client and possibly its provider. Each new image requires a new request. No live feed or automatic polling.
- **Guidance**. window_guide highlights a point for eight seconds. draft_at uses the visible point to resolve a supported edit. Omvia does not submit messages or perform arbitrary clicks and keystrokes. Pause cancels visual operations.

## What was tested

Isolated Windows fixtures covered both client tool lists, a disposable field lookup and marker, PNG crop and cancellation, draft verification and occupied-field rejection, history privacy, the two local panels, 30 policy blocks, portable mode, extension startup and empty-profile setup and removal. The model transport was checked with a loopback test service. Live provider accounts, microphone recognition, actual model output, WhatsApp and a separate laptop were not tested.
