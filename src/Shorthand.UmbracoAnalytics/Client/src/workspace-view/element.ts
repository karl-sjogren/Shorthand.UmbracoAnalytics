import { css, customElement, html, nothing, state } from '@umbraco-cms/backoffice/external/lit';
import { UMB_DOCUMENT_WORKSPACE_CONTEXT } from '@umbraco-cms/backoffice/document';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import '../components/overview.element.ts';

@customElement('shorthand-analytics-document-workspace-view')
export class ShorthandAnalyticsDocumentWorkspaceViewElement extends UmbLitElement {
  @state()
  private _contentKey?: string;

  constructor() {
    super();

    this.consumeContext(UMB_DOCUMENT_WORKSPACE_CONTEXT, context => {
      this.observe(context?.unique, unique => {
        this._contentKey = unique ?? undefined;
      });
    });
  }

  render() {
    if(!this._contentKey) {
      return nothing;
    }

    return html`<shorthand-analytics-overview content-key=${this._contentKey}></shorthand-analytics-overview>`;
  }

  static styles = [
    css`
      :host {
        display: block;
        padding: var(--uui-size-layout-1);
      }
    `
  ];
}

export default ShorthandAnalyticsDocumentWorkspaceViewElement;

declare global {
  interface HTMLElementTagNameMap {
    'shorthand-analytics-document-workspace-view': ShorthandAnalyticsDocumentWorkspaceViewElement;
  }
}
