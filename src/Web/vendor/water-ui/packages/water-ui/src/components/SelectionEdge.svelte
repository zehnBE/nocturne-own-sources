<!-- Replacement for water-ui SelectionEdge: a narrow bar at the selected item. -->
<script lang="ts">
  interface Props {
    active?: boolean;
    side?: 'left' | 'top';
    class?: string;
    [key: string]: unknown;
  }

  let { active = false, side = 'left', class: className = '' }: Props = $props();
</script>

<span
  aria-hidden="true"
  class={className}
  style="pointer-events:none;position:absolute;border-radius:9999px;background:var(--primary, currentColor);transition:opacity 150ms ease-out"
  style:top={side === 'left' ? '0.25rem' : '0'}
  style:bottom={side === 'left' ? '0.25rem' : undefined}
  style:left="0"
  style:right={side === 'left' ? undefined : '0'}
  style:width={side === 'left' ? '3px' : undefined}
  style:height={side === 'left' ? undefined : '3px'}
  style:opacity={active ? 1 : 0}
></span>
