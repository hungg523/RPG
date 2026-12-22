export interface CanvasThemeTokens {
  bgCanvas: string;
  bgSurface: string;
  borderSubtle: string;
  borderGold: string;
  textPrimary: string;
  textMuted: string;
  textGold: string;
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
}

const FALLBACK_THEME: CanvasThemeTokens = {
  bgCanvas: "#0e0c0b",
  bgSurface: "#171411",
  borderSubtle: "#4f4234",
  borderGold: "#c8a24f",
  textPrimary: "#ede7db",
  textMuted: "#b2a89a",
  textGold: "#e8c36a",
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
    borderSubtle: readVar(styles, "--border-subtle", FALLBACK_THEME.borderSubtle),
    borderGold: readVar(styles, "--border-gold", FALLBACK_THEME.borderGold),
    textPrimary: readVar(styles, "--text-primary", FALLBACK_THEME.textPrimary),
    textMuted: readVar(styles, "--text-muted", FALLBACK_THEME.textMuted),
    textGold: readVar(styles, "--text-gold", FALLBACK_THEME.textGold),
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
  };
  return cachedTheme;
}

export function invalidateCanvasThemeCache(): void {
  cachedTheme = null;
}
