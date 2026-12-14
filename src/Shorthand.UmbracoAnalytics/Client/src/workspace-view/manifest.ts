import { UMB_DOCUMENT_WORKSPACE_ALIAS } from '@umbraco-cms/backoffice/document';
import { UMB_WORKSPACE_CONDITION_ALIAS } from '@umbraco-cms/backoffice/workspace';
import type { ManifestWorkspaceView } from '@umbraco-cms/backoffice/workspace';

export const manifests: Array<UmbExtensionManifest> = [
  {
    type: 'workspaceView',
    name: 'Shorthand Umbraco Analytics Document Workspace View',
    alias: 'Shorthand.UmbracoAnalytics.WorkspaceView.Document',
    elementName: 'shorthand-analytics-document-workspace-view',
    js: () => import('./element.ts'),
    weight: 50,
    meta: {
      label: '#shorthandAnalytics_tabLabel',
      pathname: 'analytics',
      icon: 'icon-chart-curve'
    },
    conditions: [
      {
        alias: UMB_WORKSPACE_CONDITION_ALIAS,
        match: UMB_DOCUMENT_WORKSPACE_ALIAS
      },
      {
        alias: 'Umb.Condition.WorkspaceEntityIsNew',
        match: false
      }
    ]
  } as ManifestWorkspaceView
];
