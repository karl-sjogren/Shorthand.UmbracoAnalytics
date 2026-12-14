import { css, customElement, html, property } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { formatNumber } from '../shared/format.ts';

export type BarListItem = {
  label: string;
  value: number;
  detail?: string;
};

@customElement('shorthand-analytics-bar-list')
export class ShorthandAnalyticsBarListElement extends UmbLitElement {
  @property({ type: Array })
  items: BarListItem[] = [];

  @property()
  labelHeading = '';

  @property()
  valueHeading = '';

  @property({ attribute: false })
  emptyMessage?: string;

  render() {
    if(this.items.length === 0) {
      return html`<p class="empty">${this.emptyMessage ?? this.localize.term('shorthandAnalytics_noData')}</p>`;
    }

    const maximum = Math.max(...this.items.map(item => item.value));

    return html`
      <div class="headings">
        <span>${this.labelHeading}</span>
        <span>${this.valueHeading}</span>
      </div>
      <ol>
        ${this.items.map(item => html`
          <li>
            <div class="row">
              <span class="label" title=${item.label}>${item.label}</span>
              <span class="value">
                ${item.detail ? html`<span class="detail">${item.detail}</span>` : ''}
                ${formatNumber(item.value)}
              </span>
            </div>
            <div class="track">
              <div class="bar" style="width: ${maximum === 0 ? 0 : item.value / maximum * 100}%"></div>
            </div>
          </li>
        `)}
      </ol>
    `;
  }

  static styles = [
    css`
      :host {
        --sua-series-visitors: light-dark(#257de0, #338ced);

        display: block;
        color: var(--uui-color-text);
      }

      .headings {
        display: flex;
        justify-content: space-between;
        margin-bottom: var(--uui-size-space-2);
        color: var(--uui-color-text-alt);
        font-size: var(--uui-type-small-size);
      }

      ol {
        margin: 0;
        padding: 0;
        list-style: none;
      }

      li {
        margin-bottom: var(--uui-size-space-3);
      }

      .row {
        display: flex;
        gap: var(--uui-size-space-3);
        justify-content: space-between;
      }

      .label {
        overflow: hidden;
        text-overflow: ellipsis;
        white-space: nowrap;
      }

      .value {
        flex-shrink: 0;
        font-variant-numeric: tabular-nums;
      }

      .detail {
        margin-right: var(--uui-size-space-3);
        color: var(--uui-color-text-alt);
      }

      .track {
        height: 4px;
        margin-top: var(--uui-size-space-1);
      }

      .bar {
        height: 100%;
        min-width: 4px;
        border-radius: 2px;
        background: var(--sua-series-visitors);
      }

      .empty {
        color: var(--uui-color-text-alt);
      }
    `
  ];
}

export default ShorthandAnalyticsBarListElement;

declare global {
  interface HTMLElementTagNameMap {
    'shorthand-analytics-bar-list': ShorthandAnalyticsBarListElement;
  }
}
