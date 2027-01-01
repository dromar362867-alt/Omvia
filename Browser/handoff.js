// Only Chrome's explicit selection event supplies text. No page or clipboard access.
const id = "review-in-omvia";
chrome.runtime.onInstalled.addListener(() => {
  chrome.contextMenus.removeAll(() => chrome.contextMenus.create({
    id, title: "Review in Omvia", contexts: ["selection"]
  }));
});
function notice(message) {
  chrome.notifications.create({type:"basic", iconUrl:"icon.png", title:"Omvia", message});
}
chrome.contextMenus.onClicked.addListener(async info => {
  if (info.menuItemId !== id) return;
  const text = (info.selectionText || "").trim();
  if (!text.startsWith("{") || !text.endsWith("}") || new TextEncoder().encode(text).length > 8192) {
    notice("Select just one Omvia JSON action, including its braces.");
    return;
  }
  try {
    const reply = await chrome.runtime.sendNativeMessage("app.omvia.review", text);
    notice(reply.done ? "Action completed. Check the target window." :
      "No confirmed result. Check the action format, window and control before retrying.");
  } catch {
    notice("No reply. Check that Omvia is installed and inspect the target before retrying.");
  }
});
