<!--
  Replacement for water-ui Artwork: no watercolour. With `icon` the Lucide icon as line art,
  otherwise an empty placeholder of the size `class` gives. Reports `mode: none` once.
-->
<script lang="ts">
  import type { ArtworkAutoplay, ArtworkMode, ArtworkMotion, CropWindow, FitMode, IconArtworkSource, Surface } from '../types';
  import { reportNone, type PlayerProgressCallback, type PlayerReadyCallback, type PlayerStateCallback } from '../engine';

  interface Props {
    artwork?: string;
    icon?: IconArtworkSource;
    palette?: string;
    surface?: Surface;
    motion?: ArtworkMotion;
    mode?: ArtworkMode;
    autoplay?: ArtworkAutoplay;
    position?: 'relative' | 'absolute' | 'fixed' | 'sticky';
    fit?: FitMode;
    crop?: CropWindow;
    seed?: number;
    sizeHint?: number;
    durationMs?: number;
    tail?: number;
    priority?: boolean;
    releaseAfterFinish?: boolean;
    class?: string;
    onready?: PlayerReadyCallback;
    onstatechange?: PlayerStateCallback;
    onprogress?: PlayerProgressCallback;
    [key: string]: unknown;
  }

  let { icon, position, class: className = '', onstatechange }: Props = $props();

  $effect(() => reportNone(onstatechange));
</script>

<div class="wui-frame {className}" style:position={position} aria-hidden="true" role="presentation">
  {#if icon}
    <svg
      xmlns="http://www.w3.org/2000/svg"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      stroke-width="1.5"
      stroke-linecap="round"
      stroke-linejoin="round"
      style="display:block;width:100%;height:100%;opacity:0.55"
    >
      {#each icon.icon as [tag, attrs], i (i)}
        <svelte:element this={tag} xmlns="http://www.w3.org/2000/svg" {...attrs} />
      {/each}
    </svg>
  {/if}
</div>

<style>
  /* No specificity: a class of the app (absolute, fixed) wins. */
  :where(.wui-frame) {
    position: relative;
  }
</style>
