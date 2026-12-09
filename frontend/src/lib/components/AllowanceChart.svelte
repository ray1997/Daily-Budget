<script lang="ts">
  import type { AllowancePointDto } from '$lib/types';

  interface Props {
    points: AllowancePointDto[];
    currencySymbol?: string;
  }

  let { points, currencySymbol = '฿' }: Props = $props();

  const W = 340;
  const H = 170;
  const padL = 38;
  const padR = 10;
  const padT = 12;
  const padB = 26;
  const plotW = W - padL - padR;
  const plotH = H - padT - padB;

  const compactFmt = new Intl.NumberFormat(undefined, { notation: 'compact', maximumFractionDigits: 1 });
  const amountFmt = new Intl.NumberFormat(undefined, { maximumFractionDigits: 2 });

  let activeIndex = $state<number | null>(null);
  let svgEl = $state<SVGSVGElement | null>(null);

  const chart = $derived.by(() => {
    const pts = points ?? [];
    if (pts.length === 0) return null;

    const values = pts.map((p) => p.dailyAllowance);
    let min = Math.min(...values);
    let max = Math.max(...values);
    if (min === max) {
      const pad = Math.max(1, Math.abs(min) * 0.1);
      min -= pad;
      max += pad;
    }

    const step = niceStep((max - min) / 3);
    const yMin = Math.floor(min / step) * step;
    const yMax = Math.ceil(max / step) * step;
    const yTicks: number[] = [];
    for (let v = yMin; v <= yMax + step / 2; v += step) yTicks.push(v);

    const n = pts.length;
    const coords = pts.map((p, i) => ({
      x: padL + (n === 1 ? plotW / 2 : (i / (n - 1)) * plotW),
      y: padT + (1 - (p.dailyAllowance - yMin) / (yMax - yMin)) * plotH,
      value: p.dailyAllowance,
      date: p.date
    }));

    const linePath = n > 1 ? smoothPath(coords) : '';
    const areaPath =
      n > 1 ? `${linePath} L ${coords[n - 1].x.toFixed(2)} ${H - padB} L ${coords[0].x.toFixed(2)} ${H - padB} Z` : '';

    const labelCount = Math.min(4, n);
    const indices = new Set<number>();
    for (let k = 0; k < labelCount; k++) {
      indices.add(labelCount === 1 ? 0 : Math.round((k * (n - 1)) / (labelCount - 1)));
    }
    const xLabels = [...indices]
      .sort((a, b) => a - b)
      .map((i) => ({
        x: coords[i].x,
        label: shortDate(coords[i].date),
        anchor: i === 0 ? 'start' : i === n - 1 ? 'end' : 'middle'
      }));

    return { coords, yTicks, xLabels, linePath, areaPath, yMin, yMax };
  });

  const active = $derived(chart && activeIndex != null ? chart.coords[activeIndex] : null);

  const tooltip = $derived.by(() => {
    if (!active || !chart) return null;
    const tw = 108;
    const th = 40;
    let x = active.x - tw / 2;
    x = Math.max(padL, Math.min(x, W - padR - tw));
    let y = active.y - th - 10;
    if (y < padT) y = active.y + 12;
    return {
      x,
      y,
      w: tw,
      h: th,
      date: fullDate(active.date),
      amount: `${amountFmt.format(active.value)}${currencySymbol}`
    };
  });

  function yFor(value: number, yMin: number, yMax: number): number {
    return padT + (1 - (value - yMin) / (yMax - yMin)) * plotH;
  }

  function updateActive(event: PointerEvent) {
    if (!svgEl || !chart || chart.coords.length === 0) return;
    const rect = svgEl.getBoundingClientRect();
    if (rect.width === 0) return;
    const x = ((event.clientX - rect.left) / rect.width) * W;
    let best = 0;
    let bestDist = Infinity;
    chart.coords.forEach((c, i) => {
      const d = Math.abs(c.x - x);
      if (d < bestDist) {
        bestDist = d;
        best = i;
      }
    });
    activeIndex = best;
  }

  function clearActive() {
    activeIndex = null;
  }

  function niceStep(raw: number): number {
    if (raw <= 0) return 1;
    const exponent = Math.floor(Math.log10(raw));
    const fraction = raw / 10 ** exponent;
    const niceFraction = fraction <= 1 ? 1 : fraction <= 2 ? 2 : fraction <= 5 ? 5 : 10;
    return niceFraction * 10 ** exponent;
  }

  function smoothPath(pts: { x: number; y: number }[]): string {
    if (pts.length < 2) return '';
    const clampY = (y: number) => Math.max(padT, Math.min(H - padB, y));
    let d = `M ${pts[0].x.toFixed(2)} ${pts[0].y.toFixed(2)}`;
    for (let i = 0; i < pts.length - 1; i++) {
      const p0 = pts[i - 1] ?? pts[i];
      const p1 = pts[i];
      const p2 = pts[i + 1];
      const p3 = pts[i + 2] ?? p2;
      const c1x = p1.x + (p2.x - p0.x) / 6;
      const c1y = clampY(p1.y + (p2.y - p0.y) / 6);
      const c2x = p2.x - (p3.x - p1.x) / 6;
      const c2y = clampY(p2.y - (p3.y - p1.y) / 6);
      d += ` C ${c1x.toFixed(2)} ${c1y.toFixed(2)}, ${c2x.toFixed(2)} ${c2y.toFixed(2)}, ${p2.x.toFixed(2)} ${p2.y.toFixed(2)}`;
    }
    return d;
  }

  function shortDate(value: string): string {
    const d = new Date(`${value}T00:00:00`);
    if (Number.isNaN(d.getTime())) return value;
    return `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}`;
  }

  function fullDate(value: string): string {
    const d = new Date(`${value}T00:00:00`);
    if (Number.isNaN(d.getTime())) return value;
    return `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}/${d.getFullYear()}`;
  }
</script>

{#if !chart}
  <p class="mt-3 text-sm text-muted">No trend yet.</p>
{:else}
  <div class="relative mt-3 aspect-[2/1] w-full">
    <svg
      bind:this={svgEl}
      viewBox={`0 0 ${W} ${H}`}
      class="h-full w-full overflow-visible"
      role="img"
      aria-label="Daily allowance trend"
    >
      <defs>
        <linearGradient id="allowance-area" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stop-color="var(--accent)" stop-opacity="0.22" />
          <stop offset="100%" stop-color="var(--accent)" stop-opacity="0" />
        </linearGradient>
      </defs>

      {#each chart.yTicks as tick}
        {@const y = yFor(tick, chart.yMin, chart.yMax)}
        <line
          x1={padL}
          y1={y}
          x2={W - padR}
          y2={y}
          stroke="var(--line)"
          stroke-width="1"
          stroke-dasharray={tick === chart.yMin ? undefined : '3 3'}
        />
        <text x={padL - 6} y={y} text-anchor="end" dominant-baseline="middle" font-size="11" fill="var(--muted)">
          {compactFmt.format(tick)}
        </text>
      {/each}

      {#each chart.xLabels as xl}
        <text x={xl.x} y={H - 8} text-anchor={xl.anchor} font-size="11" fill="var(--muted)">{xl.label}</text>
      {/each}

      {#if chart.areaPath}
        <path d={chart.areaPath} fill="url(#allowance-area)" />
      {/if}
      {#if chart.linePath}
        <path
          d={chart.linePath}
          fill="none"
          stroke="var(--accent)"
          stroke-width="2.5"
          stroke-linecap="round"
          stroke-linejoin="round"
        />
      {/if}

      {#each chart.coords as c, i}
        <circle
          cx={c.x}
          cy={c.y}
          r={activeIndex === i ? 4.5 : 3}
          fill={activeIndex === i ? 'var(--accent)' : 'var(--card)'}
          stroke="var(--accent)"
          stroke-width="2"
        />
      {/each}

      {#if active && tooltip}
        <line
          x1={active.x}
          y1={padT}
          x2={active.x}
          y2={H - padB}
          stroke="var(--muted)"
          stroke-width="1"
          stroke-dasharray="3 3"
          opacity="0.6"
        />
        <g transform={`translate(${tooltip.x}, ${tooltip.y})`}>
          <rect width={tooltip.w} height={tooltip.h} rx="8" fill="var(--card)" stroke="var(--line)" />
          <text x="9" y="16" font-size="10" fill="var(--muted)">{tooltip.date}</text>
          <text x="9" y="30" font-size="11" font-weight="600" fill="var(--ink)">{tooltip.amount}</text>
        </g>
      {/if}

      <!-- svelte-ignore a11y_no_static_element_interactions -->
      <rect
        x="0"
        y="0"
        width={W}
        height={H}
        fill="transparent"
        onpointermove={updateActive}
        onpointerdown={updateActive}
        onpointerleave={clearActive}
      />
    </svg>
  </div>
{/if}
