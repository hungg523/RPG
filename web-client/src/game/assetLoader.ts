type ImageEntry = {
  img: HTMLImageElement;
  loaded: boolean;
  failed: boolean;
};

export type AssetCategory =
  | "tileset"
  | "biomeGround"
  | "biomeCliff"
  | "landmark"
  | "decor"
  | "combatant"
  | "skill"
  | "support"
  | "item"
  | "unique"
  | "currency"
  | "component"
  | "prop"
  | "npc"
  | "portrait"
  | "uiIcon";

const cache = new Map<string, ImageEntry>();

export function getImageUrlForAsset(category: AssetCategory, id: string): string {
  switch (category) {
    case "tileset":
      return `/assets/tilesets/tileset_${id}.png`;
    case "biomeGround":
      return `/assets/biomes/ground_${id}.png`;
    case "biomeCliff":
      return `/assets/biomes/cliff_${id}.png`;
    case "landmark":
      return `/assets/landmarks/LANDMARK_${id}.png`;
    case "decor":
      return `/assets/decors/DECOR_${id}.png`;
    case "combatant":
      return `/assets/sprites/combatants/${id}.png`;
    case "skill":
      return `/assets/icons/skills/${id}.png`;
    case "support":
      return `/assets/icons/supports/${id}.png`;
    case "unique":
      return `/assets/icons/uniques/${id}.png`;
    case "currency":
      return `/assets/icons/currencies/${id}.png`;
    case "component":
      return `/assets/icons/components/${id}.png`;
    case "prop":
      return `/assets/sprites/props/${id}.png`;
    case "npc":
      return `/assets/sprites/npcs/${id}.png`;
    case "portrait":
      return `/assets/sprites/portraits/${id}.png`;
    case "uiIcon":
      return `/assets/icons/ui/${id}.png`;
    case "item":
    default:
      return `/assets/icons/items/${id}.png`;
  }
}

export function getOrLoadImage(url: string): HTMLImageElement | null {
  let entry = cache.get(url);
  if (!entry) {
    const img = new Image();
    entry = { img, loaded: false, failed: false };
    img.onload = () => {
      if (entry) entry.loaded = true;
    };
    img.onerror = () => {
      if (entry) entry.failed = true;
    };
    img.src = url;
    cache.set(url, entry);
  }
  return entry.loaded && !entry.failed ? entry.img : null;
}

/** Loads every URL into the shared cache; resolves once each has loaded or failed. */
export function preloadImages(urls: string[], onEach?: () => void): Promise<void> {
  return Promise.all(
    [...new Set(urls)].map(
      (url) =>
        new Promise<void>((resolve) => {
          getOrLoadImage(url);
          const entry = cache.get(url)!;
          const done = () => {
            onEach?.();
            resolve();
          };
          if (entry.loaded || entry.failed) done();
          else {
            entry.img.addEventListener("load", done, { once: true });
            entry.img.addEventListener("error", done, { once: true });
          }
        })
    )
  ).then(() => undefined);
}

export function getHeroSheetUrl(archetype: string): string {
  const spriteId = HERO_SPRITE_BY_ARCHETYPE[(archetype ?? "").toUpperCase()] ?? "HERO_ASHWALKER_MALE";
  return `/assets/sprites/sheets/${spriteId}_SHEET.png`;
}

export function getTilesetImage(id: string): HTMLImageElement | null {
  return getOrLoadImage(getImageUrlForAsset("tileset", id));
}

export function getBiomeGroundImage(biome: string): HTMLImageElement | null {
  return getOrLoadImage(getImageUrlForAsset("biomeGround", biome));
}

export function getBiomeCliffImage(biome: string, variant: number): HTMLImageElement | null {
  return getOrLoadImage(getImageUrlForAsset("biomeCliff", `${biome}_${variant}`));
}

export function getLandmarkImage(sceneKind: string): HTMLImageElement | null {
  return getOrLoadImage(getImageUrlForAsset("landmark", sceneKind));
}

export function getDecorImage(family: string, variant: number): HTMLImageElement | null {
  return getOrLoadImage(getImageUrlForAsset("decor", `${family}_${variant}`));
}

export function getCombatantImage(id: string): HTMLImageElement | null {
  return getOrLoadImage(getImageUrlForAsset("combatant", id));
}

export function getPortraitUrl(id: string): string {
  return getImageUrlForAsset("portrait", id);
}

export function getPortraitImage(id: string): HTMLImageElement | null {
  if (!id) return null;
  return getOrLoadImage(getPortraitUrl(id));
}

export function getSupportUrl(id: string): string {
  return getImageUrlForAsset("support", id);
}

export function getSupportImage(id: string): HTMLImageElement | null {
  if (!id) return null;
  return getOrLoadImage(getSupportUrl(id));
}

export function getItemImage(baseItemId: string, uniqueId?: string | null): HTMLImageElement | null {
  if (uniqueId) {
    const u = getOrLoadImage(getImageUrlForAsset("unique", uniqueId));
    if (u) return u;
  }
  return getOrLoadImage(getImageUrlForAsset("item", baseItemId));
}

export function getCurrencyImage(id: string): HTMLImageElement | null {
  return getOrLoadImage(getImageUrlForAsset("currency", id));
}

export function getComponentImage(id: string): HTMLImageElement | null {
  return getOrLoadImage(getImageUrlForAsset("component", id));
}

export function getPropImage(id: string): HTMLImageElement | null {
  return getOrLoadImage(getImageUrlForAsset("prop", id));
}

export function getNpcSpriteImage(spriteId: string): HTMLImageElement | null {
  if (!spriteId) return null;
  if (spriteId.startsWith("PROP_")) return getPropImage(spriteId);
  return getOrLoadImage(getImageUrlForAsset("npc", spriteId));
}

const HERO_SPRITE_BY_ARCHETYPE: Record<string, string> = {
  ASHWALKER_MALE: "HERO_ASHWALKER_MALE",
  ASHWALKER_FEMALE: "HERO_ASHWALKER_FEMALE",
  ASHWALKER: "HERO_ASHWALKER_MALE",
  ASSASSIN: "HERO_ASSASSIN",
  VANGUARD: "HERO_VANGUARD",
  ARCANIST: "HERO_ARCANIST",
};

export function getHeroPortraitUrl(archetype: string): string {
  const spriteId = HERO_SPRITE_BY_ARCHETYPE[(archetype ?? "").toUpperCase()] ?? "HERO_ASHWALKER_MALE";
  return getImageUrlForAsset("combatant", spriteId);
}

export function getHeroSpriteImage(archetype: string): HTMLImageElement | null {
  const spriteId = HERO_SPRITE_BY_ARCHETYPE[(archetype ?? "").toUpperCase()];
  if (spriteId) {
    const img = getCombatantImage(spriteId);
    if (img) return img;
  }
  return getCombatantImage("HERO_ASHWALKER");
}

export function getHeroSheetImage(archetype: string): HTMLImageElement | null {
  const key = (archetype ?? "").toUpperCase();
  const spriteId = HERO_SPRITE_BY_ARCHETYPE[key] ?? "HERO_ASHWALKER_MALE";
  const img = getOrLoadImage(`/assets/sprites/sheets/${spriteId}_SHEET.png`);
  if (img) return img;
  return spriteId.startsWith("HERO_ASHWALKER")
    ? getOrLoadImage("/assets/sprites/sheets/HERO_ASSASSIN_SHEET.png")
    : null;
}
