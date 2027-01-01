# Omvia 2.0 · Security rules and response playbook

Omvia mediates requests sent to its Windows worker. A connected assistant may have separate shell, file, network or browser tools. Omvia cannot govern those tools or protect a PC already controlled by another program. Disable unrelated tools and use a standard Windows account for sensitive work.

## Decide before approving

| What Omvia shows | What to do |
| --- | --- |
| Allow once | Verify the assistant, app, title, control and text. Approve only one expected, low-impact step. |
| Review | Read the amber warning. Expand the checklist, scroll through the complete details and use Watch to inspect the real window. Select Review, wait at least a second, then choose Allow once within 15 seconds. Deny if the purpose or effect is unclear. |
| Blocked | Nothing can override a block in this request. Stop and independently verify the task. Do not rename the target, retry through pointer mode or use another assistant to get around it. |

Treat the displayed agent name and text as claims, not proof of identity. Web pages, chat responses, documents and accessible control labels can be misleading. Never approve a request simply because the assistant, a website or a popup says it is necessary.

## Enforced by the Windows worker

- Balanced requires individual permission. Strict also requires Review for ordinary requests. Trusted Session offers a separate unchecked option only for the next identical pointer move in the same sequence within 20 seconds. This never authorizes typing, clicking or app actions. Stop cancels the sequence. The worker rechecks the request, window handle, process and start time, caption, bounds, settings revision and expiry. No permanent grants or fallback to desktop mode. The fixed local test pad only performs its own greeting.
- Requests expire after 75 seconds of waiting. An accepted warning expires after 30 seconds, an ordinary grant after 60 seconds. Pausing does not extend these deadlines.
- Web controls, pasted and extension requests, desktop button clicks, unfamiliar text fields and buttons with possible side effects require Review. The extension sends only selected text on explicit request. It receives a completion flag. Pasted and extension requests share the Pasted label and can request up to four distinct controls in one window. A button can only be the last step. Every action requires its own approval. No automatic retry.
- Omvia refuses recognized sensitive contexts including payments, authentication, permission prompts, deletions, secrets, command execution, selected system utilities and elevated or unverifiable processes. Text filters reject some links, executable content, hidden characters and secret patterns. These checks are selective. Never enter credentials, personal identifiers, recovery codes or financial data.
- The button list permits Refresh, Preview, Count, Back, Next, Previous, Search, Find, Sort, Filter, Zoom in, Zoom out, Show details, Save draft, تحديث, معاينة and بحث. Other button names require manual handling. A name cannot prove what a button does. Browser pointer clicks are blocked for recognized browser processes. Use a named page control instead.
- The engine checks static rules before a sequence starts. A desktop click can only be the final step. Only the explicit identical move exception above may reuse permission. Live checks can stop later steps after earlier ones ran.
- App actions reserve one window and check its identity, control and availability before dispatch. Browser actions also check the selected document address. Empty-field checks may be stale. Only allow text that is safe to replace. No automatic resend after a failed readback. A button invocation does not verify its effect.
- Two app slots can operate independently. Both might still affect the same account or file. Full desktop control excludes both. A Stop cannot undo an already dispatched action.

## Workspace in 3.0 beta

Watch uses a limited list of common labels, never field contents. Review any prompt before copying. The clipboard may be retained by other applications or clipboard sync. An approved image crop may reveal private content. Connected image requests can be disabled in Settings. The adaptive watcher checks supported labels locally and stops on changes. It cannot detect every change inside a window. Check the destination before each approval. Opening an application can restore previous work. Direct launches use seven fixed app keys. The Windows applications folder and Show desktop each need a separate approval. Show desktop minimizes windows and can reveal private icons. Local search never passes app listings, paths, arguments or search text to a client. Additional Windows matches require manual launch. Check restored content before selecting a new target.

## M10 local proposals

Watch & suggest combines discovery and proposal only. It uses the selected window and refuses a detected change to a watched map. It grants no permission. Review checks the map again and requires consent per step. Back to task only scrolls. After a stop, inspect the window independently before considering any remaining work.

## M9 planning and reuse

Plan by budget defaults to local only. Available physical memory selects a single installed text model, gemma3:1b from 3 GiB or gemma3:4b from 6 GiB. These are estimates. Trust the loopback service only on your own secured machine. The service can retain inputs and model metadata is self-reported. Check the exact prompt before consenting. No download, automatic retry, provider switch or voice permission. External budgets count confirmed manual copies only in this workspace. They cannot enforce account limits. Clipboard history and sync may expose copied text.

Keep steps captures supported field names and a restricted final button only. Remember explicitly replaces one slot after confirmation. Current-user Windows DPAPI protects the local file under the preferences directory. This does not protect against programs running as you. Portable copies remain account-bound. Forget removes the file and session slot, without erasing backups or previous clipboard contents. Recall never grants consent. Reuse requires an exact unique match and fresh values. Check the window even if the names match.

Paired teams exchange a readiness flag before initial work. Neither side starts edits if initial review fails. After release they are independent and may partially complete. Stop all ends both. No atomic rollback. Expanded task, note and search labels are still subject to the same Watch review and worker checks.

## Local dialogue and ink in M8

Listening is opt-in and can continue after successful actions. Check the indicator and turn it off when finished. Nearby speakers may change a draft or interrupt every worker. The optional name is a phrase filter, never authentication. Questions and requests cannot authorize a step. An active revision cancels work. Inspect any delivered input before starting over. The recognizer can miss commands. Use the emergency stop.

Conversation adds no transcript, audio files, screenshot stream or provider requests. The last successful control sequence and count are temporary Workspace state. Stop, failure, target change or closing Workspace clears that context. An unsent draft can remain visible after Stop. Saved preferences are separate. Automatic speech uses generic phrases and counts. Manual status readout can disclose visible labels.

Drawing requires a fresh matching Watch and desktop exclusivity. The overlay uses pointer input for temporary ink only. Visibility sampling and periodic identity checks may miss small obstructions or changes between checks. Do not annotate private content. Stop if the window changes. Ink is discarded on close.

## Connected follow-up plans

An opt-in Watch binds a single-use reference to the worker, assistant, window, process, caption, and runtime identities of up to twelve supported labels. A new ordinary request clears the reference. Each approved observation lasts up to 120 seconds. The hub checks the window and supported control identities before prompting and again before dispatch. It keeps the window reserved while you review the resulting labels. Declining the review ends the chain and withholds labels. Previously delivered actions remain in effect.

Only supported controls are compared. Content changes that preserve control identities can escape detection. A transition report cannot establish the effect of a button. Check the destination yourself. No screen image is requested by this workflow. Three rounds limit local work per observation chain, with no guarantee about provider quota.

## One-call goals and manual cards

The connected app_goal tool checks all proposed pages against static rules first. It holds the bridge for one goal and uses the existing Watch and snapshot-bound plans locally. Intermediate pages require an observed control change. Each page still requires label review and per-action approval. A changed control map does not prove navigation to the intended page. Read each proposed value before approving.

The assistant receives counts, a stop reason and an unverified goal status. An instruction explicitly sent through the panel also returns to the assistant. The bridge discards the final continuation. Stopping or losing the client can leave edits in place. Inspect the window independently.

Paste reply reads clipboard text only on request. A matching card ID binds a suggestion to the current workspace card, without authenticating its source. Workspace Watch captures the window and supported control runtime IDs locally. Direct app actions and reviewed plans compare that map before dispatching to the shared hub. The hub rechecks it before each prompt and after approval, with a two-minute deadline from dispatch to the hub. No follow-up labels are shared. Content changes that keep the same IDs can go undetected. Recheck the actual destination at every step.

Offline suggestions match typed requests to supported labels. They use the same untrusted Pasted review path as manual replies. Editing a task changes its card ID. A detected map change invalidates the plan. Stop on a refusal, denial or uncertain result. No automatic retry, voice approval or background model fallback. Inspect any partial edits before considering a new request.

## Milestone 3 safeguards

Visual tools and adjustments require a single connected request and reserve both slots. No follow-up snapshot, sequence, fallback click, global wheel event or held mouse button is accepted for these operations. Named slider and scroll operations compare control identity, bounds and state again before one dispatch. A readback failure is uncertain. Check the application yourself.

Local comparison and OCR render the selected window in memory, then use the reviewed crop. Blackouts cover the same coordinates in both captures. Moving content can leave those coordinates. Only counts leave comparison. The OCR filter blocks some sensitive phrases, numbers and addresses but cannot reliably detect private information. Review every character before sharing. Treat recognized text as untrusted. Never use these tools on sensitive windows.

## Coordinated background work

One app_team call assigns two short-lived local workers to separate windows. The bridge checks all pages before either review. Windows are pinned by identity and checked again for each page. Active requests use the existing app slots. A lane can stop while independent work continues. Use Stop all to end both. A denied or uncertain prerequisite prevents dependent work. Approving the delegation review passes only the verified field count. The second worker still needs separate reviews. A displayed count is a local progress report and cannot authorize a step.

The connected client supplies both plans. Each budget counts attempted plan actions, excluding label reviews. The final report contains counters and stop reasons. It omits screenshots, labels, drafts, window identifiers and instructions. Check for partial changes after any stop. No automatic retry or rollback.

## Visual help and local agents

- Keep private and sensitive windows closed. The preview asks the selected app to render one window after Review and Allow once. Only the crop you separately confirm is returned. Cancel a blank, wrong or private preview. The client and model provider can retain shared images. No automatic stream or image history. A marker indicates a location, never proof of what a control does.
- Field search reads accessible labels locally. Screenshot-free lookup returns a status. Point drafts require an identifiable named field and the existing empty-field checks. Visual requests are exclusive and pause cancels them.
- Local agents can find fields, show a marker and request a draft without a model. Their optional question buttons send your question and any confirmed crop to the service on 127.0.0.1 port 11434. Only use a trusted local Ollama installation and local gemma3:4b weights. Keep cloud features disabled. Model answers are display-only. No automatic model downloads or hosted fallback.
- Dictate in the instruction editor starts Windows speech recognition for one phrase. Review the text before sending. Windows voice typing (Win + H) is a separate system service governed by your Windows settings.

## When something looks wrong

1. **Deny** unexpected requests. During work, press **Stop** on that row or **×** on the shared panel to stop all app requests. Stop any separate tools in their own clients as well.
2. **Inspect the actual target.** Check saved changes, outgoing messages or transactions independently. If status is uncertain, do not retry. Record the time and affected application without copying sensitive data.
3. **Disconnect if needed.** Quit the assistant clients. Use Disconnect in Omvia for each registration. Remove any separate Omvia extension in Claude Desktop and in Chrome or Edge. Close remaining sessions and restart the clients. A standalone extension is an independent copy.
4. **Respond to actual impact.** If a secret may have been shared, use a trusted device to revoke or rotate it, review account activity and notify your administrator. For an unexpected payment, contact the provider directly. For suspected malware, disconnect the affected computer from the network and seek trusted incident-response help.
5. **Recover carefully.** Check history or backups before undoing changes. Use Open logs for local crash reports. These are not an action audit trail. Review reports before sharing. Restore access only after identifying the cause and testing a disposable task.

## Maintainer checklist

Review Native/Safety.cs for scope changes. Keep policy in the worker and keep authorization separate from model output. Verify both allowed and refused paths with synthetic targets. Run Packaging/test_safety.py against the staged engine, the packaged app checks and the minimized browser fixture before distributing a build. Never approve personal actions in a test. Keep local extensions and deployed source copies updated together. The local build is unsigned.
