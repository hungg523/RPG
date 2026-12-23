import { useMemo, useState } from "react";
import { Check, Copy, RefreshCw } from "lucide-react";
import type { AdminCatalogOverviewDto } from "../../api/types";
import {
  AdminEmptyState,
  AdminErrorState,
  AdminLoadingSkeleton,
  formatNumber,
} from "./adminShared";

type SubView = "MonsterMods" | "RarePacks" | "MapModifiers" | "Affixes";

interface Props {
  overview: AdminCatalogOverviewDto | null;
  error: unknown;
  onRetry: () => void;
}

export function AdminCatalogTab({ overview, error, onRetry }: Props) {
  const [subView, setSubView] = useState<SubView>("MonsterMods");
  const [search, setSearch] = useState("");
  const [scopeFilter, setScopeFilter] = useState("All");
  const [showWarnings, setShowWarnings] = useState(false);
  const [copiedHash, setCopiedHash] = useState(false);

  const scopes = useMemo(() => {
    if (!overview) return ["All"];
    if (subView === "MonsterMods") {
      return ["All", ...Array.from(new Set(overview.monsterMods.map((m) => m.scope))).sort()];
    }
    if (subView === "MapModifiers") {
      return ["All", ...Array.from(new Set(overview.mapModifiers.map((m) => m.scope))).sort()];
    }
    if (subView === "Affixes") {
      return ["All", "Prefix", "Suffix"];
    }
    return ["All"];
  }, [overview, subView]);

  const filteredMods = useMemo(() => {
    if (!overview) return [];
    const q = search.trim().toLowerCase();
    return overview.monsterMods.filter((m) => {
      if (scopeFilter !== "All" && m.scope !== scopeFilter) return false;
      if (!q) return true;
      return (
        m.id.toLowerCase().includes(q) ||
        m.name.toLowerCase().includes(q) ||
        m.scope.toLowerCase().includes(q) ||
        m.modifierSummary.toLowerCase().includes(q) ||
        m.allowedTags.some((t) => t.toLowerCase().includes(q))
      );
    });
  }, [overview, search, scopeFilter]);

  const filteredPacks = useMemo(() => {
    if (!overview) return [];
    const q = search.trim().toLowerCase();
    if (!q) return overview.rarePacks;
    return overview.rarePacks.filter(
      (p) =>
        p.packId.toLowerCase().includes(q) ||
        p.name.toLowerCase().includes(q) ||
        p.counterplayHint.toLowerCase().includes(q) ||
        p.preferredScopes.some((s) => s.toLowerCase().includes(q))
    );
  }, [overview, search]);

  const filteredMapMods = useMemo(() => {
    if (!overview) return [];
    const q = search.trim().toLowerCase();
    return overview.mapModifiers.filter((m) => {
      if (scopeFilter !== "All" && m.scope !== scopeFilter) return false;
      if (!q) return true;
      return (
        m.id.toLowerCase().includes(q) ||
        m.name.toLowerCase().includes(q) ||
        m.modifierSummary.toLowerCase().includes(q)
      );
    });
  }, [overview, search, scopeFilter]);

  const filteredAffixes = useMemo(() => {
    const list = overview?.affixes ?? [];
    const q = search.trim().toLowerCase();
    return list.filter((a) => {
      if (scopeFilter !== "All" && a.slot !== scopeFilter) return false;
      if (!q) return true;
      return (
        a.id.toLowerCase().includes(q) ||
        a.name.toLowerCase().includes(q) ||
        a.statGroup.toLowerCase().includes(q) ||
        a.tierSummary.toLowerCase().includes(q) ||
        a.tags.some((t) => t.toLowerCase().includes(q))
      );
    });
  }, [overview, search, scopeFilter]);

  if (error) return <AdminErrorState error={error} onRetry={onRetry} />;
  if (!overview) return <AdminLoadingSkeleton rows={6} />;

  const copyHash = () => {
    if (!overview.contentHash) return;
    void navigator.clipboard?.writeText(overview.contentHash);
    setCopiedHash(true);
    window.setTimeout(() => setCopiedHash(false), 1600);
  };

  return (
    <section className="admin-panel" aria-label="Frozen catalog and modifier inspector">
      <div className="admin-section-head">
        <h2>Frozen Engine Catalog &amp; Mod Pools</h2>
        <div className="admin-toolbar">
          <span className={`admin-badge ${overview.isFrozen ? "admin-badge-ok" : "admin-badge-warn"}`}>
            {overview.isFrozen ? "Frozen Immutable" : "Mutable"}
          </span>
          <span className={`admin-badge ${overview.validationPassed ? "admin-badge-ok" : "admin-badge-danger"}`}>
            L1-L4: {overview.validationPassed ? "PASS" : `${overview.validationErrorCount} ERR`}
          </span>
          <button type="button" onClick={onRetry}>
            <RefreshCw size={16} aria-hidden="true" /> Reload
          </button>
        </div>
      </div>

      <div className="admin-meta-strip">
        <div className="admin-meta-item">
          <span className="admin-meta-label">Version</span>
          <strong className="tabular">
            v{overview.contentVersion} (Schema {overview.schemaVersion})
          </strong>
        </div>
        <div className="admin-meta-item">
          <span className="admin-meta-label">Content Hash (ETag)</span>
          <div className="admin-hash-row">
            <code className="tabular">{overview.contentHash}</code>
            <button type="button" className="admin-icon-btn" onClick={copyHash} aria-label="Copy content hash">
              {copiedHash ? <Check size={14} /> : <Copy size={14} />}
            </button>
          </div>
        </div>
        <div className="admin-meta-item">
          <span className="admin-meta-label">Data Source</span>
          <span className="tabular admin-truncate" title={overview.dataSource}>
            {overview.dataSource}
          </span>
        </div>
        <div className="admin-meta-item">
          <span className="admin-meta-label">Validator Warnings</span>
          <button
            type="button"
            className="admin-link-btn tabular"
            onClick={() => setShowWarnings((w) => !w)}
          >
            {formatNumber(overview.validationWarningCount)} warning(s) {showWarnings ? "▲" : "▼"}
          </button>
        </div>
      </div>

      {showWarnings && (
        <div className="admin-inline">
          {overview.validationWarnings.length === 0 ? (
            <p className="admin-muted">Zero validator warnings reported.</p>
          ) : (
            <ul className="admin-warning-list">
              {overview.validationWarnings.map((w, idx) => (
                <li key={idx}>{w}</li>
              ))}
            </ul>
          )}
        </div>
      )}

      <div className="admin-counts-strip tabular">
        <span>Monsters <strong>{overview.counts.monsters}</strong></span>
        <span>Monster Mods <strong>{overview.counts.monsterMods}</strong></span>
        <span>Rare Packs <strong>{overview.counts.rarePacks}</strong></span>
        <span>Map Mods <strong>{overview.counts.mapModifiers}</strong></span>
        <span>Item Affixes <strong>{overview.counts.affixes}</strong></span>
        <span>Base Items <strong>{overview.counts.baseItems}</strong></span>
        <span>Uniques <strong>{overview.counts.uniqueItems}</strong></span>
        <span>Skills <strong>{overview.counts.skills}</strong></span>
        <span>Maps <strong>{overview.counts.maps}</strong></span>
        <span>Quests <strong>{overview.counts.quests}</strong></span>
        <span>NPCs <strong>{overview.counts.npcs}</strong></span>
      </div>

      <div className="admin-subnav-bar">
        <div className="admin-segmented" role="tablist" aria-label="Catalog views">
          <button
            type="button"
            role="tab"
            aria-selected={subView === "MonsterMods"}
            className={subView === "MonsterMods" ? "active" : ""}
            onClick={() => {
              setSubView("MonsterMods");
              setScopeFilter("All");
            }}
          >
            Monster Mods ({overview.monsterMods.length})
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={subView === "RarePacks"}
            className={subView === "RarePacks" ? "active" : ""}
            onClick={() => {
              setSubView("RarePacks");
              setScopeFilter("All");
            }}
          >
            Rare Packs ({overview.rarePacks.length})
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={subView === "MapModifiers"}
            className={subView === "MapModifiers" ? "active" : ""}
            onClick={() => {
              setSubView("MapModifiers");
              setScopeFilter("All");
            }}
          >
            Map Modifiers ({overview.mapModifiers.length})
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={subView === "Affixes"}
            className={subView === "Affixes" ? "active" : ""}
            onClick={() => {
              setSubView("Affixes");
              setScopeFilter("All");
            }}
          >
            Item Affixes ({overview.affixes?.length ?? overview.counts.affixes})
          </button>
        </div>

        <div className="admin-toolbar">
          <input
            type="search"
            className="admin-search"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Filter ID, name, tag, effect..."
            aria-label="Filter catalog entries"
          />
          {scopes.length > 1 && (
            <select
              value={scopeFilter}
              onChange={(e) => setScopeFilter(e.target.value)}
              aria-label="Filter by scope"
            >
              {scopes.map((s) => (
                <option key={s} value={s}>
                  Scope: {s}
                </option>
              ))}
            </select>
          )}
        </div>
      </div>

      {subView === "MonsterMods" && (
        filteredMods.length === 0 ? (
          <AdminEmptyState
            message="No monster modifiers match the filter."
            ctaLabel="Clear Filter"
            onAction={() => {
              setSearch("");
              setScopeFilter("All");
            }}
          />
        ) : (
          <div className="admin-table-wrap">
            <table>
              <thead>
                <tr>
                  <th>ID</th>
                  <th>Name</th>
                  <th>Scope</th>
                  <th>Weight</th>
                  <th>Min Lv</th>
                  <th>Reward</th>
                  <th>Tags / Exclusions</th>
                  <th>Modifiers</th>
                </tr>
              </thead>
              <tbody>
                {filteredMods.map((mod) => (
                  <tr key={mod.id}>
                    <td className="tabular">{mod.id}</td>
                    <td><strong>{mod.name}</strong></td>
                    <td><span className="admin-badge admin-badge-muted">{mod.scope}</span></td>
                    <td className="tabular">{mod.weight}</td>
                    <td className="tabular">{mod.minAreaLevel}</td>
                    <td className="tabular">
                      <span className={mod.rewardBonusMultiplier >= 0.3 ? "admin-badge admin-badge-gold" : ""}>
                        +{Math.round(mod.rewardBonusMultiplier * 100)}%
                      </span>
                    </td>
                    <td>
                      {mod.allowedTags.length > 0 && (
                        <span className="admin-subline">Tags: {mod.allowedTags.join(", ")}</span>
                      )}
                      {mod.excludedModIds.length > 0 && (
                        <span className="admin-subline">Excl: {mod.excludedModIds.join(", ")}</span>
                      )}
                      {mod.allowedTags.length === 0 && mod.excludedModIds.length === 0 && "Global"}
                    </td>
                    <td className="tabular">{mod.modifierSummary || "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )
      )}

      {subView === "RarePacks" && (
        filteredPacks.length === 0 ? (
          <AdminEmptyState
            message="No rare affix packs match the filter."
            ctaLabel="Clear Filter"
            onAction={() => setSearch("")}
          />
        ) : (
          <div className="admin-table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Pack</th>
                  <th>Telegraph</th>
                  <th>EHP Cap</th>
                  <th>Preferred Scopes</th>
                  <th>Pack Aura</th>
                  <th>Counterplay Hint</th>
                </tr>
              </thead>
              <tbody>
                {filteredPacks.map((pack) => (
                  <tr key={pack.packId}>
                    <td>
                      <strong>{pack.name}</strong>
                      <span className="admin-subline tabular">{pack.packId}</span>
                    </td>
                    <td className="tabular">
                      <span
                        className="admin-swatch"
                        style={{ backgroundColor: pack.telegraphColorHex }}
                        aria-hidden="true"
                      />
                      {pack.telegraphColorHex}
                    </td>
                    <td className="tabular">{pack.maxEhpMultiplierCap.toFixed(1)}x</td>
                    <td>{pack.preferredScopes.join(", ")}</td>
                    <td className="tabular">{pack.auraSummary}</td>
                    <td>{pack.counterplayHint}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )
      )}

      {subView === "MapModifiers" && (
        filteredMapMods.length === 0 ? (
          <AdminEmptyState
            message="No map modifiers match the filter."
            ctaLabel="Clear Filter"
            onAction={() => {
              setSearch("");
              setScopeFilter("All");
            }}
          />
        ) : (
          <div className="admin-table-wrap">
            <table>
              <thead>
                <tr>
                  <th>ID</th>
                  <th>Name</th>
                  <th>Scope</th>
                  <th>Weight</th>
                  <th>Effect</th>
                </tr>
              </thead>
              <tbody>
                {filteredMapMods.map((mp) => (
                  <tr key={mp.id}>
                    <td className="tabular">{mp.id}</td>
                    <td><strong>{mp.name}</strong></td>
                    <td><span className="admin-badge admin-badge-muted">{mp.scope}</span></td>
                    <td className="tabular">{mp.weight}</td>
                    <td className="tabular">{mp.modifierSummary}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )
      )}

      {subView === "Affixes" && (
        filteredAffixes.length === 0 ? (
          <AdminEmptyState
            message="No item affixes match the filter."
            ctaLabel="Clear Filter"
            onAction={() => {
              setSearch("");
              setScopeFilter("All");
            }}
          />
        ) : (
          <div className="admin-table-wrap">
            <table>
              <thead>
                <tr>
                  <th>ID</th>
                  <th>Name</th>
                  <th>Slot / Scope</th>
                  <th>Stat Group</th>
                  <th>Weight</th>
                  <th>Tags</th>
                  <th>Tier Range</th>
                </tr>
              </thead>
              <tbody>
                {filteredAffixes.map((afx) => (
                  <tr key={afx.id}>
                    <td className="tabular">{afx.id}</td>
                    <td><strong>{afx.name}</strong></td>
                    <td>
                      <span className={`admin-badge ${afx.slot === "Prefix" ? "admin-badge-gold" : "admin-badge-muted"}`}>
                        {afx.slot}
                      </span>
                      <span className="admin-subline">{afx.scope}</span>
                    </td>
                    <td className="tabular">{afx.statGroup}</td>
                    <td className="tabular">{afx.weight}</td>
                    <td>{afx.tags.join(", ") || "Global"}</td>
                    <td className="tabular">{afx.tierSummary}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )
      )}
    </section>
  );
}
