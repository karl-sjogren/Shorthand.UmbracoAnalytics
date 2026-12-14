import type { ManifestDashboard } from '@umbraco-cms/backoffice/dashboard';

export const manifests: Array<UmbExtensionManifest> = [
  {
    type: 'dashboard',
    name: 'Shorthand Umbraco Analytics Dashboard',
    alias: 'Shorthand.UmbracoAnalytics.Dashboard',
    elementName: 'shorthand-analytics-dashboard',
    js: () => import('./element.ts'),
    weight: 900,
    meta: {
      label: '#shorthandAnalytics_dashboardLabel',
      pathname: 'analytics'
    },
    conditions: [
      {
        alias: 'Umb.Condition.SectionAlias',
        match: 'Umb.Section.Content'
      }
    ]
  } as ManifestDashboard
];
