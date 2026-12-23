import { execFileSync } from 'node:child_process';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';

// Checks the client against the oldest supported backoffice, the normal type check uses the newest.
// The imports are redirected through the package's own export map, so new imports are covered as well.
const packageFolder = 'node_modules/backoffice-17';
const cacheFolder = 'node_modules/.cache/umbraco17';
const relativeRoot = '../../..';

const { exports } = JSON.parse(readFileSync(`${packageFolder}/package.json`, 'utf8'));
const paths = Object.fromEntries(
  Object.entries(exports)
    .filter(([name, target]) => name !== '.' && typeof target === 'string' && /\.(js|d\.ts)$/.test(target))
    .map(([name, target]) => [
      `@umbraco-cms/backoffice/${name.slice(2)}`,
      [`${relativeRoot}/${packageFolder}/${target.slice(2).replace(/(\.d\.ts|\.js)$/, '.d.ts')}`]
    ])
);

const configuration = {
  extends: `${relativeRoot}/tsconfig.json`,
  compilerOptions: {
    paths,
    types: [paths['@umbraco-cms/backoffice/extension-types'][0], 'vite/client']
  },
  include: [`${relativeRoot}/src`]
};

mkdirSync(cacheFolder, { recursive: true });
writeFileSync(`${cacheFolder}/tsconfig.json`, JSON.stringify(configuration, null, 2));

try {
  execFileSync('yarn', ['tsc', '--project', `${cacheFolder}/tsconfig.json`], { stdio: 'inherit', shell: true });
} catch {
  console.error('The client does not type check against Umbraco 17.');
  process.exit(1);
}
