# Omvia 3.0 Beta 3 · Windows x64

Omvia is free to use. The workspace, practice window, control discovery, markers and supported app actions work without any account or model. Hosted AI has its own limits. No AI subscription or API key is required by Omvia.

## Install or upgrade

1. Locate the local test build Omvia-Setup-3.0.0-beta.3-x64.exe. This test build is unsigned. Compare its SHA-256 with the trusted checksum list. Keep the previous verified installer if you want to roll back.
2. Exit Omvia from the tray and fully quit your assistant apps. Run Setup as a regular user. Both runtimes are bundled. If updating, use the same folder. The portable ZIP is a separate alternative.
3. Finish the first-run screens. Skip connections for a local trial. From the dashboard, choose **Open workspace**.

## First local task in Beta 3

Check for **3.0.0 Beta 3 · M11** at the bottom of the workspace navigation. Widen the window if the label is hidden. Choose Practice, verify the target and type `Write “Spring” in Title`. Choose **Watch & suggest** to preview the task offline. [Follow the English and Arabic walkthrough](USING.md#milestone-10-everyday-tasks) for review, recovery and single-field drafts.

## Desktop and installed apps

Use **F11** on the dashboard or maximize a window normally. **Open workspace** lets you [search for installed apps](USING.md#milestone-6-desktop-and-app-search) before they are running. Direct choices depend on the installed app and location. Other Start menu matches open manually through **All Windows apps**.

Connected clients can request one **open_app** action with a fixed key. Choose `apps` for the Windows Applications folder or `desktop` to minimize windows. Each request requires desktop exclusivity and local approval. A successful receipt means Windows received the request. Verify the actual result before selecting a window. The client receives no list of installed apps.

## Plan from the current window (Milestone 7)

Start with [the bilingual Practice example](USING.md#milestone-7-offline-suggestions). **Suggest steps** uses the task and the currently watched controls locally. It needs no account, model, screenshots or copied text. Quote literal values with straight or curly double quotes or guillemets. Try `Set subject to "Spring"` in a new Practice window. With only Title available for that meaning, Omvia suggests Title. A window with Subject gets that exact match instead.

The parser supports a limited English and Arabic vocabulary for up to four distinct steps. It can propose a final explicit Preview, Count or Refresh when Watch and policy permit it. It cannot infer an arbitrary interface from pixels, choose a recipient or plan unknown future pages. Check each proposed mapping. **Do selected action** still treats the box as literal text.

For broader language, use **Copy for free chat** with one task and its approved generic labels. A single reply can cover this card. Nothing goes back to chat automatically. Editing the task clears the reply. Watching again issues a new card. Never reuse a stopped plan.

## Try the whole workflow for free

1. Choose **Practice** once. It opens a disposable window with two text boxes. Leave it open and choose **Watch** in the workspace. You should see three controls.
2. Select **Field · Draft** and choose **Guide me**. After you allow the request, look for the eight-second marker. To try local input, type a short draft, then choose **Do selected action** and review it. No chat requests are involved.
3. Close Practice and reopen it for fresh fields. Choose Watch. In the task box, type or dictate with F8
   > Fill Title with Friday check-in, fill Draft with Friday at 10 works for me, then choose Preview.
4. Choose **Copy for free chat**. Inspect the exact prompt before copying it to your clipboard. Paste it into Claude or ChatGPT. Copy the short reply block, choose **Paste reply** and check the lines. The first line identifies this card. Each remaining line contains a control number and, for a field, its text. Choose **Review plan**. Review each field and the final preview separately. Nothing is sent from Practice.
5. Close Practice to discard the contents. A changed task or control map invalidates the previous reply. Stop on a denial, a block or an uncertain result. Earlier steps may already have taken effect.

## Connect an assistant directly

Choose **Connect** beside Claude Desktop, Claude Code or Codex and restart that client. If using the optional standalone Claude extension, install the new MCPB instead of the direct connection. A separate extension does not update when you update Setup. Try this prompt in the connected client with the English Practice window open and empty.

> Use Omvia app_plan once in OmviaPractice, window Omvia Practice. Fill Title with Friday check-in, Draft with Friday at 10 works for me, and invoke Preview last. No screenshots or retries.

[Codex with ChatGPT](https://help.openai.com/en/articles/11369540-using-codex-with-your-chatgpt-plan) supports ChatGPT Free subject to plan limits. [Claude Desktop extensions](https://support.claude.com/en/articles/10949351-getting-started-with-local-mcp-servers-on-claude-desktop) depend on client and account availability. The ordinary chat workflow above works by copying and pasting. Omvia cannot make provider usage unlimited or guarantee that every reply will use valid JSON.

## One request across known pages (Milestone 2 development build)

Open the English Practice window with `OmviaPractice.exe --rounds`. In a connected assistant, try this single request.

> Use Omvia in Omvia Practice. Fill Notes with Friday check-in, choose Next, fill Notes with Friday at 10 works for me. Then choose Preview and report what you verified.

For known pages the assistant can call **app_goal** once. Omvia checks the proposed steps locally, asks for an initial control review and uses a fresh approved map after every page. You still review every action. An intermediate button must change the supported controls. The final reply counts completed steps, verified fields and observed transitions. Even when all four steps ran, check both lines in Practice yourself. A stop can leave partial edits. Never repeat a stopped task automatically.

- [Claude Desktop](https://support.claude.com/en/articles/10949351-getting-started-with-local-mcp-servers-on-claude-desktop) can use the direct connection or the standalone extension. Quit fully before changing the direct registration. [Claude Code](https://code.claude.com/docs/en/mcp) has its own local MCP configuration and account limits.
- [Local Codex with ChatGPT Free](https://help.openai.com/en/articles/11369540-using-codex-with-your-chatgpt-plan) is the connected Free route, subject to plan limits and tool availability. A local Codex session is separate from a regular ChatGPT conversation.
- [Ordinary ChatGPT](https://help.openai.com/en/articles/12584461-connecting-custom-mcp-servers-in-chatgpt) has no direct local MCP connection for this worker. Use the workspace card above. Choose Watch again for each new page. Results stay on your PC unless you share them. The older browser selection menu uses a different, single-action JSON format.

One user request can involve several provider turns or client approval prompts. No model is called by the local loop. If the client times out, check the actual window and stop.

## Continue when later controls are unknown

For connected Claude Desktop, Claude Code or Codex, open the packaged practice window with `OmviaPractice.exe --rounds`. Use a single goal such as

> Use Omvia in OmviaPractice, window Omvia Practice. Watch once with continuation enabled. Fill Notes with Friday, choose Next, then fill Notes with Monday and choose Preview. Use the newest snapshot each time. Stop on uncertainty. No retries or images.

Review the labels before sharing, approve each action and review the exact labels after each round. Confirm the preview yourself. A verified fill checks the field value. An observed transition means the supported controls changed. Neither proves that the whole task succeeded. Reset recreates a disposable page for testing.

The connected worker accepts at most three plans of up to four actions, with one final permitted button per plan. The latest reference expires after two minutes and works only in the same worker and unchanged window. A denial can leave earlier edits in place. If sharing is declined, the receipt withholds labels and ends continuation. A new task requires a fresh approved Watch. Ordinary free chat needs a fresh Watch and card for each round. There is no automatic conversation transfer.

## Advanced autonomy and efficiency (Milestone 9 development build)

[Try the M9 walkthrough](USING.md#milestone-9-planning-and-reusable-steps). Use deterministic local suggestions for supported requests. Flexible planning selects one local text model using available physical memory or one manual chat destination using explicit session allowances. No provider credentials, billing lookup or automatic provider calls. Claude and free ChatGPT still take one short prompt. The original connected tools remain available.

The workspace supports three reusable sequences, each up to four distinct controls. Only explicit Remember writes encrypted control names. Recall loads them into the selected slot. No saved target, action permission or field value. Exact matches, task-card decoding, snapshot checks and per-step reviews still apply. Watch adds bilingual task and note fields plus search terms. This extends named UI Automation support only.

## Conversational workspace (Milestone 8 development build)

[Try a bilingual conversation in Practice](USING.md#milestone-8-local-conversation). Ask about the watched controls, a proposed plan or completed actions. Revise a single proposed fill by referring to it as “that”. Typed and recognized phrases use local rules. They never start a review. After success, listening can continue while visible. Another action still needs a fresh Watch and review.

**Draw over app** reserves the desktop for temporary pen or highlighter strokes over a visible watched window. It uses the window bounds and supported control identities. It does not capture pixels. Occlusion checks sample points and cannot detect every obstruction or content change. Dismiss the ink before interacting with the app. The floating editor adds shortcuts for drawing, suggestions and questions.

The [assistant walkthrough](USING.md#milestone-5-assistant) covers the bilingual floating editor, Listen, corrections, teaching and preferences. The compact editor shares the live workspace draft. Returning to the workspace keeps edits in memory. There is no saved transcript or new bridge tool.

### Safety and privacy

Listening requires an explicit click each session. The optional name prefixes questions, tasks and corrections while listening is already active. It cannot wake the app. Windows speech runs locally. Nearby voices can interrupt work or change an unsent draft. A stop or correction stops **all** workers, including independent lanes. Neither action undoes delivered input. The workspace discards its current card and reply. Recheck the target and obtain a fresh review for every step. Never treat a spoken result as proof of success.

Automatic speech is limited to generic progress, question responses and counts. The separate manual readout can speak the visible status. A low-confidence recognized command or a correction overlapping automatic speech or its one-second tail stops without replacing text. Unrecognized phrases can be missed. Use the visible emergency controls. The application does not record audio or save the board. Closing the board discards it. Closing the app overlay also discards its strokes.

Standard retains the existing dispatch timing. Steady adds one second and Slow adds 2.5 seconds after approval for field fills, button invocations and the desktop pointer path. These are cancellable waits. They do not extend permission, change validation, or alter tool payloads. A changed settings revision invalidates an outstanding approval.

## Two coordinated windows (Milestone 4 development build)

Use **app_team** when one connected assistant knows the exact controls in two different visible windows. Ask it to set an action limit per window. Two ordinary Practice windows have the same title. Use the [packaged fixture](Packaging/BUILD.md#milestone-4-development-checks) to try this with unique titles.

The assistant supplies two targets and a flat list of steps. Omvia groups steps by target, keeps their order and starts a new page after each button. Each target gets one to three pages of up to four actions each. Every fill or button costs one action. Local reviews cost no actions. Limits do not predict provider quota.

~~~json
{
  "targets": [
    {"app":"OmviaPractice","title_contains":"Fixture-A","budget":1},
    {"app":"OmviaPractice","title_contains":"Fixture-B","budget":1}
  ],
  "steps": [
    {"lane":1,"action":"fill","control":"Notes","text":"Friday"},
    {"lane":2,"action":"fill","control":"Notes","text":"Monday"}
  ],
  "handoff":false
}
~~~

The numbered glass rows show separate counts and controls. Review each map and action. Pause and resume before dispatch, deny a pending request or stop one row. The other independent task can continue. Use × or Esc during an active review to stop both. A pause can outlast the permission or snapshot. A stop cannot undo input.

For coordinated startup, use `"paired":true` with handoff false. Both workers must obtain an approved initial map, valid snapshot and matching first page before either starts actions. The first ready worker waits up to 60 seconds. A waiting worker reports `peer_unready` if its partner fails before readiness or time expires. A pending review may still need dismissal. Only readiness is exchanged. After both pass, the lanes are independent. This gives no guarantee that both will finish.

For a dependency, set **handoff** to true. Worker 1 must end with a verified fill. Its last label review also asks to delegate. Approval lets worker 2 see the number of verified fields and begin its own review. Denial leaves worker 2 unstarted. No values, images or labels pass between workers. Verify both windows yourself even if both rows report finished. Stop on uncertainty and inspect partial changes.

## Milestone 3 development tools

Start with accessible labels and named actions. Use **window_adjust** for one page up or down in a named native list or pane. For a controlled drag, give the exact slider name (Zoom, Magnification or تكبير) and its destination value from 0 to 100 within the actual range. Omvia moves the thumb through Windows accessibility and checks the result. For Next, Previous or Back, keep using a named button. Never guess a control or repeat a failed action.

When labels are insufficient, ask for **window_region** on a disposable visible window. After Review and Allow once, drag to select a region. Drag again on the preview to black out details. Select again clears the masks.

- **compare** takes a second local capture one second after confirmation. Only the change count and pixel total return. A caret can change the count. A zero count cannot prove an app finished.
- **ocr** uses installed Windows recognition languages. Check the exact text for errors and private details. Only Share text returns it to the client and possibly its provider. Cancel if unsure.
- Request **window_view** explicitly only if an image is necessary. Check the masked preview before sharing. Block image requests disables all three capture paths.

Markers and visual review follow the target monitor. Use physical pixels relative to the window, including on screens left of the primary display. Keep the window stationary. These tools reserve the desktop and cannot run in a goal or alongside background actions.

## Keep usage low

- Choose **Settings → Block image requests from connected assistants** to prevent assistant-requested screenshots. Watch returns at most twelve approved generic labels. It excludes field contents, screenshots and document text. The window title stays out of the workspace prompt. Your own task text may still contain private information.
- **Watch for changes locally** checks supported labels every two to eight seconds while the workspace is visible. It sends no updates to chat. It cannot detect every change within a document or conversation.
- Ask a connected client for **find_field** with a label fragment such as message to highlight one matching field. If you explicitly want visual help, **window_view** requires a local preview and a separate crop confirmation. The longest edge is at most 1,024 pixels. Provider retention may apply.
- Use **app_plan** for up to four distinct controls in one window, with at most one final permitted button. Every step is checked and approved. A tool call can still consume more than one provider turn. No automatic retry or image polling.
- **Local agents** supports two different windows. Visual operations reserve the desktop. Optional local planning and visual Q&A require a trusted local Ollama installation and gemma3:4b. The model is a separate download. Use local weights with cloud features disabled. No hosted fallback.

## Limits

This beta supports selected accessible controls and predefined launches for Notepad, Calculator, Paint, machine installations of Chrome, Edge and Firefox, and the Store edition of WhatsApp. It cannot guarantee WhatsApp compatibility, select arbitrary contacts, send a message, control all applications or run unrestricted keyboard sequences. It does not provide continuous remote video, a wake word, cross-client chat sync, autonomous delegation or isolated virtual desktops. F8 requires an installed Windows speech recognizer. Emergency stop does not undo delivered input.

Use Esc or the configured emergency shortcut to stop active workers. Use **Stop all** in the workspace to cancel local planning and dictation. Review [security and recovery](SECURITY.md) before working on real data.
