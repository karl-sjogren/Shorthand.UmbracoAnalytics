import { css, customElement, html, nothing, state } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { AnalyticsRepository } from '../api/analytics.repository.ts';
import '../components/overview.element.ts';
import { formatNumber } from '../shared/format.ts';
import { ignoreStorageKey } from '../tracker/tracker.ts';

const currentVisitorsRefreshInterval = 30_000;

@customElement('shorthand-analytics-dashboard')
export class ShorthandAnalyticsDashboardElement extends UmbLitElement {
  @state()
  private _currentVisitors?: number;

  // The backoffice runs on the same origin as the site, so the tracker reads the same flag
  @state()
  private _ignoreVisits = localStorage.getItem(ignoreStorageKey) === 'true';

  #repository = new AnalyticsRepository(this);
  #refreshTimer?: number;

  connectedCallback() {
    super.connectedCallback();

    this.#loadCurrentVisitors();
    this.#refreshTimer = window.setInterval(() => this.#loadCurrentVisitors(), currentVisitorsRefreshInterval);
  }

  disconnectedCallback() {
    super.disconnectedCallback();
    window.clearInterval(this.#refreshTimer);
  }

  render() {
    return html`
      <div class="header">
        ${this._currentVisitors === undefined ? nothing : html`
          <span class="current-visitors">
            <span class="pulse ${this._currentVisitors === 0 ? 'idle' : ''}" aria-hidden="true"></span>
            ${formatNumber(this._currentVisitors)} ${this.localize.term('shorthandAnalytics_currentVisitors')}
          </span>
        `}
        <uui-toggle
          label=${this.localize.term('shorthandAnalytics_ignoreMyVisits')}
          .checked=${this._ignoreVisits}
          @change=${this.#onIgnoreChange}></uui-toggle>
      </div>
      <shorthand-analytics-overview></shorthand-analytics-overview>
    `;
  }

  async #loadCurrentVisitors() {
    const currentVisitors = await this.#repository.getCurrentVisitors();
    if(currentVisitors !== undefined) {
      this._currentVisitors = currentVisitors;
    }
  }

  #onIgnoreChange(event: Event) {
    this._ignoreVisits = (event.target as HTMLElement & { checked: boolean }).checked;

    if(this._ignoreVisits) {
      localStorage.setItem(ignoreStorageKey, 'true');
    } else {
      localStorage.removeItem(ignoreStorageKey);
    }
  }

  static styles = [
    css`
      :host {
        display: block;
        padding: var(--uui-size-layout-1);
      }

      .header {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: var(--uui-size-space-5);
        margin-bottom: var(--uui-size-layout-1);
      }

      .current-visitors {
        display: flex;
        align-items: center;
        gap: var(--uui-size-space-2);
        color: var(--uui-color-text);

        /* Without this the line box is taller than the glyphs and the dot ends up below the text's visual center */
        line-height: 1;
      }

      .pulse {
        flex-shrink: 0;
        width: 8px;
        height: 8px;
        border-radius: 50%;
        background: var(--uui-color-positive);
      }

      .pulse.idle {
        background: var(--uui-color-danger);
      }
    `
  ];
}

export default ShorthandAnalyticsDashboardElement;

declare global {
  interface HTMLElementTagNameMap {
    'shorthand-analytics-dashboard': ShorthandAnalyticsDashboardElement;
  }
}
