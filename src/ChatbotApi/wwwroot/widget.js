/*
 * AI chat widget. Embed on any website with one line:
 *   <script src="https://YOUR-API-HOST/widget.js" data-title="Ask us anything" data-color="#0f766e"></script>
 * The script talks to the /api/chat endpoint on the same host it was loaded from.
 */
(function () {
  const script = document.currentScript;
  const apiBase = (script && script.dataset.api) || new URL(script.src).origin;
  const title = (script && script.dataset.title) || "Ask us anything";
  const color = (script && script.dataset.color) || "#0f766e";
  const greeting = (script && script.dataset.greeting) || "Hi! I can answer questions about our hours, prices, bookings and more.";

  const css = `
    .aiw-btn{position:fixed;right:20px;bottom:20px;width:58px;height:58px;border-radius:50%;border:0;background:${color};color:#fff;
      font-size:26px;cursor:pointer;box-shadow:0 6px 20px rgba(0,0,0,.25);z-index:99999}
    .aiw-panel{position:fixed;right:20px;bottom:90px;width:360px;max-width:calc(100vw - 40px);height:520px;max-height:calc(100vh - 120px);
      background:#fff;border-radius:14px;box-shadow:0 12px 40px rgba(0,0,0,.25);display:none;flex-direction:column;overflow:hidden;
      font-family:system-ui,-apple-system,Segoe UI,Roboto,sans-serif;z-index:99999}
    .aiw-panel.open{display:flex}
    .aiw-head{background:${color};color:#fff;padding:14px 16px;font-weight:600;display:flex;justify-content:space-between;align-items:center}
    .aiw-head button{background:none;border:0;color:#fff;font-size:20px;cursor:pointer}
    .aiw-log{flex:1;overflow-y:auto;padding:14px;background:#f6f7f9}
    .aiw-msg{max-width:85%;margin:6px 0;padding:9px 12px;border-radius:12px;line-height:1.4;font-size:14px;white-space:pre-wrap}
    .aiw-bot{background:#fff;color:#1f2937;border:1px solid #e5e7eb}
    .aiw-user{background:${color};color:#fff;margin-left:auto}
    .aiw-src{font-size:11px;color:#6b7280;margin:-2px 0 6px 4px}
    .aiw-form{display:flex;border-top:1px solid #e5e7eb}
    .aiw-form input{flex:1;border:0;padding:14px;font-size:14px;outline:none}
    .aiw-form button{border:0;background:${color};color:#fff;padding:0 18px;cursor:pointer;font-weight:600}
    .aiw-form button:disabled{opacity:.6;cursor:default}`;
  const style = document.createElement("style");
  style.textContent = css;
  document.head.appendChild(style);

  const btn = document.createElement("button");
  btn.className = "aiw-btn";
  btn.setAttribute("aria-label", "Open chat");
  btn.textContent = "💬";

  const panel = document.createElement("div");
  panel.className = "aiw-panel";
  panel.setAttribute("role", "dialog");
  panel.innerHTML = `
    <div class="aiw-head"><span></span><button aria-label="Close chat">×</button></div>
    <div class="aiw-log" aria-live="polite"></div>
    <form class="aiw-form"><input placeholder="Type your question..." maxlength="1000" aria-label="Your question"/><button>Send</button></form>`;
  panel.querySelector(".aiw-head span").textContent = title;

  document.body.appendChild(btn);
  document.body.appendChild(panel);

  const log = panel.querySelector(".aiw-log");
  const form = panel.querySelector("form");
  const input = form.querySelector("input");
  const send = form.querySelector("button");
  const history = [];

  function add(role, text, sources) {
    const div = document.createElement("div");
    div.className = "aiw-msg " + (role === "user" ? "aiw-user" : "aiw-bot");
    div.textContent = text; // textContent, never innerHTML: no script injection from answers
    log.appendChild(div);
    if (sources && sources.length) {
      const src = document.createElement("div");
      src.className = "aiw-src";
      src.textContent = "Source: " + [...new Set(sources.map(s => s.section))].join(", ");
      log.appendChild(src);
    }
    log.scrollTop = log.scrollHeight;
    return div;
  }

  add("assistant", greeting);

  btn.addEventListener("click", () => { panel.classList.toggle("open"); if (panel.classList.contains("open")) input.focus(); });
  panel.querySelector(".aiw-head button").addEventListener("click", () => panel.classList.remove("open"));

  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    const message = input.value.trim();
    if (!message) return;
    input.value = "";
    add("user", message);
    send.disabled = true;
    const typing = add("assistant", "Typing...");
    try {
      const res = await fetch(apiBase + "/api/chat", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ message, history: history.slice(-8) })
      });
      typing.remove();
      if (!res.ok) {
        add("assistant", res.status === 429 ? "You're sending messages too fast. Please wait a moment." : "Sorry, something went wrong. Please try again.");
        return;
      }
      const data = await res.json();
      add("assistant", data.answer, data.sources);
      history.push({ role: "user", content: message }, { role: "assistant", content: data.answer });
    } catch {
      typing.remove();
      add("assistant", "I can't reach the server right now. Please try again.");
    } finally {
      send.disabled = false;
      input.focus();
    }
  });
})();
