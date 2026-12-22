import { manifests as dashboard } from './dashboard/manifest.ts';
import { manifests as listModal } from './list-modal/manifest.ts';
import { manifests as localization } from './localization/manifest.ts';
import { manifests as workspaceView } from './workspace-view/manifest.ts';

// Loaded from umbraco-package.json
export const manifests: Array<UmbExtensionManifest> = [
  ...dashboard,
  ...listModal,
  ...localization,
  ...workspaceView
];
