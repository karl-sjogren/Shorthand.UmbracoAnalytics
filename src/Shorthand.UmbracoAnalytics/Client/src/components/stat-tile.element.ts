import { css, customElement, html, nothing, property } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { formatPercent } from '../shared/format.ts';

@customElement('shorthand-analytics-stat-tile')
export class ShorthandAnalyticsStatTileElement extends UmbLitElement {
  @property()
  label = '';

  @property()
  value = '';

  @property()
  hint?: string;

  // Relative change from the previous period, null when there is nothing to compare with
  @property({ type: Number })
  change?: number | null;

  render() {
    return html`
      <div class="label">
        ${this.label}
        ${this.hint ? html`<span class="hint" title=${this.hint} aria-label=${this.hint}>*</span>` : nothing}
      </div>
      <div class="value">${this.value}</div>
      ${this.#renderChange()}
    `;
  }

  #renderChange() {
    if(this.change === undefined) {
      return nothing;
    }

    if(this.change === null) {
      return html`<div class="change">${this.localize.term('shorthandAnalytics_noComparison')}</div>`;
    }

    // Arrow and sign carry the direction, so the text stays in neutral ink
    const arrow = this.change > 0 ? '▲' : this.change < 0 ? '▼' : '';
    return html`
      <div class="change">
        ${arrow} ${formatPercent(Math.abs(this.change))} ${this.localize.term('shorthandAnalytics_comparedToPrevious')}
      </div>
    `;
  }

  static styles = [
    css`
      :host {
        display: block;
        padding: var(--uui-size-space-4) var(--uui-size-space-5);
        border: 1px solid var(--uui-color-border);
        border-radius: var(--uui-border-radius);
        background: var(--uui-color-surface);
        color: var(--uui-color-text);
      }

      .label {
        color: var(--uui-color-text-alt);
        font-size: var(--uui-type-small-size);
      }

      .hint {
        cursor: help;
      }

      .value {
        margin-top: var(--uui-size-space-1);
        font-size: var(--uui-type-h4-size);
        font-weight: 700;
        font-variant-numeric: tabular-nums;
      }

      .change {
        margin-top: var(--uui-size-space-1);
        color: var(--uui-color-text-alt);
        font-size: var(--uui-type-small-size);
      }
    `
  ];
}

export default ShorthandAnalyticsStatTileElement;

declare global {
  interface HTMLElementTagNameMap {
    'shorthand-analytics-stat-tile': ShorthandAnalyticsStatTileElement;
  }
}
