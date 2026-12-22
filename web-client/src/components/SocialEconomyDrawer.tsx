import { useCallback, useEffect, useRef, useState } from "react";
import { X, Trophy, Archive, Store, RefreshCw, Coins, ArrowDownToLine, ArrowUpFromLine, ShoppingBag, Ban } from "lucide-react";
import { api, ApiError } from "../api/client";
import type {
  InventoryAndBuildSnapshot,
  ItemSummaryDto,
  LeaderboardEntryDto,
  MarketListingDto,
  PendingPayoutDto,
  StashItemDto,
} from "../api/types";
import { getImageUrlForAsset } from "../game/assetLoader";
import {
  CANONICAL_CRAFTING_CURRENCIES,
  MARKET_BURN_FEE_PERCENT,
  computeMarketBurnFee,
  formatCurrencyAsFc,
  getCurrencyBalance,
  getCurrencyDisplayName,
  getCurrencyIconId,
} from "../game/currencyDisplay";
import { t, type UiLang } from "../i18n/uiText";

type TabKey = "leaderboard" | "stash" | "market";

interface Props {
  instanceId: string;
  myUserId: string;
  build: InventoryAndBuildSnapshot;
  initialTab?: TabKey;
  lang?: UiLang;
  onBuildUpdated: (build: InventoryAndBuildSnapshot, toast: string) => void;
  onClose: () => void;
}

const RARITIES = ["All", "Common", "Magic", "Rare", "Unique"] as const;
const SLOTS = ["All", "MainHand", "OffHand", "Helm", "Chest", "Gloves", "Boots", "Amulet", "RingLeft", "RingRight", "Quiver"] as const;

export function SocialEconomyDrawer({
  instanceId,
  myUserId,
  build,
  initialTab = "leaderboard",
  lang = "en",
  onBuildUpdated,
  onClose,
}: Props) {
  const [tab, setTab] = useState<TabKey>(initialTab);
  const [loading, setLoading] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [sort, setSort] = useState<"level" | "bosses" | "tier" | "playtime">("level");
  const [leaderboard, setLeaderboard] = useState<LeaderboardEntryDto[]>([]);
  const [stash, setStash] = useState<StashItemDto[]>([]);
  const [listings, setListings] = useState<MarketListingDto[]>([]);
  const [payouts, setPayouts] = useState<PendingPayoutDto[]>([]);

  const [rarityFilter, setRarityFilter] = useState<string>("All");
  const [slotFilter, setSlotFilter] = useState<string>("All");
  const [searchTerm, setSearchTerm] = useState<string>("");
  const [debouncedSearch, setDebouncedSearch] = useState<string>("");
  const marketAbortRef = useRef<AbortController | null>(null);

  useEffect(() => {
    const id = window.setTimeout(() => setDebouncedSearch(searchTerm.trim()), 250);
    return () => window.clearTimeout(id);
  }, [searchTerm]);

  const [listingItem, setListingItem] = useState<ItemSummaryDto | null>(null);
  const [listingOrb, setListingOrb] = useState<string>("CUR_SUNDERING_EMBER");
  const [listingPrice, setListingPrice] = useState<number>(1);

  const loadLeaderboard = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setLeaderboard(await api.getLeaderboard(sort, 25));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Failed to load leaderboard.");
    } finally {
      setLoading(false);
    }
  }, [sort]);

  const loadStash = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setStash(await api.listStash());
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Failed to load shared stash.");
    } finally {
      setLoading(false);
    }
  }, []);

  const loadMarket = useCallback(async () => {
    marketAbortRef.current?.abort();
    const controller = new AbortController();
    marketAbortRef.current = controller;
    setLoading(true);
    setError(null);
    try {
      const [rows, pending] = await Promise.all([
        api.browseMarket({
          rarity: rarityFilter === "All" ? undefined : rarityFilter,
          slot: slotFilter === "All" ? undefined : slotFilter,
          q: debouncedSearch || undefined,
          status: "Active",
          signal: controller.signal,
        }),
        api.listPendingPayouts(controller.signal),
      ]);
      if (controller.signal.aborted) return;
      setListings(rows);
      setPayouts(pending);
    } catch (err) {
      if (err instanceof DOMException && err.name === "AbortError") return;
      if (controller.signal.aborted) return;
      setError(err instanceof ApiError ? err.message : "Failed to load player market.");
    } finally {
      if (!controller.signal.aborted) setLoading(false);
    }
  }, [rarityFilter, slotFilter, debouncedSearch]);

  useEffect(() => {
    if (tab === "leaderboard") void loadLeaderboard();
    else if (tab === "stash") void loadStash();
    else void loadMarket();
    return () => {
      if (tab === "market") marketAbortRef.current?.abort();
    };
  }, [tab, loadLeaderboard, loadStash, loadMarket]);

  function iconFor(baseItemId: string, uniqueId?: string | null): string {
    return uniqueId
      ? getImageUrlForAsset("unique", uniqueId)
      : getImageUrlForAsset("item", baseItemId);
  }

  function formatPlaytime(sec: number): string {
    const mins = Math.floor(sec / 60);
    const hrs = Math.floor(mins / 60);
    return hrs > 0 ? `${hrs}h ${mins % 60}m` : `${mins}m`;
  }

  async function runEconomyAction(
    fn: () => Promise<{ message: string; build?: InventoryAndBuildSnapshot | null }>,
    afterRefresh: () => Promise<void>
  ) {
    setBusy(true);
    setError(null);
    try {
      const res = await fn();
      if (res.build) onBuildUpdated(res.build, res.message);
      await afterRefresh();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Action failed.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <div className="drawer-panel" style={{ width: "min(680px, 95vw)" }} onClick={(e) => e.stopPropagation()}>
        <div className="drawer-header">
          <h2>{t(lang, "leaderboard")} · {t(lang, "sharedStash")} · {t(lang, "playerMarket")}</h2>
          <button type="button" className="btn btn-icon" onClick={onClose} aria-label="Close social economy drawer">
            <X size={16} />
          </button>
        </div>

        <div className="drawer-body">
          <div className="drawer-tabs" role="tablist">
            <button type="button" role="tab" aria-selected={tab === "leaderboard"} className={`drawer-tab ${tab === "leaderboard" ? "active" : ""}`} onClick={() => setTab("leaderboard")}>
              <Trophy size={14} />
              {t(lang, "leaderboard")}
            </button>
            <button type="button" role="tab" aria-selected={tab === "stash"} className={`drawer-tab ${tab === "stash" ? "active" : ""}`} onClick={() => setTab("stash")}>
              <Archive size={14} />
              {t(lang, "sharedStash")}
            </button>
            <button type="button" role="tab" aria-selected={tab === "market"} className={`drawer-tab ${tab === "market" ? "active" : ""}`} onClick={() => setTab("market")}>
              <Store size={14} />
              {t(lang, "playerMarket")}
              {payouts.length > 0 && <span className="badge tabular">{payouts.length}</span>}
            </button>
          </div>

          {error && (
            <div className="error-banner" role="alert" style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8 }}>
              <span>{error}</span>
              <button
                type="button"
                className="btn"
                onClick={() => void (tab === "leaderboard" ? loadLeaderboard() : tab === "stash" ? loadStash() : loadMarket())}
              >
                Retry
              </button>
            </div>
          )}

          {tab === "leaderboard" && (
            <section style={{ display: "flex", flexDirection: "column", gap: 10 }}>
              <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8 }}>
                <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
                  {(["level", "bosses", "tier", "playtime"] as const).map((s) => (
                    <button key={s} type="button" className={`btn ${sort === s ? "btn-primary" : ""}`} onClick={() => setSort(s)}>
                      {s === "level" ? "Level" : s === "bosses" ? "Boss Kills" : s === "tier" ? "Endgame Tier" : "Playtime"}
                    </button>
                  ))}
                </div>
                <button type="button" className="btn btn-icon" onClick={() => void loadLeaderboard()} aria-label="Refresh leaderboard">
                  <RefreshCw size={14} />
                </button>
              </div>

              {loading ? (
                <div className="char-list"><div className="skeleton-row" /><div className="skeleton-row" /></div>
              ) : leaderboard.length === 0 ? (
                <div className="muted" style={{ padding: 20, textAlign: "center" }}>No ranked characters yet.</div>
              ) : (
                <div className="node-list tabular">
                  {leaderboard.map((row) => {
                    const rankClass = row.rank <= 3 ? `rank-${row.rank}` : "";
                    const isMe = row.characterId === build.characterId;
                    return (
                      <div key={row.characterId} className={`leaderboard-row ${isMe ? "is-me" : ""}`}>
                        <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
                          <span className={`rank-pill ${rankClass}`}>#{row.rank}</span>
                          <div>
                            <div style={{ fontWeight: 600, fontSize: 13 }}>
                              {row.characterName} {isMe && <span className="badge">{t(lang, "myListing")}</span>}
                            </div>
                            <div className="muted" style={{ fontSize: 11 }}>
                              {row.archetype} · {row.currentAreaId} · {row.lastChannelId.toUpperCase()}
                            </div>
                          </div>
                        </div>
                        <div style={{ display: "flex", gap: 8, alignItems: "center", fontSize: 12 }}>
                          <span className="badge">Lv.{row.level}</span>
                          <span className="muted">{row.bossKillsCount} bosses</span>
                          <span className="muted">T{row.highestEndgameTier}</span>
                          <span className="muted">{formatPlaytime(row.playtimeSeconds)}</span>
                        </div>
                      </div>
                    );
                  })}
                </div>
              )}
            </section>
          )}

          {tab === "stash" && (
            <section style={{ display: "flex", flexDirection: "column", gap: 12 }}>
              <div className="drawer-section-head">
                <span className="field-label" style={{ margin: 0 }}>{t(lang, "sharedStash")}</span>
                <button type="button" className="btn btn-icon" onClick={() => void loadStash()} aria-label={t(lang, "refresh")}>
                  <RefreshCw size={14} />
                </button>
              </div>
              <div className="stash-cap-bar tabular">
                <span className="muted tabular" style={{ fontSize: 11 }}>{stash.length} item(s)</span>
              </div>

              {loading ? (
                <div className="char-list"><div className="skeleton-row" /><div className="skeleton-row" /></div>
              ) : stash.length === 0 ? (
                <div className="muted" style={{ padding: 14, textAlign: "center" }}>Shared stash is empty. Deposit items from your satchel below to share across characters.</div>
              ) : (
                <div className="node-list">
                  {stash.map((item) => (
                    <div key={item.id} className="node-card">
                      <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
                        <img className="item-icon" src={iconFor(item.baseItemId, item.uniqueId)} alt="" />
                        <div>
                          <div className={`rarity-${item.rarity}`} style={{ fontWeight: 600, fontSize: 12 }}>{item.displayName}</div>
                          <div className="muted tabular" style={{ fontSize: 11 }}>{item.slot} · ilvl {item.itemLevel}</div>
                        </div>
                      </div>
                      <button
                        type="button"
                        className="btn btn-primary"
                        disabled={busy}
                        onClick={() => void runEconomyAction(() => api.withdrawStash(instanceId, item.id), loadStash)}
                      >
                        <ArrowDownToLine size={13} />
                        {t(lang, "withdraw")}
                      </button>
                    </div>
                  ))}
                </div>
              )}

              <div className="field-label">{t(lang, "deposit")} — {t(lang, "satchel")} ({build.bagItems.length})</div>
              {build.bagItems.length === 0 ? (
                <div className="muted">{t(lang, "noItems")}</div>
              ) : (
                <div className="node-list">
                  {build.bagItems.map((item) => (
                    <div key={item.instanceId} className="node-card">
                      <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
                        <img className="item-icon" src={iconFor(item.baseItemId, item.uniqueId)} alt="" />
                        <div>
                          <div className={`rarity-${item.rarity}`} style={{ fontWeight: 600, fontSize: 12 }}>{item.displayName}</div>
                          <div className="muted tabular" style={{ fontSize: 11 }}>{item.slot} · ilvl {item.itemLevel}</div>
                        </div>
                      </div>
                      <button
                        type="button"
                        className="btn"
                        disabled={busy}
                        onClick={() => void runEconomyAction(() => api.depositStash(instanceId, item.instanceId), loadStash)}
                      >
                        <ArrowUpFromLine size={13} />
                        {t(lang, "deposit")}
                      </button>
                    </div>
                  ))}
                </div>
              )}
            </section>
          )}

          {tab === "market" && (
            <section style={{ display: "flex", flexDirection: "column", gap: 12 }}>
              {payouts.length > 0 && (
                <div className="panel-ornate" style={{ padding: 10, display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8 }}>
                  <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
                    <Coins size={16} color="var(--text-gold)" />
                    <span className="tabular">
                      <strong>{payouts.length}</strong> pending sale payout(s) ready to claim!
                    </span>
                  </div>
                  <button
                    type="button"
                    className="btn btn-primary"
                    disabled={busy}
                    onClick={() => void runEconomyAction(() => api.claimMarketPayouts(instanceId), loadMarket)}
                  >
                    {t(lang, "claimPayouts")}
                  </button>
                </div>
              )}

              <div style={{ display: "grid", gridTemplateColumns: "1fr 120px 120px auto", gap: 6 }}>
                <input
                  className="input"
                  aria-label="Search market items or seller"
                  placeholder="Search item or seller..."
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                />
                <select className="input" aria-label="Filter by rarity" value={rarityFilter} onChange={(e) => setRarityFilter(e.target.value)}>
                  {RARITIES.map((r) => <option key={r} value={r}>{r}</option>)}
                </select>
                <select className="input" aria-label="Filter by slot" value={slotFilter} onChange={(e) => setSlotFilter(e.target.value)}>
                  {SLOTS.map((s) => <option key={s} value={s}>{s}</option>)}
                </select>
                <button type="button" className="btn btn-icon" onClick={() => void loadMarket()} aria-label="Refresh market">
                  <RefreshCw size={14} />
                </button>
              </div>

              {loading ? (
                <div className="char-list"><div className="skeleton-row" /><div className="skeleton-row" /></div>
              ) : listings.length === 0 ? (
                <div className="muted" style={{ padding: 14, textAlign: "center" }}>No active listings match your filters.</div>
              ) : (
                <div className="node-list">
                  {listings.map((l) => {
                    const isMine = l.sellerUserId === myUserId;
                    const myBalance = getCurrencyBalance(build.currencyStash, l.priceOrbType);
                    const canAfford = myBalance >= l.priceAmount;
                    const currencyLabel = getCurrencyDisplayName(l.priceOrbType);
                    const currencyIcon = getCurrencyIconId(l.priceOrbType);
                    const fcHint = formatCurrencyAsFc(l.priceOrbType, l.priceAmount);
                    return (
                      <div key={l.id} className="node-card">
                        <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
                          <img className="item-icon" src={iconFor(l.baseItemId, l.uniqueId)} alt="" />
                          <div>
                            <div className={`rarity-${l.rarity}`} style={{ fontWeight: 600, fontSize: 12 }}>
                              {l.displayName} {isMine && <span className="badge">{t(lang, "myListing")}</span>}
                            </div>
                            <div className="muted tabular" style={{ fontSize: 11 }}>
                              {l.slot} · ilvl {l.itemLevel} · Seller: {l.sellerCharacterName}
                            </div>
                          </div>
                        </div>
                        <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
                          <span className="badge tabular" title={fcHint ? `≈ ${fcHint}` : undefined}><img src={getImageUrlForAsset("currency", currencyIcon)} alt="" style={{ width: 14, height: 14, objectFit: "contain", verticalAlign: "middle", marginRight: 4 }} />{l.priceAmount} {currencyLabel}{fcHint ? ` (${fcHint})` : ""}</span>
                          {isMine ? (
                            <button
                              type="button"
                              className="btn btn-danger"
                              disabled={busy}
                              onClick={() => void runEconomyAction(() => api.cancelMarketListing(instanceId, l.id), loadMarket)}
                            >
                              <Ban size={13} />
                              {t(lang, "cancel")}
                            </button>
                          ) : (
                            <button
                              type="button"
                              className="btn btn-primary"
                              disabled={busy || !canAfford}
                              title={!canAfford ? `${t(lang, "insufficientOrbs")} (${myBalance}/${l.priceAmount} ${currencyLabel})` : t(lang, "buy")}
                              onClick={() => void runEconomyAction(() => api.buyMarketListing(instanceId, l.id), loadMarket)}
                            >
                              <ShoppingBag size={13} />
                              {canAfford ? t(lang, "buy") : t(lang, "insufficientOrbs")}
                            </button>
                          )}
                        </div>
                      </div>
                    );
                  })}
                </div>
              )}

              <div className="panel" style={{ padding: 10, display: "flex", flexDirection: "column", gap: 8 }}>
                <div className="field-label" style={{ margin: 0 }}>{t(lang, "listForSale")}</div>
                <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
                  <select
                    className="input"
                    aria-label="Select satchel item to list"
                    style={{ flex: 1, minWidth: 160 }}
                    value={listingItem?.instanceId ?? ""}
                    onChange={(e) => setListingItem(build.bagItems.find((i) => i.instanceId === e.target.value) ?? null)}
                  >
                    <option value="">Select satchel item...</option>
                    {build.bagItems.map((i) => (
                      <option key={i.instanceId} value={i.instanceId}>
                        {i.displayName} (ilvl {i.itemLevel})
                      </option>
                    ))}
                  </select>
                  <select className="input" aria-label="Select currency" style={{ width: 156 }} value={listingOrb} onChange={(e) => setListingOrb(e.target.value)}>
                    {CANONICAL_CRAFTING_CURRENCIES.map((c) => (
                      <option key={c.canonicalId} value={c.canonicalId}>{c.displayName}</option>
                    ))}
                  </select>
                  <input
                    className="input tabular"
                    aria-label="Listing price amount"
                    type="number"
                    min={1}
                    max={9999}
                    style={{ width: 78 }}
                    value={listingPrice}
                    onChange={(e) => setListingPrice(Math.max(1, Number(e.target.value) || 1))}
                  />
                  <button
                    type="button"
                    className="btn btn-primary"
                    disabled={busy || !listingItem}
                    onClick={() =>
                      listingItem &&
                      void runEconomyAction(
                        async () => {
                          const r = await api.createMarketListing(instanceId, listingItem.instanceId, listingOrb, listingPrice);
                          setListingItem(null);
                          return r;
                        },
                        loadMarket
                      )
                    }
                  >
                    {t(lang, "listForSale")}
                  </button>
                </div>
                <div className="muted tabular" style={{ fontSize: 11 }}>
                  Flame Crystal equiv: {formatCurrencyAsFc(listingOrb, listingPrice)} · {MARKET_BURN_FEE_PERCENT}% market burn fee (est. {computeMarketBurnFee(listingPrice)} {getCurrencyDisplayName(listingOrb)})
                </div>
              </div>
            </section>
          )}
        </div>
      </div>
    </div>
  );
}
