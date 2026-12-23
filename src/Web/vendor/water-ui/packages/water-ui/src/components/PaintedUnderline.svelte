<!-- Replacement for water-ui PaintedUnderline: a plain line under the active tab. -->
<script lang="ts">
  interface Props {
    active?: boolean;
    class?: string;
    [key: string]: unknown;
  }

  let { active = false, class: className = '' }: Props = $props();
</script>

<span
  aria-hidden="true"
  class={className}
  style="pointer-events:none;position:absolute;left:0;right:0;bottom:0;height:2px;border-radius:9999px;background:currentColor;transition:opacity 150ms ease-out"
  style:opacity={active ? 0.8 : 0}
></span>
