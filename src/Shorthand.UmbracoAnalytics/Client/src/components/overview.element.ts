import { css, customElement, html, nothing, property, state } from '@umbraco-cms/backoffice/external/lit';
import type { PropertyValues } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { umbOpenModal } from '@umbraco-cms/backoffice/modal';
import { AnalyticsRepository } from '../api/analytics.repository.ts';
import type {
  AnalyticsBreakdownItem,
  AnalyticsDimension,
  AnalyticsErrorPage,
  AnalyticsQuery,
  AnalyticsStatusCodeItem,
  AnalyticsSummary,
  AnalyticsTimeseriesPoint,
  AnalyticsTopPage,
  AnalyticsVisitorTotals
} from '../api/types.ts';
import { SHORTHAND_ANALYTICS_LIST_MODAL } from '../list-modal/dialog.token.ts';
import type { ShorthandAnalyticsListModalData } from '../list-modal/dialog.token.ts';
import { formatDuration, formatNumber, formatPercent, getChange } from '../shared/format.ts';
import { toBreakdownItems, toErrorPageItems, toStatusCodeItems, toTopPageItems } from '../shared/list-items.ts';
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
  private _statusCodes: AnalyticsStatusCodeItem[] = [];

  @state()
  private _errorPages: AnalyticsErrorPage[] = [];

  @state()
  private _breakdowns: Partial<Record<AnalyticsDimension, AnalyticsBreakdownItem[]>> = {};

  #repository = new AnalyticsRepository(this);
  #requestId = 0;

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
        ${this.#renderStatusCodes()}
        ${this.#renderErrorPages()}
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
    return this.#renderList(toTopPageItems(this._topPages), {
      headline: this.localize.term('shorthandAnalytics_topPages'),
      labelHeading: this.localize.term('shorthandAnalytics_page'),
      valueHeading: this.localize.term('shorthandAnalytics_timeOnPageAndVisitors'),
      query: this.#getQuery()
    });
  }

  // Every status code is loaded at once, so the box never needs a way to see more
  #renderStatusCodes() {
    return html`
      <uui-box headline=${this.localize.term('shorthandAnalytics_statusCodes')}>
        <shorthand-analytics-bar-list
          .items=${toStatusCodeItems(this._statusCodes, key => this.localize.term(key))}
          labelHeading=${this.localize.term('shorthandAnalytics_statusCode')}
          valueHeading=${this.localize.term('shorthandAnalytics_pageviews')}></shorthand-analytics-bar-list>
      </uui-box>
    `;
  }

  #renderErrorPages() {
    return this.#renderList(toErrorPageItems(this._errorPages), {
      headline: this.localize.term('shorthandAnalytics_errorPages'),
      labelHeading: this.localize.term('shorthandAnalytics_page'),
      valueHeading: this.localize.term('shorthandAnalytics_statusCodeAndPageviews'),
      query: this.#getQuery(),
      errorPages: true
    });
  }

  #renderBreakdown(breakdown: Breakdown) {
    const items = toBreakdownItems(breakdown.dimension, this._breakdowns[breakdown.dimension] ?? [], key => this.localize.term(key));

    return this.#renderList(items, {
      headline: this.localize.term(breakdown.headlineKey),
      labelHeading: this.localize.term(breakdown.labelKey),
      valueHeading: this.localize.term('shorthandAnalytics_visitors'),
      query: this.#getQuery(),
      dimension: breakdown.dimension
    });
  }

  // A full list can have more values than the box shows, so it gets a way to see all of them
  #renderList(items: BarListItem[], modalData: ShorthandAnalyticsListModalData) {
    return html`
      <uui-box headline=${modalData.headline}>
        ${items.length >= listLimit ? html`
          <uui-button
            slot="header-actions"
            compact
            look="secondary"
            label=${this.localize.term('shorthandAnalytics_showAll')}
            @click=${() => this.#openList(modalData)}></uui-button>
        ` : nothing}
        <shorthand-analytics-bar-list
          .items=${items}
          labelHeading=${modalData.labelHeading}
          valueHeading=${modalData.valueHeading}></shorthand-analytics-bar-list>
      </uui-box>
    `;
  }

  #openList(data: ShorthandAnalyticsListModalData) {
    // The promise rejects when the modal is closed, which is the only way to leave it
    umbOpenModal(this, SHORTHAND_ANALYTICS_LIST_MODAL, { data }).catch(() => undefined);
  }

  #getQuery(): AnalyticsQuery {
    return { ...this._range, contentKey: this.contentKey };
  }

  async #load() {
    const requestId = ++this.#requestId;
    const query = this.#getQuery();
    this._loading = true;

    const [summary, visitorTotals, timeseries, topPages, statusCodes, errorPages, ...breakdownResults] = await Promise.all([
      this.#repository.getSummary(query),
      this.#repository.getVisitorTotals(this.contentKey),
      this.#repository.getTimeseries(query, this.#getInterval()),
      this.contentKey ? Promise.resolve([]) : this.#repository.getTopPages(query, { limit: listLimit }),
      this.#repository.getStatusCodes(query),
      this.#repository.getErrorPages(query, { limit: listLimit }),
      ...breakdowns.map(breakdown => this.#repository.getBreakdown(query, breakdown.dimension, { limit: listLimit }))
    ]);

    // A newer period was picked while this one loaded
    if(requestId !== this.#requestId) {
      return;
    }

    this._summary = summary;
    this._visitorTotals = visitorTotals;
    this._timeseries = timeseries ?? [];
    this._topPages = topPages ?? [];
    this._statusCodes = statusCodes ?? [];
    this._errorPages = errorPages ?? [];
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
