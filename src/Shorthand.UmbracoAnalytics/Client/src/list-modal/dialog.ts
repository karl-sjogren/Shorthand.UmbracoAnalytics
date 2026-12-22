import { css, customElement, html, nothing, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';
import { AnalyticsRepository } from '../api/analytics.repository.ts';
import type { AnalyticsBreakdownItem } from '../api/types.ts';
import type { BarListItem } from '../components/bar-list.element.ts';
import '../components/bar-list.element.ts';
import { filterCountries, isSearchedOnClient, toBreakdownItems, toErrorPageItems, toTopPageItems } from '../shared/list-items.ts';
import type { ShorthandAnalyticsListModalData } from './dialog.token.ts';

const pageSize = 50;
const maxPageSize = 100;
const searchDelay = 300;

/**
 * Every value of a list for the chosen period, a page at a time, with a search field.
 */
@customElement('shorthand-analytics-list-modal')
export class ShorthandAnalyticsListModalElement extends UmbModalBaseElement<ShorthandAnalyticsListModalData, never> {
  @state()
  private _items: BarListItem[] = [];

  @state()
  private _search = '';

  @state()
  private _hasMore = false;

  @state()
  private _loading = false;

  #repository = new AnalyticsRepository(this);
  #requestId = 0;
  #searchTimer?: number;
  #allCountries?: AnalyticsBreakdownItem[];

  protected firstUpdated() {
    this.#load(true);
  }

  disconnectedCallback() {
    super.disconnectedCallback();
    window.clearTimeout(this.#searchTimer);
  }

  render() {
    if(!this.data) {
      return nothing;
    }

    return html`
      <umb-body-layout headline=${this.data.headline}>
        <uui-box>
          <uui-input
            class="search"
            label=${this.localize.term('shorthandAnalytics_search')}
            placeholder=${this.localize.term('shorthandAnalytics_search')}
            .value=${this._search}
            @input=${this.#onSearchInput}>
            <uui-icon name="icon-search" slot="prepend"></uui-icon>
          </uui-input>
          ${this._loading ? html`<uui-loader-bar></uui-loader-bar>` : nothing}
          <shorthand-analytics-bar-list
            .items=${this._items}
            .emptyMessage=${this._search.trim() === '' ? undefined : this.localize.term('shorthandAnalytics_noMatches')}
            labelHeading=${this.data.labelHeading}
            valueHeading=${this.data.valueHeading}></shorthand-analytics-bar-list>
          ${this._hasMore ? html`
            <uui-button
              class="load-more"
              look="secondary"
              label=${this.localize.term('shorthandAnalytics_loadMore')}
              ?disabled=${this._loading}
              @click=${() => this.#load(false)}></uui-button>
          ` : nothing}
        </uui-box>
        <div slot="actions">
          <uui-button label=${this.localize.term('general_close')} @click=${() => this._rejectModal()}></uui-button>
        </div>
      </umb-body-layout>
    `;
  }

  async #load(reset: boolean) {
    const data = this.data;
    if(!data) {
      return;
    }

    const requestId = ++this.#requestId;
    this._loading = true;

    const result = isSearchedOnClient(data.dimension)
      ? await this.#loadCountries(data)
      : await this.#loadPage(data, reset ? 0 : this._items.length);

    // The search changed while this page loaded
    if(requestId !== this.#requestId) {
      return;
    }

    this._loading = false;
    if(!result) {
      return;
    }

    this._items = reset || isSearchedOnClient(data.dimension) ? result.items : [...this._items, ...result.items];
    this._hasMore = result.hasMore;
  }

  async #loadPage({ query, dimension, errorPages }: ShorthandAnalyticsListModalData, offset: number) {
    const list = { limit: pageSize, offset, search: this._search.trim() || undefined };

    if(dimension === undefined && errorPages) {
      const pages = await this.#repository.getErrorPages(query, list);
      return pages && { items: toErrorPageItems(pages), hasMore: pages.length === pageSize };
    }

    if(dimension === undefined) {
      const pages = await this.#repository.getTopPages(query, list);
      return pages && { items: toTopPageItems(pages), hasMore: pages.length === pageSize };
    }

    const breakdown = await this.#repository.getBreakdown(query, dimension, list);
    return breakdown && { items: toBreakdownItems(dimension, breakdown, this.#localize), hasMore: breakdown.length === pageSize };
  }

  // There are only a few hundred countries, so all of them are loaded once and filtered locally
  async #loadCountries({ query }: ShorthandAnalyticsListModalData) {
    if(!this.#allCountries) {
      const countries: AnalyticsBreakdownItem[] = [];
      let page: AnalyticsBreakdownItem[] | undefined;

      do {
        page = await this.#repository.getBreakdown(query, 'Country', { limit: maxPageSize, offset: countries.length });
        if(!page) {
          return undefined;
        }

        countries.push(...page);
      } while(page.length === maxPageSize);

      this.#allCountries = countries;
    }

    const matches = filterCountries(this.#allCountries, this._search, this.#localize);
    return { items: toBreakdownItems('Country', matches, this.#localize), hasMore: false };
  }

  #localize = (key: string) =>
    this.localize.term(key);

  #onSearchInput(event: Event) {
    this._search = (event.target as HTMLElement & { value: string }).value;

    window.clearTimeout(this.#searchTimer);
    this.#searchTimer = window.setTimeout(() => this.#load(true), searchDelay);
  }

  static styles = [
    css`
      .search {
        width: 100%;
        margin-bottom: var(--uui-size-space-5);
      }

      .search uui-icon {
        align-self: center;
        padding-left: var(--uui-size-space-3);
      }

      uui-loader-bar {
        margin-bottom: var(--uui-size-space-3);
      }

      .load-more {
        display: block;
        margin-top: var(--uui-size-space-3);
      }
    `
  ];
}

export default ShorthandAnalyticsListModalElement;

declare global {
  interface HTMLElementTagNameMap {
    'shorthand-analytics-list-modal': ShorthandAnalyticsListModalElement;
  }
}
