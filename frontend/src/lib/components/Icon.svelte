<script lang="ts">
  import { ICON_PATHS, type IconName } from '$lib/icons';

  interface Props {
    name: IconName;
    /** Icon size in pixels. Defaults to 24. */
    size?: number;
    /** Classes applied to the svg element. */
    class?: string;
    /** Set when the icon carries meaning on its own (otherwise it is aria-hidden). */
    label?: string;
  }

  let { name, size = 24, class: className = '', label }: Props = $props();
</script>

<svg
  xmlns="http://www.w3.org/2000/svg"
  viewBox="0 0 24 24"
  width={size}
  height={size}
  fill="currentColor"
  class={className}
  focusable="false"
  role={label ? 'img' : undefined}
  aria-label={label}
  aria-hidden={label ? undefined : 'true'}
>
  {#each ICON_PATHS[name] as d}
    <path {d} />
  {/each}
</svg>
