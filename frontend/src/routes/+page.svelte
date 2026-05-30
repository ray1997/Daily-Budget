<script lang="ts">
  import { onMount } from 'svelte';
  import { apiFetch, beginOidcLogin, getToken, logout } from '$lib/auth';
  import type { InfoStatus, ReprintRequest, RepairRequest, SignType, VerificationStatus, VerifyItem } from '$lib/types';

  type Tab = 'info' | 'verify' | 'repair' | 'reprint';

  const signTypes: SignType[] = ['None', 'A3Full', 'A4FullLandscape', 'A4QuarterLandscape', 'A4QuarterPortrait', 'A416SplitPortrait', 'A432SplitPortrait'];
  const actionButtons: { status: VerificationStatus; label: string; tone: string }[] = [
    { status: 'Correct', label: 'Correct', tone: 'bg-emerald-600' },
    { status: 'WrongPrice', label: 'Wrong price', tone: 'bg-amber-600' },
    { status: 'WrongPromotionDate', label: 'Wrong promo', tone: 'bg-orange-600' },
    { status: 'MissingSign', label: 'Missing', tone: 'bg-red-600' },
    { status: 'DamagedSign', label: 'Damaged', tone: 'bg-slate-700' }
  ];

  let authed = false;
  let tab: Tab = 'verify';
  let status: InfoStatus | null = null;
  let verifyItems: VerifyItem[] = [];
  let reprints: ReprintRequest[] = [];
  let repairs: RepairRequest[] = [];
  let q = 'D';
  let busy = false;
  let error = '';
  let comment = '';
  let reprintFilter: SignType | '' = '';
  let selectedReprints: Record<string, boolean> = {};
  let repairSku = '';
  let repairLocation = '';
  let repairType: SignType = 'A4QuarterLandscape';
  let repairNotes = '';

  onMount(async () => {
    authed = !!getToken();
    if (authed) await refreshAll();
  });

  async function refreshAll() {
    await Promise.all([loadStatus(), search(), loadReprints(), loadRepairs()]);
  }

  async function loadStatus() {
    status = await apiFetch<InfoStatus>('/api/signs/status');
  }

  async function upload(endpoint: string, event: Event) {
    const input = event.currentTarget as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    busy = true;
    error = '';
    try {
      const data = new FormData();
      data.append('file', file);
      await apiFetch(`/api/signs/imports/${endpoint}`, { method: 'POST', body: data });
      await refreshAll();
    } catch (err) {
      error = err instanceof Error ? err.message : 'Import failed';
    } finally {
      input.value = '';
      busy = false;
    }
  }

  async function search() {
    if (!authed) return;
    verifyItems = await apiFetch<VerifyItem[]>(`/api/signs/verify?q=${encodeURIComponent(q)}`);
  }

  async function verify(signId: string, status: VerificationStatus) {
    await apiFetch(`/api/signs/verify/${signId}`, { method: 'POST', body: JSON.stringify({ status, comment }) });
    verifyItems = verifyItems.filter((item) => item.signId !== signId);
    comment = '';
    await Promise.all([loadStatus(), loadReprints(), loadRepairs()]);
  }

  async function updateSign(item: VerifyItem) {
    await apiFetch(`/api/signs/signs/${item.signId}`, { method: 'PUT', body: JSON.stringify({ signType: item.signType, quantity: item.signQuantity }) });
  }

  async function loadReprints() {
    const suffix = reprintFilter ? `?signType=${reprintFilter}` : '';
    reprints = await apiFetch<ReprintRequest[]>(`/api/signs/reprints${suffix}`);
  }

  async function exportReprints() {
    const ids = Object.entries(selectedReprints).filter(([, selected]) => selected).map(([id]) => id).join(',');
    const blob = await apiFetch<Blob>(`/api/signs/reprints/export${ids ? `?ids=${ids}` : ''}`);
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = 'reprint.xls';
    link.click();
    URL.revokeObjectURL(url);
  }

  async function completeReprint(id: string) {
    await apiFetch(`/api/signs/reprints/${id}/done`, { method: 'POST' });
    await Promise.all([loadStatus(), loadReprints()]);
  }

  async function loadRepairs() {
    repairs = await apiFetch<RepairRequest[]>('/api/signs/repairs');
  }

  async function createRepair() {
    await apiFetch('/api/signs/repairs', { method: 'POST', body: JSON.stringify({ sku: repairSku, location: repairLocation, signType: repairType, notes: repairNotes }) });
    repairSku = '';
    repairLocation = '';
    repairNotes = '';
    await Promise.all([loadStatus(), loadRepairs()]);
  }

  async function completeRepair(id: string) {
    await apiFetch(`/api/signs/repairs/${id}/done`, { method: 'POST' });
    await Promise.all([loadStatus(), loadRepairs()]);
  }

  function showSignType(value: SignType) {
    return value
      .replace('A3Full', 'A3 Full')
      .replace('A4FullLandscape', 'A4 Full Landscape')
      .replace('A4QuarterLandscape', 'A4 Quarter Landscape')
      .replace('A4QuarterPortrait', 'A4 Quarter Portrait')
      .replace('A416SplitPortrait', 'A4 16 Split Portrait')
      .replace('A432SplitPortrait', 'A4 32 Split Portrait')
      .replace('None', 'NONE');
  }
</script>

<svelte:head><title>Price Sign Verification</title></svelte:head>

<div class="min-h-screen bg-slate-100 pb-24 text-slate-900">
  <header class="sticky top-0 z-10 bg-white/95 p-4 shadow-sm backdrop-blur">
    <div class="mx-auto flex max-w-md items-center justify-between gap-3">
      <div>
        <p class="text-xs font-semibold uppercase tracking-wide text-calm-700">Retail floor</p>
        <h1 class="text-xl font-bold">Price Sign Verify</h1>
      </div>
      {#if authed}
        <button class="rounded-full bg-slate-100 px-4 py-2 text-sm font-semibold" on:click={() => { logout(); location.reload(); }}>Logout</button>
      {:else}
        <button class="rounded-full bg-calm-700 px-4 py-2 text-sm font-semibold text-white" on:click={beginOidcLogin}>Login</button>
      {/if}
    </div>
  </header>

  {#if !authed}
    <main class="mx-auto grid max-w-md gap-4 p-4">
      <section class="rounded-3xl bg-white p-6 shadow-sm">
        <h2 class="text-2xl font-bold">Sign verification built for walking the store.</h2>
        <p class="mt-2 text-slate-600">Sign in with your OIDC provider, then import locations and prices to start checking signs.</p>
        <button class="mt-5 w-full rounded-2xl bg-calm-700 p-4 text-lg font-bold text-white" on:click={beginOidcLogin}>Sign in</button>
      </section>
    </main>
  {:else}
    <main class="mx-auto grid max-w-md gap-4 p-4">
      {#if error}<p class="rounded-2xl bg-red-50 p-3 text-red-700">{error}</p>{/if}

      {#if tab === 'info'}
        <section class="rounded-3xl bg-white p-5 shadow-sm">
          <h2 class="text-xl font-bold">INFO</h2>
          <div class="mt-4 grid grid-cols-2 gap-3">
            <div class="rounded-2xl bg-calm-50 p-4"><p class="text-sm text-slate-500">Products</p><p class="text-3xl font-bold">{status?.productCount ?? 0}</p></div>
            <div class="rounded-2xl bg-calm-50 p-4"><p class="text-sm text-slate-500">Signs</p><p class="text-3xl font-bold">{status?.signCount ?? 0}</p></div>
            <div class="rounded-2xl bg-amber-50 p-4"><p class="text-sm text-slate-500">Reprints</p><p class="text-3xl font-bold">{status?.openReprintCount ?? 0}</p></div>
            <div class="rounded-2xl bg-red-50 p-4"><p class="text-sm text-slate-500">Repairs</p><p class="text-3xl font-bold">{status?.openRepairCount ?? 0}</p></div>
          </div>
        </section>
        <section class="grid gap-3 rounded-3xl bg-white p-5 shadow-sm">
          <h3 class="font-bold">Imports</h3>
          <label class="rounded-2xl border-2 border-dashed p-4 text-center font-semibold">Location XLSX<input class="hidden" type="file" accept=".xlsx,.xls" on:change={(e) => upload('location', e)} /></label>
          <p class="text-sm text-slate-500">Last: {status?.locationImport?.importedAt ?? 'never'} · Rows: {status?.locationImport?.rowsProcessed ?? 0}</p>
          <label class="rounded-2xl border-2 border-dashed p-4 text-center font-semibold">Price CSV<input class="hidden" type="file" accept=".csv" on:change={(e) => upload('price', e)} /></label>
          <p class="text-sm text-slate-500">Last: {status?.priceImport?.importedAt ?? 'never'} · Rows: {status?.priceImport?.rowsProcessed ?? 0}</p>
          <label class="rounded-2xl border-2 border-dashed p-4 text-center font-semibold">Stock Amount Info<input class="hidden" type="file" accept=".csv,.xlsx,.xls" on:change={(e) => upload('stock', e)} /></label>
          <p class="text-sm text-slate-500">Last: {status?.stockImport?.importedAt ?? 'never'} · Rows: {status?.stockImport?.rowsProcessed ?? 0}</p>
          {#if busy}<p class="text-calm-700">Working...</p>{/if}
        </section>
      {:else if tab === 'verify'}
        <section class="rounded-3xl bg-white p-4 shadow-sm">
          <label class="text-sm font-semibold text-slate-500" for="search">Search SKU, barcode, name, or location</label>
          <div class="mt-2 flex gap-2">
            <input id="search" class="min-w-0 flex-1 rounded-2xl border p-4 text-lg" bind:value={q} placeholder="D016B* or D310A032+" on:keydown={(e) => e.key === 'Enter' && search()} />
            <button class="rounded-2xl bg-calm-700 px-5 font-bold text-white" on:click={search}>Go</button>
          </div>
        </section>
        <input class="rounded-2xl border p-4" bind:value={comment} placeholder="Optional comment for next action" />
        <div class="grid gap-3">
          {#each verifyItems as item}
            <article class="rounded-3xl bg-white p-4 shadow-sm">
              <div class="flex items-start justify-between gap-3">
                <div>
                  <p class="text-lg font-bold">{item.location}</p>
                  <p class="text-sm text-slate-500">SKU {item.sku} · {item.primaryBarcode ?? 'No barcode'}</p>
                </div>
                <p class="rounded-full bg-calm-50 px-3 py-1 text-sm font-bold text-calm-700">{item.currentPrice == null ? 'No price' : `$${item.currentPrice.toFixed(2)}`}</p>
              </div>
              <h3 class="mt-3 text-xl font-bold">{item.productName}</h3>
              <p class="text-sm text-slate-600">{item.brand ?? 'No brand'} {item.productModel ? `· ${item.productModel}` : ''}</p>
              <p class="mt-2 text-sm text-slate-500">Promo: {item.promotionStartDate ?? '—'} to {item.promotionEndDate ?? '—'}</p>
              <div class="mt-3 grid grid-cols-[1fr_5rem] gap-2">
                <select class="rounded-2xl border p-3" bind:value={item.signType} on:change={() => updateSign(item)}>
                  {#each signTypes as type}<option value={type}>{showSignType(type)}</option>{/each}
                </select>
                <input class="rounded-2xl border p-3" type="number" min="1" bind:value={item.signQuantity} on:change={() => updateSign(item)} />
              </div>
              <div class="mt-4 grid grid-cols-2 gap-2">
                {#each actionButtons as action}
                  <button class={`min-h-14 rounded-2xl p-3 font-bold text-white ${action.tone}`} on:click={() => verify(item.signId, action.status)}>{action.label}</button>
                {/each}
              </div>
            </article>
          {/each}
          {#if verifyItems.length === 0}<p class="rounded-3xl bg-white p-6 text-center text-slate-500">No signs found.</p>{/if}
        </div>
      {:else if tab === 'repair'}
        <section class="grid gap-3 rounded-3xl bg-white p-5 shadow-sm">
          <h2 class="text-xl font-bold">REPAIR</h2>
          <input class="rounded-2xl border p-4" bind:value={repairSku} placeholder="SKU" />
          <input class="rounded-2xl border p-4" bind:value={repairLocation} placeholder="Location" />
          <select class="rounded-2xl border p-4" bind:value={repairType}>{#each signTypes as type}<option value={type}>{showSignType(type)}</option>{/each}</select>
          <textarea class="rounded-2xl border p-4" bind:value={repairNotes} placeholder="Notes or holder issue"></textarea>
          <button class="rounded-2xl bg-calm-700 p-4 font-bold text-white" on:click={createRepair}>Add repair</button>
        </section>
        <div class="grid gap-3">
          {#each repairs as repair}
            <article class="rounded-3xl bg-white p-4 shadow-sm">
              <p class="font-bold">{repair.location} · {repair.sku}</p>
              <p class="text-sm text-slate-500">{showSignType(repair.signType)}</p>
              <p class="mt-2">{repair.notes}</p>
              <button class="mt-3 w-full rounded-2xl bg-slate-100 p-3 font-bold" on:click={() => completeRepair(repair.id)}>Done</button>
            </article>
          {/each}
        </div>
      {:else}
        <section class="rounded-3xl bg-white p-5 shadow-sm">
          <h2 class="text-xl font-bold">REPRINT</h2>
          <div class="mt-3 flex gap-2">
            <select class="min-w-0 flex-1 rounded-2xl border p-3" bind:value={reprintFilter} on:change={loadReprints}>
              <option value="">All sign types</option>
              {#each signTypes as type}<option value={type}>{showSignType(type)}</option>{/each}
            </select>
            <button class="rounded-2xl bg-calm-700 px-4 font-bold text-white" on:click={exportReprints}>Export XLS</button>
          </div>
        </section>
        <div class="grid gap-3">
          {#each reprints as reprint}
            <article class="rounded-3xl bg-white p-4 shadow-sm">
              <div class="flex gap-3">
                <input class="h-7 w-7" type="checkbox" bind:checked={selectedReprints[reprint.id]} />
                <div class="min-w-0 flex-1">
                  <p class="font-bold">{reprint.location} · Qty {reprint.quantity}</p>
                  <p class="truncate text-sm text-slate-500">{reprint.productName}</p>
                  <p class="text-sm text-slate-500">{showSignType(reprint.signType)} · {reprint.reason} · {reprint.primaryBarcode ?? reprint.sku}</p>
                </div>
              </div>
              <button class="mt-3 w-full rounded-2xl bg-slate-100 p-3 font-bold" on:click={() => completeReprint(reprint.id)}>Printed</button>
            </article>
          {/each}
        </div>
      {/if}
    </main>

    <nav class="fixed inset-x-0 bottom-0 mx-auto grid max-w-md grid-cols-4 gap-1 rounded-t-3xl bg-white p-2 shadow-[0_-10px_35px_rgba(15,23,42,0.12)]">
      {#each [['info', 'INFO'], ['verify', 'VERIFY'], ['repair', 'REPAIR'], ['reprint', 'REPRINT']] as item}
        <button class={`rounded-2xl p-3 text-xs font-bold ${tab === item[0] ? 'bg-calm-700 text-white' : 'bg-slate-100 text-slate-600'}`} on:click={() => tab = item[0] as Tab}>{item[1]}</button>
      {/each}
    </nav>
  {/if}
</div>
