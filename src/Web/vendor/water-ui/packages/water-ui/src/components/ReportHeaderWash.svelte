<!-- Replacement for water-ui ReportHeaderWash: an empty layer behind the report header. -->
<script lang="ts">
  interface Props {
    name?: string;
    position?: 'relative' | 'absolute' | 'fixed' | 'sticky';
    class?: string;
    [key: string]: unknown;
  }

  let { position, class: className = '' }: Props = $props();
</script>

<div aria-hidden="true" style:position class="overflow-hidden {className}"></div>
