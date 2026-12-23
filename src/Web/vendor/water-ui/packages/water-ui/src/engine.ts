// Replacement for water-ui: engine, players and appearance setting without graphics.
import type { CropWindow, IconArtworkSource, LiveClock, Surface, TimedOp } from './types';

export interface PlayerState {
  /** What draws. Always `none` here: there are no graphics. */
  mode: 'pending' | 'live' | 'baked' | 'static' | 'none';
  motion: 'full' | 'reduced';
  playing?: boolean;
  seeking?: boolean;
  finished: boolean;
  progress: number;
  easedProgress?: number;
  error?: Error;
}

/** The state every player of the replacement reports. */
export const NONE_STATE: PlayerState = Object.freeze({
  mode: 'none',
  motion: 'reduced',
  playing: false,
  seeking: false,
  finished: true,
  progress: 1,
  easedProgress: 1,
}) as PlayerState;

export interface ArtworkPlayer {
  readonly state: PlayerState;
  paint(ops: readonly TimedOp[], clock?: LiveClock): void;
  play(): void;
  seekTo(progress: number): void;
  finishImmediately(): void;
  on(event: string, callback: () => void): () => void;
  dispose(): void;
}

export type PlayerReadyCallback = (player: ArtworkPlayer) => void | (() => void);
export type PlayerStateCallback = (state: PlayerState) => void;
export type PlayerProgressCallback = (progress: number, eased?: boolean) => void;

/** Compute module of the original engine; there is none here, the type stays for callers. */
export interface WasmModule {
  catalogueScene(...args: unknown[]): string;
  [key: string]: (...args: unknown[]) => unknown;
}

export interface MountOptions {
  artwork?: string;
  icon?: IconArtworkSource;
  scene?: (module: WasmModule, width: number, height: number, dpr: number) => string;
  crop?: CropWindow | ((width: number, height: number) => CropWindow);
  surface?: Surface;
  onReady?: PlayerReadyCallback;
  onStateChange?: PlayerStateCallback;
  onProgress?: PlayerProgressCallback;
  blendTicks?: boolean;
  [key: string]: unknown;
}

/** Reports `none` once, after the current tick (asynchronous like the original engine). */
export function reportNone(onStateChange: PlayerStateCallback | undefined): () => void {
  let active = true;
  queueMicrotask(() => {
    if (active) onStateChange?.(NONE_STATE);
  });
  return () => {
    active = false;
  };
}

/** Starts no player: reports `none`, `onReady` never comes. */
export function mountPlayer(_frame: HTMLElement, _canvas: HTMLCanvasElement, options: MountOptions): () => void {
  return reportNone(options.onStateChange);
}

/** Light or dark, as the page is shown now. */
export function hostSurface(): Surface {
  if (typeof document !== 'undefined') {
    const root = document.documentElement;
    if (root.classList.contains('dark')) return 'dark';
    if (root.classList.contains('light')) return 'light';
  }
  if (typeof matchMedia === 'function' && matchMedia('(prefers-color-scheme: dark)').matches) return 'dark';
  return 'light';
}

/** Calls `onchange` when light/dark changes. Returns the unsubscribe function. */
export function watchSurface(onchange: (surface: Surface) => void): () => void {
  if (typeof document === 'undefined') return () => {};
  let current = hostSurface();
  const check = () => {
    const next = hostSurface();
    if (next !== current) {
      current = next;
      onchange(next);
    }
  };
  const observer = new MutationObserver(check);
  observer.observe(document.documentElement, { attributes: true, attributeFilter: ['class', 'style'] });
  const query = typeof matchMedia === 'function' ? matchMedia('(prefers-color-scheme: dark)') : undefined;
  query?.addEventListener('change', check);
  return () => {
    observer.disconnect();
    query?.removeEventListener('change', check);
  };
}

export interface EngineHost {
  readonly ready: boolean;
  readonly booting: boolean;
  warm(): Promise<void>;
  whenNotBooting(): Promise<void>;
}

const host: EngineHost = {
  ready: true,
  booting: false,
  warm: () => Promise.resolve(),
  whenNotBooting: () => Promise.resolve(),
};

/** The replacement engine: always ready, never starts, draws nothing. */
export function getEngineHost(): EngineHost {
  return host;
}

/** Delay after which the app warms up the engine. */
export const WARM_IDLE_TIMEOUT_MS = 3000;

export type Presentation = 'animated' | 'still' | 'off';
export const PRESENTATIONS: readonly Presentation[] = ['animated', 'still', 'off'];

let presentation: Presentation = 'animated';

export function getPresentation(): Presentation {
  return presentation;
}

export function setPresentation(value: Presentation): void {
  presentation = value;
}

/** The app draws nothing from this; the palette is only a name. */
export function defaultPaletteFor(_artwork: string): string {
  return 'water';
}

/** Scene for a glucose bloom; never called here (no player starts). */
export function bloomScene(_module: WasmModule, _width: number, _height: number, _options: Record<string, unknown>): string {
  return '';
}

/** Suitcase scene of the packing tool; never called here. */
export interface PackingSuitcase {
  pack(category: string, stillUnpacked: number): TimedOp[];
  unpack(): TimedOp[];
  countChanged(stillUnpacked: number): TimedOp[];
}

export function packingSuitcaseScene(
  _module: WasmModule,
  _width: number,
  _height: number,
  _options: Record<string, unknown>
): { sceneJson: string; painter: PackingSuitcase } {
  return { sceneJson: '', painter: { pack: () => [], unpack: () => [], countChanged: () => [] } };
}

export const PACKING_LIVE_CLOCK: LiveClock = {};
