import { useMemo, useState } from "react";
import { LayoutGrid, List, Sparkles, Wrench, X } from "lucide-react";
import { api, ApiError } from "../api/client";
import type { CatalogResponse, InventoryAndBuildSnapshot, ItemSummaryDto } from "../api/types";
import { getImageUrlForAsset } from "../game/assetLoader";
import { getCurrencyDisplayName, getCurrencyIconId, isCraftingCurrency } from "../game/currencyDisplay";
import { t, type UiLang } from "../i18n/uiText";
import { ContextMenu, type ContextMenuState } from "./ContextMenu";

interface Props {
  instanceId: string;
  build: InventoryAndBuildSnapshot;
  catalog: CatalogResponse | null;
  lang?: UiLang;
  onBuildUpdated: (build: InventoryAndBuildSnapshot, toast: string) => void;
  onClose: () => void;
}

const SLOTS = [
  "MainHand",
  "OffHand",
  "Helm",
  "Chest",
  "Gloves",
  "Boots",
  "Amulet",
  "RingLeft",
  "RingRight",
  "Quiver",
] as const;

const RARITY_FILTERS = ["All", "Unique", "Rare", "Magic", "Common"] as const;

type RarityFilter = (typeof RARITY_FILTERS)[number];
type SelectedKey = { id: string; equippedSlot?: string } | null;

function itemIcon(item: ItemSummaryDto): string {
  return item.uniqueId
    ? getImageUrlForAsset("unique", item.uniqueId)
    : getImageUrlForAsset("item", item.baseItemId);
}

export function InventoryDrawer({
  instanceId,
  build,
  catalog,
  lang = "en",
  onBuildUpdated,
  onClose,
}: Props) {
  const [selectedKey, setSelectedKey] = useState<SelectedKey>(null);
  const [rarityFilter, setRarityFilter] = useState<RarityFilter>("All");
  const [slotFilter, setSlotFilter] = useState<string>("All");
  const [searchTerm, setSearchTerm] = useState("");
  const [viewMode, setViewMode] = useState<"grid" | "list">("grid");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [ctxMenu, setCtxMenu] = useState<ContextMenuState | null>(null);

  const equippedCount = useMemo(
    () => SLOTS.reduce((acc, slot) => (build.equipment[slot] ? acc + 1 : acc), 0),
    [build.equipment],
  );

  const selectedItem = useMemo<ItemSummaryDto | null>(() => {
    if (!selectedKey) return null;
    if (selectedKey.equippedSlot) {
      const eq = build.equipment[selectedKey.equippedSlot];
      if (eq && eq.instanceId === selectedKey.id) return eq;
    }
    const bagMatch = build.bagItems.find((i) => i.instanceId === selectedKey.id);
    if (bagMatch) return bagMatch;
    const overflowMatch = build.overflowItems.find((i) => i.instanceId === selectedKey.id);
    if (overflowMatch) return overflowMatch;
    for (const slot of SLOTS) {
      const eq = build.equipment[slot];
      if (eq && eq.instanceId === selectedKey.id) return eq;
    }
    return null;
  }, [build.bagItems, build.equipment, build.overflowItems, selectedKey]);

  const resolvedEquippedSlot = useMemo<string | undefined>(() => {
    if (!selectedItem) return undefined;
    if (selectedKey?.equippedSlot && build.equipment[selectedKey.equippedSlot]?.instanceId === selectedItem.instanceId) {
      return selectedKey.equippedSlot;
    }
    return SLOTS.find((slot) => build.equipment[slot]?.instanceId === selectedItem.instanceId);
  }, [build.equipment, selectedItem, selectedKey]);

  const visibleBagItems = useMemo(() => {
    const query = searchTerm.trim().toLowerCase();
    return build.bagItems.filter((item) => {
      if (rarityFilter !== "All" && item.rarity !== rarityFilter) return false;
      if (slotFilter !== "All" && item.slot !== slotFilter) return false;
      if (query) {
        const hay = `${item.displayName} ${item.slot} ${item.itemClass}`.toLowerCase();
        if (!hay.includes(query)) return false;
      }
      return true;
    });
  }, [build.bagItems, rarityFilter, slotFilter, searchTerm]);

  const matchingComponents = useMemo(() => {
    if (!catalog || !selectedItem) return [];
    return catalog.components.filter((c) => c.applicableSlots.includes(selectedItem.slot));
  }, [catalog, selectedItem]);

  async function runAction(
    fn: () => Promise<{ message: string; build: InventoryAndBuildSnapshot }>,
    clearSelection = false,
  ) {
    setBusy(true);
    setError(null);
    try {
      const res = await fn();
      onBuildUpdated(res.build, res.message);
      if (clearSelection) setSelectedKey(null);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Action failed.");
    } finally {
      setBusy(false);
    }
  }

  function openItemContextMenu(
    e: React.MouseEvent,
    item: ItemSummaryDto,
    equippedSlot?: (typeof SLOTS)[number],
  ) {
    e.preventDefault();
    const tooHighLevel = item.requiredLevel > build.level;
    const entries: ContextMenuState["entries"] = [
      equippedSlot
        ? {
            kind: "action",
            id: "unequip",
            label: t(lang, "unequip"),
            disabled: busy,
            onSelect: () => void runAction(() => api.unequipSlot(instanceId, equippedSlot), true),
          }
        : {
            kind: "action",
            id: "equip",
            label: t(lang, "equip"),
            disabled: busy || tooHighLevel,
            onSelect: () => void runAction(() => api.equipItem(instanceId, item.instanceId), true),
          },
      {
        kind: "action",
        id: "inspect",
        label: t(lang, "ctxInspect"),
        icon: <Sparkles size={13} />,
        onSelect: () => setSelectedKey({ id: item.instanceId, equippedSlot }),
      },
    ];
    const availOrbs = Object.entries(build.currencyStash).filter(([, c]) => c > 0);
    if (availOrbs.length > 0 && item.rarity !== "Unique") {
      entries.push({ kind: "separator", id: "sep-orb" });
      for (const [orb, count] of availOrbs.slice(0, 3)) {
        entries.push({
          kind: "action",
          id: `orb-${orb}`,
          label: `${t(lang, "ctxQuickCraft")}: ${getCurrencyDisplayName(orb)}`,
          shortcut: `×${count}`,
          disabled: busy,
          onSelect: () => {
            setSelectedKey({ id: item.instanceId, equippedSlot });
            void runAction(() => api.craftOrb(instanceId, item.instanceId, orb), false);
          },
        });
      }
    }
    setCtxMenu({ x: e.clientX, y: e.clientY, title: item.displayName, entries });
  }

  function renderPaperdollSlot(slot: (typeof SLOTS)[number]) {
    const item = build.equipment[slot];
    if (!item) {
      return (
        <div key={slot} className="paperdoll-slot empty" title={`${slot} · ${t(lang, "emptySlot")}`}>
          <div style={{ minWidth: 0 }}>
            <div className="muted" style={{ fontSize: 10 }}>{slot}</div>
            <div style={{ fontSize: 11 }}>{t(lang, "emptySlot")}</div>
          </div>
        </div>
      );
    }
    const isSelected = selectedKey?.id === item.instanceId;
    return (
      <button
        key={slot}
        type="button"
        className={`paperdoll-slot rarity-border-${item.rarity} ${isSelected ? "selected" : ""}`}
        title={`${item.displayName} (${slot} · ilvl ${item.itemLevel})`}
        onClick={() => setSelectedKey({ id: item.instanceId, equippedSlot: slot })}
        onContextMenu={(e) => openItemContextMenu(e, item, slot)}
        onDoubleClick={() => {
          if (!busy) {
            void runAction(() => api.unequipSlot(instanceId, slot), true);
          }
        }}
      >
        <img
          className="item-icon"
          src={itemIcon(item)}
          alt=""
          style={{ width: 26, height: 26, flexShrink: 0 }}
        />
        <div style={{ minWidth: 0, flex: 1 }}>
          <div className="muted" style={{ fontSize: 9 }}>{slot}</div>
          <div
            className={`rarity-${item.rarity}`}
            style={{
              fontSize: 11,
              fontWeight: 600,
              overflow: "hidden",
              textOverflow: "ellipsis",
              whiteSpace: "nowrap",
            }}
          >
            {item.displayName}
          </div>
        </div>
      </button>
    );
  }

  function renderGridTile(item: ItemSummaryDto) {
    const isSelected = selectedKey?.id === item.instanceId;
    const tooHighLevel = item.requiredLevel > build.level;
    return (
      <button
        key={item.instanceId}
        type="button"
        className={`satchel-tile rarity-border-${item.rarity} ${isSelected ? "selected" : ""}`}
        title={`${item.displayName} (${item.slot} · ilvl ${item.itemLevel} · ${t(lang, "reqLevel")}${item.requiredLevel})`}
        onClick={() => setSelectedKey({ id: item.instanceId })}
        onContextMenu={(e) => openItemContextMenu(e, item)}
        onDoubleClick={() => {
          if (!busy && !tooHighLevel) {
            void runAction(() => api.equipItem(instanceId, item.instanceId), true);
          }
        }}
      >
        {tooHighLevel && (
          <span className="satchel-tile-req tabular">!{item.requiredLevel}</span>
        )}
        <span className="satchel-tile-ilvl tabular">{item.itemLevel}</span>
        <img
          src={itemIcon(item)}
          alt=""
          style={{ width: 30, height: 30, objectFit: "contain" }}
        />
        <span className={`satchel-tile-name rarity-${item.rarity}`}>{item.displayName}</span>
      </button>
    );
  }

  const reqTooHigh = selectedItem ? selectedItem.requiredLevel > build.level : false;

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <div className="drawer-panel inv-drawer-panel" onClick={(e) => e.stopPropagation()}>
        <div className="drawer-header">
          <div style={{ display: "flex", alignItems: "center", gap: 8, minWidth: 0 }}>
            <h2>{t(lang, "bag")} &amp; Crafting</h2>
            <span className="badge tabular">{t(lang, "equippedGear")} {equippedCount}/10</span>
            <span className="badge tabular">{t(lang, "satchel")} {build.bagItems.length}</span>
          </div>
          <button
            type="button"
            className="btn btn-icon"
            onClick={onClose}
            aria-label={t(lang, "close")}
          >
            <X size={16} />
          </button>
        </div>

        <div className="drawer-body" style={{ display: "flex", flexDirection: "column", gap: 10 }}>
          {error && <div className="error-banner" role="alert">{error}</div>}

          <div className="inv-orb-bar" aria-label={t(lang, "currencyOrbs")}>
            {Object.entries(build.currencyStash).map(([orb, count]) => (
              <div key={orb} className="inv-orb-cell" title={`${getCurrencyDisplayName(orb)}: ${count}`}>
                <div style={{ display: "flex", alignItems: "center", gap: 4, minWidth: 0 }}>
                  <img
                    src={getImageUrlForAsset("currency", getCurrencyIconId(orb))}
                    alt=""
                    style={{ width: 16, height: 16, objectFit: "contain", flexShrink: 0 }}
                  />
                  <span>{getCurrencyDisplayName(orb)}</span>
                </div>
                <strong className="tabular">{count}</strong>
              </div>
            ))}
          </div>

          <div className="inv-workspace">
            <div className="inv-left">
              <div className="paperdoll-grid" aria-label={t(lang, "equippedGear")}>
                {renderPaperdollSlot("Helm")}
                {renderPaperdollSlot("Amulet")}
                {renderPaperdollSlot("Quiver")}

                {renderPaperdollSlot("MainHand")}
                <div className="paperdoll-hero-cell">
                  <img
                    src={getImageUrlForAsset("combatant", `HERO_${build.archetype.toUpperCase()}`)}
                    alt={build.archetype}
                    style={{ width: 42, height: 42, objectFit: "contain" }}
                  />
                  <span className="badge tabular">Lv.{build.level}</span>
                </div>
                {renderPaperdollSlot("OffHand")}

                {renderPaperdollSlot("Gloves")}
                {renderPaperdollSlot("Chest")}
                {renderPaperdollSlot("Boots")}

                {renderPaperdollSlot("RingLeft")}
                <div className="stat-cell" style={{ display: "flex", flexDirection: "column", justifyContent: "center", gap: 2 }}>
                  <div style={{ display: "flex", justifyContent: "space-between", fontSize: 10 }}>
                    <span className="muted">Armour</span>
                    <strong className="tabular">{build.derivedStats.armour}</strong>
                  </div>
                  <div style={{ display: "flex", justifyContent: "space-between", fontSize: 10 }}>
                    <span className="muted">HP</span>
                    <strong className="tabular">{build.derivedStats.maxHealth.toFixed(0)}</strong>
                  </div>
                </div>
                {renderPaperdollSlot("RingRight")}
              </div>

              <div className="satchel-controls">
                <input
                  type="text"
                  className="input"
                  style={{ flex: 1, minWidth: 130, padding: "4px 8px" }}
                  aria-label={t(lang, "searchItems")}
                  placeholder={t(lang, "searchItems")}
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                />
                <select
                  className="input"
                  style={{ width: 120, padding: "4px 6px" }}
                  aria-label={t(lang, "allSlots")}
                  value={slotFilter}
                  onChange={(e) => setSlotFilter(e.target.value)}
                >
                  <option value="All">{t(lang, "allSlots")}</option>
                  {SLOTS.map((slot) => (
                    <option key={slot} value={slot}>{slot}</option>
                  ))}
                </select>
                <button
                  type="button"
                  className="btn btn-icon btn-sm"
                  aria-label="Toggle satchel view"
                  onClick={() => setViewMode((m) => (m === "grid" ? "list" : "grid"))}
                >
                  {viewMode === "grid" ? <List size={15} /> : <LayoutGrid size={15} />}
                </button>
                <div className="filter-pills" role="group" aria-label="Filter satchel by rarity">
                  {RARITY_FILTERS.map((r) => (
                    <button
                      key={r}
                      type="button"
                      className={`filter-pill ${rarityFilter === r ? "active" : ""}`}
                      onClick={() => setRarityFilter(r)}
                    >
                      {r === "All" ? t(lang, "filterAll") : r}
                    </button>
                  ))}
                </div>
              </div>

              <div style={{ display: "flex", flexDirection: "column", gap: 6 }}>
                <div className="field-label tabular" style={{ margin: 0 }}>
                  {t(lang, "satchel")} ({visibleBagItems.length}/{build.bagItems.length})
                </div>

                {visibleBagItems.length === 0 ? (
                  <div className="muted" style={{ fontSize: 12, padding: "8px 0" }}>{t(lang, "noItems")}</div>
                ) : viewMode === "grid" ? (
                  <div className="satchel-grid">
                    {visibleBagItems.map(renderGridTile)}
                  </div>
                ) : (
                  <div className="satchel-list">
                    {visibleBagItems.map((item) => {
                      const isSelected = selectedKey?.id === item.instanceId;
                      const tooHighLevel = item.requiredLevel > build.level;
                      return (
                        <button
                          key={item.instanceId}
                          type="button"
                          className={`item-row ${isSelected ? "selected" : ""}`}
                          onClick={() => setSelectedKey({ id: item.instanceId })}
                          onContextMenu={(e) => openItemContextMenu(e, item)}
                          onDoubleClick={() => {
                            if (!busy && !tooHighLevel) {
                              void runAction(() => api.equipItem(instanceId, item.instanceId), true);
                            }
                          }}
                        >
                          <img
                            className="item-icon"
                            src={itemIcon(item)}
                            alt=""
                            style={{ width: 28, height: 28, flexShrink: 0 }}
                          />
                          <div style={{ flex: 1, minWidth: 0 }}>
                            <div
                              className={`rarity-${item.rarity}`}
                              style={{
                                fontWeight: 600,
                                fontSize: 12,
                                overflow: "hidden",
                                textOverflow: "ellipsis",
                                whiteSpace: "nowrap",
                              }}
                            >
                              {item.displayName}
                            </div>
                            <div className="muted tabular" style={{ fontSize: 10 }}>
                              {item.slot} · ilvl {item.itemLevel} ·{" "}
                              <span style={tooHighLevel ? { color: "var(--text-danger)", fontWeight: 700 } : undefined}>
                                {t(lang, "reqLevel")}{item.requiredLevel}
                              </span>
                            </div>
                          </div>
                        </button>
                      );
                    })}
                  </div>
                )}
              </div>

              {build.overflowItems.length > 0 && (
                <div style={{ display: "flex", flexDirection: "column", gap: 6 }}>
                  <div className="field-label tabular" style={{ margin: 0 }}>
                    {t(lang, "overflowTray")} ({build.overflowItems.length})
                  </div>
                  <div className="satchel-grid">
                    {build.overflowItems.map(renderGridTile)}
                  </div>
                </div>
              )}
            </div>

            <aside className="inv-inspector" aria-label={selectedItem ? selectedItem.displayName : t(lang, "selectItemHint")}>
              {selectedItem ? (
                <>
                  <div style={{ display: "flex", alignItems: "flex-start", gap: 10 }}>
                    <img
                      className="item-icon"
                      src={itemIcon(selectedItem)}
                      alt=""
                      style={{ width: 40, height: 40, flexShrink: 0 }}
                    />
                    <div style={{ flex: 1, minWidth: 0 }}>
                      <div
                        className={`rarity-${selectedItem.rarity}`}
                        style={{ fontWeight: 700, fontSize: 13, lineHeight: 1.25 }}
                      >
                        {selectedItem.displayName}
                      </div>
                      <div className="muted tabular" style={{ fontSize: 11, marginTop: 2 }}>
                        {selectedItem.rarity} · {selectedItem.slot} · ilvl {selectedItem.itemLevel}
                      </div>
                      <div
                        className="tabular"
                        style={{
                          fontSize: 11,
                          fontWeight: reqTooHigh ? 700 : 500,
                          color: reqTooHigh ? "var(--text-danger)" : "var(--text-muted)",
                        }}
                      >
                        {t(lang, "reqLevel")}{selectedItem.requiredLevel}
                      </div>
                    </div>
                  </div>

                  <div>
                    {resolvedEquippedSlot ? (
                      <button
                        type="button"
                        className="btn"
                        style={{ width: "100%" }}
                        disabled={busy}
                        onClick={() => void runAction(() => api.unequipSlot(instanceId, resolvedEquippedSlot), true)}
                      >
                        {t(lang, "unequip")}
                      </button>
                    ) : (
                      <button
                        type="button"
                        className="btn btn-primary"
                        style={{ width: "100%" }}
                        disabled={busy || reqTooHigh}
                        onClick={() => void runAction(() => api.equipItem(instanceId, selectedItem.instanceId), true)}
                      >
                        {t(lang, "equip")}
                      </button>
                    )}
                  </div>

                  <div className="inv-affix-box">
                    {selectedItem.affixLines.map((line, i) => (
                      <div key={i} style={{ color: line.colorHex || "var(--text-secondary)" }}>
                        {line.text}
                      </div>
                    ))}
                    {selectedItem.compareLines.map((line, i) => (
                      <div
                        key={`c${i}`}
                        style={{ color: line.colorHex || "var(--text-secondary)", fontWeight: 600 }}
                      >
                        {line.text}
                      </div>
                    ))}
                  </div>

                  <div style={{ display: "flex", flexDirection: "column", gap: 6 }}>
                    <div className="field-label" style={{ display: "flex", alignItems: "center", gap: 4, margin: 0 }}>
                      <Sparkles size={13} /> {t(lang, "currencyOrbs")}
                    </div>
                    <div className="inv-craft-grid">
                      {Object.entries(build.currencyStash)
                        .filter(([orb]) => isCraftingCurrency(orb))
                        .map(([orb, count]) => (
                        <button
                          key={orb}
                          type="button"
                          className="btn btn-sm tabular"
                          style={{ justifyContent: "space-between", padding: "4px 6px" }}
                          disabled={busy || count <= 0}
                          onClick={() =>
                            void runAction(() => api.craftOrb(instanceId, selectedItem.instanceId, orb), false)
                          }
                        >
                          <span style={{ display: "inline-flex", alignItems: "center", gap: 4, minWidth: 0 }}>
                            <img
                              src={getImageUrlForAsset("currency", getCurrencyIconId(orb))}
                              alt=""
                              style={{ width: 15, height: 15, objectFit: "contain", flexShrink: 0 }}
                            />
                            <span style={{ overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" }}>
                              {getCurrencyDisplayName(orb)}
                            </span>
                          </span>
                          <span>({count})</span>
                        </button>
                      ))}
                    </div>
                  </div>

                  <div style={{ display: "flex", flexDirection: "column", gap: 6 }}>
                    <div className="field-label" style={{ display: "flex", alignItems: "center", gap: 4, margin: 0 }}>
                      <Wrench size={13} /> {t(lang, "attachComponent")}
                    </div>
                    {matchingComponents.length === 0 ? (
                      <div className="muted" style={{ fontSize: 11 }}>{t(lang, "noComponentsForSlot")}</div>
                    ) : (
                      <div className="inv-craft-grid">
                        {matchingComponents.map((c) => {
                          const count = build.componentStash[c.id] ?? 0;
                          return (
                            <button
                              key={c.id}
                              type="button"
                              className="btn btn-sm tabular"
                              style={{ justifyContent: "space-between", padding: "4px 6px" }}
                              disabled={busy || count <= 0}
                              onClick={() =>
                                void runAction(() => api.attachComponent(instanceId, selectedItem.instanceId, c.id), false)
                              }
                            >
                              <span style={{ display: "inline-flex", alignItems: "center", gap: 4, minWidth: 0 }}>
                                <img
                                  src={getImageUrlForAsset("component", c.id)}
                                  alt=""
                                  style={{ width: 15, height: 15, objectFit: "contain", flexShrink: 0 }}
                                />
                                <span style={{ overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" }}>
                                  {c.name}
                                </span>
                              </span>
                              <span>({count})</span>
                            </button>
                          );
                        })}
                      </div>
                    )}
                  </div>
                </>
              ) : (
                <div className="inv-empty-inspector">
                  <Sparkles size={20} color="var(--text-gold)" />
                  <div style={{ fontSize: 12 }}>{t(lang, "selectItemHint")}</div>
                </div>
              )}
            </aside>
          </div>
        </div>
      </div>
      <ContextMenu menu={ctxMenu} onClose={() => setCtxMenu(null)} />
    </div>
  );
}
