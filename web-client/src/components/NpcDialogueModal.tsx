import { useState } from "react";
import { X, MessageSquare, ArrowRight } from "lucide-react";
import type { NpcDto } from "../api/types";

interface Props {
  npc: NpcDto;
  onClose: () => void;
  onQuickAction?: (screen: string) => void;
}

export function NpcDialogueModal({ npc, onClose, onQuickAction }: Props) {
  const [lineIndex, setLineIndex] = useState(0);
  const current = npc.lines[lineIndex] ?? npc.lines[0];
  const hasNext = npc.lines.length > 1;

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <div
        className="panel"
        style={{
          maxWidth: 460,
          width: "92vw",
          padding: 16,
          display: "flex",
          flexDirection: "column",
          gap: 12,
        }}
        onClick={(e) => e.stopPropagation()}
        role="dialog"
        aria-label={npc.name}
      >
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 10 }}>
          <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
            <img
              src={npc.spriteId.startsWith("PROP_") ? `/assets/sprites/props/${npc.spriteId}.png` : `/assets/sprites/npcs/${npc.spriteId}.png`}
              onError={(e) => {
                e.currentTarget.style.display = "none";
              }}
              alt={npc.name}
              style={{ width: 44, height: 44, objectFit: "contain", border: "1px solid var(--border-subtle)", borderRadius: "var(--radius-sm)", background: "var(--bg-canvas)" }}
            />
            <div>
              <h2 style={{ margin: 0, fontSize: 15, color: "var(--text-gold)" }}>{npc.name}</h2>
              <div className="muted" style={{ fontSize: 11 }}>
                {npc.title} · {npc.faction}
              </div>
            </div>
          </div>
          <button type="button" className="btn btn-icon" onClick={onClose} aria-label="Close">
            <X size={16} />
          </button>
        </div>

        {current ? (
          <div style={{ padding: "10px 12px", background: "var(--bg-canvas)", border: "1px solid var(--border-subtle)", borderRadius: "var(--radius-sm)", fontSize: 13, lineHeight: 1.5, color: "var(--text-primary)" }}>
            <div className="muted tabular" style={{ fontSize: 10, marginBottom: 4 }}>
              <MessageSquare size={11} style={{ verticalAlign: "middle", marginRight: 4 }} />
              {current.voiceCode} · {lineIndex + 1}/{npc.lines.length}
            </div>
            {current.text}
          </div>
        ) : (
          <div className="muted" style={{ fontSize: 12 }}>No dialogue entries available.</div>
        )}

        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8 }}>
          {hasNext ? (
            <button type="button" className="btn" onClick={() => setLineIndex((i) => (i + 1) % npc.lines.length)}>
              Next Line
            </button>
          ) : (
            <span />
          )}
          <div style={{ display: "flex", gap: 8 }}>
            {npc.quickActionScreen && onQuickAction && (
              <button
                type="button"
                className="btn btn-primary"
                onClick={() => {
                  onQuickAction(npc.quickActionScreen!);
                  onClose();
                }}
              >
                Open {npc.quickActionScreen}
                <ArrowRight size={14} />
              </button>
            )}
            <button type="button" className="btn" onClick={onClose}>
              Close
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
