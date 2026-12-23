<!--
  Replacement for water-ui DropSurface: the element (link, button, div) with its attributes and
  the children inside, without paint drops. The paint parameters are accepted and ignored.
-->
<script lang="ts">
  import type { Snippet } from 'svelte';

  interface Props {
    as?: string;
    class?: string;
    contentClass?: string;
    children: Snippet;
    [key: string]: unknown;
  }

  let {
    as = 'div',
    class: className = '',
    contentClass = '',
    children,
    index: _index,
    name: _name,
    trigger: _trigger,
    selected: _selected,
    shown: _shown,
    peak: _peak,
    fonts: _fonts,
    motion: _motion,
    palette: _palette,
    tintSurface: _tintSurface,
    progress: _progress,
    revealMs: _revealMs,
    exitMs: _exitMs,
    generation: _generation,
    surface: _surface,
    deposit: _deposit,
    kind: _kind,
    spatter: _spatter,
    intensity: _intensity,
    onresolved: _onresolved,
    ...rest
  }: Props = $props();
</script>

<svelte:element
  this={as}
  role={as === 'div' ? 'presentation' : undefined}
  {...rest}
  class="relative isolate overflow-hidden {className}"
>
  <div class="relative z-10 {contentClass}">
    {@render children()}
  </div>
</svelte:element>
