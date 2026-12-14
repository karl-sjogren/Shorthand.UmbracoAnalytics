import { css, customElement, html, nothing, property, state } from '@umbraco-cms/backoffice/external/lit';
import type { PropertyValues } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { AnalyticsRepository } from '../api/analytics.repository.ts';
import type {
  AnalyticsBreakdownItem,
  AnalyticsDimension,
  AnalyticsQuery,
  AnalyticsSummary,
  AnalyticsTimeseriesPoint,
  AnalyticsTopPage,
  AnalyticsVisitorTotals
} from '../api/types.ts';
import { formatDuration, formatNumber, formatPercent, getChange } from '../shared/format.ts';
import { getPeriodRange, getRangeDays, isValidRange, periods } from '../shared/period.ts';
import type { AnalyticsPeriod, DateRange } from '../shared/period.ts';
import type { BarListItem } from './bar-list.element.ts';
import './bar-list.element.ts';
import './stat-tile.element.ts';
import './timeseries-chart.element.ts';

type Breakdown = {
  dimension: AnalyticsDimension;
  headlineKey: string;
  labelKey: string;
};

const listLimit = 10;

const breakdowns: Breakdown[] = [
  { dimension: 'Source', headlineKey: 'shorthandAnalytics_sources', labelKey: 'shorthandAnalytics_source' },
  { dimension: 'Country', headlineKey: 'shorthandAnalytics_countries', labelKey: 'shorthandAnalytics_country' },
  { dimension: 'Device', headlineKey: 'shorthandAnalytics_devices', labelKey: 'shorthandAnalytics_device' },
  { dimension: 'Browser', headlineKey: 'shorthandAnalytics_browsers', labelKey: 'shorthandAnalytics_browser' },
  { dimension: 'OperatingSystem', headlineKey: 'shorthandAnalytics_operatingSystems', labelKey: 'shorthandAnalytics_operatingSystem' },
  { dimension: 'EntryPage', headlineKey: 'shorthandAnalytics_entryPages', labelKey: 'shorthandAnalytics_page' }
];

/**
 * Summary, chart and breakdowns for a period, for the whole site or one content item.
 */
@customElement('shorthand-analytics-overview')
export class ShorthandAnalyticsOverviewElement extends UmbLitElement {
  @property({ attribute: 'content-key' })
  contentKey?: string;

  @state()
  private _period: AnalyticsPeriod = 'last30Days';

  @state()
  private _range: DateRange = getPeriodRange('last30Days', new Date());

  @state()
  private _loading = false;

  @state()
  private _summary?: AnalyticsSummary;

  @state()
  private _visitorTotals?: AnalyticsVisitorTotals;

  @state()
  private _timeseries: AnalyticsTimeseriesPoint[] = [];

  @state()
  private _topPages: AnalyticsTopPage[] = [];

  @state()
  private _breakdowns: Partial<Record<AnalyticsDimension, AnalyticsBreakdownItem[]>> = {};

  #repository = new AnalyticsRepository(this);
  #requestId = 0;
  #regionNames = new Intl.DisplayNames(undefined, { type: 'region' });

  protected updated(changedProperties: PropertyValues) {
    super.updated(changedProperties);

    if(changedProperties.has('contentKey') || changedProperties.has('_range')) {
      this.#load();
    }
  }

  render() {
    return html`
      ${this.#renderToolbar()}
      ${this.#renderSummary()}
      ${this.#renderVisitorTotals()}
      <uui-box headline=${this.localize.term('shorthandAnalytics_chartHeadline')}>
        <shorthand-analytics-timeseries-chart
          .points=${this._timeseries}
          .interval=${this.#getInterval()}></shorthand-analytics-timeseries-chart>
      </uui-box>
      <div class="lists">
        ${this.contentKey ? nothing : this.#renderTopPages()}
        ${breakdowns.map(breakdown => this.#renderBreakdown(breakdown))}
      </div>
    `;
  }

  #renderToolbar() {
    const options = periods.map(period => ({
      name: this.localize.term(`shorthandAnalytics_period_${period}`),
      value: period,
      selected: period === this._period
    }));

    return html`
      <div class="toolbar">
        <uui-select label=${this.localize.term('shorthandAnalytics_period')} .options=${options} @change=${this.#onPeriodChange}></uui-select>
        ${this._period === 'custom' ? html`
          <uui-input type="date" label=${this.localize.term('shorthandAnalytics_from')} .value=${this._range.from} data-field="from" @change=${this.#onCustomDateChange}></uui-input>
          <uui-input type="date" label=${this.localize.term('shorthandAnalytics_to')} .value=${this._range.to} data-field="to" @change=${this.#onCustomDateChange}></uui-input>
        ` : nothing}
        ${this._loading ? html`<uui-loader-circle></uui-loader-circle>` : nothing}
      </div>
    `;
  }

  #renderSummary() {
    const summary = this._summary;
    if(!summary) {
      return nothing;
    }

    const { current, previous } = summary;
    const visitorsHint = getRangeDays(this._range) > 1 ? this.localize.term('shorthandAnalytics_sumOfDailyHint') : undefined;

    return html`
      <div class="tiles">
        <shorthand-analytics-stat-tile
          label=${this.localize.term('shorthandAnalytics_uniqueVisitors')}
          value=${formatNumber(current.uniqueVisitors)}
          .hint=${visitorsHint}
          .change=${getChange(current.uniqueVisitors, previous.uniqueVisitors)}></shorthand-analytics-stat-tile>
        <shorthand-analytics-stat-tile
          label=${this.localize.term('shorthandAnalytics_pageviews')}
          value=${formatNumber(current.pageviews)}
          .change=${getChange(current.pageviews, previous.pageviews)}></shorthand-analytics-stat-tile>
        <shorthand-analytics-stat-tile
          label=${this.localize.term('shorthandAnalytics_visits')}
          value=${formatNumber(current.visits)}
          .change=${getChange(current.visits, previous.visits)}></shorthand-analytics-stat-tile>
        <shorthand-analytics-stat-tile
          label=${this.localize.term('shorthandAnalytics_bounceRate')}
          value=${formatPercent(current.bounceRate)}
          .change=${getChange(current.bounceRate, previous.bounceRate)}></shorthand-analytics-stat-tile>
        <shorthand-analytics-stat-tile
          label=${this.localize.term('shorthandAnalytics_visitDuration')}
          value=${formatDuration(current.averageVisitDurationSeconds)}
          .change=${getChange(current.averageVisitDurationSeconds, previous.averageVisitDurationSeconds)}></shorthand-analytics-stat-tile>
        <shorthand-analytics-stat-tile
          label=${this.localize.term('shorthandAnalytics_timeOnPage')}
          value=${formatDuration(current.averageTimeOnPageSeconds)}
          .change=${getChange(current.averageTimeOnPageSeconds, previous.averageTimeOnPageSeconds)}></shorthand-analytics-stat-tile>
      </div>
    `;
  }

  #renderVisitorTotals() {
    const totals = this._visitorTotals;
    if(!totals) {
      return nothing;
    }

    const hint = this.localize.term('shorthandAnalytics_sumOfDailyHint');

    return html`
      <div class="tiles totals">
        <shorthand-analytics-stat-tile label=${this.localize.term('shorthandAnalytics_visitorsToday')} value=${formatNumber(totals.today)}></shorthand-analytics-stat-tile>
        <shorthand-analytics-stat-tile label=${this.localize.term('shorthandAnalytics_visitorsThisWeek')} value=${formatNumber(totals.thisWeek)} .hint=${hint}></shorthand-analytics-stat-tile>
        <shorthand-analytics-stat-tile label=${this.localize.term('shorthandAnalytics_visitorsThisMonth')} value=${formatNumber(totals.thisMonth)} .hint=${hint}></shorthand-analytics-stat-tile>
      </div>
    `;
  }

  #renderTopPages() {
    const items: BarListItem[] = this._topPages.map(page => ({
      label: page.path,
      value: page.visitors,
      detail: page.averageTimeOnPageSeconds > 0 ? formatDuration(page.averageTimeOnPageSeconds) : undefined
    }));

    return html`
      <uui-box headline=${this.localize.term('shorthandAnalytics_topPages')}>
        <shorthand-analytics-bar-list
          .items=${items}
          labelHeading=${this.localize.term('shorthandAnalytics_page')}
          valueHeading=${this.localize.term('shorthandAnalytics_timeOnPageAndVisitors')}></shorthand-analytics-bar-list>
      </uui-box>
    `;
  }

  #renderBreakdown(breakdown: Breakdown) {
    const items: BarListItem[] = (this._breakdowns[breakdown.dimension] ?? []).map(item => ({
      label: this.#formatDimensionValue(breakdown.dimension, item.value),
      value: item.visitors
    }));

    return html`
      <uui-box headline=${this.localize.term(breakdown.headlineKey)}>
        <shorthand-analytics-bar-list
          .items=${items}
          labelHeading=${this.localize.term(breakdown.labelKey)}
          valueHeading=${this.localize.term('shorthandAnalytics_visitors')}></shorthand-analytics-bar-list>
      </uui-box>
    `;
  }

  async #load() {
    const requestId = ++this.#requestId;
    const query: AnalyticsQuery = { ...this._range, contentKey: this.contentKey };
    this._loading = true;

    const [summary, visitorTotals, timeseries, topPages, ...breakdownResults] = await Promise.all([
      this.#repository.getSummary(query),
      this.#repository.getVisitorTotals(this.contentKey),
      this.#repository.getTimeseries(query, this.#getInterval()),
      this.contentKey ? Promise.resolve([]) : this.#repository.getTopPages(query, listLimit),
      ...breakdowns.map(breakdown => this.#repository.getBreakdown(query, breakdown.dimension, listLimit))
    ]);

    // A newer period was picked while this one loaded
    if(requestId !== this.#requestId) {
      return;
    }

    this._summary = summary;
    this._visitorTotals = visitorTotals;
    this._timeseries = timeseries ?? [];
    this._topPages = topPages ?? [];
    this._breakdowns = Object.fromEntries(breakdowns.map((breakdown, index) => [breakdown.dimension, breakdownResults[index] ?? []]));
    this._loading = false;
  }

  #getInterval() {
    const days = getRangeDays(this._range);
    if(days === 1) {
      return 'Hour';
    }

    return days > 92 ? 'Month' : 'Day';
  }

  #formatDimensionValue(dimension: AnalyticsDimension, value: string | null): string {
    if(value === null) {
      return this.localize.term(dimension === 'Source' ? 'shorthandAnalytics_direct' : 'shorthandAnalytics_unknown');
    }

    if(dimension === 'Country') {
      return this.#regionNames.of(value) ?? value;
    }

    return value;
  }

  #onPeriodChange(event: Event) {
    const period = (event.target as HTMLElement & { value: string }).value as AnalyticsPeriod;
    this._period = period;

    if(period !== 'custom') {
      this._range = getPeriodRange(period, new Date());
    }
  }

  #onCustomDateChange(event: Event) {
    const input = event.target as HTMLElement & { value: string };
    const range = { ...this._range, [input.dataset.field as keyof DateRange]: input.value };

    if(isValidRange(range)) {
      this._range = range;
    }
  }

  static styles = [
    css`
      :host {
        display: flex;
        flex-direction: column;
        gap: var(--uui-size-layout-1);
      }

      .toolbar {
        display: flex;
        align-items: center;
        gap: var(--uui-size-space-3);
      }

      .tiles {
        display: grid;
        grid-template-columns: repeat(auto-fill, minmax(180px, 1fr));
        gap: var(--uui-size-space-4);
      }

      .lists {
        display: grid;
        grid-template-columns: repeat(auto-fill, minmax(360px, 1fr));
        gap: var(--uui-size-layout-1);
      }
    `
  ];
}

export default ShorthandAnalyticsOverviewElement;

declare global {
  interface HTMLElementTagNameMap {
    'shorthand-analytics-overview': ShorthandAnalyticsOverviewElement;
  }
}
