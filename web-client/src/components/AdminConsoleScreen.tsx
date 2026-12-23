import { useCallback, useEffect, useState } from "react";
import {
  Activity,
  ArrowLeft,
  CalendarDays,
  CheckCircle2,
  Coins,
  Layers,
  RefreshCw,
  Server,
  Users,
} from "lucide-react";
import { api } from "../api/client";
import type {
  AdminCatalogOverviewDto,
  AdminInstanceDetailDto,
  AdminMarketListingDto,
  AdminUserSummaryDto,
  DeepHealthDto,
  EconomyAuditLogDto,
  EconomySummaryDto,
  LiveEventDto,
  ServerStatusDto,
  UserProfileDto,
} from "../api/types";
import { AdminCatalogTab } from "./admin/AdminCatalogTab";
import { AdminEconomyTab } from "./admin/AdminEconomyTab";
import { AdminEventsTab } from "./admin/AdminEventsTab";
import { AdminHealthTab, type TickSample } from "./admin/AdminHealthTab";
import { AdminInstancesTab } from "./admin/AdminInstancesTab";
import { AdminUsersTab } from "./admin/AdminUsersTab";
import { AdminErrorState } from "./admin/adminShared";
import "../styles/admin.css";

type AdminTab = "Overview" | "Instances" | "Players" | "Catalog" | "Events" | "Economy";

const POLL_OPTIONS = [
  { label: "Off", ms: 0 },
  { label: "5s", ms: 5000 },
  { label: "15s", ms: 15000 },
  { label: "30s", ms: 30000 },
] as const;

export function AdminConsoleScreen({ user, onBack }: { user: UserProfileDto; onBack: () => void }) {
  const [tab, setTab] = useState<AdminTab>("Overview");
  const [pollMs, setPollMs] = useState<number>(15000);
  const [lastRefreshedAt, setLastRefreshedAt] = useState<string>("—");

  const [health, setHealth] = useState<DeepHealthDto | null>(null);
  const [serverStatus, setServerStatus] = useState<ServerStatusDto | null>(null);
  const [tickHistory, setTickHistory] = useState<TickSample[]>([]);
  const [instances, setInstances] = useState<AdminInstanceDetailDto[] | null>(null);
  const [users, setUsers] = useState<AdminUserSummaryDto[] | null>(null);
  const [catalogOverview, setCatalogOverview] = useState<AdminCatalogOverviewDto | null>(null);
  const [events, setEvents] = useState<LiveEventDto[] | null>(null);
  const [audit, setAudit] = useState<EconomyAuditLogDto[] | null>(null);
  const [econSummary, setEconSummary] = useState<EconomySummaryDto | null>(null);
  const [listings, setListings] = useState<AdminMarketListingDto[] | null>(null);

  const [userSearch, setUserSearch] = useState("");
  const [userRoleFilter, setUserRoleFilter] = useState("All");
  const [auditLimit, setAuditLimit] = useState(100);
  const [auditActionType, setAuditActionType] = useState("All");
  const [auditSearch, setAuditSearch] = useState("");
  const [listingStatus, setListingStatus] = useState("Active");

  const [healthError, setHealthError] = useState<unknown>(null);
  const [instancesError, setInstancesError] = useState<unknown>(null);
  const [usersError, setUsersError] = useState<unknown>(null);
  const [catalogError, setCatalogError] = useState<unknown>(null);
  const [eventsError, setEventsError] = useState<unknown>(null);
  const [auditError, setAuditError] = useState<unknown>(null);
  const [listingsError, setListingsError] = useState<unknown>(null);

  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState<unknown>(null);
  const [actionNotice, setActionNotice] = useState<string | null>(null);

  const markRefreshed = () =>
    setLastRefreshedAt(new Date().toLocaleTimeString("en", { hour12: false }));

  const loadHealth = useCallback(async () => {
    try {
      setHealthError(null);
      const [h, s] = await Promise.all([api.getDeepHealth(), api.getAdminServerStatus()]);
      setHealth(h);
      setServerStatus(s);
      setTickHistory((prev) => [
        ...prev.slice(-29),
        { ts: Date.now(), avgMs: h.instances.avgTickMs, maxMs: h.instances.maxTickMs },
      ]);
      markRefreshed();
    } catch (e) {
      setHealthError(e);
    }
  }, []);

  const loadInstances = useCallback(async () => {
    try {
      setInstancesError(null);
      setInstances(await api.getAdminInstances());
      markRefreshed();
    } catch (e) {
      setInstancesError(e);
    }
  }, []);

  const loadUsers = useCallback(async () => {
    try {
      setUsersError(null);
      setUsers(await api.getAdminUsers({ search: userSearch, role: userRoleFilter, limit: 100 }));
      markRefreshed();
    } catch (e) {
      setUsersError(e);
    }
  }, [userSearch, userRoleFilter]);

  const loadCatalog = useCallback(async () => {
    try {
      setCatalogError(null);
      setCatalogOverview(await api.getAdminCatalogOverview());
      markRefreshed();
    } catch (e) {
      setCatalogError(e);
    }
  }, []);

  const loadEvents = useCallback(async () => {
    try {
      setEventsError(null);
      setEvents(await api.listAdminEvents(false));
      markRefreshed();
    } catch (e) {
      setEventsError(e);
    }
  }, []);

  const loadAudit = useCallback(async () => {
    try {
      setAuditError(null);
      const [rows, summary] = await Promise.all([
        api.getEconomyAudit(auditLimit, auditActionType, auditSearch),
        api.getEconomySummary(),
      ]);
      setAudit(rows);
      setEconSummary(summary);
      markRefreshed();
    } catch (e) {
      setAuditError(e);
    }
  }, [auditLimit, auditActionType, auditSearch]);

  const loadListings = useCallback(async () => {
    try {
      setListingsError(null);
      setListings(await api.getAdminMarketListings(listingStatus, 100));
      markRefreshed();
    } catch (e) {
      setListingsError(e);
    }
  }, [listingStatus]);

  const refreshActive = useCallback(() => {
    void loadHealth();
    if (tab === "Instances") void loadInstances();
    else if (tab === "Players") void loadUsers();
    else if (tab === "Catalog") void loadCatalog();
    else if (tab === "Events") void loadEvents();
    else if (tab === "Economy") {
      void loadAudit();
      void loadListings();
    }
  }, [tab, loadHealth, loadInstances, loadUsers, loadCatalog, loadEvents, loadAudit, loadListings]);

  useEffect(() => {
    void loadHealth();
  }, [loadHealth]);

  useEffect(() => {
    if (tab === "Instances") void loadInstances();
    else if (tab === "Players") void loadUsers();
    else if (tab === "Catalog" && !catalogOverview) void loadCatalog();
    else if (tab === "Events" && events === null) void loadEvents();
    else if (tab === "Economy") {
      void loadAudit();
      void loadListings();
    }
  }, [tab, catalogOverview, events, loadInstances, loadUsers, loadCatalog, loadEvents, loadAudit, loadListings]);

  useEffect(() => {
    if (pollMs <= 0) return;
    const id = window.setInterval(refreshActive, pollMs);
    return () => window.clearInterval(id);
  }, [pollMs, refreshActive]);

  const runAction = async (fn: () => Promise<string | void>) => {
    setBusy(true);
    setActionError(null);
    setActionNotice(null);
    try {
      const msg = await fn();
      if (msg) setActionNotice(msg);
      refreshActive();
    } catch (e) {
      setActionError(e);
    } finally {
      setBusy(false);
    }
  };

  const navItems: ReadonlyArray<readonly [AdminTab, typeof Activity, string?]> = [
    ["Overview", Activity],
    ["Instances", Server, health ? String(health.instances.activeInstances) : undefined],
    ["Players", Users, health ? String(health.users) : undefined],
    ["Catalog", Layers, catalogOverview ? String(catalogOverview.counts.monsterMods) : undefined],
    ["Events", CalendarDays, health ? String(health.liveEvents) : undefined],
    ["Economy", Coins, health ? String(health.activeMarketListings) : undefined],
  ];

  return (
    <main className="admin-console">
      <header className="admin-header">
        <button type="button" className="admin-back" onClick={onBack}>
          <ArrowLeft size={16} aria-hidden="true" /> Back
        </button>
        <div className="admin-header-title">
          <h1>Server Operations Console</h1>
          <span className="admin-user">
            {user.username} · {user.role}
          </span>
        </div>

        <div className="admin-header-controls">
          {serverStatus && (
            <span
              className={`admin-badge ${serverStatus.isAcceptingPlayers ? "admin-badge-ok" : "admin-badge-danger"}`}
            >
              {serverStatus.isAcceptingPlayers ? "ONLINE" : "MAINTENANCE"}
            </span>
          )}
          <span className="admin-clock tabular" title="Last refreshed">
            Updated {lastRefreshedAt}
          </span>
          <label className="admin-poll-select">
            Auto
            <select
              value={pollMs}
              onChange={(e) => setPollMs(Number(e.target.value))}
              aria-label="Auto refresh interval"
            >
              {POLL_OPTIONS.map((opt) => (
                <option key={opt.ms} value={opt.ms}>
                  {opt.label}
                </option>
              ))}
            </select>
          </label>
          <button type="button" onClick={refreshActive} disabled={busy}>
            <RefreshCw size={16} aria-hidden="true" /> Refresh
          </button>
        </div>
      </header>

      <nav className="admin-tabs" aria-label="Server management sections">
        {navItems.map(([name, Icon, count]) => (
          <button
            type="button"
            className={tab === name ? "active" : ""}
            key={name}
            onClick={() => setTab(name)}
          >
            <Icon size={16} aria-hidden="true" />
            <span>{name}</span>
            {count !== undefined && <span className="admin-tab-count tabular">{count}</span>}
          </button>
        ))}
      </nav>

      {Boolean(actionError) && (
        <AdminErrorState error={actionError} onRetry={() => setActionError(null)} />
      )}
      {actionNotice && (
        <div className="admin-notice" role="status">
          <CheckCircle2 size={16} aria-hidden="true" />
          <span>{actionNotice}</span>
          <button type="button" onClick={() => setActionNotice(null)}>
            Dismiss
          </button>
        </div>
      )}

      {tab === "Overview" && (
        <AdminHealthTab
          health={health}
          serverStatus={serverStatus}
          tickHistory={tickHistory}
          error={healthError}
          busy={busy}
          onRetry={() => void loadHealth()}
          onRunAction={runAction}
          onServerStatusChange={setServerStatus}
        />
      )}

      {tab === "Instances" && (
        <AdminInstancesTab
          instances={instances}
          error={instancesError}
          busy={busy}
          onRetry={() => void loadInstances()}
          onRunAction={runAction}
        />
      )}

      {tab === "Players" && (
        <AdminUsersTab
          currentUserId={user.id}
          users={users}
          search={userSearch}
          roleFilter={userRoleFilter}
          error={usersError}
          busy={busy}
          onSearchChange={setUserSearch}
          onRoleFilterChange={setUserRoleFilter}
          onReload={() => void loadUsers()}
          onRunAction={runAction}
        />
      )}

      {tab === "Catalog" && (
        <AdminCatalogTab
          overview={catalogOverview}
          error={catalogError}
          onRetry={() => void loadCatalog()}
        />
      )}

      {tab === "Events" && (
        <AdminEventsTab
          events={events}
          error={eventsError}
          busy={busy}
          onRetry={() => void loadEvents()}
          onRunAction={runAction}
        />
      )}

      {tab === "Economy" && (
        <AdminEconomyTab
          summary={econSummary}
          audit={audit}
          listings={listings}
          auditLimit={auditLimit}
          actionTypeFilter={auditActionType}
          auditSearch={auditSearch}
          listingStatus={listingStatus}
          error={auditError}
          listingsError={listingsError}
          busy={busy}
          onAuditLimitChange={setAuditLimit}
          onActionTypeFilterChange={setAuditActionType}
          onAuditSearchChange={setAuditSearch}
          onListingStatusChange={setListingStatus}
          onReloadAudit={() => void loadAudit()}
          onReloadListings={() => void loadListings()}
          onRunAction={runAction}
        />
      )}
    </main>
  );
}

export default AdminConsoleScreen;
