import { useMemo, useState } from "react";
import { RefreshCw, Save, Trash2 } from "lucide-react";
import { api } from "../../api/client";
import type { AdminInstanceDetailDto } from "../../api/types";
import {
  AdminConfirmBar,
  AdminEmptyState,
  AdminErrorState,
  AdminLoadingSkeleton,
  formatDateTime,
  formatNumber,
  shortGuid,
} from "./adminShared";

interface Props {
  instances: AdminInstanceDetailDto[] | null;
  error: unknown;
  busy: boolean;
  onRetry: () => void;
  onRunAction: (fn: () => Promise<string | void>) => Promise<void>;
}

export function AdminInstancesTab({ instances, error, busy, onRetry, onRunAction }: Props) {
  const [search, setSearch] = useState("");
  const [confirmDrainId, setConfirmDrainId] = useState<string | null>(null);
  const [drainReason, setDrainReason] = useState("");

  const filtered = useMemo(() => {
    if (!instances) return [];
    const q = search.trim().toLowerCase();
    if (!q) return instances;
    return instances.filter(
      (i) =>
        i.characterName.toLowerCase().includes(q) ||
        i.areaId.toLowerCase().includes(q) ||
        i.areaName.toLowerCase().includes(q) ||
        i.channelId.toLowerCase().includes(q) ||
        i.instanceId.toLowerCase().includes(q)
    );
  }, [instances, search]);

  if (error) return <AdminErrorState error={error} onRetry={onRetry} />;
  if (instances === null) return <AdminLoadingSkeleton rows={5} />;

  const confirmingInstance = confirmDrainId
    ? instances.find((i) => i.instanceId === confirmDrainId) ?? null
    : null;

  return (
    <section className="admin-panel" aria-label="Active world instances">
      <div className="admin-section-head">
        <h2>Live World Instances ({filtered.length})</h2>
        <div className="admin-toolbar">
          <input
            type="search"
            className="admin-search"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Filter character, area, channel..."
            aria-label="Filter active instances"
          />
          <button type="button" onClick={onRetry} disabled={busy}>
            <RefreshCw size={16} aria-hidden="true" /> Reload
          </button>
        </div>
      </div>

      {confirmingInstance && (
        <div className="admin-stack">
          <label>
            Drain reason (sent to player)
            <input
              type="text"
              value={drainReason}
              onChange={(e) => setDrainReason(e.target.value)}
              placeholder="Operator requested instance save & disconnect"
            />
          </label>
          <AdminConfirmBar
            message={`Save and drain instance ${shortGuid(confirmingInstance.instanceId)} (${confirmingInstance.characterName} in ${confirmingInstance.areaId})?`}
            confirmLabel="Confirm Drain"
            busy={busy}
            onCancel={() => {
              setConfirmDrainId(null);
              setDrainReason("");
            }}
            onConfirm={() => {
              const targetId = confirmingInstance.instanceId;
              const reason = drainReason;
              setConfirmDrainId(null);
              setDrainReason("");
              void onRunAction(async () => {
                const res = await api.drainAdminInstance(targetId, reason);
                return res.message;
              });
            }}
          />
        </div>
      )}

      {instances.length === 0 ? (
        <AdminEmptyState
          message="No active world instances are currently running."
          ctaLabel="Refresh"
          onAction={onRetry}
        />
      ) : filtered.length === 0 ? (
        <AdminEmptyState
          message="No active instances match the current filter."
          ctaLabel="Clear Filter"
          onAction={() => setSearch("")}
        />
      ) : (
        <div className="admin-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Instance</th>
                <th>Character</th>
                <th>Area</th>
                <th>Channel</th>
                <th>Clients</th>
                <th>Monsters</th>
                <th>Tick (Last / Max)</th>
                <th>State</th>
                <th>Last Activity</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {filtered.map((inst) => {
                const tickBadge =
                  inst.maxTickDurationMs >= 16
                    ? "admin-badge-danger"
                    : inst.maxTickDurationMs >= 8
                      ? "admin-badge-warn"
                      : "admin-badge-ok";
                return (
                  <tr key={inst.instanceId}>
                    <td className="tabular" title={inst.instanceId}>
                      {shortGuid(inst.instanceId)}
                    </td>
                    <td>
                      <strong>{inst.characterName}</strong>
                      <span className="admin-subline tabular">
                        Lv.{inst.playerLevel} · {inst.archetype}
                      </span>
                    </td>
                    <td>
                      {inst.areaName}
                      <span className="admin-subline tabular">{inst.areaId}</span>
                    </td>
                    <td className="tabular">{inst.channelId || "—"}</td>
                    <td className="tabular">{formatNumber(inst.connectedClients)}</td>
                    <td className="tabular">{formatNumber(inst.activeMonsters)}</td>
                    <td className="tabular">
                      <span className={`admin-badge ${tickBadge}`}>
                        {inst.lastTickDurationMs.toFixed(2)} / {inst.maxTickDurationMs.toFixed(2)} ms
                      </span>
                    </td>
                    <td>
                      <span className={`admin-badge ${inst.isDirty ? "admin-badge-warn" : "admin-badge-ok"}`}>
                        {inst.isDirty ? "Unsaved" : "Clean"}
                      </span>
                    </td>
                    <td className="tabular">{formatDateTime(inst.lastActivityUtc)}</td>
                    <td>
                      <div className="admin-row-actions">
                        <button
                          type="button"
                          disabled={busy}
                          onClick={() =>
                            void onRunAction(async () => {
                              const res = await api.saveAdminInstance(inst.instanceId);
                              return res.message;
                            })
                          }
                        >
                          <Save size={14} aria-hidden="true" /> Save
                        </button>
                        <button
                          type="button"
                          className="admin-btn-danger"
                          disabled={busy}
                          onClick={() => setConfirmDrainId(inst.instanceId)}
                        >
                          <Trash2 size={14} aria-hidden="true" /> Drain
                        </button>
                      </div>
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
