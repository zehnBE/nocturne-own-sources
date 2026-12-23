<!-- Replacement for water-ui DropGroup: only the children. -->
<script lang="ts">
  import type { Snippet } from 'svelte';

  interface Props {
    name?: string;
    children: Snippet;
    [key: string]: unknown;
  }

  let { children }: Props = $props();
</script>

{@render children()}
