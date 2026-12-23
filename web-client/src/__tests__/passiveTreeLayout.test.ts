import { describe, expect, it } from "vitest";
import type { PassiveNode } from "../game/passiveTree/passiveTreeLayout";
import {
  computePassiveTreeLayout,
  getCascadeRefundSet,
  getNodeStatus,
  getPrerequisiteChain,
  matchesPassiveFilter,
} from "../game/passiveTree/passiveTreeLayout";

function makeNode(
  id: string,
  name: string,
  branch: string,
  prerequisiteNodeId: string,
  alternativeNodes: string[] = [],
  isKeystone = false,
  description = "+10% Stat"
): PassiveNode {
  return {
    id,
    name,
    description,
    branch,
    prerequisite: !prerequisiteNodeId
      ? "None"
      : alternativeNodes.length > 0
        ? "Alternative"
        : "Linked",
    prerequisiteNodeId,
    alternativeNodes,
    isKeystone,
  };
}

const CANONICAL_76: PassiveNode[] = [
  // Attributes (PNS001-PNS010)
  makeNode("PNS001", "Gate of Vigor", "Attributes", "", [], false, "+10 Strength"),
  makeNode("PNS002", "Nimble Footwork", "Attributes", "PNS001", [], false, "+10 Dexterity"),
  makeNode("PNS003", "Keen Mind", "Attributes", "PNS002", [], false, "+10 Intelligence"),
  makeNode("PNS004", "Path of Iron", "Attributes", "PNS003", ["PNS005"], false, "+15 Strength, +40 Health"),
  makeNode("PNS005", "Path of Grace", "Attributes", "PNS003", ["PNS004"], false, "+15 Dexterity, +50 Evasion"),
  makeNode("PNS006", "Mind Well", "Attributes", "PNS003", [], false, "+12 Intelligence, +25 Mana"),
  makeNode("PNS007", "Balanced Soul", "Attributes", "PNS006", [], false, "+8 STR / DEX / INT"),
  makeNode("PNS008", "Scholar's Reservoir", "Attributes", "PNS007", ["PNS009"], false, "+20% Increased Mana"),
  makeNode("PNS009", "Titan's Frame", "Attributes", "PNS007", ["PNS008"], false, "+18% Increased Health"),
  makeNode("PNS010", "Omni-Stat Ascension", "Attributes", "PNS007", [], true, "+15% All Attributes"),

  // Combat (PNS011-PNS020)
  makeNode("PNS011", "Gate of Force", "Combat", "", [], false, "+12% Damage"),
  makeNode("PNS012", "Precision Aim", "Combat", "PNS011", [], false, "+30 Accuracy, +2% Crit Chance"),
  makeNode("PNS013", "Keen Edges", "Combat", "PNS012", [], false, "+15% Damage"),
  makeNode("PNS014", "Pyre & Storm", "Combat", "PNS013", ["PNS015"], false, "+25% Elemental Damage"),
  makeNode("PNS015", "Shadow Brutality", "Combat", "PNS013", ["PNS014"], false, "+25% Physical & Acid Damage"),
  makeNode("PNS016", "Ruthless Strikes", "Combat", "PNS013", [], false, "+25% Critical Multiplier"),
  makeNode("PNS017", "Arcane Tempo", "Combat", "PNS016", [], false, "+8% Attack & Spell Speed"),
  makeNode("PNS018", "Piercing Focus", "Combat", "PNS017", ["PNS019"], false, "+10% Resistance Penetration"),
  makeNode("PNS019", "Executioner's Eye", "Combat", "PNS017", ["PNS018"], false, "+8% Critical Chance"),
  makeNode("PNS020", "Glass Shard Savant", "Combat", "PNS017", [], true, "+20% More Hit Damage"),

  // DoT (PNS021-PNS030)
  makeNode("PNS021", "Gate of Decay", "DoT", "", [], false, "+15% Damage over Time"),
  makeNode("PNS022", "Venomous Coating", "DoT", "PNS021", [], false, "+18% Poison & Acid Damage"),
  makeNode("PNS023", "Kindled Embers", "DoT", "PNS022", [], false, "+20% Fire DoT"),
  makeNode("PNS024", "Serrated Steel", "DoT", "PNS023", [], false, "+20% Physical DoT"),
  makeNode("PNS025", "Lingering Rot", "DoT", "PNS024", ["PNS026"], false, "+20% Chaos DoT Mult"),
  makeNode("PNS026", "Flash Ignition", "DoT", "PNS024", ["PNS025"], false, "+20% Fire DoT Mult"),
  makeNode("PNS027", "Corrosive Blood", "DoT", "PNS024", [], false, "+15% Physical DoT Mult"),
  makeNode("PNS028", "Wretched Plague", "DoT", "PNS027", [], false, "+20% DoT Damage"),
  makeNode("PNS029", "Entropic Resonance", "DoT", "PNS028", [], false, "+20% Chaos & Acid Damage"),
  makeNode("PNS030", "Rotkeeper's Pact", "DoT", "PNS029", [], true, "+25% More DoT"),

  // Utility (PNS031-PNS040)
  makeNode("PNS031", "Gate of Shelter", "Utility", "", [], false, "+35 Health"),
  makeNode("PNS032", "Warden's Plating", "Utility", "PNS031", [], false, "+60 Evasion"),
  makeNode("PNS033", "Bastion Stance", "Utility", "PNS032", [], false, "+8% Block Chance"),
  makeNode("PNS034", "Spellward", "Utility", "PNS033", ["PNS035"], false, "+10% All Elemental Resistance"),
  makeNode("PNS035", "Voidward", "Utility", "PNS033", ["PNS034"], false, "+15% Chaos & Acid Resistance"),
  makeNode("PNS036", "Fleet Step", "Utility", "PNS033", [], false, "+10% Cooldown Reduction"),
  makeNode("PNS037", "Crit Deflection", "Utility", "PNS036", [], false, "+25% Block Effectiveness"),
  makeNode("PNS038", "Efficiency Lens", "Utility", "PNS037", [], false, "-12% Resource Cost"),
  makeNode("PNS039", "Vigilant Heart", "Utility", "PNS038", [], false, "+15% Health"),
  makeNode("PNS040", "Aegis of Hearthfall", "Utility", "PNS039", [], true, "+15% Block Chance"),

  // Sub-Cluster 1: Attributes (PNS041-PNS046)
  makeNode("PNS041", "Aether Attunement", "Attributes", "PNS002"),
  makeNode("PNS042", "Primal Fortitude", "Attributes", "PNS041"),
  makeNode("PNS043", "Mind Over Matter", "Attributes", "PNS042", ["PNS044"]),
  makeNode("PNS044", "Feral Reflexes", "Attributes", "PNS042", ["PNS043"]),
  makeNode("PNS045", "Triune Harmony", "Attributes", "PNS042"),
  makeNode("PNS046", "Ascendant Vessel", "Attributes", "PNS045", [], true),

  // Sub-Cluster 2: Combat (PNS047-PNS052)
  makeNode("PNS047", "Elemental Focus", "Combat", "PNS012"),
  makeNode("PNS048", "Shattering Strikes", "Combat", "PNS047"),
  makeNode("PNS049", "Cryomancer's Edge", "Combat", "PNS048", ["PNS050"]),
  makeNode("PNS050", "Stormcaller's Arc", "Combat", "PNS048", ["PNS049"]),
  makeNode("PNS051", "Overcharged Conduit", "Combat", "PNS048"),
  makeNode("PNS052", "Cataclysmic Focus", "Combat", "PNS051", [], true),

  // Sub-Cluster 3: DoT (PNS053-PNS058)
  makeNode("PNS053", "Seeping Toxins", "DoT", "PNS022"),
  makeNode("PNS054", "Cinder Scar", "DoT", "PNS053"),
  makeNode("PNS055", "Plague Alchemist", "DoT", "PNS054", ["PNS056"]),
  makeNode("PNS056", "Pyre Conflagration", "DoT", "PNS054", ["PNS055"]),
  makeNode("PNS057", "Festering Ruin", "DoT", "PNS054"),
  makeNode("PNS058", "Entropy Incarnate", "DoT", "PNS057", [], true),

  // Sub-Cluster 4: Utility (PNS059-PNS064)
  makeNode("PNS059", "Arcane Resilience", "Utility", "PNS032"),
  makeNode("PNS060", "Tactical Cadence", "Utility", "PNS059"),
  makeNode("PNS061", "Phantom Stride", "Utility", "PNS060", ["PNS062"]),
  makeNode("PNS062", "Iron Sentinel", "Utility", "PNS060", ["PNS061"]),
  makeNode("PNS063", "Sanctuary Aura", "Utility", "PNS060"),
  makeNode("PNS064", "Timeless Bastion", "Utility", "PNS063", [], true),

  // Cardinal Hybrid Bridges (PNS065-PNS076)
  makeNode("PNS065", "Arcane Edge", "Attributes", "PNS041"),
  makeNode("PNS066", "Battle Trance", "Attributes", "PNS065"),
  makeNode("PNS067", "Sovereign Conduit", "Attributes", "PNS066", [], true),

  makeNode("PNS068", "Vicious Wounds", "Combat", "PNS016"),
  makeNode("PNS069", "Venomous Precision", "Combat", "PNS068"),
  makeNode("PNS070", "Crimson Harvest", "Combat", "PNS069", [], true),

  makeNode("PNS071", "Blighted Carapace", "DoT", "PNS053"),
  makeNode("PNS072", "Miasma Ward", "DoT", "PNS071"),
  makeNode("PNS073", "Hollow Covenant", "DoT", "PNS072", [], true),

  makeNode("PNS074", "Tempered Sinew", "Utility", "PNS036"),
  makeNode("PNS075", "Unyielding Bulwark", "Utility", "PNS074"),
  makeNode("PNS076", "Colossus Oath", "Utility", "PNS075", [], true),
];

describe("passiveTreeLayout (76-node 8-point compass rose)", () => {
  it("lays out all 76 canonical nodes with zero overlaps (min distance >= 74px across 2850 pairs)", () => {
    const layout = computePassiveTreeLayout(CANONICAL_76);
    expect(layout.nodes).toHaveLength(76);
    expect(layout.banners).toHaveLength(4);
    expect(layout.hybridTethers).toHaveLength(4);
    expect(layout.nodes.filter((n) => n.tier === "keystone")).toHaveLength(12);

    let minDist = Infinity;
    let closestPair = "";
    for (let i = 0; i < layout.nodes.length; i++) {
      const a = layout.nodes[i];
      expect(Number.isFinite(a.x)).toBe(true);
      expect(Number.isFinite(a.y)).toBe(true);
      expect(a.glyph.length).toBeGreaterThan(0);

      for (let j = i + 1; j < layout.nodes.length; j++) {
        const b = layout.nodes[j];
        const d = Math.hypot(a.x - b.x, a.y - b.y);
        if (d < minDist) {
          minDist = d;
          closestPair = `${a.node.id}-${b.node.id}`;
        }
      }
    }

    expect(minDist, `closest pair ${closestPair} is ${minDist.toFixed(1)}px`).toBeGreaterThanOrEqual(74);
  });

  it("produces 72 prerequisite edges, 10 symmetric exclusive pairs, and 4 hybrid tethers", () => {
    const layout = computePassiveTreeLayout(CANONICAL_76);
    const prereqEdges = layout.edges.filter((e) => e.kind === "prereq");
    const exclEdges = layout.edges.filter((e) => e.kind === "exclusive");

    expect(prereqEdges).toHaveLength(72);
    expect(exclEdges).toHaveLength(10);

    for (const edge of layout.edges) {
      expect(layout.nodeById.has(edge.fromId)).toBe(true);
      expect(layout.nodeById.has(edge.toId)).toBe(true);
      expect(Number.isFinite(edge.cx)).toBe(true);
      expect(Number.isFinite(edge.cy)).toBe(true);
    }

    for (const tether of layout.hybridTethers) {
      expect(layout.nodeById.has(tether.fromId)).toBe(true);
      expect(layout.nodeById.has(tether.toId)).toBe(true);
      expect(Number.isFinite(tether.cx) && Number.isFinite(tether.cy)).toBe(true);
    }
  });

  it("places unknown modded nodes deterministically beyond the outer ring without colliding", () => {
    const extended = [
      ...CANONICAL_76,
      makeNode("MOD_X_PNS099", "Astral Echo", "Combat", "PNS020", [], false, "+10% Echo"),
      makeNode("MOD_X_PNS100", "Void Star", "Void", "", [], true, "+20% Void"),
    ];
    const layout = computePassiveTreeLayout(extended);
    expect(layout.nodes).toHaveLength(78);
    const n99 = layout.nodeById.get("MOD_X_PNS099")!;
    const n100 = layout.nodeById.get("MOD_X_PNS100")!;
    expect(Number.isFinite(n99.x) && Number.isFinite(n99.y)).toBe(true);
    expect(Number.isFinite(n100.x) && Number.isFinite(n100.y)).toBe(true);
    expect(Math.hypot(n99.x - n100.x, n99.y - n100.y)).toBeGreaterThanOrEqual(74);
  });

  it("computes prerequisite chain, exclusive conflict flag, and node status", () => {
    const layout = computePassiveTreeLayout(CANONICAL_76);
    const allocated = new Set(["PNS001", "PNS002", "PNS003", "PNS004"]);

    expect(getNodeStatus(layout.nodeById.get("PNS001")!.node, allocated, 2)).toBe("allocated");
    expect(getNodeStatus(layout.nodeById.get("PNS005")!.node, allocated, 2)).toBe("exclusiveLocked");
    expect(getNodeStatus(layout.nodeById.get("PNS006")!.node, allocated, 2)).toBe("available");
    expect(getNodeStatus(layout.nodeById.get("PNS006")!.node, allocated, 0)).toBe("locked");

    const chainToHybrid = getPrerequisiteChain("PNS067", layout.nodeById, allocated);
    expect(chainToHybrid.nodeIds).toEqual(["PNS041", "PNS065", "PNS066", "PNS067"]);
    expect(chainToHybrid.blockedByExclusive).toBe(false);

    const blockedChain = getPrerequisiteChain("PNS005", layout.nodeById, allocated);
    expect(blockedChain.blockedByExclusive).toBe(true);
  });

  it("cascades refunds across sub-clusters and cardinal hybrid bridges", () => {
    const allocated = new Set([
      "PNS001",
      "PNS002",
      "PNS041",
      "PNS042",
      "PNS045",
      "PNS046",
      "PNS065",
      "PNS066",
      "PNS067",
      "PNS011",
    ]);
    const cascade = getCascadeRefundSet("PNS041", allocated, CANONICAL_76);
    expect([...cascade].sort()).toEqual([
      "PNS041",
      "PNS042",
      "PNS045",
      "PNS046",
      "PNS065",
      "PNS066",
      "PNS067",
    ]);
    expect(cascade.has("PNS001")).toBe(false);
    expect(cascade.has("PNS002")).toBe(false);
    expect(cascade.has("PNS011")).toBe(false);
  });

  it("filters nodes by branch and search query", () => {
    const critNode = CANONICAL_76.find((n) => n.id === "PNS016")!;
    expect(matchesPassiveFilter(critNode, "critical", "ALL")).toBe(true);
    expect(matchesPassiveFilter(critNode, "critical", "Combat")).toBe(true);
    expect(matchesPassiveFilter(critNode, "critical", "DoT")).toBe(false);
    expect(matchesPassiveFilter(critNode, "poison", "Combat")).toBe(false);
    expect(matchesPassiveFilter(critNode, "pns016", "ALL")).toBe(true);
  });
});
