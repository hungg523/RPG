import { useState } from "react";
import { Ban, Download, RefreshCw } from "lucide-react";
import { api } from "../../api/client";
import type {
  AdminMarketListingDto,
  EconomyAuditLogDto,
  EconomySummaryDto,
} from "../../api/types";
import { getCurrencyDisplayName } from "../../game/currencyDisplay";
import {
  AdminConfirmBar,
  AdminEmptyState,
  AdminErrorState,
  AdminLoadingSkeleton,
  formatDateTime,
  formatNumber,
} from "./adminShared";

type EconomySubView = "Audit" | "Listings";

interface Props {
  summary: EconomySummaryDto | null;
  audit: EconomyAuditLogDto[] | null;
  listings: AdminMarketListingDto[] | null;
  auditLimit: number;
  actionTypeFilter: string;
  auditSearch: string;
  listingStatus: string;
  error: unknown;
  listingsError: unknown;
  busy: boolean;
  onAuditLimitChange: (limit: number) => void;
  onActionTypeFilterChange: (val: string) => void;
  onAuditSearchChange: (val: string) => void;
  onListingStatusChange: (status: string) => void;
  onReloadAudit: () => void;
  onReloadListings: () => void;
  onRunAction: (fn: () => Promise<string | void>) => Promise<void>;
}

const ACTION_TYPES = [
  "All",
  "MarketList",
  "MarketBuy",
  "MarketCancel",
  "AdminCancelListing",
  "PayoutClaim",
  "Craft",
];

function exportAuditCsv(rows: EconomyAuditLogDto[]) {
  const esc = (v: unknown) => `"${String(v ?? "").replace(/"/g, '""')}"`;
  const headers = ["CreatedAtUtc", "ActionType", "ItemDisplayName", "OrbType", "OrbDelta", "ActorUserId", "ReferenceId"];
  const lines = [
    headers.join(","),
    ...rows.map((r) =>
      [r.createdAtUtc, r.actionType, r.itemDisplayName, r.orbType ?? "", r.orbDelta, r.actorUserId, r.referenceId ?? ""]
        .map(esc)
        .join(",")
    ),
  ];
  const blob = new Blob([lines.join("\n")], { type: "text/csv;charset=utf-8;" });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = `economy-audit-${new Date().toISOString().slice(0, 10)}.csv`;
  link.click();
  URL.revokeObjectURL(url);
}

export function AdminEconomyTab({
  summary,
  audit,
  listings,
  auditLimit,
  actionTypeFilter,
  auditSearch,
  listingStatus,
  error,
  listingsError,
  busy,
  onAuditLimitChange,
  onActionTypeFilterChange,
  onAuditSearchChange,
  onListingStatusChange,
  onReloadAudit,
  onReloadListings,
  onRunAction,
}: Props) {
  const [subView, setSubView] = useState<EconomySubView>("Audit");
  const [confirmCancelId, setConfirmCancelId] = useState<string | null>(null);

  const confirmingListing =
    confirmCancelId && listings ? listings.find((l) => l.id === confirmCancelId) ?? null : null;

  return (
    <section className="admin-panel" aria-label="Economy and marketplace moderation">
      <div className="admin-section-head">
        <h2>Flame Crystal Economy &amp; Market Moderation</h2>
      </div>

      {summary && (
        <div className="admin-grid">
          <article className="admin-card">
            <h3>Market Volume</h3>
            <dl>
              <dt>Active / Sold listings</dt>
              <dd className="tabular">
                {formatNumber(summary.activeListings)} / {formatNumber(summary.soldListings)}
              </dd>
              <dt>Pending payouts</dt>
              <dd className="tabular">{formatNumber(summary.pendingPayouts)}</dd>
              <dt>Total traded volume</dt>
              <dd className="tabular">{summary.totalVolumeFormatted}</dd>
            </dl>
          </article>
          <article className="admin-card">
            <h3>Burn Sink ({summary.burnFeePercent}%)</h3>
            <dl>
              <dt>Total burned</dt>
              <dd className="tabular">{summary.totalBurnedFormatted}</dd>
              <dt>Burned subunits</dt>
              <dd className="tabular">{formatNumber(summary.totalBurnedFlameDust)} Dust</dd>
              <dt>Currencies tracked</dt>
              <dd className="tabular">{formatNumber(summary.byCurrency.length)}</dd>
            </dl>
          </article>
        </div>
      )}

      {summary && summary.byCurrency.length > 0 && (
        <div className="admin-table-wrap admin-inline">
          <table>
            <thead>
              <tr>
                <th>Currency</th>
                <th>Listings</th>
                <th>Volume (Units)</th>
                <th>Burned (Units)</th>
                <th>Volume (Dust)</th>
                <th>Burned (Dust)</th>
              </tr>
            </thead>
            <tbody>
              {summary.byCurrency.map((c) => (
                <tr key={c.canonicalId}>
                  <td><strong>{c.displayName}</strong></td>
                  <td className="tabular">{formatNumber(c.listingCount)}</td>
                  <td className="tabular">{formatNumber(c.volumeUnits)}</td>
                  <td className="tabular">{formatNumber(c.burnedUnits)}</td>
                  <td className="tabular">{formatNumber(c.volumeFlameDust)}</td>
                  <td className="tabular">{formatNumber(c.burnedFlameDust)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <div className="admin-subnav-bar">
        <div className="admin-segmented" role="tablist" aria-label="Economy views">
          <button
            type="button"
            role="tab"
            aria-selected={subView === "Audit"}
            className={subView === "Audit" ? "active" : ""}
            onClick={() => setSubView("Audit")}
          >
            Audit Ledger ({audit?.length ?? 0})
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={subView === "Listings"}
            className={subView === "Listings" ? "active" : ""}
            onClick={() => setSubView("Listings")}
          >
            Market Listings ({listings?.length ?? 0})
          </button>
        </div>

        {subView === "Audit" ? (
          <div className="admin-toolbar">
            <input
              type="search"
              className="admin-search"
              value={auditSearch}
              onChange={(e) => onAuditSearchChange(e.target.value)}
              placeholder="Search item, action, ref..."
              aria-label="Search audit ledger"
            />
            <select
              value={actionTypeFilter}
              onChange={(e) => onActionTypeFilterChange(e.target.value)}
              aria-label="Filter by action type"
            >
              {ACTION_TYPES.map((a) => (
                <option key={a} value={a}>
                  Action: {a}
                </option>
              ))}
            </select>
            <select
              value={auditLimit}
              onChange={(e) => onAuditLimitChange(Number(e.target.value))}
              aria-label="Audit row limit"
            >
              {[50, 100, 250].map((n) => (
                <option key={n} value={n}>
                  Limit {n}
                </option>
              ))}
            </select>
            <button
              type="button"
              disabled={!audit || audit.length === 0}
              onClick={() => audit && exportAuditCsv(audit)}
            >
              <Download size={16} aria-hidden="true" /> Export CSV
            </button>
          </div>
        ) : (
          <div className="admin-toolbar">
            <select
              value={listingStatus}
              onChange={(e) => onListingStatusChange(e.target.value)}
              aria-label="Filter listing status"
            >
              {["Active", "Sold", "Cancelled", "All"].map((st) => (
                <option key={st} value={st}>
                  Status: {st}
                </option>
              ))}
            </select>
            <button type="button" onClick={onReloadListings} disabled={busy}>
              <RefreshCw size={16} aria-hidden="true" /> Reload
            </button>
          </div>
        )}
      </div>

      {subView === "Audit" && (
        error ? (
          <AdminErrorState error={error} onRetry={onReloadAudit} />
        ) : audit === null ? (
          <AdminLoadingSkeleton rows={5} />
        ) : audit.length === 0 ? (
          <AdminEmptyState
            message="No economy audit entries match the current criteria."
            ctaLabel="Reset Filters"
            onAction={() => {
              onActionTypeFilterChange("All");
              onAuditSearchChange("");
              onReloadAudit();
            }}
          />
        ) : (
          <div className="admin-table-wrap">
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
                    <td className="tabular">{formatDateTime(row.createdAtUtc)}</td>
                    <td><span className="admin-badge admin-badge-muted">{row.actionType}</span></td>
                    <td>{row.itemDisplayName || "—"}</td>
                    <td>{row.orbType ? getCurrencyDisplayName(row.orbType) : "—"}</td>
                    <td className="tabular">{row.orbDelta || "—"}</td>
                    <td className="tabular">{row.referenceId ?? "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )
      )}

      {subView === "Listings" && (
        <>
          {confirmingListing && (
            <AdminConfirmBar
              message={`Cancel active listing "${confirmingListing.displayName}" (${confirmingListing.sellerCharacterName}) and return the item to the seller's account stash?`}
              confirmLabel="Cancel & Return"
              busy={busy}
              onCancel={() => setConfirmCancelId(null)}
              onConfirm={() => {
                const targetId = confirmingListing.id;
                setConfirmCancelId(null);
                void onRunAction(async () => {
                  const res = await api.cancelAdminMarketListing(targetId);
                  return res.message;
                });
              }}
            />
          )}

          {listingsError ? (
            <AdminErrorState error={listingsError} onRetry={onReloadListings} />
          ) : listings === null ? (
            <AdminLoadingSkeleton rows={5} />
          ) : listings.length === 0 ? (
            <AdminEmptyState
              message={`No marketplace listings found with status "${listingStatus}".`}
              ctaLabel="Show All"
              onAction={() => onListingStatusChange("All")}
            />
          ) : (
            <div className="admin-table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Item</th>
                    <th>Seller</th>
                    <th>Price</th>
                    <th>Status</th>
                    <th>Listed</th>
                    <th>Action</th>
                  </tr>
                </thead>
                <tbody>
                  {listings.map((item) => (
                    <tr key={item.id}>
                      <td>
                        <strong>{item.displayName}</strong>
                        <span className="admin-subline tabular">
                          {item.rarity} · iLv.{item.itemLevel} · {item.slot}
                        </span>
                      </td>
                      <td>{item.sellerCharacterName}</td>
                      <td className="tabular">
                        {formatNumber(item.priceAmount)} {getCurrencyDisplayName(item.priceOrbType)}
                      </td>
                      <td>
                        <span
                          className={`admin-badge ${
                            item.status === "Active"
                              ? "admin-badge-ok"
                              : item.status === "Sold"
                                ? "admin-badge-gold"
                                : "admin-badge-muted"
                          }`}
                        >
                          {item.status}
                        </span>
                      </td>
                      <td className="tabular">{formatDateTime(item.createdAtUtc)}</td>
                      <td>
                        {item.status === "Active" ? (
                          <button
                            type="button"
                            className="admin-btn-danger"
                            disabled={busy}
                            onClick={() => setConfirmCancelId(item.id)}
                          >
                            <Ban size={14} aria-hidden="true" /> Cancel
                          </button>
                        ) : (
                          <span className="admin-muted">—</span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}
    </section>
  );
}
