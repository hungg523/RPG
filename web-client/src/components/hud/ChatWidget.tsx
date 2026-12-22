import { useEffect, useState } from "react";
import { MessageCircle, Send } from "lucide-react";
import type { ChannelChatMessageDto } from "../../api/types";
import { t, type UiLang } from "../../i18n/uiText";

interface Props {
  lang: UiLang;
  areaId: string;
  messages: ChannelChatMessageDto[];
  open: boolean;
  unreadCount: number;
  onToggle: () => void;
  onClose: () => void;
  onSend: (message: string, scope: "Channel" | "Area") => void;
}

export function ChatWidget({ lang, areaId, messages, open, unreadCount, onToggle, onClose, onSend }: Props) {
  const [scope, setScope] = useState<"Channel" | "Area">("Channel");
  const [text, setText] = useState("");

  useEffect(() => {
    if (!open) return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.isComposing || e.keyCode === 229) return;
      if (e.key === "Escape") onClose();
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [open, onClose]);

  return (
    <section className="chat-widget">
      <button type="button" className="btn btn-sm" onClick={onToggle}>
        <MessageCircle size={14} /> {open ? t(lang, "hideChat") : t(lang, "chat")}
        {!open && unreadCount > 0 && <span className="chat-unread-badge tabular">{unreadCount}</span>}
      </button>
      {open && (
        <div className="panel chat-panel">
          <div className="drawer-tabs">
            <button
              type="button"
              className={`btn ${scope === "Channel" ? "btn-primary" : ""}`}
              onClick={() => setScope("Channel")}
            >
              {t(lang, "channel")}
            </button>
            <button
              type="button"
              className={`btn ${scope === "Area" ? "btn-primary" : ""}`}
              onClick={() => setScope("Area")}
            >
              {t(lang, "area")}
            </button>
          </div>
          <div className="chat-messages">
            {messages
              .filter((m) => m.scope === "Channel" || m.areaId === areaId)
              .map((m) => (
                <p className="chat-message" key={m.id}>
                  <strong>{m.senderName}</strong>{" "}
                  <time className="tabular">
                    {new Date(m.sentAtUtc).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}
                  </time>
                  : {m.message}
                </p>
              ))}
          </div>
          <form
            className="chat-compose"
            onSubmit={(e) => {
              e.preventDefault();
              const msg = text.trim();
              if (msg) onSend(msg, scope);
              setText("");
            }}
          >
            <input
              className="input"
              value={text}
              onChange={(e) => setText(e.target.value)}
              aria-label="Chat message"
              onKeyDown={(e) => {
                if (e.nativeEvent.isComposing || e.keyCode === 229) return;
                if (e.key === "Escape") {
                  onClose();
                  return;
                }
                e.stopPropagation();
              }}
            />
            <button className="btn btn-primary" type="submit" aria-label={t(lang, "send")}>
              <Send size={14} />
            </button>
          </form>
        </div>
      )}
    </section>
  );
}
