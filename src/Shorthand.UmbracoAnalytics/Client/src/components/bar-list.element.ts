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
            <span class="label" title=${item.label}>${item.label}</span>
            <span class="detail">${item.detail ?? ''}</span>
            <span class="value">${formatNumber(item.value)}</span>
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

      /* The rows share the list's columns, so details and values line up whatever the width of each number */
      ol {
        display: grid;
        grid-template-columns: minmax(0, 1fr) auto auto;
        column-gap: var(--uui-size-space-3);
        margin: 0;
        padding: 0;
        list-style: none;
      }

      li {
        display: grid;
        grid-column: 1 / -1;
        grid-template-columns: subgrid;
        margin-bottom: var(--uui-size-space-3);
      }

      .label {
        overflow: hidden;
        text-overflow: ellipsis;
        white-space: nowrap;
      }

      .value {
        text-align: right;
        font-variant-numeric: tabular-nums;
      }

      .detail {
        text-align: right;
        color: var(--uui-color-text-alt);
        font-variant-numeric: tabular-nums;
      }

      .track {
        grid-column: 1 / -1;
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
