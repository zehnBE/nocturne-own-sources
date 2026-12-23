<!-- Replacement for water-ui AvatarWash: a plain circle of size `size`. -->
<script lang="ts">
  interface Props {
    name?: string;
    size?: number;
    class?: string;
    [key: string]: unknown;
  }

  let { size = 40, class: className = '' }: Props = $props();
</script>

<span
  aria-hidden="true"
  class={className}
  style="position:relative;display:inline-flex;flex-shrink:0;overflow:hidden;border-radius:9999px;background:currentColor;opacity:0.15"
  style:width="{size}px"
  style:height="{size}px"
></span>
