<script lang="ts">
  import { onMount } from 'svelte';
  import { goto } from '$app/navigation';
  import { loadPreferences, savePreferences } from '$lib/preferences';

  let preferences = loadPreferences();

  onMount(() => {
    applyTheme();
  });

  function persist() {
    savePreferences(preferences);
    applyTheme();
  }

  function applyTheme() {
    document.documentElement.classList.toggle('dark', preferences.darkTheme);
  }
</script>

<main class="min-h-screen bg-calm-50 p-4 text-slate-800 dark:bg-slate-900 dark:text-slate-100">
  <div class="mx-auto max-w-md rounded-3xl bg-white p-5 shadow-sm dark:bg-slate-800">
    <div class="mb-4 flex items-center justify-between">
      <h1 class="text-xl font-semibold">Settings</h1>
      <button class="rounded-xl bg-slate-100 px-3 py-2 text-sm dark:bg-slate-700" on:click={() => goto('/')}>Back</button>
    </div>

    <section class="space-y-4">
      <label class="block">
        <p class="mb-1 text-sm">App language</p>
        <select class="w-full rounded-xl border p-2 dark:border-slate-600 dark:bg-slate-900" bind:value={preferences.language} on:change={persist}>
          <option>English</option>
        </select>
      </label>

      <label class="flex items-center justify-between rounded-xl border p-3 dark:border-slate-600">
        <span>Enable dark theme</span>
        <input type="checkbox" bind:checked={preferences.darkTheme} on:change={persist} />
      </label>

      <div class="rounded-xl border p-3 dark:border-slate-600">
        <p class="mb-2 font-medium">Graph selections</p>
        <label class="flex items-center justify-between py-1"><span>Daily usage graph</span><input type="checkbox" bind:checked={preferences.showDailyUsageGraph} on:change={persist} /></label>
        <label class="flex items-center justify-between py-1"><span>Daily allowance drift graph</span><input type="checkbox" bind:checked={preferences.showAllowanceGraph} on:change={persist} /></label>
      </div>

      <div class="rounded-xl border p-3 dark:border-slate-600">
        <p class="mb-2 font-medium">Badge toggle</p>
        <label class="flex items-center justify-between py-1"><span>Salary in</span><input type="checkbox" bind:checked={preferences.showBadgeSalaryIn} on:change={persist} /></label>
        <label class="flex items-center justify-between py-1"><span>Daily budget</span><input type="checkbox" bind:checked={preferences.showBadgeDailyBudget} on:change={persist} /></label>
        <label class="flex items-center justify-between py-1"><span>Salary date</span><input type="checkbox" bind:checked={preferences.showBadgeSalaryDate} on:change={persist} /></label>
        <label class="flex items-center justify-between py-1"><span>Projection</span><input type="checkbox" bind:checked={preferences.showBadgeProjection} on:change={persist} /></label>
      </div>

      <div class="rounded-xl border p-3 text-sm text-slate-500 dark:border-slate-600 dark:text-slate-300">End cycle settings: coming soon.</div>
      <label class="flex items-center justify-between rounded-xl border p-3 dark:border-slate-600">
        <span>Fresh baseline settings (Begin new cycle)</span>
        <input type="checkbox" bind:checked={preferences.defaultFreshBaseline} on:change={persist} />
      </label>
    </section>
  </div>
</main>
