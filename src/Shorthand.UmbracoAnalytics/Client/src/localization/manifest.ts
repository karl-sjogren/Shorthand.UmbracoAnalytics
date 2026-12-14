import type { ManifestLocalization } from '@umbraco-cms/backoffice/localization';

export const manifests: Array<UmbExtensionManifest> = [
  {
    type: 'localization',
    alias: 'Shorthand.UmbracoAnalytics.Localize.English',
    name: 'Shorthand Umbraco Analytics English',
    meta: {
      culture: 'en'
    },
    js: () => import('./translations/en.ts')
  } as ManifestLocalization,
  {
    type: 'localization',
    alias: 'Shorthand.UmbracoAnalytics.Localize.Swedish',
    name: 'Shorthand Umbraco Analytics Swedish',
    meta: {
      culture: 'sv'
    },
    js: () => import('./translations/sv.ts')
  } as ManifestLocalization
];
