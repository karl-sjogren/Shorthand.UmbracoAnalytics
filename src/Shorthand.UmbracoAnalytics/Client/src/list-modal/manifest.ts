import type { ManifestModal } from '@umbraco-cms/backoffice/modal';

export const manifests: Array<UmbExtensionManifest> = [
  {
    type: 'modal',
    name: 'Shorthand Umbraco Analytics List Modal',
    alias: 'Shorthand.UmbracoAnalytics.Modal.List',
    js: () => import('./dialog.ts')
  } as ManifestModal
];
