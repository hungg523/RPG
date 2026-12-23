import { useRef, useState } from "react";
import { Megaphone, Plus, Sparkles } from "lucide-react";
import { api } from "../../api/client";
import type { LiveEventDto, LiveEventType } from "../../api/types";
import {
  AdminEmptyState,
  AdminErrorState,
  AdminLoadingSkeleton,
  formatDateTime,
} from "./adminShared";

const EVENT_TYPES: LiveEventType[] = [
  "BonusXp",
  "BonusComponentDrop",
  "SpireSurge",
  "BossInvasion",
  "Announcement",
];

interface EventPreset {
  label: string;
  code: string;
  title: string;
  description: string;
  eventType: LiveEventType;
  modifierValue: number;
}

const PRESETS: EventPreset[] = [
  {
    label: "+50% XP Surge",
    code: "EVT_XP_SURGE",
    title: "Ashen Harvest",
    description: "All monsters across the Reach grant +50% experience.",
    eventType: "BonusXp",
    modifierValue: 1.5,
  },
  {
    label: "2x Component Drop",
    code: "EVT_COMP_DROP",
    title: "Crucible Overflow",
    description: "Socketable component drops are doubled across dungeons and endgame maps.",
    eventType: "BonusComponentDrop",
    modifierValue: 2.0,
  },
  {
    label: "Spire Surge",
    code: "EVT_SPIRE_SURGE",
    title: "Shattered Spire Resonance",
    description: "Spire encounters grant heightened rewards and rare pack density.",
    eventType: "SpireSurge",
    modifierValue: 1.35,
  },
  {
    label: "Boss Invasion",
    code: "EVT_BOSS_INVASION",
    title: "Warden Siege",
    description: "Boss encounters intensify across endgame realms.",
    eventType: "BossInvasion",
    modifierValue: 1.25,
  },
];

interface Props {
  events: LiveEventDto[] | null;
  error: unknown;
  busy: boolean;
  onRetry: () => void;
  onRunAction: (fn: () => Promise<string | void>) => Promise<void>;
}

function getEventLifecycleStatus(ev: LiveEventDto): { label: string; cls: string } {
  if (!ev.isActive) return { label: "Inactive", cls: "admin-badge-muted" };
  const now = Date.now();
  if (ev.startsAtUtc && Date.parse(ev.startsAtUtc) > now) {
    return { label: "Scheduled", cls: "admin-badge-warn" };
  }
  if (ev.endsAtUtc && Date.parse(ev.endsAtUtc) < now) {
    return { label: "Expired", cls: "admin-badge-muted" };
  }
  return { label: "Live", cls: "admin-badge-ok" };
}

export function AdminEventsTab({ events, error, busy, onRetry, onRunAction }: Props) {
  const codeRef = useRef<HTMLInputElement>(null);
  const [code, setCode] = useState("");
  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [eventType, setEventType] = useState<LiveEventType>("BonusXp");
  const [modifierValue, setModifierValue] = useState("1.5");
  const [startsAt, setStartsAt] = useState("");
  const [endsAt, setEndsAt] = useState("");
  const [isActive, setIsActive] = useState(true);

  const [announceTitle, setAnnounceTitle] = useState("");
  const [announceMsg, setAnnounceMsg] = useState("");

  const applyPreset = (p: EventPreset) => {
    const suffix = new Date().toISOString().slice(5, 10).replace("-", "");
    setCode(`${p.code}_${suffix}`);
    setTitle(p.title);
    setDescription(p.description);
    setEventType(p.eventType);
    setModifierValue(String(p.modifierValue));
    setIsActive(true);
    codeRef.current?.focus();
  };

  const handleKeySubmit = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "Enter" && !e.shiftKey && !e.nativeEvent.isComposing && e.keyCode !== 229) {
      e.preventDefault();
      e.currentTarget.form?.requestSubmit();
    }
  };

  return (
    <section className="admin-panel" aria-label="Live operations and announcements">
      <div className="admin-section-head">
        <h2>Live Events &amp; Realm Broadcasts</h2>
      </div>

      <div className="admin-grid">
        <article className="admin-card">
          <h3>Create Live Event</h3>
          <div className="admin-preset-row">
            <span className="admin-meta-label">Quick Presets:</span>
            {PRESETS.map((p) => (
              <button type="button" key={p.code} className="admin-preset-btn" onClick={() => applyPreset(p)}>
                <Sparkles size={13} aria-hidden="true" /> {p.label}
              </button>
            ))}
          </div>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void onRunAction(async () => {
                await api.createLiveEvent({
                  code: code.trim(),
                  title: title.trim(),
                  description: description.trim(),
                  eventType,
                  modifierValue: Number(modifierValue) || 1,
                  startsAtUtc: startsAt ? new Date(startsAt).toISOString() : undefined,
                  endsAtUtc: endsAt ? new Date(endsAt).toISOString() : undefined,
                  isActive,
                });
                setCode("");
                setTitle("");
                setDescription("");
                setStartsAt("");
                setEndsAt("");
                return `Created live event "${title.trim()}".`;
              });
            }}
          >
            <div className="admin-form-row">
              <label>
                Code
                <input ref={codeRef} required value={code} onChange={(e) => setCode(e.target.value)} />
              </label>
              <label>
                Event type
                <select value={eventType} onChange={(e) => setEventType(e.target.value as LiveEventType)}>
                  {EVENT_TYPES.map((v) => (
                    <option key={v} value={v}>
                      {v}
                    </option>
                  ))}
                </select>
              </label>
            </div>
            <div className="admin-form-row">
              <label>
                Title
                <input required value={title} onChange={(e) => setTitle(e.target.value)} onKeyDown={handleKeySubmit} />
              </label>
              <label>
                Modifier value
                <input
                  type="number"
                  step="any"
                  value={modifierValue}
                  onChange={(e) => setModifierValue(e.target.value)}
                />
              </label>
            </div>
            <div className="admin-form-row">
              <label>
                Starts at (optional)
                <input type="datetime-local" value={startsAt} onChange={(e) => setStartsAt(e.target.value)} />
              </label>
              <label>
                Ends at (optional)
                <input type="datetime-local" value={endsAt} onChange={(e) => setEndsAt(e.target.value)} />
              </label>
            </div>
            <label>
              Description
              <textarea value={description} onChange={(e) => setDescription(e.target.value)} />
            </label>
            <label className="admin-check">
              <input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
              Activate immediately within schedule window
            </label>
            <button type="submit" className="admin-btn-primary" disabled={busy}>
              <Plus size={16} aria-hidden="true" /> Create Event
            </button>
          </form>
        </article>

        <article className="admin-card">
          <h3>Broadcast System Announcement</h3>
          <p className="admin-muted">
            Pushes an immediate SignalR banner to every connected player across all realm channels.
          </p>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void onRunAction(async () => {
                await api.announceSystem(announceTitle.trim(), announceMsg.trim());
                setAnnounceTitle("");
                setAnnounceMsg("");
                return "System announcement broadcast to all connected players.";
              });
            }}
          >
            <label>
              Headline
              <input
                required
                value={announceTitle}
                onChange={(e) => setAnnounceTitle(e.target.value)}
                onKeyDown={handleKeySubmit}
                placeholder="Realm Notice"
              />
            </label>
            <label>
              Message
              <textarea
                required
                value={announceMsg}
                onChange={(e) => setAnnounceMsg(e.target.value)}
                placeholder="Server maintenance begins in 10 minutes. Return to Hearthfall to secure your progress."
              />
            </label>
            <button type="submit" className="admin-btn-primary" disabled={busy}>
              <Megaphone size={16} aria-hidden="true" /> Send Broadcast
            </button>
          </form>
        </article>
      </div>

      <h3 className="admin-subhead">Event Ledger</h3>
      {error ? (
        <AdminErrorState error={error} onRetry={onRetry} />
      ) : events === null ? (
        <AdminLoadingSkeleton rows={4} />
      ) : events.length === 0 ? (
        <AdminEmptyState
          message="No live events configured."
          ctaLabel="Create Event"
          onAction={() => codeRef.current?.focus()}
        />
      ) : (
        <div className="admin-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Code</th>
                <th>Title</th>
                <th>Type</th>
                <th>Modifier</th>
                <th>Starts</th>
                <th>Ends</th>
                <th>Status</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {events.map((ev) => {
                const st = getEventLifecycleStatus(ev);
                return (
                  <tr key={ev.id}>
                    <td className="tabular">{ev.code}</td>
                    <td><strong>{ev.title}</strong></td>
                    <td>{ev.eventType}</td>
                    <td className="tabular">{ev.modifierValue}x</td>
                    <td className="tabular">{formatDateTime(ev.startsAtUtc)}</td>
                    <td className="tabular">{formatDateTime(ev.endsAtUtc)}</td>
                    <td>
                      <span className={`admin-badge ${st.cls}`}>{st.label}</span>
                    </td>
                    <td>
                      <button
                        type="button"
                        disabled={busy}
                        onClick={() =>
                          void onRunAction(async () => {
                            await api.toggleLiveEvent(ev.id, !ev.isActive);
                            return `${ev.isActive ? "Deactivated" : "Activated"} event ${ev.code}.`;
                          })
                        }
                      >
                        {ev.isActive ? "Deactivate" : "Activate"}
                      </button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
