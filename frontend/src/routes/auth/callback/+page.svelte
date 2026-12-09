<script lang="ts">
  import { onMount } from 'svelte';
  import { completeOidcLogin } from '$lib/auth';
  import Icon from '$lib/components/Icon.svelte';

  let status = 'Finishing login…';
  let failed = false;

  onMount(async () => {
    try {
      const code = new URL(location.href).searchParams.get('code');
      if (!code) throw new Error('OIDC callback did not include a code.');
      await completeOidcLogin(code);
      location.href = '/';
    } catch (error) {
      failed = true;
      status = error instanceof Error ? error.message : 'Login failed.';
    }
  });
</script>

<main class="flex min-h-screen items-center justify-center bg-base p-6 text-center">
  <div class="card flex items-center gap-3 p-6 text-left">
    <Icon
      name={failed ? 'warning' : 'refresh'}
      size={20}
      class={failed ? 'shrink-0 text-danger' : 'shrink-0 animate-spin text-accent'}
    />
    <p class="text-sm font-semibold text-ink">{status}</p>
  </div>
</main>
