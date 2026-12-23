import { Fragment, useState } from "react";
import { ChevronDown, ChevronRight, RefreshCw, Shield, UserX } from "lucide-react";
import { api } from "../../api/client";
import type { AdminUserSummaryDto } from "../../api/types";
import {
  AdminConfirmBar,
  AdminEmptyState,
  AdminErrorState,
  AdminLoadingSkeleton,
  formatDateTime,
  formatDuration,
  formatNumber,
} from "./adminShared";

interface Props {
  currentUserId: string;
  users: AdminUserSummaryDto[] | null;
  search: string;
  roleFilter: string;
  error: unknown;
  busy: boolean;
  onSearchChange: (val: string) => void;
  onRoleFilterChange: (val: string) => void;
  onReload: () => void;
  onRunAction: (fn: () => Promise<string | void>) => Promise<void>;
}

export function AdminUsersTab({
  currentUserId,
  users,
  search,
  roleFilter,
  error,
  busy,
  onSearchChange,
  onRoleFilterChange,
  onReload,
  onRunAction,
}: Props) {
  const [expandedIds, setExpandedIds] = useState<Record<string, boolean>>({});
  const [confirmKickId, setConfirmKickId] = useState<string | null>(null);
  const [kickReason, setKickReason] = useState("");

  if (error) return <AdminErrorState error={error} onRetry={onReload} />;
  if (users === null) return <AdminLoadingSkeleton rows={6} />;

  const confirmingUser = confirmKickId ? users.find((u) => u.userId === confirmKickId) ?? null : null;

  const toggleExpand = (userId: string) =>
    setExpandedIds((prev) => ({ ...prev, [userId]: !prev[userId] }));

  return (
    <section className="admin-panel" aria-label="Accounts and character rosters">
      <div className="admin-section-head">
        <h2>Accounts &amp; Character Rosters ({users.length})</h2>
        <div className="admin-toolbar">
          <input
            type="search"
            className="admin-search"
            value={search}
            onChange={(e) => onSearchChange(e.target.value)}
            placeholder="Search username, email, character..."
            aria-label="Search accounts"
          />
          <select
            value={roleFilter}
            onChange={(e) => onRoleFilterChange(e.target.value)}
            aria-label="Filter by role"
          >
            <option value="All">All Roles</option>
            <option value="Admin">Admin</option>
            <option value="Player">Player</option>
          </select>
          <button type="button" onClick={onReload} disabled={busy}>
            <RefreshCw size={16} aria-hidden="true" /> Reload
          </button>
        </div>
      </div>

      {confirmingUser && (
        <div className="admin-stack">
          <label>
            Kick reason (revokes refresh tokens &amp; drains active sessions)
            <input
              type="text"
              value={kickReason}
              onChange={(e) => setKickReason(e.target.value)}
              placeholder="Operator session reset"
            />
          </label>
          <AdminConfirmBar
            message={`Disconnect active sessions and revoke refresh tokens for "${confirmingUser.username}"?`}
            confirmLabel="Confirm Kick"
            busy={busy}
            onCancel={() => {
              setConfirmKickId(null);
              setKickReason("");
            }}
            onConfirm={() => {
              const targetId = confirmingUser.userId;
              const reason = kickReason;
              setConfirmKickId(null);
              setKickReason("");
              void onRunAction(async () => {
                const res = await api.kickAdminUser(targetId, reason);
                return res.message;
              });
            }}
          />
        </div>
      )}

      {users.length === 0 ? (
        <AdminEmptyState
          message={search || roleFilter !== "All" ? "No accounts match the current filter." : "No accounts registered."}
          ctaLabel={search || roleFilter !== "All" ? "Clear Filters" : "Reload"}
          onAction={() => {
            if (search || roleFilter !== "All") {
              onSearchChange("");
              onRoleFilterChange("All");
            } else {
              onReload();
            }
          }}
        />
      ) : (
        <div className="admin-table-wrap">
          <table>
            <thead>
              <tr>
                <th aria-label="Expand" />
                <th>Account</th>
                <th>Role</th>
                <th>Presence</th>
                <th>Characters</th>
                <th>Created</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {users.map((u) => {
                const isSelf = u.userId === currentUserId;
                const isExpanded = Boolean(expandedIds[u.userId]);
                const nextRole: "Player" | "Admin" = u.role === "Admin" ? "Player" : "Admin";
                return (
                  <Fragment key={u.userId}>
                    <tr>
                      <td>
                        <button
                          type="button"
                          className="admin-icon-btn"
                          aria-label={isExpanded ? `Collapse ${u.username} characters` : `Expand ${u.username} characters`}
                          aria-expanded={isExpanded}
                          onClick={() => toggleExpand(u.userId)}
                        >
                          {isExpanded ? <ChevronDown size={14} /> : <ChevronRight size={14} />}
                        </button>
                      </td>
                      <td>
                        <strong>{u.username}</strong>
                        <span className="admin-subline">{u.email}</span>
                      </td>
                      <td>
                        <span className={`admin-badge ${u.role === "Admin" ? "admin-badge-gold" : "admin-badge-muted"}`}>
                          {u.role}
                        </span>
                      </td>
                      <td>
                        <span className={`admin-badge ${u.isOnline ? "admin-badge-ok" : "admin-badge-muted"}`}>
                          {u.isOnline ? `Online (${u.activeInstances})` : "Offline"}
                        </span>
                      </td>
                      <td className="tabular">{formatNumber(u.characterCount)}</td>
                      <td className="tabular">{formatDateTime(u.createdAtUtc)}</td>
                      <td>
                        <div className="admin-row-actions">
                          <button
                            type="button"
                            disabled={busy || isSelf}
                            title={isSelf ? "Cannot change your own role" : `Set role to ${nextRole}`}
                            onClick={() =>
                              void onRunAction(async () => {
                                const res = await api.updateAdminUserRole(u.userId, nextRole);
                                return res.message;
                              })
                            }
                          >
                            <Shield size={14} aria-hidden="true" /> {u.role === "Admin" ? "Demote" : "Promote"}
                          </button>
                          <button
                            type="button"
                            className="admin-btn-danger"
                            disabled={busy || isSelf}
                            title={isSelf ? "Cannot kick your own session" : "Revoke tokens & drain active instances"}
                            onClick={() => setConfirmKickId(u.userId)}
                          >
                            <UserX size={14} aria-hidden="true" /> Kick
                          </button>
                        </div>
                      </td>
                    </tr>
                    {isExpanded && (
                      <tr className="admin-subrow">
                        <td colSpan={7}>
                          {u.characters.length === 0 ? (
                            <span className="admin-muted">No characters created on this account.</span>
                          ) : (
                            <table className="admin-nested-table">
                              <thead>
                                <tr>
                                  <th>Character</th>
                                  <th>Archetype</th>
                                  <th>Level</th>
                                  <th>Area</th>
                                  <th>Max Tier</th>
                                  <th>Spire</th>
                                  <th>Playtime</th>
                                  <th>Updated</th>
                                </tr>
                              </thead>
                              <tbody>
                                {u.characters.map((c) => (
                                  <tr key={c.characterId}>
                                    <td><strong>{c.name}</strong></td>
                                    <td>{c.archetype}</td>
                                    <td className="tabular">{c.level}</td>
                                    <td className="tabular">{c.currentAreaId}</td>
                                    <td className="tabular">T{c.highestEndgameTier}</td>
                                    <td className="tabular">F{c.highestSpireFloor}</td>
                                    <td className="tabular">{formatDuration(c.playtimeSeconds)}</td>
                                    <td className="tabular">{formatDateTime(c.updatedAtUtc)}</td>
                                  </tr>
                                ))}
                              </tbody>
                            </table>
                          )}
                        </td>
                      </tr>
                    )}
                  </Fragment>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
