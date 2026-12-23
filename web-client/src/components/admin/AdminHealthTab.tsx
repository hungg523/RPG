import { useState } from "react";
import { Database, Play, Power, ShieldAlert } from "lucide-react";
import { api } from "../../api/client";
import type { AuditSavesResult, DeepHealthDto, ServerStatusDto } from "../../api/types";
import {
  AdminConfirmBar,
  AdminErrorState,
  AdminLoadingSkeleton,
  formatBytes,
  formatDateTime,
  formatDuration,
  formatNumber,
} from "./adminShared";

export interface TickSample {
  ts: number;
  avgMs: number;
  maxMs: number;
}

interface Props {
  health: DeepHealthDto | null;
  serverStatus: ServerStatusDto | null;
  tickHistory: TickSample[];
  error: unknown;
  busy: boolean;
  onRetry: () => void;
  onRunAction: (fn: () => Promise<string | void>) => Promise<void>;
  onServerStatusChange: (status: ServerStatusDto) => void;
}

function TickSparkline({ samples }: { samples: TickSample[] }) {
  const width = 320;
  const height = 72;
  const budgetMs = 16.67;
  const peak = Math.max(budgetMs, ...samples.map((s) => s.maxMs), 2);
  const toX = (idx: number) =>
    samples.length <= 1 ? width : (idx / (samples.length - 1)) * (width - 8) + 4;
  const toY = (ms: number) => height - 6 - (Math.min(ms, peak) / peak) * (height - 14);

  const avgPoints = samples.map((s, i) => `${toX(i).toFixed(1)},${toY(s.avgMs).toFixed(1)}`).join(" ");
  const maxPoints = samples.map((s, i) => `${toX(i).toFixed(1)},${toY(s.maxMs).toFixed(1)}`).join(" ");
  const budgetY = toY(budgetMs);

  return (
    <div className="admin-sparkline-wrap">
      <div className="admin-sparkline-legend">
        <span>60Hz Tick Budget (16.67ms)</span>
        <span className="tabular">
          Peak: {peak.toFixed(2)} ms · Samples: {samples.length}
        </span>
      </div>
      <svg
        className="admin-sparkline"
        viewBox={`0 0 ${width} ${height}`}
        role="img"
        aria-label="Server tick latency sparkline"
      >
        <line
          x1={0}
          y1={budgetY}
          x2={width}
          y2={budgetY}
          className="admin-spark-budget"
          strokeDasharray="4 4"
        />
        {samples.length > 1 && (
          <>
            <polyline points={maxPoints} className="admin-spark-max" fill="none" />
            <polyline points={avgPoints} className="admin-spark-avg" fill="none" />
          </>
        )}
      </svg>
    </div>
  );
}

export function AdminHealthTab({
  health,
  serverStatus,
  tickHistory,
  error,
  busy,
  onRetry,
  onRunAction,
  onServerStatusChange,
}: Props) {
  const [maintenanceReason, setMaintenanceReason] = useState("");
  const [drainInstances, setDrainInstances] = useState(true);
  const [confirmStop, setConfirmStop] = useState(false);
  const [saveAudit, setSaveAudit] = useState<AuditSavesResult | null>(null);
  const [saveError, setSaveError] = useState<unknown>(null);
  const [auditing, setAuditing] = useState(false);

  if (error) return <AdminErrorState error={error} onRetry={onRetry} />;
  if (!health) return <AdminLoadingSkeleton rows={6} />;

  const rateLimited = health.hub.rateLimitedCalls ?? health.hub.rejectedRateLimit ?? 0;
  const invalidPayloads = health.hub.rejectedInvalidPayloads ?? health.hub.rejectedInvalidPayload ?? 0;
  const avgTick = health.instances.avgTickMs;
  const maxTick = health.instances.maxTickMs;
  const tickClass = maxTick >= 16 ? "admin-badge-danger" : maxTick >= 8 ? "admin-badge-warn" : "admin-badge-ok";

  const handleAuditSaves = async () => {
    setAuditing(true);
    setSaveError(null);
    try {
      setSaveAudit(await api.auditSaves());
    } catch (e) {
      setSaveError(e);
    } finally {
      setAuditing(false);
    }
  };

  return (
    <section className="admin-panel" aria-label="System overview">
      <div className="admin-section-head">
        <h2>System Overview &amp; Server Control</h2>
        <span className={`admin-badge tabular ${tickClass}`}>
          Tick {avgTick.toFixed(2)} / {maxTick.toFixed(2)} ms
        </span>
      </div>

      <div className="admin-grid">
        <article className="admin-card">
          <h3>Server Lifecycle</h3>
          {serverStatus ? (
            <>
              <dl>
                <dt>Admission</dt>
                <dd>
                  <span
                    className={`admin-badge ${serverStatus.isAcceptingPlayers ? "admin-badge-ok" : "admin-badge-danger"}`}
                  >
                    {serverStatus.status}
                  </span>
                </dd>
                <dt>Active instances</dt>
                <dd className="tabular">{formatNumber(serverStatus.activeInstances)}</dd>
                <dt>Last updated</dt>
                <dd className="tabular">{formatDateTime(serverStatus.updatedAtUtc)}</dd>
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
                <div className="admin-stack">
                  <label>
                    Maintenance reason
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
                    Save &amp; drain all active instances
                  </label>

                  {confirmStop ? (
                    <AdminConfirmBar
                      message={
                        drainInstances
                          ? `Stop accepting players and drain ${serverStatus.activeInstances} active instance(s)?`
                          : "Stop accepting new players (keep current instances running)?"
                      }
                      confirmLabel="Confirm Stop"
                      busy={busy}
                      onCancel={() => setConfirmStop(false)}
                      onConfirm={() => {
                        setConfirmStop(false);
                        void onRunAction(async () => {
                          const res = await api.stopServer(maintenanceReason, drainInstances);
                          onServerStatusChange(res.server);
                          setMaintenanceReason("");
                          return res.message;
                        });
                      }}
                    />
                  ) : (
                    <button
                      type="button"
                      className="admin-btn-danger"
                      disabled={busy}
                      onClick={() => setConfirmStop(true)}
                    >
                      <Power size={16} aria-hidden="true" /> Stop Server
                    </button>
                  )}
                </div>
              ) : (
                <button
                  type="button"
                  className="admin-btn-primary"
                  disabled={busy}
                  onClick={() =>
                    void onRunAction(async () => {
                      const res = await api.startServer();
                      onServerStatusChange(res.server);
                      return res.message;
                    })
                  }
                >
                  <Play size={16} aria-hidden="true" /> Start Server
                </button>
              )}
            </>
          ) : (
            <AdminLoadingSkeleton rows={2} />
          )}
        </article>

        <article className="admin-card">
          <h3>Runtime &amp; Simulation Telemetry</h3>
          <dl>
            <dt>Active instances</dt>
            <dd className="tabular">{formatNumber(health.instances.activeInstances)}</dd>
            <dt>Connected clients</dt>
            <dd className="tabular">{formatNumber(health.instances.totalConnectedClients)}</dd>
            <dt>Avg / Max tick</dt>
            <dd className="tabular">
              {avgTick.toFixed(2)} / {maxTick.toFixed(2)} ms
            </dd>
            <dt>Dropped broadcasts</dt>
            <dd className="tabular">{formatNumber(health.instances.totalDroppedBroadcasts)}</dd>
            <dt>Working set</dt>
            <dd className="tabular">{health.workingSetMb.toFixed(1)} MB</dd>
            <dt>Process uptime</dt>
            <dd className="tabular">{formatDuration(health.uptimeSeconds)}</dd>
          </dl>
          <TickSparkline samples={tickHistory} />
        </article>

        <article className="admin-card">
          <h3>Database &amp; Save Integrity</h3>
          <dl>
            <dt>Connection</dt>
            <dd>
              <span className={`admin-badge ${health.dbConnected ? "admin-badge-ok" : "admin-badge-danger"}`}>
                {health.dbConnected ? "Connected" : "Disconnected"}
              </span>
            </dd>
            <dt>Integrity check</dt>
            <dd className="tabular">{health.quickCheck || "N/A"}</dd>
            <dt>DB / WAL size</dt>
            <dd className="tabular">
              {formatBytes(health.databaseBytes)} / {formatBytes(health.walBytes)}
            </dd>
            <dt>Users / Characters</dt>
            <dd className="tabular">
              {formatNumber(health.users)} / {formatNumber(health.characters)}
            </dd>
            <dt>Active listings / Payouts</dt>
            <dd className="tabular">
              {formatNumber(health.activeMarketListings)} / {formatNumber(health.pendingPayouts)}
            </dd>
          </dl>

          <div className="admin-btn-row">
            <button
              type="button"
              disabled={busy}
              onClick={() =>
                void onRunAction(async () => {
                  await api.checkpointDb();
                  return "SQLite WAL checkpoint truncated cleanly.";
                })
              }
            >
              <Database size={16} aria-hidden="true" /> Checkpoint WAL
            </button>
            <button type="button" disabled={busy || auditing} onClick={() => void handleAuditSaves()}>
              <ShieldAlert size={16} aria-hidden="true" /> {auditing ? "Auditing..." : "Audit Saves"}
            </button>
          </div>

          {Boolean(saveError) && <AdminErrorState error={saveError} onRetry={() => void handleAuditSaves()} />}
          {saveAudit && (
            <div className="admin-inline">
              <div className="admin-inline-meta tabular">
                <strong>
                  {formatNumber(saveAudit.cleanCount)}/{formatNumber(saveAudit.totalScanned)} clean
                </strong>
                <span>
                  {formatNumber(saveAudit.hardErrorCount)} hard · {formatNumber(saveAudit.warningCount)} warn
                </span>
              </div>
              {saveAudit.issues.length > 0 ? (
                <div className="admin-table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>Character</th>
                        <th>Issues</th>
                      </tr>
                    </thead>
                    <tbody>
                      {saveAudit.issues.map((issue) => (
                        <tr key={issue.characterId}>
                          <td>{issue.characterName}</td>
                          <td className="tabular">
                            {issue.hardErrors}H / {issue.warnings}W: {issue.codes.join(", ")}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              ) : (
                <p className="admin-muted">All scanned character saves passed integrity invariants.</p>
              )}
            </div>
          )}
        </article>

        <article className="admin-card">
          <h3>Hub Guards &amp; Kernel Modules</h3>
          <dl>
            <dt>Active SignalR connections</dt>
            <dd className="tabular">{formatNumber(health.hub.activeConnections)}</dd>
            <dt>Rate-limited calls</dt>
            <dd className="tabular">{formatNumber(rateLimited)}</dd>
            <dt>Invalid payload rejects</dt>
            <dd className="tabular">{formatNumber(invalidPayloads)}</dd>
            <dt>Live events / Audit rows</dt>
            <dd className="tabular">
              {formatNumber(health.liveEvents)} / {formatNumber(health.economyAuditLogs)}
            </dd>
          </dl>
          <h4>Loaded Kernel Modules ({health.modules.length})</h4>
          {health.modules.length > 0 ? (
            <div className="admin-chip-list">
              {health.modules.map((mod) => (
                <span className="admin-chip" key={mod}>
                  {mod}
                </span>
              ))}
            </div>
          ) : (
            <p className="admin-muted">No modules loaded.</p>
          )}
        </article>
      </div>
    </section>
  );
}
