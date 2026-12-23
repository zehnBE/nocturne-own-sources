<!-- Replacement for water-ui ConfirmationBackground: no background picture, only the layer. -->
<script lang="ts">
  interface Props {
    class?: string;
    [key: string]: unknown;
  }

  let { class: className = '' }: Props = $props();
</script>

<div
  aria-hidden="true"
  class={className}
  style="pointer-events:none;position:absolute;inset:0;overflow:hidden;border-radius:inherit"
></div>
