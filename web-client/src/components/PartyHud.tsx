import { useState } from "react";
import { ChevronDown, ChevronRight, Crown } from "lucide-react";
import { api } from "../api/client";
import type { OtherPlayerDto, PartyDto, PartyInviteDto } from "../api/types";
import { t, type UiLang } from "../i18n/uiText";

interface Props {
  instanceId: string; myCharacterId: string; currentAreaId: string; party: PartyDto | null;
  pendingInvites: PartyInviteDto[]; otherPlayers: OtherPlayerDto[]; lang?: UiLang;
  onPartyChanged: (party: PartyDto | null) => void; onWarped: () => void; onToast: (message: string) => void;
}

export function PartyHud({ instanceId, myCharacterId, currentAreaId, party, pendingInvites, otherPlayers, lang = "en", onPartyChanged, onWarped, onToast }: Props) {
  const [busy, setBusy] = useState(false);
  const [collapsed, setCollapsed] = useState(false);
  const leader = party?.leaderCharacterId === myCharacterId;
  async function act<T>(fn: () => Promise<T>, done: (value: T) => void) {
    setBusy(true);
    try { done(await fn()); } catch (error) { onToast(error instanceof Error ? error.message : "Party action failed."); }
    finally { setBusy(false); }
  }
  const nearby = otherPlayers.filter((p) => p.characterId !== myCharacterId && !party?.members.some((m) => m.characterId === p.characterId));
  return <aside className="panel party-hud">
    <header className="party-header">
      <button type="button" className="party-toggle" aria-expanded={!collapsed} onClick={() => setCollapsed((value) => !value)}>
        {collapsed ? <ChevronRight size={14} /> : <ChevronDown size={14} />}
        {party ? `${t(lang, "party")} ${party.members.length}/4` : t(lang, "solo")}
        {pendingInvites.length > 0 && <span className="hud-badge-gold badge tabular">{pendingInvites.length}</span>}
      </button>
      <div>{!party ? <button type="button" className="btn btn-sm" disabled={busy} onClick={() => void act(() => api.createParty(instanceId), (p) => { onPartyChanged(p); onToast("Party created."); })}>{t(lang, "createParty")}</button> : <button type="button" className="btn btn-sm" disabled={busy} onClick={() => void act(() => api.leaveParty(instanceId), (r) => { onPartyChanged(r.party); onToast("Left party."); })}>{t(lang, "leave")}</button>}</div>
    </header>
    {!collapsed && (party !== null || nearby.length > 0) && <div className="party-body">
      {party?.members.map((m) => <div key={m.characterId} className="party-member-row">
        <div className="party-member-top"><strong className="party-member-name">{m.name}</strong>{m.isLeader && <Crown size={13} color="var(--text-gold)" aria-label="Leader" />}<span className="muted tabular">Lv {m.level}</span><span className="muted">{m.archetype}</span>{leader && !m.isLeader && <button type="button" className="btn btn-sm" disabled={busy} onClick={() => void act(() => api.kickPartyMember(instanceId, m.characterId), onPartyChanged)}>{t(lang, "kick")}</button>}</div>
        <div className="party-member-top"><span className="badge">{m.areaId}</span><span className="tabular">{Math.round(m.health)}/{Math.round(m.maxHealth)}</span><div className="party-hp-track"><div className="party-hp-fill" style={{ width: `${m.maxHealth > 0 ? Math.max(0, Math.min(100, m.health / m.maxHealth * 100)) : 0}%` }} /></div></div>
      </div>)}
      {party && !leader && party.members.find((m) => m.isLeader)?.areaId !== currentAreaId && <button type="button" className="btn btn-sm" disabled={busy} onClick={() => void act(() => api.warpToLeader(instanceId), () => { onWarped(); onToast("Warped to party leader."); })}>{t(lang, "warp")}</button>}
      {nearby.length > 0 && <div className="party-nearby"><strong>{t(lang, "nearby")}</strong>{nearby.map((p) => <div className="party-nearby-row" key={p.characterId}><span>{p.name} <span className="muted tabular">Lv {p.level}</span></span><button type="button" className="btn btn-sm" disabled={busy} onClick={() => void act(() => api.inviteParty(instanceId, p.characterId), () => onToast(`Invite sent to ${p.name}.`))}>{t(lang, "invite")}</button></div>)}</div>}
    </div>}
    {pendingInvites.map((i) => <div key={i.inviteId} className="party-invite-card"><strong>{i.fromName} invited you</strong><div className="party-member-top"><button type="button" className="btn btn-sm btn-primary" disabled={busy} onClick={() => void act(() => api.respondPartyInvite(instanceId, i.inviteId, true), (r) => { if ("members" in r) onPartyChanged(r); onToast("Party invite accepted."); })}>{t(lang, "accept")}</button><button type="button" className="btn btn-sm" disabled={busy} onClick={() => void act(() => api.respondPartyInvite(instanceId, i.inviteId, false), () => onToast("Party invite declined."))}>{t(lang, "decline")}</button></div></div>)}
  </aside>;
}
