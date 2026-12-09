<script lang="ts">
  import Icon from './Icon.svelte';
  import { avatarInitial } from '$lib/user';
  import type { Theme } from '$lib/theme';
  import type { CornerStyle } from '$lib/corners';

  interface Props {
    name: string;
    email?: string;
    theme: Theme;
    corners: CornerStyle;
    remainingMoney?: number;
    nextSalaryDate?: string;
    showFreshBaseline?: boolean;
    onThemeChange: (theme: Theme) => void;
    onCornersChange: (style: CornerStyle) => void;
    onFreshBaseline: (balance: string, salaryDate: string) => Promise<void>;
    onLogout: () => void;
  }

  let {
    name,
    email = '',
    theme,
    corners,
    remainingMoney = 0,
    nextSalaryDate = '',
    showFreshBaseline = false,
    onThemeChange,
    onCornersChange,
    onFreshBaseline,
    onLogout
  }: Props = $props();

  let open = $state(false);
  let root = $state<HTMLDivElement | null>(null);

  let baselineOpen = $state(false);
  let balance = $state('');
  let salaryDate = $state('');
  let baselineSaving = $state(false);
  let baselineError = $state('');
  let balanceInput = $state<HTMLInputElement | null>(null);

  const initial = $derived(avatarInitial(name));

  $effect(() => {
    if (!open) return;

    const onPointerDown = (event: PointerEvent) => {
      if (root && !root.contains(event.target as Node)) open = false;
    };
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') open = false;
    };

    document.addEventListener('pointerdown', onPointerDown);
    document.addEventListener('keydown', onKeyDown);
    return () => {
      document.removeEventListener('pointerdown', onPointerDown);
      document.removeEventListener('keydown', onKeyDown);
    };
  });

  $effect(() => {
    if (!baselineOpen) return;

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !baselineSaving) baselineOpen = false;
    };
    document.addEventListener('keydown', onKeyDown);
    return () => document.removeEventListener('keydown', onKeyDown);
  });

  $effect(() => {
    if (!baselineOpen) return;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    return () => {
      document.body.style.overflow = previousOverflow;
    };
  });

  $effect(() => {
    if (!baselineOpen) return;
    const frame = requestAnimationFrame(() => balanceInput?.focus());
    return () => cancelAnimationFrame(frame);
  });

  function chooseTheme(next: Theme) {
    onThemeChange(next);
  }

  function chooseCorners(next: CornerStyle) {
    onCornersChange(next);
  }

  function openBaseline() {
    open = false;
    baselineError = '';
    balance = remainingMoney ? String(remainingMoney) : '';
    salaryDate = nextSalaryDate ?? '';
    baselineOpen = true;
  }

  async function submitBaseline(event: SubmitEvent) {
    event.preventDefault();
    if (baselineSaving) return;

    if (!balance.trim() || Number.isNaN(Number(balance))) {
      baselineError = 'Enter the money you have now.';
      return;
    }

    baselineSaving = true;
    baselineError = '';
    try {
      await onFreshBaseline(balance, salaryDate);
      baselineOpen = false;
    } catch (error) {
      baselineError = error instanceof Error ? error.message : 'Could not start a new cycle.';
    } finally {
      baselineSaving = false;
    }
  }

  function handleLogout() {
    open = false;
    onLogout();
  }
</script>

<div class="relative" bind:this={root}>
  <button
    type="button"
    class="flex items-center gap-1.5 rounded-full border border-line bg-surface py-1 pl-1 pr-2 shadow-card transition hover:border-muted"
    aria-haspopup="menu"
    aria-expanded={open}
    aria-label="Account menu"
    title={name}
    onclick={() => (open = !open)}
  >
    <span class="grid h-8 w-8 place-items-center rounded-full bg-accent text-sm font-semibold leading-none text-accent-ink">
      {initial}
    </span>
    <Icon
      name="chevron-down"
      size={15}
      class={`text-muted transition-transform duration-200 ${open ? 'rotate-180' : ''}`}
    />
  </button>

  {#if open}
    <div
      class="absolute right-0 top-[calc(100%+8px)] z-50 w-64 overflow-hidden rounded-2xl border border-line bg-surface shadow-float"
      role="menu"
      aria-label="Account"
    >
      <div class="border-b border-line px-4 py-3">
        <p class="truncate text-sm font-semibold text-ink">{name}</p>
        {#if email}
          <p class="mt-0.5 truncate text-xs text-muted">{email}</p>
        {/if}
      </div>

      <div class="px-3 py-3">
        <p class="mb-2 flex items-center gap-1.5 px-1 text-[11px] font-semibold uppercase tracking-[0.12em] text-muted">
          <Icon name="settings" size={13} />
          Appearance
        </p>
        <div class="grid grid-cols-2 gap-1 rounded-xl bg-raised p-1" role="group" aria-label="Theme">
          <button
            type="button"
            class={`flex items-center justify-center gap-1.5 rounded-lg px-2 py-2 text-sm font-medium transition ${
              theme === 'light' ? 'bg-surface text-ink shadow-sm' : 'text-muted hover:text-ink'
            }`}
            aria-pressed={theme === 'light'}
            onclick={() => chooseTheme('light')}
          >
            <Icon name="weather-sunny" size={16} />
            Light
          </button>
          <button
            type="button"
            class={`flex items-center justify-center gap-1.5 rounded-lg px-2 py-2 text-sm font-medium transition ${
              theme === 'dark' ? 'bg-surface text-ink shadow-sm' : 'text-muted hover:text-ink'
            }`}
            aria-pressed={theme === 'dark'}
            onclick={() => chooseTheme('dark')}
          >
            <Icon name="weather-moon" size={16} />
            Dark
          </button>
        </div>

        <p class="mb-2 mt-3 flex items-center gap-1.5 px-1 text-[11px] font-semibold uppercase tracking-[0.12em] text-muted">
          <Icon name="settings" size={13} />
          Edges
        </p>
        <div class="grid grid-cols-2 gap-1 rounded-xl bg-raised p-1" role="group" aria-label="Corner style">
          <button
            type="button"
            class={`flex items-center justify-center gap-1.5 rounded-lg px-2 py-2 text-sm font-medium transition ${
              corners === 'rounded' ? 'bg-surface text-ink shadow-sm' : 'text-muted hover:text-ink'
            }`}
            aria-pressed={corners === 'rounded'}
            onclick={() => chooseCorners('rounded')}
          >
            <span class="h-3.5 w-3.5 rounded-[4px] border-2 border-current" aria-hidden="true"></span>
            Rounded
          </button>
          <button
            type="button"
            class={`flex items-center justify-center gap-1.5 rounded-lg px-2 py-2 text-sm font-medium transition ${
              corners === 'sharp' ? 'bg-surface text-ink shadow-sm' : 'text-muted hover:text-ink'
            }`}
            aria-pressed={corners === 'sharp'}
            onclick={() => chooseCorners('sharp')}
          >
            <span class="h-3.5 w-3.5 border-2 border-current" aria-hidden="true"></span>
            Sharp
          </button>
        </div>
      </div>

      {#if showFreshBaseline}
        <div class="border-t border-line p-1.5">
          <button
            type="button"
            class="flex w-full items-center gap-2.5 rounded-xl px-3 py-2.5 text-left text-sm font-medium text-ink transition hover:bg-raised"
            role="menuitem"
            onclick={openBaseline}
          >
            <Icon name="refresh" size={18} class="text-muted" />
            Fresh baseline
          </button>
        </div>
      {/if}

      <div class="border-t border-line p-1.5">
        <button
          type="button"
          class="flex w-full items-center gap-2.5 rounded-xl px-3 py-2.5 text-left text-sm font-medium text-danger transition hover:bg-danger-soft"
          role="menuitem"
          onclick={handleLogout}
        >
          <Icon name="sign-out" size={18} />
          Log out
        </button>
      </div>
    </div>
  {/if}
</div>

{#if baselineOpen}
  <div class="fixed inset-0 z-[60] flex items-end justify-center p-4 sm:items-center">
    <button
      type="button"
      class="absolute inset-0 cursor-default bg-black/60"
      tabindex="-1"
      aria-label="Close fresh baseline"
      onclick={() => {
        if (!baselineSaving) baselineOpen = false;
      }}
    ></button>

    <div
      class="relative w-full max-w-md rounded-3xl border border-line bg-surface p-5 shadow-float"
      role="dialog"
      aria-modal="true"
      aria-labelledby="fresh-baseline-title"
    >
      <div class="flex items-start justify-between gap-3">
        <div>
          <h2 id="fresh-baseline-title" class="flex items-center gap-2 text-lg font-semibold text-ink">
            <Icon name="refresh" size={18} class="text-accent" />
            Fresh baseline
          </h2>
          <p class="mt-1 text-sm text-muted">
            Set the money you actually have now and start a clean cycle. Your salary settings stay the same.
          </p>
        </div>
        <button
          type="button"
          class="icon-btn shrink-0"
          aria-label="Close"
          disabled={baselineSaving}
          onclick={() => (baselineOpen = false)}
        >
          <Icon name="dismiss" size={18} />
        </button>
      </div>

      <form class="mt-4 grid gap-3" onsubmit={submitBaseline}>
        <label class="grid gap-1.5">
          <span class="text-sm font-medium text-ink">Current money</span>
          <input
            class="field"
            bind:this={balanceInput}
            bind:value={balance}
            inputmode="decimal"
            autocomplete="off"
            placeholder="0"
            required
          />
        </label>

        <label class="grid gap-1.5">
          <span class="text-sm font-medium text-ink">Next salary date</span>
          <input class="field" bind:value={salaryDate} type="date" />
        </label>

        {#if baselineError}
          <p class="flex items-start gap-2 rounded-xl bg-danger-soft p-3 text-sm text-danger">
            <Icon name="warning" size={16} class="mt-0.5 shrink-0" />
            {baselineError}
          </p>
        {/if}

        <div class="mt-1 flex gap-2">
          <button
            type="button"
            class="btn-soft flex-1 whitespace-nowrap px-3 disabled:cursor-not-allowed disabled:opacity-60"
            disabled={baselineSaving}
            onclick={() => (baselineOpen = false)}
          >
            Cancel
          </button>
          <button
            class="btn-primary flex-1 whitespace-nowrap px-3 disabled:cursor-not-allowed disabled:opacity-60"
            disabled={baselineSaving}
          >
            {#if baselineSaving}
              <Icon name="refresh" size={16} class="animate-spin" />
              Starting…
            {:else}
              Start cycle
            {/if}
          </button>
        </div>
      </form>
    </div>
  </div>
{/if}
