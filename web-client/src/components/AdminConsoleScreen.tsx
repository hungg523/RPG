import { useCallback, useEffect, useState } from "react";
import { Activity, ArrowLeft, CalendarDays, Play, Power, RefreshCw, ScrollText } from "lucide-react";
import { ApiError, api } from "../api/client";
import type {
  AuditSavesResult,
  DeepHealthDto,
  EconomyAuditLogDto,
  EconomySummaryDto,
  LiveEventDto,
  LiveEventType,
  ServerStatusDto,
  UserProfileDto,
} from "../api/types";
import { getCurrencyDisplayName } from "../game/currencyDisplay";
import "../styles/admin.css";

type Tab = "Health" | "Events" | "Audit";
const eventTypes: LiveEventType[] = ["BonusXp", "BonusComponentDrop", "SpireSurge", "BossInvasion", "Announcement"];

const formatDate = (value: string | null | undefined) =>
  value ? new Date(value).toLocaleString("en", { dateStyle: "short", timeStyle: "short" }) : "—";

const formatNum = (value: number | undefined) => (value ?? 0).toLocaleString("en");

function ErrorState({ error, retry }: { error: unknown; retry: () => void }) {
  const message =
    error instanceof ApiError && error.status === 403
      ? "Admin role is required to access this data."
      : error instanceof Error
        ? error.message
        : "Request failed.";
  return (
    <div className="admin-state">
      <span>{message}</span>
      <button type="button" onClick={retry}>
        Retry
      </button>
    </div>
  );
}

function LoadingSkeleton() {
  return (
    <div className="admin-loading">
      {[0, 1, 2, 3].map((n) => (
        <div className="admin-skeleton" key={n} />
      ))}
    </div>
  );
}

export function AdminConsoleScreen({ user, onBack }: { user: UserProfileDto; onBack: () => void }) {
  const [tab, setTab] = useState<Tab>("Health");
  const [health, setHealth] = useState<DeepHealthDto | null>(null);
  const [serverStatus, setServerStatus] = useState<ServerStatusDto | null>(null);
  const [maintenanceReason, setMaintenanceReason] = useState("");
  const [drainInstances, setDrainInstances] = useState(true);
  const [serverActionNote, setServerActionNote] = useState<string | null>(null);
  const [events, setEvents] = useState<LiveEventDto[] | null>(null);
  const [audit, setAudit] = useState<EconomyAuditLogDto[] | null>(null);
  const [econSummary, setEconSummary] = useState<EconomySummaryDto | null>(null);

  const [healthError, setHealthError] = useState<unknown>(null);
  const [eventsError, setEventsError] = useState<unknown>(null);
  const [auditError, setAuditError] = useState<unknown>(null);

  const [busy, setBusy] = useState(false);
  const [limit, setLimit] = useState(100);
  const [saveAudit, setSaveAudit] = useState<AuditSavesResult | null>(null);
  const [saveError, setSaveError] = useState<unknown>(null);
  const [actionError, setActionError] = useState<unknown>(null);

  const loadHealth = useCallback(async () => {
    try {
      setHealthError(null);
      const [h, s] = await Promise.all([api.getDeepHealth(), api.getAdminServerStatus()]);
      setHealth(h);
      setServerStatus(s);
    } catch (e) {
      setHealthError(e);
    }
  }, []);

  const loadEvents = useCallback(async () => {
    try {
      setEventsError(null);
      setEvents(await api.listAdminEvents(false));
    } catch (e) {
      setEventsError(e);
    }
  }, []);

  const loadAudit = useCallback(async () => {
    try {
      setAuditError(null);
      const [rows, summary] = await Promise.all([api.getEconomyAudit(limit), api.getEconomySummary()]);
      setAudit(rows);
      setEconSummary(summary);
    } catch (e) {
      setAuditError(e);
    }
  }, [limit]);

  useEffect(() => {
    void loadHealth();
    void loadEvents();
    void loadAudit();
  }, [loadHealth, loadEvents, loadAudit]);

  const refresh = () => {
    void loadHealth();
    void loadEvents();
    void loadAudit();
  };

  const runAction = async (fn: () => Promise<unknown>) => {
    setBusy(true);
    setActionError(null);
    try {
      await fn();
      refresh();
    } catch (e) {
      setActionError(e);
    } finally {
      setBusy(false);
    }
  };

  const formSubmit =
    (fn: (data: FormData) => Promise<unknown>) => async (e: React.FormEvent<HTMLFormElement>) => {
      e.preventDefault();
      await runAction(() => fn(new FormData(e.currentTarget)));
    };

  const keySubmit = (e: React.KeyboardEvent<HTMLInputElement | HTMLTextAreaElement>) => {
    if (e.key === "Enter" && !e.shiftKey && !e.nativeEvent.isComposing && e.keyCode !== 229) {
      e.preventDefault();
      e.currentTarget.form?.requestSubmit();
    }
  };

  return (
    <main className="admin-console">
      <header className="admin-header">
        <button type="button" className="admin-back" onClick={onBack}>
          <ArrowLeft size={16} /> Back
        </button>
        <div>
          <h1>Admin Console</h1>
          <span className="admin-user">
            {user.username} · {user.role}
          </span>
        </div>
        <button type="button" onClick={refresh}>
          <RefreshCw size={16} /> Refresh
        </button>
      </header>

      <nav className="admin-tabs" aria-label="Admin sections">
        {(
          [
            ["Health", Activity],
            ["Events", CalendarDays],
            ["Audit", ScrollText],
          ] as const
        ).map(([name, Icon]) => (
          <button type="button" className={tab === name ? "active" : ""} key={name} onClick={() => setTab(name)}>
            <Icon size={16} />
            {name}
          </button>
        ))}
      </nav>

      {Boolean(actionError) && <ErrorState error={actionError} retry={() => setActionError(null)} />}

      {tab === "Health" && (
        <section className="admin-panel">
          <h2>System Health</h2>
          {healthError ? (
            <ErrorState error={healthError} retry={() => void loadHealth()} />
          ) : !health ? (
            <LoadingSkeleton />
          ) : (
            <div className="admin-grid">
              <article>
                <h3>Server Control</h3>
                {serverStatus ? (
                  <>
                    <dl>
                      <dt>Status</dt>
                      <dd>{serverStatus.status}</dd>
                      <dt>Active instances</dt>
                      <dd className="tabular">{formatNum(serverStatus.activeInstances)}</dd>
                      <dt>Last updated</dt>
                      <dd className="tabular">{formatDate(serverStatus.updatedAtUtc)}</dd>
                      <dt>Updated by</dt>
                      <dd>{serverStatus.updatedBy || "—"}</dd>
                      {serverStatus.reason && (
                        <>
                          <dt>Reason</dt>
                          <dd>{serverStatus.reason}</dd>
                        </>
                      )}
                    </dl>
                    {serverStatus.isAcceptingPlayers ? (
                      <form
                        onSubmit={(e) => {
                          e.preventDefault();
                          void runAction(async () => {
                            const res = await api.stopServer(maintenanceReason, drainInstances);
                            setServerStatus(res.server);
                            setServerActionNote(res.message);
                            setMaintenanceReason("");
                          });
                        }}
                      >
                        <label>
                          Maintenance reason (optional)
                          <input
                            type="text"
                            value={maintenanceReason}
                            onChange={(e) => setMaintenanceReason(e.target.value)}
                            placeholder="Patch deploy / Scheduled maintenance"
                          />
                        </label>
                        <label className="admin-check">
                          <input
                            type="checkbox"
                            checked={drainInstances}
                            onChange={(e) => setDrainInstances(e.target.checked)}
                          />
                          Save &amp; disconnect active instances
                        </label>
                        <button type="submit" disabled={busy}>
                          <Power size={16} /> Stop Server
                        </button>
                      </form>
                    ) : (
                      <button
                        type="button"
                        disabled={busy}
                        onClick={() =>
                          void runAction(async () => {
                            const res = await api.startServer();
                            setServerStatus(res.server);
                            setServerActionNote(res.message);
                          })
                        }
                      >
                        <Play size={16} /> Start Server
                      </button>
                    )}
                    {serverActionNote && <p className="admin-inline">{serverActionNote}</p>}
                  </>
                ) : (
                  <p>Loading server status...</p>
                )}
              </article>

              <article>
                <h3>Database</h3>
                <dl>
                  <dt>Status</dt>
                  <dd>{health.dbConnected ? "Connected" : "Disconnected"}</dd>
                  <dt>Quick check</dt>
                  <dd>{health.quickCheck}</dd>
                  <dt>Database size</dt>
                  <dd className="tabular">{formatNum(health.databaseBytes)} bytes</dd>
                  <dt>WAL size</dt>
                  <dd className="tabular">{formatNum(health.walBytes)} bytes</dd>
                </dl>
                <button type="button" disabled={busy} onClick={() => void runAction(() => api.checkpointDb())}>
                  Checkpoint DB
                </button>{" "}
                <button
                  type="button"
                  disabled={busy}
                  onClick={() =>
                    void (async () => {
                      try {
                        setSaveError(null);
                        setSaveAudit(await api.auditSaves());
                      } catch (e) {
                        setSaveError(e);
                      }
                    })()
                  }
                >
                  Audit Saves
                </button>
                {Boolean(saveError) && <ErrorState error={saveError} retry={() => setSaveError(null)} />}
                {saveAudit && (
                  <div className="admin-inline">
                    <strong className="tabular">
                      {formatNum(saveAudit.hardErrorCount)} hard / {formatNum(saveAudit.warningCount)} warn ·{" "}
                      {formatNum(saveAudit.cleanCount)}/{formatNum(saveAudit.totalScanned)} clean
                    </strong>
                    {saveAudit.issues.length ? (
                      <table>
                        <tbody>
                          {saveAudit.issues.map((issue) => (
                            <tr key={issue.characterId}>
                              <td>{issue.characterName}</td>
                              <td>
                                {issue.hardErrors}H / {issue.warnings}W: {issue.codes.join(", ")}
                              </td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    ) : (
                      <p>No save issues found.</p>
                    )}
                  </div>
                )}
              </article>

              <article>
                <h3>Runtime</h3>
                <dl>
                  <dt>Active instances</dt>
                  <dd className="tabular">{formatNum(health.instances.activeInstances)}</dd>
                  <dt>Connected clients</dt>
                  <dd className="tabular">{formatNum(health.instances.totalConnectedClients)}</dd>
                  <dt>Average / max tick</dt>
                  <dd className="tabular">
                    {formatNum(health.instances.avgTickMs)} / {formatNum(health.instances.maxTickMs)} ms
                  </dd>
                  <dt>Dropped broadcasts</dt>
                  <dd className="tabular">{formatNum(health.instances.totalDroppedBroadcasts)}</dd>
                  <dt>Working set</dt>
                  <dd className="tabular">{formatNum(health.workingSetMb)} MB</dd>
                  <dt>Uptime</dt>
                  <dd className="tabular">{formatNum(health.uptimeSeconds)} s</dd>
                </dl>
              </article>

              <article>
                <h3>Hub Guards</h3>
                <dl>
                  <dt>Active connections</dt>
                  <dd className="tabular">{formatNum(health.hub.activeConnections)}</dd>
                  <dt>Rate limit rejects</dt>
                  <dd className="tabular">{formatNum(health.hub.rejectedRateLimit)}</dd>
                  <dt>Invalid payload rejects</dt>
                  <dd className="tabular">{formatNum(health.hub.rejectedInvalidPayload)}</dd>
                </dl>
              </article>

              <article>
                <h3>Loaded Modules</h3>
                {health.modules.length ? (
                  <ul>
                    {health.modules.map((m) => (
                      <li key={m}>{m}</li>
                    ))}
                  </ul>
                ) : (
                  <p>No modules loaded.</p>
                )}
              </article>
            </div>
          )}
        </section>
      )}

      {tab === "Events" && (
        <section className="admin-panel">
          <h2>Live Events</h2>
          <div className="admin-grid">
            <article>
              <h3>Create Live Event</h3>
              <form
                onSubmit={formSubmit((d) =>
                  api.createLiveEvent({
                    code: String(d.get("code")),
                    title: String(d.get("title")),
                    description: String(d.get("description")),
                    eventType: String(d.get("eventType")) as LiveEventType,
                    modifierValue: Number(d.get("modifierValue")),
                    isActive: d.get("isActive") === "on",
                  })
                )}
              >
                <label>
                  Code
                  <input required name="code" />
                </label>
                <label>
                  Title
                  <input required name="title" onKeyDown={keySubmit} />
                </label>
                <label>
                  Description
                  <textarea name="description" />
                </label>
                <label>
                  Event type
                  <select name="eventType">
                    {eventTypes.map((v) => (
                      <option key={v}>{v}</option>
                    ))}
                  </select>
                </label>
                <label>
                  Modifier value
                  <input name="modifierValue" type="number" step="any" defaultValue="1" />
                </label>
                <label className="admin-check">
                  <input name="isActive" type="checkbox" defaultChecked /> Active
                </label>
                <button type="submit" disabled={busy}>
                  Create Event
                </button>
              </form>
            </article>

            <article>
              <h3>Broadcast Announcement</h3>
              <form
                onSubmit={formSubmit((d) => api.announceSystem(String(d.get("title")), String(d.get("message"))))}
              >
                <label>
                  Title
                  <input required name="title" onKeyDown={keySubmit} />
                </label>
                <label>
                  Message
                  <textarea required name="message" />
                </label>
                <button type="submit" disabled={busy}>
                  Broadcast
                </button>
              </form>
            </article>
          </div>

          <h3>Event Ledger</h3>
          {eventsError ? (
            <ErrorState error={eventsError} retry={() => void loadEvents()} />
          ) : events === null ? (
            <LoadingSkeleton />
          ) : events.length === 0 ? (
            <div className="admin-state">
              <span>No live events found.</span>
              <button
                type="button"
                onClick={() => document.querySelector<HTMLInputElement>('.admin-grid input[name="code"]')?.focus()}
              >
                Create Event
              </button>
            </div>
          ) : (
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
                  <th />
                </tr>
              </thead>
              <tbody>
                {events.map((ev) => (
                  <tr key={ev.id}>
                    <td>{ev.code}</td>
                    <td>{ev.title}</td>
                    <td>{ev.eventType}</td>
                    <td className="tabular">{ev.modifierValue}</td>
                    <td className="tabular">{formatDate(ev.startsAtUtc)}</td>
                    <td className="tabular">{formatDate(ev.endsAtUtc)}</td>
                    <td>{ev.isActive ? "Active" : "Inactive"}</td>
                    <td>
                      <button
                        type="button"
                        disabled={busy}
                        onClick={() => void runAction(() => api.toggleLiveEvent(ev.id, !ev.isActive))}
                      >
                        {ev.isActive ? "Deactivate" : "Activate"}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>
      )}

      {tab === "Audit" && (
        <section className="admin-panel">
          <div className="admin-title-row">
            <h2>Flame Crystal Economy & Audit</h2>
            <label>
              Limit{" "}
              <select value={limit} onChange={(e) => setLimit(Number(e.target.value))}>
                {[50, 100, 250].map((n) => (
                  <option key={n}>{n}</option>
                ))}
              </select>
            </label>
          </div>
          {econSummary && (
            <div className="admin-grid">
              <article>
                <h3>Market Volume</h3>
                <dl>
                  <dt>Active / Sold</dt>
                  <dd className="tabular">
                    {formatNum(econSummary.activeListings)} / {formatNum(econSummary.soldListings)}
                  </dd>
                  <dt>Pending payouts</dt>
                  <dd className="tabular">{formatNum(econSummary.pendingPayouts)}</dd>
                  <dt>Total volume</dt>
                  <dd className="tabular">{econSummary.totalVolumeFormatted}</dd>
                </dl>
              </article>
              <article>
                <h3>Burn Sink ({econSummary.burnFeePercent}%)</h3>
                <dl>
                  <dt>Total burned</dt>
                  <dd className="tabular">{econSummary.totalBurnedFormatted}</dd>
                  <dt>Burned subunits</dt>
                  <dd className="tabular">{formatNum(econSummary.totalBurnedFlameDust)} Dust</dd>
                  <dt>Currencies tracked</dt>
                  <dd className="tabular">{formatNum(econSummary.byCurrency.length)}</dd>
                </dl>
              </article>
            </div>
          )}
          {auditError ? (
            <ErrorState error={auditError} retry={() => void loadAudit()} />
          ) : audit === null ? (
            <LoadingSkeleton />
          ) : audit.length === 0 ? (
            <div className="admin-state">
              <span>No economy audit entries found.</span>
              <button type="button" onClick={() => void loadAudit()}>
                Refresh
              </button>
            </div>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>Created</th>
                  <th>Action</th>
                  <th>Item</th>
                  <th>Currency</th>
                  <th>Delta</th>
                  <th>Ref</th>
                </tr>
              </thead>
              <tbody>
                {audit.map((row) => (
                  <tr key={row.id}>
                    <td className="tabular">{formatDate(row.createdAtUtc)}</td>
                    <td>{row.actionType}</td>
                    <td>{row.itemDisplayName || "—"}</td>
                    <td>{row.orbType ? getCurrencyDisplayName(row.orbType) : "—"}</td>
                    <td className="tabular">{row.orbDelta || "—"}</td>
                    <td className="tabular">{row.referenceId ?? "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>
      )}
    </main>
  );
}

export default AdminConsoleScreen;
