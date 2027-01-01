# Omvia for Windows

[Safety rules and response playbook](SECURITY.md) · Warnings require Review and then Allow once. Blocked actions cannot be approved. Check the exact button list before using app mode.

Start with [the 3.0 workspace and free-chat guide](OMVIA-3.md). See [Omvia 2.0](OMVIA-2.md) for the wizard, tray, profiles, activity, appearance, portable mode and offline rollback.

## Install the standalone release

For the 3.0 test build, verify and run **Omvia-Setup-3.0.0-beta.3-x64.exe**. The installer includes the Windows worker, local Python bridge and both private runtimes. It installs under your Windows account and adds a Start menu shortcut. Open **Omvia**, run **Check installation**, then choose **Connect** for one assistant or **Connect all** for every ready client. Both replace recognized development registrations. Sign in to your chosen client and restart it. The setup window can be closed while agents work.

Choose **Try demo** to see the desktop approval without a client. **Open logs** opens `%LOCALAPPDATA%\Omvia\Logs`. The newest 20 crash reports stay local. For removal, disconnect the clients, close running sessions and use Installed apps in Windows Settings. Logs remain unless you select data removal. See the [installed guide source](Packaging/Guide.html) for troubleshooting and [build instructions](Packaging/BUILD.md) to create a new installer.

## Milestone 11 finding your way

| Start here | Use it for |
| --- | --- |
| **Quick task** on the dashboard or tray | Open the island at the top center. Type a task and press Enter, or select the Omvia loop to choose a window first. Choose **Watch & suggest**, check the steps, then **Review plan**. |
| **Open workspace** | The same task with room for the assistant, app search, budgets and saved steps. |
| **Compact view** and **Workspace** | Switch between the two. Draft, target and proposal stay in memory. |

### Dynamic Island

Drag the loop to move the island. Release it near the work area edges or center to snap. Select the loop for options or press Alt+Down from the input. Ctrl+M collapses the island to the rotating loop or restores the bar. The empty bar also collapses after 15 seconds of inactivity when the pointer is away, provided there is no open menu, proposal, listening or running task. Click the loop to reopen. Use the microphone button to start or end listening.

**Watch when I open this island** is off by default. Choose a window and enable the checkbox to watch its supported control names locally in the current workspace session. Watch uses neither screenshots nor a remote assistant. It does not start the microphone or approve actions. Edge lighting and the Watching label indicate observation. Minimize pauses Watch. Reopening rechecks the same target. Stop, a changed target, or closing the workspace clears this permission. Use Stop or Esc to interrupt. The animated edge light and slow orbit follow the Windows animation setting and Omvia’s Reduce motion preference.

Enter in the draft only asks for a local proposal. It never approves or runs one. In the floating window Esc stops all work, and **More** holds **Controls**, **Next step**, **Suggest steps** and **Draw over app**. **Stop** stays visible during activity. **Stop all** is also available from the tray. The ivory pearl in the Omvia loop is lit while a request is open. **Settings → Reduce motion** turns animation off.

### التنقل

اختر **مهمة سريعة** لمهمة واحدة في نافذة صغيرة، أو **مساحة العمل** لكل الأدوات. يطلب Enter اقتراحًا محليًا فقط ولا يوافق على أي خطوة. يوقف Esc كل العمل في النافذة الصغيرة، ويبقى **إيقاف الكل** ظاهرًا دائمًا. تضيء اللؤلؤة العاجية عند وجود طلب مفتوح.

## Milestone 10 everyday tasks

Check for **3.0.0 Beta 3 · M11** at the bottom of the workspace navigation. The label hides in a narrow window. Beta 1 packages can have identical names across older milestones. Use the Beta 3 checksum list from the same verified build. A separately exported extension has its own copy of the worker.

1. Open the workspace. Choose **Practice** or select an open window. Verify its title.
2. In **Draft or task**, type `Write “Spring” in Title` including both quotation marks. Choose **Watch & suggest**. This reads supported labels locally and prepares a proposal without using a copy budget, a model or the clipboard.
3. Check the field and value. Choose **Review plan** and decide on each step. Inspect the actual result. Button dispatch alone cannot confirm the outcome.
4. **Back to task** scrolls to the window picker. It does not refresh, approve or repeat anything. After denial or uncertainty, stop. If a window changed, check earlier edits. Start a fresh task only for work you know remains.

For a literal draft, use **Watch**, select the exact field, type only the text and choose **Do selected action**. The side navigation leads to the assistant, installed app search, budgets and reusable slots. Remember remains optional.

### أول مهمة محلية

افتح مساحة العمل واختر **تجربة** وتأكد من النافذة. اكتب `اكتب «ربيع» في العنوان` مع علامتي الاقتباس ثم اختر **راقب واقترح**. راجع الحقل والقيمة قبل اختيار **مراجعة الخطة** وقرر لكل خطوة على حدة. **العودة للمهمة** تعيدك إلى اختيار النافذة دون إعادة التنفيذ. عند الرفض أو الشك توقف وراجع أي تغييرات سابقة.

## Milestone 9 planning and reusable steps

Start in **Workspace → Practice → Watch**. Type `Put "Spring" in Title and "Blue" in Draft then click Preview` and choose **Suggest steps**. This understands a limited set of English and Arabic requests offline, even without a model. For example, use `اكتب «ربيع» في العنوان ثم اضغط معاينة` in Arabic Practice. Task forms now recognize names such as Task name, Details and عنوان المهمة. Check the actual field and never use private content.

### Use the same steps with different values

1. Check the proposed fields, order and button. Choose a slot before proposing. **Keep steps** takes the supported control names from the proposal and clears its old reply. The slot lasts until you close the workspace.
2. Enter `June|Sky` in Fresh values, one value per field in the displayed order. Use no spaces around the separator. Leave this box empty for a button alone. **Propose again** replaces the task and reply. It checks the current window and creates a new proposal. If you changed windows, Watch the new one first. Names and capitalization must match exactly.
3. Check the new preview. Choose **Review plan** and decide on each step separately. Stop on any mismatch. Changes to the task, slot, values or planning controls clear the proposal. If you edit, Watch again as needed. Check partial changes before planning remaining work.
4. To keep the slot beyond this session, choose **Remember** and confirm the displayed names. This replaces that numbered slot on disk. **Recall** replaces the in-memory slot with saved names. **Forget** clears that slot in memory and on disk. None of these actions stores values, app names, approvals or transcripts. A separate saved slot can still exist when a session slot looks empty. Use the same Windows account to recall it.

### Choose a planner

**Plan by budget** starts with Local only. It selects installed Ollama gemma3:4b with at least 6 GiB of free physical memory, or gemma3:1b with at least 3 GiB. Below that it stops. Check the proposed local prompt before allowing it. The separate **Plan locally · Ollama** button still explicitly requests 4B. A missing model or invalid result stops planning.

For manual help, turn Local only off and set Claude and Codex copy budgets from zero to five. The larger remaining count wins, with Claude first on ties. Confirm the prompt, paste it once into the named chat and bring back the reply. Only successful budgeted copies use a unit. The counters reset on workspace close. They do not track tokens, subscriptions or other requests. **Copy for free chat** remains available separately for one manual Claude or free ChatGPT request. Check clipboard privacy and provider limits yourself.

For two connected workers, ask for “both windows reviewed before starting either edit” and specify `paired=true` in app_team. Review both first maps within a minute of the first worker becoming ready. An initial refusal prevents both edits. After both are ready, each proceeds independently with its own approvals. Use **Stop all** to interrupt both.

## Milestone 8 local conversation

Open **Workspace → Practice → Watch**. Keep the microphone off to try the examples by typing in **Ask locally** and pressing Enter. For voice, choose **Listen on / off** once and check the indicator. If you enabled the name option, start spoken turns with “Omvia” or “أومفيا”. Stop works without the name.

| Try in English | جرّب بالعربية | What happens |
| --- | --- | --- |
| What do you see? | ماذا ترى؟ | Rechecks the selected window and lists supported controls. |
| Write Spring in Title | اكتب ربيع في العنوان | Suggests one fill locally. Nothing is entered in Practice. |
| Change that to Summer | غير ذلك إلى صيف | Replaces a single proposed fill with a new proposal and ID. |
| What's the plan? | ما الخطة؟ | Shows the number and order of proposed controls. |
| What's next? | ماذا بعد؟ | Names the first proposed control to review. |
| What have you done? | ماذا أنجزت؟ | Reports completed actions and the last successful plan’s controls for this window. |

Use **Review plan** only after checking each value. Approve each step on screen. Progress counts worker success, including button invocation. Check the actual app for the result. After success, ask about progress or use **Watch** again before proposing another action. These local phrases cover common tasks. Use [Suggest steps](#milestone-7-offline-suggestions) for a longer quoted task or one manually reviewed card in Claude or free ChatGPT. Chat replies stay subject to the same checks.

During review, **Interrupt**, “stop” or a recognized replacement stops all Omvia work. A replacement can leave an unsent draft. Check for partial changes, Watch again and request a fresh suggestion for remaining work only. “Change that” requires one unambiguous fill. Name a field explicitly for a new task. There is no spoken approval, automatic continuation or retry. Recognition can miss a phrase. Use **Stop all** or the emergency shortcut when unsure.

**Compact view** shares the draft and status. Use **Controls**, **Next step** or **Suggest steps** under **More** there. **Assistant preferences → Short answers without control names** shortens local answers. Choose **Save preferences** to remember it. Spoken progress is optional and uses fixed phrases and counts. Manual **Read status aloud** may include visible names. Avoid using it around others.

For temporary ink, Watch a fully visible supported window, then choose **Draw over app**. The window comes forward and listening ends. Use **Pen** or **Highlighter**, **Undo**, **Clear** and **Done**. Esc dismisses the layer. Drawing reserves the desktop, intercepts pointer input over the app and discards the current plan. A detected move, loss of focus or changed control map ends drawing. Nothing is exported. Watch again to resume planning. **Teach** still opens a separate blank board.

## Milestone 7 offline suggestions

Choose **Open workspace → Practice → Watch**. In **Draft or task**, type `Put "Spring" in Title and write "Blue" in Notes then click Preview`. Choose **Suggest steps**. In Practice the only matching notes field is **Draft**. Read the proposed order and quoted values. Choose **Review plan** only if the mapping is right. Check the app, exact control and text on each panel before choosing **Review** and **Allow once**. Verify the preview yourself.

في نافذة التجربة اختر **راقب**، ثم اكتب `اكتب "ربيع" في العنوان ثم اضغط معاينة`. اختر **اقترح خطوات** وراجع النص والوجهة قبل اختيار **مراجعة الخطة**. وافق على كل خطوة على حدة. إذا تغيّرت النافذة، توقف وراجع ما تم قبل طلب اقتراح جديد.

If multiple fields could fit, use the exact visible name. When the controls change, check what already happened and choose **Watch** again. Describe only the work still needed. If a field is occupied, leave it intact. On denial or uncertainty, stop. **Stop all** interrupts pending work. It cannot reverse an edit.

## Milestone 6 desktop and app search

Press **F11** on the Omvia home screen to enter or leave full screen. **Esc** also exits full screen and can stop ongoing work. The workspace has its own compact shortcut. You can maximize either window with its title bar.

1. Choose **Open workspace**. In **Open an app**, type an English or Arabic name. You can search before an app has a window. Choose a supported result and **Open**. Review the app and approve only if you recognize it.
2. For other apps, enter at least two characters to see up to five local Windows matches. **All Windows apps** asks permission to open the Windows Applications folder. Find and open the app yourself there. Windows may restore previous work.
3. Use **Refresh windows** and select the exact visible window, then choose **Watch**. A launch does not select a target or approve later actions. If a launch fails or looks uncertain, stop and inspect the desktop.
4. **Show desktop** requests permission to minimize windows, including Omvia. It can reveal personal icons. Use the taskbar to return. This action does not click desktop icons, type into Start or grant general screen access.

## Milestone 5 assistant

Open **Workspace** and choose **Practice**, then **Watch**. Select the Title field and enter a harmless draft. **Compact view** floats above other windows. Drag its logo to move it. **Workspace** returns to the full editor with the same in-memory draft. Use F9 in either window, or choose F10 or F11 in **Assistant preferences**. F8 still dictates one phrase.

**Listen on / off** starts local Windows recognition for this session. Check the microphone indicator. Choose **Do selected action** to bring up a review. While it is pending, try one of these phrases.

| English | العربية | Result |
| --- | --- | --- |
| stop | توقف | Stop all active Omvia work |
| correct Friday morning | صحح صباح الجمعة | Stop all and put the replacement in the workspace draft |
| Omvia correct Friday morning | أومفيا صحح صباح الجمعة | Same correction when the activation name is required |

Inspect the actual window for partial changes. Choose **Watch** again and check the field and text before requesting a new action. Each step still needs its own on-screen approval. A correction never resumes work or changes the connected chat. **Interrupt** works without speech. For urgent stops use **Stop all**, Esc or your configured emergency shortcut. Recognition can miss words.

Listening starts off. Closing compact view, minimizing the workspace, starting a guide or teaching session, drawing over an app, stopping work or a failed plan turns it off. In M8 listening may stay on across successful actions while the workspace is visible. Toggle it off explicitly when finished. Save preferences to remember the shortcut, name requirement, pace and optional spoken updates. In M8 the name gates spoken questions, tasks and corrections. Windows needs a matching installed recognizer and voice. If unavailable, use typing and the on-screen status.

Choose **Teach** for a blank local board. Sketch with **Pen**, switch to **Pointer** to point without adding strokes, or choose **Undo** or **Clear**. Esc closes the board. To highlight a real control use **Guide me** with the usual review.

## Milestone 4 development workflow

One connected client can use [app_team](OMVIA-3.md#two-coordinated-windows-milestone-4-development-build) for two known, uniquely titled visible windows. The client holds one call open while two temporary workers use the shared app panel. Give each a step limit. Stop or pause the numbered row you intend. Closing the panel stops both. Only an explicitly approved dependency shares a count with the second worker. This workflow needs no screenshots or polling. Use the existing single-window tools for one task.

## Milestone 3 development workflow

See [local comparison, OCR, navigation and zoom](OMVIA-3.md#milestone-3-development-tools). For Arabic guidance, اختر منطقة صغيرة، واسحب فوق البيانات الخاصة لتغطيتها، ثم راجع النص قبل مشاركته. ألغِ الطلب عند الشك.

## Milestone 2 development workflow

For one request across known pages, use [the connected Practice example](OMVIA-3.md#one-request-across-known-pages-milestone-2-development-build). The workspace also accepts short numbered replies from ordinary free chat through **Paste reply**. No clipboard monitoring or automatic return to chat. The older browser menu and Web chat box below use their original JSON format.

## Native connections and browser handoff

For hands-free transfer, sign in to **Codex** with your ChatGPT account, or open **Claude Desktop** once and quit it completely. In Omvia choose **Connect** beside the client, then restart that client. Ask it to use omvia. Each action still requires local approval. Claude Desktop is separate from Claude Code. Use either the direct Claude Desktop connection or the exported extension, never both. Account and organization policies can disable local tools.

For ordinary web chats, install Omvia first. Open **Chrome / Edge folder** in Omvia and keep that folder in place. In chrome://extensions or edge://extensions enable Developer mode and choose **Load unpacked**, then select the opened Browser folder. Save the template from **Free chat → Copy prompt** in a dedicated chat once, with the instruction to apply it to future Omvia tasks. Select one JSON reply including its braces and right-click **Review in Omvia**. Verify the Windows target before allowing. The extension has no website or clipboard permissions. No action result is posted to chat. Remove it from the browser extensions page before uninstalling Omvia.

## Using a free account

- **Any chat plan** works by hand. In Omvia, expand **Web chat**, choose **Copy prompt**, paste it into your chat and add your request. Supply the process, unique window title and exact button or empty field name. Paste only the JSON reply back into Omvia and choose **Review action**. Verify the details in the **Pasted** row before approving. The response stays on your PC unless you share it. Never paste secrets. For a short plan use the 3.0 workspace. Desktop commands are excluded from chat handoff.
- **Codex** uses your existing account and plan limits. Connect the local client and restart it. Standard ChatGPT web chat does not receive this connection.
- **Claude Desktop** can use the separate **Export Claude extension** button. Open the generated Omvia.mcpb from Settings → Extensions → Install Extension if your client allows local extensions. It includes an independent copy of Omvia. Remove or update it separately in Claude Desktop. Delete the exported file when finished. The extension and installer are unsigned.
- **Claude Code** requires its own eligible sign-in or billing. Omvia supplies no model credits.
- On upgrade select **Connect** to migrate each recognized desktop_companion registration. Custom entries stay untouched. Restart your clients afterward.

## Run it from the source folder

- Double-click **Show both cursors.cmd** to run two real cursor tests in disposable windows. Starting this shortcut authorizes those two fixed greetings only. Keep your mouse still while watching. Both tests run solo, so each cursor is olive. While two agents work together, GPT/Codex turns blue and Claude turns orange. The remaining agent returns to olive when the other pauses or finishes. The glow stays still and the trail disappears when motion is reduced. App-only markers are visual cues during the approved check and never move the Windows pointer.
- In a new Codex or Claude Code session, ask “Use omvia to show your desktop demo.” A floating panel asks for **Allow once**. Choose **Deny** to decline. After approval the panel shrinks. The round control switches between **Pause** and **Resume**. The coral square always means **Stop**. To prevent an accidental restart when approaching Pause, the mouse cannot trigger Resume in the first half second after a pause.
- For a Notepad draft, open a blank file with a unique title and ask “Use omvia to type Hello into my empty Notepad document Scratch.txt.” Check the title and text before allowing. No save or submit is performed.
- For pointer actions, keep the relevant point visible. The assistant needs the exact process, unique title fragment and physical pixel coordinates measured from the outer top-left corner of that window. The panel previews the point before permission. Decline if the point looks wrong.

The overlay appears only for calls to this tool. It does not change system cursor settings or intercept actions in Freefall, browser tools or other applications. Login startup is optional and off by default.

## Two agents in separate windows

Open fresh Codex and Claude Code sessions so both load the new MCP tool. Give each a different window. Two sessions from the same client also work if they have independent MCP connections. A single connection still handles one request at a time.

For example, if your classic Windows app has a process named SampleDesk, a window titled Draft A and a field labeled Subject, ask:

> Use omvia app_action in SampleDesk, window Draft A. Fill the empty Subject field with "Meeting ideas". Stay in app mode.

In a second session, for a different supported window, try:

> Use omvia app_action in SampleDesk, window List B. Invoke the Refresh button once. Stay in app mode.

These are example names. Use the actual process name without .exe, a unique title fragment and the exact accessible name of the control. Keep the window open. It may be covered or minimized before the request. You can restore, move or minimize it while the action runs. Separate tabs inside one window share the same reservation.

| Tool argument | Meaning |
| --- | --- |
| app, title_contains | Process and unique visible top-level window |
| control | Exact accessible control name, unique for its type |
| action = fill | Use text for one printable line of up to 120 characters in an empty, writable accessible text field |
| action = invoke | Omit text. Invoke one uniquely named supported button |

### One floating panel

[See the shared panel](Agent%20panel.png)

- Drag the dotted grip beside the agent count. The panel remembers its position on this installation. The chevron folds it to a small bar and expands it again. New requests reopen the rows. The top-right **×** stops all rows.
- Select the **Watch app** eye icon on a row to restore that window and request foreground focus. You can also open it from the taskbar, move it or minimize it again. Watch shows the real application window. It never approves the action or streams a screenshot.
- Review the app, title, control and proposed text. Scroll the details if needed. **Allow once** and **Deny** apply only to that request. The **step counter** expands or hides its checklist. Use the row's pause, resume, stop and pencil controls independently. Editing requests focus. **Send & stop** returns your instructions to that agent.
- App actions have no global shortcuts. Working elsewhere or watching the app leaves them running. Changing tabs, editing or focusing the target control, closing the window or losing access to the control can still stop an action. Pause first to take over. A message already sent cannot be recalled.
- The panel appears for app requests and hides when the last row finishes. Full desktop mode keeps its own exclusive controls and takeover behavior.

A reservation starts before approval and lasts through pause and panel cleanup. A second request for that window, a third concurrent app action or a desktop request during app work returns busy. Nothing queues or switches modes automatically. To use the existing full desktop tools, finish or stop both app actions and explicitly request desktop control. A desktop sequence holds both slots for its entire duration.

### Minimized browsers and modern apps

Give each agent a separate window. Choose the page in Chrome (`chrome`) or Edge (`msedge`) before minimizing the window. An inactive tab may have no accessible controls. Use a fresh MCP session after updating the worker. For example, with a page titled Project scratchpad and a field labeled Draft:

> Use omvia app_action in chrome, title Project scratchpad. Fill Draft with "Review tomorrow". Keep the window minimized. Stop if the result is uncertain.

Windows UI Automation must expose the named button or field. Browser approval shows the site origin or local page path. The worker rechecks the original window, title, accessible document, full document address and control before dispatch. If the browser has suspended the page or the controls are missing, the action stops. The companion only requests restoration when you select Watch. Browser toolbars, embedded frames and internal browser URLs are outside the supported scope.

**Browser field state may lag.** A minimized page can report an empty value after the page has received the text. Only approve if replacing the contents is safe. If the tool says readback is unavailable, check the page before doing anything else. Never resend automatically.

### Compatibility

- Modern controls use Windows UI Automation with automatic focus disabled. WPF and Chromium buttons and plain text fields passed the live fixture checks. Compatible XAML and WinUI providers are accepted but unverified. Rich editors, modern Notepad documents, custom controls and individual apps may lack the necessary patterns.
- Classic Win32 fields use WM_SETTEXT. Native buttons use WM_COMMAND with BN_CLICKED and a verified parent and command ID. Text actions check readback. A successful button dispatch alone cannot confirm its effect.
- No target action requests foreground activation, global mouse or keyboard input, desktop capture or pointer animation. Choosing Watch or editing guidance deliberately requests focus. Applications can still change focus, open dialogs or have other side effects in their own handlers. Use familiar low-risk controls. Avoid secrets, prompts, destructive operations and privileged apps.
- Owned dialogs, password fields, focused controls and ambiguous targets are rejected. The two windows can still share app data. Avoid editing the same underlying file concurrently.

## While a desktop action is running

- **Active** — A moving border lights up the display containing the target. Codex uses turquoise, blue and violet. Claude uses gold, coral and pink. The border is click-through.
- **Paused** — Move the mouse, use the keyboard, change focus or choose Pause. The glow dims. The small Drop follows your real pointer without sending clicks or typing. The task still holds the desktop slot. Let go of modifier keys before resuming.
- **Resume** — Press Resume and leave the mouse still. The companion checks the approved window again and travels back from your current position. If it already clicked, it continues without another click. While typing, it checks the existing text, caret and selection before sending the next character. If the target has changed it can stop for safety.
- **Stop** — Press Stop or Esc to end the session and remove the glow and pointer. Closing the panel also ends the session. No automatic resume.

## Desktop checklist and shortcuts

The expanded panel shows the ordered steps of the current request. The highlighted step is current. A check means that step completed. A control invocation confirms dispatch only. Click the step count to collapse or expand the list. The assistant can request up to eight moves, named-control clicks or blank Notepad drafts with desktop_sequence. Review each action individually. A stop, failure, denial or submitted instruction ends the remaining sequence.

| Shortcut | While the panel is open |
| --- | --- |
| Ctrl + Alt + P | Pause |
| Ctrl + Alt + R | Resume an approved, paused action after releasing the keys |
| Esc or Ctrl + Alt + X | End the request and cancel remaining actions |
| Ctrl + Alt + L | Toggle the checklist |
| Ctrl + Alt + I | Pause and focus the instruction editor |
| Ctrl + Enter | Send the edited note from the text box and stop |

Shortcuts are registered only while the panel is open. If a key combination is unavailable, use the controls in the panel. A shortcut cannot approve an action.

Use the pencil to open the editor. Back keeps your draft in this action. Reopen the editor to change it. The draft is discarded when the action ends. Sending a note interrupts the request and returns your instructions to the connected assistant as its tool result. Check any partially completed work. A revised desktop action needs new approval. In the standalone test pad there is no assistant to receive a message, so editing is preview-only.

[View the native checklist and guidance panel](Checklist%20preview.png)
## Scope

Each connected assistant keeps one local Windows worker ready. Idle workers hold no control lock and do not watch for input. The worker exits with the MCP bridge. An unanswered approval prompt expires after 75 seconds. Closing the instruction editor restarts that countdown. The companion does not set a time limit on a pause. The calling client can still cancel a request, time out or disconnect. One full-desktop controller or up to two independent app controllers may be active at a time. The displayed label is supplied by the configured launch command and is not proof of identity. Never approve unexpected requests.

Full desktop mode supports a test pad, one pointer move or activation of a named control that supports Windows UI Automation Invoke, and typing one short line in an empty Notepad editor. No screenshots are taken. Clicks are bound to the approved control. A successful invocation confirms Windows accepted the request. Check the result in the app. Unsupported controls stop without a global click. Notepad targets the original editor handle and checks the resulting text. Use low-risk targets and avoid privileged windows, sensitive forms and destructive actions. A changing interface can race a Windows input event. Stopping cannot undo a click or text already entered. A partially typed line may remain.

Omvia runs independently. The cursor artwork is adapted from Freefall under its [MIT license](Native/Freefall-LICENSE.txt). No Freefall files or settings are needed at runtime.

## Development

Built with .NET 10 WPF and a project-local Python 3.12 environment. Run these from the project directory in PowerShell.

~~~powershell
uv venv --python 3.12 .venv
uv pip install -r requirements.txt
dotnet build Native -c Release
dotnet build Checks -c Release
.venv\Scripts\python.exe check_mcp.py --offline
.venv\Scripts\python.exe check_mcp.py
~~~

Run `Checks\bin\Release\net10.0-windows\Checks.exe --apps` from the project root on a quiet interactive desktop to exercise concurrent app mode. Leave the pointer and keyboard still for the measurements. The test driver interacts only with its own disposable fixtures and child panels. It approves fixed test actions and denies the desktop probe.

To exercise the minimized browser and WPF fixtures, run `Checks\bin\Release\net10.0-windows\Checks.exe --minimized` for Chrome or append `--edge` for Edge. This briefly opens a real browser with a temporary profile and a local test page. It minimizes both test windows, exercises two workers and closes the fixtures. Leave the desktop idle for the focus and pointer measurements.

Add `--watch` to the minimized test to exercise the shared panel, watching a browser before approval, watching WPF during execution and minimizing both after approval. Use `--roundtrip` instead to start the browser visible, minimize and restore it. The tests use temporary browser profiles and enable renderer accessibility. They move the test panel programmatically without taking over the mouse.

The offline check uses stubs. The full MCP check opens both clients and tests contention with a deliberately missing window. Run it when no other desktop action is active. Each manual Notepad test opens a new uniquely named file in the Test pads directory.

The following checks require an interactive Windows desktop. The last two require manual approval on the panel.

~~~powershell
dotnet run --project Checks -c Release -- --playback
.venv\Scripts\python.exe check_stop.py
.venv\Scripts\python.exe check_disconnect.py
.venv\Scripts\python.exe check_guide.py
.venv\Scripts\python.exe check_mcp.py --live
.venv\Scripts\python.exe check_notes.py Codex Claude
~~~

To disconnect, run `codex mcp remove omvia` and `claude mcp remove --scope user omvia`. Reopen the assistant clients afterward. These commands leave Freefall intact.


To exercise the motion and control guards on a disposable WPF button, run `dotnet run --project Checks -c Release`. See [measurements and limitations](RESULTS.md). When updating the executable, close connected MCP sessions first so the running workers release their files.
