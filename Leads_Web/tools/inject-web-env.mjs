
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const webRoot = path.resolve(__dirname, '..');
const monorepoEnv = path.resolve(webRoot, '../.env');
const envFile = process.env.ENV_FILE || (fs.existsSync(monorepoEnv) ? monorepoEnv : '');

function parseEnvFile(filePath) {
  if (!filePath || !fs.existsSync(filePath)) return {};
  const out = {};
  for (const line of fs.readFileSync(filePath, 'utf8').split(/\r?\n/)) {
    const trimmed = line.trim();
    if (!trimmed || trimmed.startsWith('#')) continue;
    const eq = trimmed.indexOf('=');
    if (eq <= 0) continue;
    const key = trimmed.slice(0, eq).trim();
    let value = trimmed.slice(eq + 1).trim();
    if (
      (value.startsWith('"') && value.endsWith('"')) ||
      (value.startsWith("'") && value.endsWith("'"))
    ) {
      value = value.slice(1, -1);
    }
    out[key] = value;
  }
  return out;
}

function escapeTsString(value) {
  return String(value).replace(/\\/g, '\\\\').replace(/'/g, "\\'");
}

const fileEnv = parseEnvFile(envFile);
const env = { ...fileEnv, ...process.env };

const apiPublicUrl = env.API_PUBLIC_URL || 'http://localhost:5230';
const officialSiteUrl = env.OFFICIAL_SITE_URL || 'https://www.betre.com.br';
const captchaSiteKey = env.CAPTCHA_SITE_KEY || '';
const captchaTestToken = env.CAPTCHA_TEST_TOKEN || '';
const consentVersion = env.CONSENT_VERSION || 'betre-site-current';

function renderEnvironment(production) {
  return `export const environment = {
  production: ${production ? 'true' : 'false'},
  apiBaseUrl: '${escapeTsString(apiPublicUrl)}',
  publicLeadCapture: {
    officialSiteUrl: '${escapeTsString(officialSiteUrl)}',
    captchaSiteKey: '${escapeTsString(captchaSiteKey)}',
    testCaptchaToken: '${escapeTsString(captchaTestToken)}',
    consentVersion: '${escapeTsString(consentVersion)}',
  },
} as const;
`;
}

const targets = [
  { file: 'src/environments/environment.ts', production: true },
  { file: 'src/environments/environment.hml.ts', production: true },
  { file: 'src/environments/environment.development.ts', production: false },
];

for (const { file, production } of targets) {
  const filePath = path.join(webRoot, file);
  fs.writeFileSync(filePath, renderEnvironment(production));
  console.log(`inject-web-env: ${file}`);
}

console.log(`inject-web-env: API_PUBLIC_URL=${apiPublicUrl}`);
if (envFile) console.log(`inject-web-env: fonte ${envFile}`);
