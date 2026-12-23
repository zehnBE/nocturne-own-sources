// Replacement for water-ui: types in the shape the Nocturne app uses them.

export type ArtworkId = string;
export type PaletteId = string;
export type Surface = 'light' | 'dark';
export type ArtworkMode = 'auto' | 'live' | 'baked' | 'static' | 'none';
export type ArtworkMotion = 'auto' | 'full' | 'reduced';
export type ArtworkAutoplay = 'once' | 'never' | 'loop' | 'visible';
export type FitMode = 'contain' | 'cover' | 'fill' | 'banner';
export type DetailLevel = 'small' | 'medium' | 'large';

export interface CropWindow {
  x: number;
  y: number;
  width: number;
  height: number;
}

/** Lucide icon data: a list of [tag, attributes]. */
export type IconNode = readonly (readonly [string, Readonly<Record<string, string | number | undefined>>])[];

export interface IconArtworkSource {
  icon: IconNode;
  name: string;
  [key: string]: unknown;
}

/** A paint step with its time. Without meaning here, kept for the types. */
export interface TimedOp {
  [key: string]: unknown;
}

export interface LiveClock {
  [key: string]: unknown;
}

/** Derives a fixed number from a text (FNV-1a, 31 bits). */
export function seedFromName(name: string): number {
  let hash = 0x811c9dc5;
  for (let i = 0; i < name.length; i++) {
    hash ^= name.charCodeAt(i);
    hash = Math.imul(hash, 0x01000193);
  }
  return (hash >>> 0) % 2_147_483_647;
}

/** Share at the end of a paint time in which nothing new is added. */
export const DEFAULT_TAIL = 0.5;
