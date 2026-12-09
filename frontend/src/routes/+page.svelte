<script lang="ts">
  import { onMount } from 'svelte';
  import { apiFetch, beginOidcLogin, getToken, logout } from '$lib/auth';
  import type { StoredUser } from '$lib/auth';
  import { getCurrentUser } from '$lib/user';
  import { applyTheme, getTheme } from '$lib/theme';
  import type { Theme } from '$lib/theme';
  import { applyCorners, getCorners } from '$lib/corners';
  import type { CornerStyle } from '$lib/corners';
  import AccountBadge from '$lib/components/AccountBadge.svelte';
  import AllowanceChart from '$lib/components/AllowanceChart.svelte';
  import Icon from '$lib/components/Icon.svelte';
  import type { DashboardDto, TransactionDto, TransactionType } from '$lib/types';

  let dashboard: DashboardDto | null = null;
  let currentUser: StoredUser | null = null;
  let theme: Theme = 'light';
  let corners: CornerStyle = 'rounded';
  let loading = true;
  let error = '';
  let amount = '';
  let note = '';
  let type = 'Expense';
  let editId: string | null = null;
  let editAmount = '';
  let editNote = '';
  let editDate = '';
  let editType = 'Expense';
  let cycleBalance = '';
  let cycleSalaryDate = '';
  let cycleMode = 'FixedDate';
  let cycleFixedDay = '1';
  let cycleCurrency = '฿';

  const today = new Date().toISOString().slice(0, 10);

  onMount(() => {
    theme = getTheme();
    corners = getCorners();
    currentUser = getCurrentUser();
    void load();
  });

  async function load() {
    loading = true;
    error = '';
    if (!getToken()) {
      loading = false;
      return;
    }
    try {
      dashboard = await apiFetch<DashboardDto>('/api/dashboard');
    } catch (err) {
      error = err instanceof Error ? err.message : 'Could not load dashboard.';
    } finally {
      loading = false;
    }
  }

  async function addTransaction() {
    if (!amount) return;
    await apiFetch('/api/transactions', {
      method: 'POST',
      body: JSON.stringify({ amount: Number(amount), note, transactionDate: today, type })
    });
    amount = '';
    note = '';
    await load();
  }

  function startEdit(transaction: TransactionDto) {
    editId = transaction.id;
    editAmount = String(transaction.amount);
    editNote = transaction.note;
    editDate = transaction.transactionDate;
    editType = isIncome(transaction.type) ? 'Income' : 'Expense';
  }

  async function saveEdit() {
    if (!editId) return;
    await apiFetch(`/api/transactions/${editId}`, {
      method: 'PUT',
      body: JSON.stringify({ amount: Number(editAmount), note: editNote, transactionDate: editDate, type: editType })
    });
    editId = null;
    await load();
  }

  async function deleteTransaction(id: string) {
    await apiFetch(`/api/transactions/${id}`, { method: 'DELETE' });
    await load();
  }

  async function startCycle() {
    await apiFetch('/api/cycles', {
      method: 'POST',
      body: JSON.stringify({
        startingBalance: Number(cycleBalance),
        startDate: today,
        nextSalaryDate: cycleSalaryDate || null,
        salaryCycleMode: cycleMode,
        fixedSalaryDay: Number(cycleFixedDay),
        biweeklyAnchorDate: cycleSalaryDate || null,
        lastWeekday: 5,
        currencySymbol: cycleCurrency
      })
    });
    await load();
  }

  async function startFreshCycle(balance: string, salaryDate: string) {
    const salaryCycle = dashboard?.cycle;
    await apiFetch('/api/cycles', {
      method: 'POST',
      body: JSON.stringify({
        startingBalance: Number(balance),
        startDate: today,
        nextSalaryDate: salaryDate || salaryCycle?.nextSalaryDate || null,
        salaryCycleMode: salaryCycle?.salaryCycleMode ?? 'FixedDate',
        fixedSalaryDay: salaryCycle?.fixedSalaryDay ?? 1,
        biweeklyAnchorDate: salaryDate || salaryCycle?.biweeklyAnchorDate || null,
        lastWeekday: salaryCycle?.lastWeekday ?? 5,
        currencySymbol: salaryCycle?.currencySymbol ?? cycleCurrency
      })
    });
    await load();
  }

  function changeTheme(next: Theme) {
    theme = next;
    applyTheme(next);
  }

  function changeCorners(next: CornerStyle) {
    corners = next;
    applyCorners(next);
  }

  function handleLogout() {
    logout();
    currentUser = null;
    dashboard = null;
    error = '';
  }

  function isIncome(value: TransactionType): boolean {
    return value === 'Income' || value === 1;
  }

  function money(value: number | undefined) {
    return `${Number(value ?? 0).toLocaleString(undefined, { maximumFractionDigits: 2 })}${dashboard?.cycle?.currencySymbol ?? cycleCurrency}`;
  }

  function moneyPrefix(value: number | undefined) {
    return `${dashboard?.cycle?.currencySymbol ?? cycleCurrency}${Number(value ?? 0).toLocaleString(undefined, { maximumFractionDigits: 2 })}`;
  }

  function formatDate(value: string | undefined) {
    if (!value) return '—';
    const date = new Date(`${value}T00:00:00`);
    if (Number.isNaN(date.getTime())) return value;
    const dd = String(date.getDate()).padStart(2, '0');
    const mm = String(date.getMonth() + 1).padStart(2, '0');
    return `${dd}/${mm}/${date.getFullYear()}`;
  }

  $: todayProgress = Math.min(100, Math.max(0, dashboard?.todayProgressPercent ?? 0));
  $: overBudget = (dashboard?.todayProgressPercent ?? 0) > 100;
</script>

<main class="min-h-screen bg-base pb-56 text-ink">
  <div class="mx-auto flex max-w-md flex-col gap-3.5 p-4">
    <header class="flex items-center justify-between gap-3 py-2">
      <div class="flex min-w-0 items-center gap-2.5">
        <span class="grid h-9 w-9 shrink-0 place-items-center rounded-xl bg-brand text-brand-ink shadow-card">
          <Icon name="wallet" size={20} />
        </span>
        <h1 class="truncate text-xl font-semibold tracking-tight text-ink">Daily budget</h1>
      </div>
      {#if getToken()}
        <AccountBadge
          name={currentUser?.name ?? 'Budget user'}
          email={currentUser?.email ?? ''}
          {theme}
          {corners}
          remainingMoney={dashboard?.remainingMoney}
          nextSalaryDate={dashboard?.cycle?.nextSalaryDate ?? ''}
          showFreshBaseline={Boolean(dashboard?.cycle)}
          onThemeChange={changeTheme}
          onCornersChange={changeCorners}
          onFreshBaseline={startFreshCycle}
          onLogout={handleLogout}
        />
      {/if}
    </header>

    {#if !getToken()}
      <section class="card p-6">
        <div class="mb-4 grid h-11 w-11 place-items-center rounded-2xl bg-accent-soft text-accent">
          <Icon name="wallet" size={22} />
        </div>
        <h2 class="text-xl font-semibold text-ink">Know what is safe to spend today.</h2>
        <p class="mt-2 text-sm text-muted">A calm, low-friction tracker for getting to the next salary.</p>
        <button class="btn-primary mt-6 w-full" onclick={beginOidcLogin}>
          <Icon name="person" size={18} />
          Login with OIDC
        </button>
      </section>
    {:else if loading}
      <p class="card flex items-center gap-2.5 p-6 text-sm text-muted">
        <Icon name="refresh" size={18} class="animate-spin text-accent" />
        Loading your budget…
      </p>
    {:else if error}
      <div class="card flex items-start gap-3 p-5 text-danger">
        <Icon name="warning" size={20} class="mt-0.5 shrink-0" />
        <p class="text-sm font-medium">{error}</p>
      </div>
    {:else if !dashboard?.cycle}
      <section class="card p-6">
        <h2 class="flex items-center gap-2 text-xl font-semibold text-ink">
          <Icon name="refresh" size={20} class="text-accent" />
          Start fresh
        </h2>
        <p class="mt-1 text-sm text-muted">Set the money you actually have now. No guilt, just a new baseline.</p>
        <div class="mt-4 grid gap-3">
          <input class="field" bind:value={cycleBalance} inputmode="decimal" placeholder="Current money" />
          <input class="field" bind:value={cycleSalaryDate} type="date" aria-label="Next salary date" />
          <select class="field" bind:value={cycleMode}>
            <option>FixedDate</option>
            <option>Biweekly</option>
            <option>LastWeekdayOfMonth</option>
          </select>
          <input class="field" bind:value={cycleFixedDay} inputmode="numeric" placeholder="Salary day, e.g. 1" />
          <input class="field" bind:value={cycleCurrency} placeholder="Currency symbol" />
          <button class="btn-primary" onclick={startCycle}>
            <Icon name="checkmark" size={18} />
            Begin cycle
          </button>
        </div>
      </section>
    {:else}
      <section class="card p-5">
        <p class="flex items-center gap-1.5 text-xs font-semibold uppercase tracking-[0.12em] text-muted">
          <Icon name="money" size={14} />
          Remaining money
        </p>
        <p class="mt-2 text-4xl font-bold tracking-tight text-accent">{money(dashboard.remainingMoney)}</p>
        <div class="mt-4 grid grid-cols-2 gap-2.5 text-sm">
          <div class="rounded-2xl bg-raised p-3">
            <p class="flex items-center gap-1.5 text-xs font-medium text-muted">
              <Icon name="calendar" size={14} />
              Salary:
            </p>
            <p class="mt-1 text-lg font-semibold text-ink">{dashboard.daysUntilSalary} days</p>
            <p class="mt-0.5 text-xs text-muted">{formatDate(dashboard.cycle.nextSalaryDate)}</p>
          </div>
          <div class="rounded-2xl bg-raised p-3">
            <p class="flex items-center gap-1.5 text-xs font-medium text-muted">
              <Icon name="wallet" size={14} />
              Daily budget:
            </p>
            <p class="mt-1 text-lg font-semibold text-ink">{moneyPrefix(dashboard.dailyBudget)}</p>
          </div>
        </div>
      </section>

      <section class="card p-5">
        <div class="mb-2 flex items-center justify-between gap-3 text-sm">
          <span class="font-medium text-ink">Today</span>
          <span class="text-muted">
            {money(dashboard.spentToday)} / {money(dashboard.dailyBudget)}
            <span class={`font-semibold ${overBudget ? 'text-danger' : 'text-ink'}`}>({dashboard.todayProgressPercent}%)</span>
          </span>
        </div>
        <div class="h-3 overflow-hidden rounded-full bg-raised">
          <div
            class={`h-full rounded-full transition-all duration-500 ${overBudget ? 'bg-danger' : 'bg-accent'}`}
            style={`width: ${todayProgress}%`}
          ></div>
        </div>
      </section>

      <section class="card p-5">
        <h2 class="flex items-center gap-2 text-sm font-semibold text-ink">
          <Icon name="arrow-trending" size={16} class="text-muted" />
          Daily allowance drift
        </h2>
        <AllowanceChart points={dashboard.allowanceHistory} currencySymbol={dashboard.cycle.currencySymbol} />
      </section>

      <section class="card p-5">
        <h2 class="mb-3 flex items-center gap-2 text-sm font-semibold text-ink">
          <Icon name="receipt" size={16} class="text-muted" />
          Recent transactions
        </h2>

        {#if dashboard.transactions.length === 0}
          <p class="rounded-2xl border border-dashed border-line p-4 text-center text-sm text-muted">Nothing logged yet.</p>
        {:else}
          <div class="grid grid-cols-1 gap-2.5">
            {#each dashboard.transactions as transaction}
              <article class="min-w-0 rounded-2xl border border-line p-3.5">
                {#if editId === transaction.id}
                  <div class="grid gap-2">
                    <select class="field py-2 text-sm" bind:value={editType}>
                      <option>Expense</option>
                      <option>Income</option>
                    </select>
                    <input class="field py-2 text-sm" bind:value={editAmount} inputmode="decimal" aria-label="Amount" />
                    <input class="field py-2 text-sm" bind:value={editNote} placeholder="Note" aria-label="Note" />
                    <input class="field py-2 text-sm" bind:value={editDate} type="date" aria-label="Date" />
                    <div class="flex gap-2">
                      <button class="btn-primary flex-1 px-3 py-2 text-sm" onclick={saveEdit}>
                        <Icon name="checkmark" size={16} />
                        Save
                      </button>
                      <button class="btn-soft flex-1 px-3 py-2 text-sm" onclick={() => (editId = null)}>
                        <Icon name="dismiss" size={16} />
                        Cancel
                      </button>
                    </div>
                  </div>
                {:else}
                  <div class="flex items-start justify-between gap-3">
                    <div class="min-w-0">
                      <p class={`font-semibold ${isIncome(transaction.type) ? 'text-accent' : 'text-ink'}`}>
                        {isIncome(transaction.type) ? '+' : '-'}{money(transaction.amount)}
                      </p>
                      <p class="mt-0.5 line-clamp-2 break-words text-sm text-muted">{transaction.note || 'No note'}</p>
                      <p class="mt-0.5 text-xs text-muted">{transaction.transactionDate}</p>
                    </div>
                    <div class="flex shrink-0 items-center gap-0.5">
                      <button class="icon-btn" title="Edit transaction" aria-label="Edit transaction" onclick={() => startEdit(transaction)}>
                        <Icon name="edit" size={18} />
                      </button>
                      <button
                        class="icon-btn hover:text-danger"
                        title="Delete transaction"
                        aria-label="Delete transaction"
                        onclick={() => deleteTransaction(transaction.id)}
                      >
                        <Icon name="delete" size={18} />
                      </button>
                    </div>
                  </div>
                {/if}
              </article>
            {/each}
          </div>
        {/if}
      </section>
    {/if}
  </div>

  {#if getToken() && dashboard?.cycle}
    <form
      class="fixed inset-x-0 bottom-0 z-40 mx-auto max-w-md rounded-t-3xl border border-b-0 border-line bg-surface px-4 pt-4 pb-[calc(1rem+env(safe-area-inset-bottom))] shadow-float"
      onsubmit={(event) => {
        event.preventDefault();
        void addTransaction();
      }}
    >
      <div class="flex gap-2">
        <select class="field w-36 px-3 py-3" bind:value={type} aria-label="Transaction type">
          <option>Expense</option>
          <option>Income</option>
        </select>
        <input class="field min-w-0 flex-1 py-3 text-lg" bind:value={amount} inputmode="decimal" placeholder="Amount" aria-label="Amount" />
      </div>
      <input class="field mt-2" bind:value={note} placeholder="Note (optional)" aria-label="Note" />
      <button class="btn-primary mt-2 w-full">
        <Icon name="add" size={18} />
        Add transaction
      </button>
    </form>
  {/if}
</main>
