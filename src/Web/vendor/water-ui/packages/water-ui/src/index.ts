// Replacement for water-ui (see README.md): the exports the Nocturne app uses.
export { default as Artwork } from './components/Artwork.svelte';
export { default as AvatarWash } from './components/AvatarWash.svelte';
export { default as ConfirmationBackground } from './components/ConfirmationBackground.svelte';
export { default as DropGroup } from './components/DropGroup.svelte';
export { default as DropSurface } from './components/DropSurface.svelte';
export { default as PaintedUnderline } from './components/PaintedUnderline.svelte';
export { default as ReportHeaderWash } from './components/ReportHeaderWash.svelte';
export { default as SelectionEdge } from './components/SelectionEdge.svelte';

export type {
  ArtworkAutoplay,
  ArtworkId,
  ArtworkMode,
  ArtworkMotion,
  CropWindow,
  DetailLevel,
  FitMode,
  IconArtworkSource,
  IconNode,
  LiveClock,
  PaletteId,
  Surface,
  TimedOp,
} from './types';
export { DEFAULT_TAIL, seedFromName } from './types';

export type {
  ArtworkPlayer,
  EngineHost,
  MountOptions,
  PackingSuitcase,
  PlayerProgressCallback,
  PlayerReadyCallback,
  PlayerState,
  PlayerStateCallback,
  Presentation,
  WasmModule,
} from './engine';
export {
  PACKING_LIVE_CLOCK,
  PRESENTATIONS,
  WARM_IDLE_TIMEOUT_MS,
  bloomScene,
  defaultPaletteFor,
  getEngineHost,
  getPresentation,
  hostSurface,
  mountPlayer,
  packingSuitcaseScene,
  setPresentation,
  watchSurface,
} from './engine';
