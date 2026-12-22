import { css, customElement, html, nothing, property, state, svg } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import type { AnalyticsInterval, AnalyticsTimeseriesPoint } from '../api/types.ts';
import { formatNumber, getNiceMaximum } from '../shared/format.ts';
import { parseLocalDate } from '../shared/period.ts';

type Series = {
  key: 'visitors' | 'pageviews';
  labelKey: string;
  className: string;
};

const height = 260;
const margin = { top: 12, right: 88, bottom: 28, left: 48 };
const tickCount = 4;
const xLabelCount = 6;
const minimumEndLabelGap = 14;

// Both series are counts, so they share one axis
const series: Series[] = [
  { key: 'visitors', labelKey: 'shorthandAnalytics_visitors', className: 'visitors' },
  { key: 'pageviews', labelKey: 'shorthandAnalytics_pageviews', className: 'pageviews' }
];

@customElement('shorthand-analytics-timeseries-chart')
export class ShorthandAnalyticsTimeseriesChartElement extends UmbLitElement {
  @property({ type: Array })
  points: AnalyticsTimeseriesPoint[] = [];

  @property()
  interval: AnalyticsInterval = 'Day';

  @state()
  private _width = 800;

  @state()
  private _hoverIndex?: number;

  @state()
  private _showTable = false;

  #resizeObserver = new ResizeObserver(entries => {
    this._width = Math.max(320, Math.floor(entries[0].contentRect.width));
  });

  connectedCallback() {
    super.connectedCallback();
    this.#resizeObserver.observe(this);
  }

  disconnectedCallback() {
    super.disconnectedCallback();
    this.#resizeObserver.disconnect();
  }

  render() {
    return html`
      <div class="header">
        <ul class="legend">
          ${series.map(item => html`<li><span class="swatch ${item.className}"></span>${this.localize.term(item.labelKey)}</li>`)}
        </ul>
        <uui-button
          compact
          look="secondary"
          label=${this.localize.term(this._showTable ? 'shorthandAnalytics_showChart' : 'shorthandAnalytics_showTable')}
          @click=${this.#toggleTable}></uui-button>
      </div>
      ${this._showTable ? this.#renderTable() : this.#renderChart()}
    `;
  }

  #renderChart() {
    const plotWidth = this._width - margin.left - margin.right;
    const plotHeight = height - margin.top - margin.bottom;
    const maximum = getNiceMaximum(Math.max(0, ...this.points.flatMap(point => [point.visitors, point.pageviews])), tickCount);

    const x = (index: number) =>
      margin.left + (this.points.length <= 1 ? plotWidth / 2 : index * plotWidth / (this.points.length - 1));
    const y = (value: number) =>
      margin.top + plotHeight - value / maximum * plotHeight;

    const ticks = Array.from({ length: tickCount + 1 }, (_, index) => maximum / tickCount * index);
    const labelIndexes = this.#getLabelIndexes();
    const linePath = (key: Series['key']) =>
      this.points.map((point, index) => `${index === 0 ? 'M' : 'L'}${x(index)},${y(point[key])}`).join(' ');
    const baseline = y(0);
    const areaPath = this.points.length === 0
      ? ''
      : `M${x(0)},${baseline} ${this.points.map((point, index) => `L${x(index)},${y(point.visitors)}`).join(' ')} L${x(this.points.length - 1)},${baseline} Z`;

    return html`
      <div class="chart">
        <svg
          width=${this._width}
          height=${height}
          viewBox="0 0 ${this._width} ${height}"
          role="img"
          tabindex="0"
          aria-label=${this.localize.term('shorthandAnalytics_chartHeadline')}
          @pointermove=${this.#onPointerMove}
          @pointerleave=${this.#onPointerLeave}
          @keydown=${this.#onKeyDown}
          @blur=${this.#onPointerLeave}>
          ${ticks.map(tick => svg`
            <line class="grid" x1=${margin.left} x2=${margin.left + plotWidth} y1=${y(tick)} y2=${y(tick)}></line>
            <text class="axis" x=${margin.left - 8} y=${y(tick)} text-anchor="end" dominant-baseline="middle">${formatNumber(tick)}</text>
          `)}
          ${labelIndexes.map(index => svg`
            <text class="axis" x=${x(index)} y=${height - 8} text-anchor="middle">${this.#formatLabel(this.points[index].start)}</text>
          `)}
          <path class="area visitors" d=${areaPath}></path>
          ${series.map(item => svg`<path class="line ${item.className}" d=${linePath(item.key)}></path>`)}
          ${this.#renderEndLabels(x, y)}
          ${this.#renderHover(x, y, plotHeight)}
        </svg>
        ${this.#renderTooltip(x)}
      </div>
    `;
  }

  // Direct labels at the line ends, skipped when they would collide and the legend has to do the job
  #renderEndLabels(x: (index: number) => number, y: (value: number) => number) {
    const last = this.points[this.points.length - 1];
    if(!last || this._hoverIndex !== undefined) {
      return nothing;
    }

    const visitorsY = y(last.visitors);
    const pageviewsY = y(last.pageviews);
    if(Math.abs(visitorsY - pageviewsY) < minimumEndLabelGap) {
      return nothing;
    }

    const labelX = x(this.points.length - 1) + 8;
    return series.map(item => svg`
      <text class="end-label" x=${labelX} y=${item.key === 'visitors' ? visitorsY : pageviewsY} dominant-baseline="middle">
        ${this.localize.term(item.labelKey)}
      </text>
    `);
  }

  #renderHover(x: (index: number) => number, y: (value: number) => number, plotHeight: number) {
    if(this._hoverIndex === undefined) {
      return nothing;
    }

    const point = this.points[this._hoverIndex];
    const hoverX = x(this._hoverIndex);

    return svg`
      <line class="crosshair" x1=${hoverX} x2=${hoverX} y1=${margin.top} y2=${margin.top + plotHeight}></line>
      ${series.map(item => svg`<circle class="marker ${item.className}" cx=${hoverX} cy=${y(point[item.key])} r="4"></circle>`)}
    `;
  }

  #renderTooltip(x: (index: number) => number) {
    if(this._hoverIndex === undefined) {
      return nothing;
    }

    const point = this.points[this._hoverIndex];
    const flip = x(this._hoverIndex) > this._width / 2;
    const style = flip
      ? `right: ${this._width - x(this._hoverIndex) + 12}px`
      : `left: ${x(this._hoverIndex) + 12}px`;

    return html`
      <div class="tooltip" style=${style}>
        <strong>${this.#formatTooltipLabel(point.start)}</strong>
        ${series.map(item => html`
          <div class="tooltip-row">
            <span class="swatch ${item.className}"></span>
            <span>${this.localize.term(item.labelKey)}</span>
            <span class="tooltip-value">${formatNumber(point[item.key])}</span>
          </div>
        `)}
      </div>
    `;
  }

  #renderTable() {
    return html`
      <table>
        <thead>
          <tr>
            <th scope="col">${this.localize.term('shorthandAnalytics_date')}</th>
            ${series.map(item => html`<th scope="col" class="numeric">${this.localize.term(item.labelKey)}</th>`)}
          </tr>
        </thead>
        <tbody>
          ${this.points.map(point => html`
            <tr>
              <th scope="row">${this.#formatTooltipLabel(point.start)}</th>
              ${series.map(item => html`<td class="numeric">${formatNumber(point[item.key])}</td>`)}
            </tr>
          `)}
        </tbody>
      </table>
    `;
  }

  #getLabelIndexes(): number[] {
    const count = this.points.length;
    if(count <= xLabelCount) {
      return this.points.map((_, index) => index);
    }

    const step = (count - 1) / (xLabelCount - 1);
    return Array.from({ length: xLabelCount }, (_, index) => Math.round(index * step));
  }

  #formatLabel(value: string): string {
    const date = parseLocalDate(value);

    switch(this.interval) {
      case 'Hour':
        return new Intl.DateTimeFormat(undefined, { hour: '2-digit', minute: '2-digit' }).format(date);
      case 'Month':
        return new Intl.DateTimeFormat(undefined, { month: 'short', year: '2-digit' }).format(date);
      default:
        return new Intl.DateTimeFormat(undefined, { day: 'numeric', month: 'short' }).format(date);
    }
  }

  #formatTooltipLabel(value: string): string {
    const date = parseLocalDate(value);

    switch(this.interval) {
      case 'Hour':
        return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(date);
      case 'Month':
        return new Intl.DateTimeFormat(undefined, { month: 'long', year: 'numeric' }).format(date);
      default:
        return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(date);
    }
  }

  #onPointerMove(event: PointerEvent) {
    if(this.points.length === 0) {
      return;
    }

    const bounds = (event.currentTarget as SVGSVGElement).getBoundingClientRect();
    const plotWidth = this._width - margin.left - margin.right;
    const relative = (event.clientX - bounds.left - margin.left) / plotWidth;

    this._hoverIndex = Math.min(this.points.length - 1, Math.max(0, Math.round(relative * (this.points.length - 1))));
  }

  #onPointerLeave() {
    this._hoverIndex = undefined;
  }

  #onKeyDown(event: KeyboardEvent) {
    if(this.points.length === 0 || (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight')) {
      return;
    }

    event.preventDefault();
    const current = this._hoverIndex ?? (event.key === 'ArrowLeft' ? this.points.length : -1);
    const next = current + (event.key === 'ArrowLeft' ? -1 : 1);

    this._hoverIndex = Math.min(this.points.length - 1, Math.max(0, next));
  }

  #toggleTable() {
    this._showTable = !this._showTable;
  }

  static styles = [
    css`
      :host {
        --sua-series-visitors: light-dark(#257de0, #338ced);
        --sua-series-pageviews: light-dark(#f47230, #e76624);

        display: block;
        position: relative;
      }

      .header {
        display: flex;
        align-items: center;
        justify-content: space-between;
        margin-bottom: var(--uui-size-space-3);
      }

      .legend {
        display: flex;
        gap: var(--uui-size-space-5);
        margin: 0;
        padding: 0;
        list-style: none;
        color: var(--uui-color-text);
      }

      .legend li {
        display: flex;
        align-items: center;
        gap: var(--uui-size-space-2);
      }

      .swatch {
        display: inline-block;
        width: 12px;
        height: 3px;
        border-radius: 2px;
      }

      .swatch.visitors {
        background: var(--sua-series-visitors);
      }

      .swatch.pageviews {
        background: var(--sua-series-pageviews);
      }

      .chart {
        position: relative;
      }

      svg {
        display: block;
        overflow: visible;
        outline: none;
      }

      svg:focus-visible {
        outline: 2px solid var(--uui-color-focus);
        outline-offset: 2px;
      }

      .grid {
        stroke: var(--uui-color-divider);
        stroke-width: 1;
      }

      .axis,
      .end-label {
        fill: var(--uui-color-text-alt);
        font-size: 11px;
      }

      .end-label {
        fill: var(--uui-color-text);
      }

      .line {
        fill: none;
        stroke-width: 2;
        stroke-linejoin: round;
        stroke-linecap: round;
      }

      .line.visitors {
        stroke: var(--sua-series-visitors);
      }

      .line.pageviews {
        stroke: var(--sua-series-pageviews);
      }

      .area.visitors {
        fill: var(--sua-series-visitors);
        fill-opacity: 0.12;
      }

      .crosshair {
        stroke: var(--uui-color-border-emphasis);
        stroke-width: 1;
      }

      .marker {
        stroke: var(--uui-color-surface);
        stroke-width: 2;
      }

      .marker.visitors {
        fill: var(--sua-series-visitors);
      }

      .marker.pageviews {
        fill: var(--sua-series-pageviews);
      }

      .tooltip {
        position: absolute;
        top: var(--uui-size-space-3);
        min-width: 160px;
        padding: var(--uui-size-space-3);
        border: 1px solid var(--uui-color-border);
        border-radius: var(--uui-border-radius);
        background: var(--uui-color-surface);
        box-shadow: var(--uui-shadow-depth-2);
        color: var(--uui-color-text);
        pointer-events: none;
      }

      .tooltip-row {
        display: flex;
        align-items: center;
        gap: var(--uui-size-space-2);
        margin-top: var(--uui-size-space-2);
      }

      .tooltip-value {
        margin-left: auto;
        font-variant-numeric: tabular-nums;
      }

      table {
        width: 100%;
        border-collapse: collapse;
        color: var(--uui-color-text);
      }

      th,
      td {
        padding: var(--uui-size-space-2) var(--uui-size-space-3);
        border-bottom: 1px solid var(--uui-color-divider);
        text-align: left;
      }

      .numeric {
        text-align: right;
        font-variant-numeric: tabular-nums;
      }
    `
  ];
}

export default ShorthandAnalyticsTimeseriesChartElement;

declare global {
  interface HTMLElementTagNameMap {
    'shorthand-analytics-timeseries-chart': ShorthandAnalyticsTimeseriesChartElement;
  }
}
