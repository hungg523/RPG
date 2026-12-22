import { Shield } from "lucide-react";
import type { MonsterTickDto } from "../../api/types";

interface Props {
  monsters: MonsterTickDto[];
}

export function BossFrame({ monsters }: Props) {
  const boss = monsters.find((m) => m.kind === "Boss" && m.health > 0);
  if (!boss) return null;

  const phase = `P${Math.max(1, boss.bossPhase || 1)}`;
  const pct = boss.maxHealth > 0 ? Math.max(0, Math.min(100, (boss.health / boss.maxHealth) * 100)) : 0;

  return (
    <div className="boss-hud panel-ornate">
      <div className="boss-heading">
        <strong>{boss.name}</strong>
        <span className="badge">{phase}</span>
        {boss.isImmuneToDamage && (
          <span className="badge" style={{ display: "inline-flex", alignItems: "center", gap: 4 }}>
            <Shield size={12} /> Immune
          </span>
        )}
        <span className="tabular">
          {Math.ceil(boss.health).toLocaleString()} / {Math.ceil(boss.maxHealth).toLocaleString()}
        </span>
      </div>
      <div className="boss-track">
        <span style={{ width: `${pct}%` }} />
      </div>
    </div>
  );
}
