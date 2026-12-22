import { useEffect, useState } from "react";
import { X, MessageSquare, ArrowRight, CheckCircle2, Sparkles } from "lucide-react";
import { api, ApiError } from "../api/client";
import type { InventoryAndBuildSnapshot, NpcDto } from "../api/types";

interface Props {
  npc: NpcDto;
  instanceId?: string;
  build?: InventoryAndBuildSnapshot;
  onBuildUpdated?: (build: InventoryAndBuildSnapshot, toast: string) => void;
  onClose: () => void;
  onQuickAction?: (screen: string) => void;
}

export function NpcDialogueModal({ npc, instanceId, build, onBuildUpdated, onClose, onQuickAction }: Props) {
  const [lineIndex, setLineIndex] = useState(0);
  const [lines, setLines] = useState(() => npc.lines.filter((l) => !l.unlockCondition));
  const [busy, setBusy] = useState(false);
  const [questError, setQuestError] = useState<string | null>(null);
  const current = lines[lineIndex] ?? lines[0];
  const hasNext = lines.length > 1;

  useEffect(() => {
    setLineIndex(0);
    setLines(npc.lines.filter((l) => !l.unlockCondition));
    if (!instanceId) return;
    let cancelled = false;
    void api.talkToNpc(instanceId, npc.id)
      .then((res) => {
        if (cancelled) return;
        if (Array.isArray(res.lines)) setLines(res.lines);
        if (res.build && onBuildUpdated) onBuildUpdated(res.build, res.message);
      })
      .catch(() => {});
    return () => { cancelled = true; };
    // Trigger once per opened NPC dialogue
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [instanceId, npc.id]);

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.isComposing || e.keyCode === 229) return;
      if (e.key === "Escape") onClose();
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [onClose]);

  const npcQuests = (build?.quests ?? []).filter((q) =>
    (q.status === "Available" && q.giverNpcId === npc.id) ||
    (q.status === "ReadyToTurnIn" && q.turnInNpcId === npc.id));

  async function runQuest(fn: () => Promise<{ message: string; build: InventoryAndBuildSnapshot }>) {
    setBusy(true);
    setQuestError(null);
    try {
      const res = await fn();
      onBuildUpdated?.(res.build, res.message);
    } catch (err) {
      setQuestError(err instanceof ApiError ? err.message : "Quest action failed.");
    } finally {
      setBusy(false);
    }
  }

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
              {current.voiceCode} · {lineIndex + 1}/{lines.length}
            </div>
            {current.text}
          </div>
        ) : (
          <div className="muted" style={{ fontSize: 12 }}>No dialogue entries available.</div>
        )}

        {questError && <div className="error-banner" role="alert">{questError}</div>}

        {npcQuests.length > 0 && instanceId && (
          <div style={{ display: "flex", flexDirection: "column", gap: 6 }}>
            {npcQuests.map((q) => (
              <div key={q.id} style={{ padding: "8px 10px", background: "var(--bg-canvas)", border: "1px solid var(--border-subtle)", borderRadius: "var(--radius-sm)", display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8 }}>
                <div style={{ minWidth: 0 }}>
                  <div style={{ fontSize: 12, fontWeight: 600, color: "var(--text-gold)" }}>
                    {q.status === "ReadyToTurnIn" ? <CheckCircle2 size={12} style={{ verticalAlign: "middle", marginRight: 4 }} /> : <Sparkles size={12} style={{ verticalAlign: "middle", marginRight: 4 }} />}
                    {q.title}
                  </div>
                  <div className="muted tabular" style={{ fontSize: 10 }}>
                    +{q.rewardXp} XP{q.rewardFlameDust > 0 ? ` · ${q.rewardFlameDust} Dust` : ""}
                  </div>
                </div>
                {q.status === "ReadyToTurnIn" ? (
                  <button type="button" className="btn btn-primary" disabled={busy} onClick={() => void runQuest(() => api.turnInQuest(instanceId, q.id))}>
                    Complete
                  </button>
                ) : (
                  <button type="button" className="btn btn-primary" disabled={busy} onClick={() => void runQuest(() => api.acceptQuest(instanceId, q.id))}>
                    Accept
                  </button>
                )}
              </div>
            ))}
          </div>
        )}

        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8 }}>
          {hasNext ? (
            <button type="button" className="btn" onClick={() => setLineIndex((i) => (i + 1) % lines.length)}>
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
