import { manifests as dashboard } from './dashboard/manifest.ts';
import { manifests as localization } from './localization/manifest.ts';
import { manifests as workspaceView } from './workspace-view/manifest.ts';

// Loaded from umbraco-package.json
export const manifests: Array<UmbExtensionManifest> = [
  ...dashboard,
  ...localization,
  ...workspaceView
];
