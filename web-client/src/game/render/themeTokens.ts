export interface CanvasThemeTokens {
  bgCanvas: string;
  bgSurface: string;
  bgVoid: string;
  borderSubtle: string;
  borderGold: string;
  textPrimary: string;
  textMuted: string;
  textGold: string;
  textHighlight: string;
  resHealth: string;
  resEs: string;
  telegraphDanger: string;
  beneficialTeal: string;
  interactableGold: string;
  dotViolet: string;
  rarityCommon: string;
  rarityMagic: string;
  rarityRare: string;
  rarityUnique: string;
  flameCrystal: string;
  damageLightning: string;
  damageAcid: string;
  allyCyan: string;
  allyLabel: string;
  hostileRing: string;
  hostileNpc: string;
  questTurnIn: string;
  questAvailable: string;
  deadMuted: string;
  heroFallback: string;
  bossMinimap: string;
  shadowInk: string;
  minimapWall: string;
  minimapWater: string;
  minimapBridge: string;
  minimapFloor: string;
  tileWater: string;
  tileBridge: string;
  tileBossLocked: string;
  tileBossOpen: string;
  bossVulnerable: string;
  bossEnraged: string;
  hitFlash: string;
  tileRoad: string; tileSanctum: string; tileShallowWater: string;
  wallFaceLeft: string; wallFaceRight: string; wallAoShadow: string;
  frostGlow: string; acidGlow: string; chasmGlow: string; ambushBeacon: string;
}

export interface BiomePalette {
  floor: string;
  floorAlt: string;
  wall: string;
  accent: string;
  mote: string;
  bg: string;
}

export const BIOME_PALETTES: Record<string, BiomePalette> = {
  fields: { bg: "#141210", floor: "#252321", floorAlt: "#201e1c", wall: "#3d3630", accent: "#d95c29", mote: "rgba(173,158,143,0.38)" },
  crypt: { bg: "#0c0f16", floor: "#151a25", floorAlt: "#111620", wall: "#263040", accent: "#2e8557", mote: "rgba(71,158,112,0.36)" },
  keep: { bg: "#181a1f", floor: "#2a2c32", floorAlt: "#24262b", wall: "#47454a", accent: "#38a3b8", mote: "rgba(191,61,56,0.40)" },
  hub: { bg: "#1e1912", floor: "#382f23", floorAlt: "#31281e", wall: "#574733", accent: "#f0c252", mote: "rgba(250,209,107,0.38)" },
  caldera: { bg: "#17100e", floor: "#281d1a", floorAlt: "#221815", wall: "#422e26", accent: "#f57a2e", mote: "rgba(250,166,64,0.42)" },
  AR01: { bg: "#15120f", floor: "#27231e", floorAlt: "#211e19", wall: "#413830", accent: "#d96a30", mote: "rgba(196,172,140,0.38)" },
  AR02: { bg: "#0b0f17", floor: "#161d29", floorAlt: "#121722", wall: "#273347", accent: "#348d68", mote: "rgba(86,168,128,0.36)" },
  AR03: { bg: "#17191f", floor: "#282b34", floorAlt: "#22252d", wall: "#44444f", accent: "#3ea6bf", mote: "rgba(191,78,68,0.36)" },
  AR04: { bg: "#1e1811", floor: "#3a3022", floorAlt: "#33291d", wall: "#5c4a34", accent: "#f0c252", mote: "rgba(250,209,107,0.42)" },
  AR05: { bg: "#16120e", floor: "#2a241c", floorAlt: "#231e17", wall: "#473b2c", accent: "#e09a43", mote: "rgba(218,186,120,0.34)" },
  AR06: { bg: "#19100d", floor: "#2d1e19", floorAlt: "#261914", wall: "#4a3025", accent: "#f57a2e", mote: "rgba(252,158,64,0.44)" },
  AR07: { bg: "#0f1116", floor: "#1c202a", floorAlt: "#171a23", wall: "#31394a", accent: "#7ea4c9", mote: "rgba(148,176,204,0.34)" },
  AR08: { bg: "#15161b", floor: "#262832", floorAlt: "#20222b", wall: "#414554", accent: "#c79a4c", mote: "rgba(204,166,102,0.34)" },
  AR09: { bg: "#14100d", floor: "#261f1a", floorAlt: "#201a16", wall: "#3f3229", accent: "#e07036", mote: "rgba(220,136,80,0.38)" },
  AR10: { bg: "#0d1414", floor: "#172423", floorAlt: "#131e1d", wall: "#293f3c", accent: "#4fb596", mote: "rgba(104,194,166,0.35)" },
  AR11: { bg: "#141418", floor: "#25262e", floorAlt: "#1f2027", wall: "#3d404d", accent: "#98a8c7", mote: "rgba(176,188,214,0.32)" },
  AR12: { bg: "#10140f", floor: "#1d261b", floorAlt: "#182016", wall: "#32402d", accent: "#72b85e", mote: "rgba(130,194,106,0.35)" },
  AR13: { bg: "#0c0d14", floor: "#171826", floorAlt: "#131420", wall: "#2b2d47", accent: "#9c70e0", mote: "rgba(156,112,224,0.40)" },
  AR14: { bg: "#171310", floor: "#2b2520", floorAlt: "#241f1b", wall: "#463c33", accent: "#e0b35c", mote: "rgba(232,195,106,0.36)" },
};

export interface VfxPalette {
  core: string;
  mid: string;
  dark: string;
}

export const VFX_PALETTES: Record<string, VfxPalette> = {
  Fire: { core: "#fff5c7", mid: "#ff851a", dark: "#cc240a" },
  Cold: { core: "#ebfaff", mid: "#73ccff", dark: "#2659d9" },
  Lightning: { core: "#f2f7ff", mid: "#8cbfff", dark: "#594cf2" },
  Chaos: { core: "#f2ccff", mid: "#9e40f2", dark: "#400d66" },
  Acid: { core: "#e6ffb3", mid: "#73e633", dark: "#1a6614" },
  Physical: { core: "#ffffff", mid: "#d9ccb3", dark: "#66594d" },
};

export const VFX_ARCANE_PALETTE: VfxPalette = {
  core: "#f7eaff",
  mid: "#b07cff",
  dark: "#5a3df2",
};

export const VFX_ACCENTS = {
  toxic: "#73d940",
  toxicHighlight: "#c8ff9a",
  toxicPool: "#24401a",
  rot: "#7a2e99",
  smokeAsh: "#3f332d",
  smokeEmber: "#5a3a24",
  smokeChar: "#1e1a19",
  acidMist: "#1a3312",
  acidPuddle: "#2f5a1c",
  voidSmoke: "#120418",
} as const;

const FALLBACK_THEME: CanvasThemeTokens = {
  bgCanvas: "#0e0c0b",
  bgSurface: "#171411",
  bgVoid: "#0a0908",
  borderSubtle: "#4f4234",
  borderGold: "#c8a24f",
  textPrimary: "#ede7db",
  textMuted: "#b2a89a",
  textGold: "#e8c36a",
  textHighlight: "#fff2c2",
  resHealth: "#b0282a",
  resEs: "#389cbd",
  telegraphDanger: "#d94a2a",
  beneficialTeal: "#2eb08a",
  interactableGold: "#f3df96",
  dotViolet: "#ad6be1",
  rarityCommon: "#e0ded6",
  rarityMagic: "#5994ff",
  rarityRare: "#f5cc4c",
  rarityUnique: "#eb7d29",
  flameCrystal: "#e8a838",
  damageLightning: "#6ba4f0",
  damageAcid: "#52cc6b",
  allyCyan: "#5cc4e8",
  allyLabel: "#8cd9f5",
  hostileRing: "#e06d53",
  hostileNpc: "#b5483a",
  questTurnIn: "#ffd166",
  questAvailable: "#f5b841",
  deadMuted: "#8a8177",
  heroFallback: "#4bd4aa",
  bossMinimap: "#ff5c3a",
  shadowInk: "#000000",
  minimapWall: "#5c4d3c",
  minimapWater: "#1f4254",
  minimapBridge: "#9c7b38",
  minimapFloor: "#363029",
  tileWater: "#12212b",
  tileBridge: "#6e5628",
  tileBossLocked: "#6e251c",
  tileBossOpen: "#1f5e4b",
  bossVulnerable: "#2eb08a",
  bossEnraged: "#e03e2f",
  hitFlash: "#ffffff",
  tileRoad: "#383129", tileSanctum: "#2c2420", tileShallowWater: "#193340",
  wallFaceLeft: "#1e1b18", wallFaceRight: "#2c2722", wallAoShadow: "rgba(0,0,0,0.34)",
  frostGlow: "#7fd4ff", acidGlow: "#8fe64a", chasmGlow: "#b170f5", ambushBeacon: "#ff7a36",
};

let cachedTheme: CanvasThemeTokens | null = null;

function readVar(styles: CSSStyleDeclaration, name: string, fallback: string): string {
  const value = styles.getPropertyValue(name).trim();
  return value || fallback;
}

export function getCanvasTheme(): CanvasThemeTokens {
  if (cachedTheme) return cachedTheme;
  if (typeof document === "undefined" || typeof getComputedStyle === "undefined") {
    return FALLBACK_THEME;
  }
  const styles = getComputedStyle(document.documentElement);
  cachedTheme = {
    bgCanvas: readVar(styles, "--bg-canvas", FALLBACK_THEME.bgCanvas),
    bgSurface: readVar(styles, "--bg-surface", FALLBACK_THEME.bgSurface),
    bgVoid: readVar(styles, "--bg-void", FALLBACK_THEME.bgVoid),
    borderSubtle: readVar(styles, "--border-subtle", FALLBACK_THEME.borderSubtle),
    borderGold: readVar(styles, "--border-gold", FALLBACK_THEME.borderGold),
    textPrimary: readVar(styles, "--text-primary", FALLBACK_THEME.textPrimary),
    textMuted: readVar(styles, "--text-muted", FALLBACK_THEME.textMuted),
    textGold: readVar(styles, "--text-gold", FALLBACK_THEME.textGold),
    textHighlight: FALLBACK_THEME.textHighlight,
    resHealth: readVar(styles, "--res-health", FALLBACK_THEME.resHealth),
    resEs: readVar(styles, "--res-es", FALLBACK_THEME.resEs),
    telegraphDanger: readVar(styles, "--telegraph-danger", FALLBACK_THEME.telegraphDanger),
    beneficialTeal: readVar(styles, "--beneficial-teal", FALLBACK_THEME.beneficialTeal),
    interactableGold: readVar(styles, "--interactable-gold", FALLBACK_THEME.interactableGold),
    dotViolet: readVar(styles, "--dot-violet", FALLBACK_THEME.dotViolet),
    rarityCommon: readVar(styles, "--rarity-common", FALLBACK_THEME.rarityCommon),
    rarityMagic: readVar(styles, "--rarity-magic", FALLBACK_THEME.rarityMagic),
    rarityRare: readVar(styles, "--rarity-rare", FALLBACK_THEME.rarityRare),
    rarityUnique: readVar(styles, "--rarity-unique", FALLBACK_THEME.rarityUnique),
    flameCrystal: FALLBACK_THEME.flameCrystal,
    damageLightning: FALLBACK_THEME.damageLightning,
    damageAcid: FALLBACK_THEME.damageAcid,
    allyCyan: FALLBACK_THEME.allyCyan,
    allyLabel: FALLBACK_THEME.allyLabel,
    hostileRing: FALLBACK_THEME.hostileRing,
    hostileNpc: FALLBACK_THEME.hostileNpc,
    questTurnIn: FALLBACK_THEME.questTurnIn,
    questAvailable: FALLBACK_THEME.questAvailable,
    deadMuted: FALLBACK_THEME.deadMuted,
    heroFallback: FALLBACK_THEME.heroFallback,
    bossMinimap: FALLBACK_THEME.bossMinimap,
    shadowInk: FALLBACK_THEME.shadowInk,
    minimapWall: FALLBACK_THEME.minimapWall,
    minimapWater: FALLBACK_THEME.minimapWater,
    minimapBridge: FALLBACK_THEME.minimapBridge,
    minimapFloor: FALLBACK_THEME.minimapFloor,
    tileWater: FALLBACK_THEME.tileWater,
    tileBridge: FALLBACK_THEME.tileBridge,
    tileBossLocked: FALLBACK_THEME.tileBossLocked,
    tileBossOpen: FALLBACK_THEME.tileBossOpen,
    bossVulnerable: readVar(styles, "--beneficial-teal", FALLBACK_THEME.bossVulnerable),
    bossEnraged: FALLBACK_THEME.bossEnraged,
    hitFlash: FALLBACK_THEME.hitFlash,
    tileRoad: FALLBACK_THEME.tileRoad, tileSanctum: FALLBACK_THEME.tileSanctum, tileShallowWater: FALLBACK_THEME.tileShallowWater,
    wallFaceLeft: FALLBACK_THEME.wallFaceLeft, wallFaceRight: FALLBACK_THEME.wallFaceRight, wallAoShadow: FALLBACK_THEME.wallAoShadow,
    frostGlow: FALLBACK_THEME.frostGlow, acidGlow: FALLBACK_THEME.acidGlow, chasmGlow: FALLBACK_THEME.chasmGlow, ambushBeacon: FALLBACK_THEME.ambushBeacon,
  };
  return cachedTheme;
}

export function invalidateCanvasThemeCache(): void {
  cachedTheme = null;
}
