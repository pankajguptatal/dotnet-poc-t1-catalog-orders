// Updates the usage tables in docs/claude-cost.md from Claude Code's local logs.
// Run by a Claude Code hook (at session start and after replies), or by hand:
//   node scripts/update-claude-cost.mjs --force
import { execSync } from 'node:child_process';
import { readFileSync, statSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const docPath = resolve(root, 'docs/claude-cost.md');
const START = '<!-- usage:start -->';
const END = '<!-- usage:end -->';
const ONE_HOUR = 60 * 60 * 1000;

const doc = readFileSync(docPath, 'utf8');
const start = doc.indexOf(START);
const end = doc.indexOf(END);
if (start < 0 || end < start) {
  throw new Error(`Markers ${START} and ${END} not found in ${docPath}`);
}

// The hook runs after every reply, so refresh at most once an hour.
if (!process.argv.includes('--force') && Date.now() - statSync(docPath).mtimeMs < ONE_HOUR) {
  process.exit(0);
}

// 1. Keep days already in the file: Claude Code deletes its own logs after about 30 days.
//    Read only the "By day" table; the weekly rows look the same and would be counted twice.
const days = new Map();
const [, savedDays = ''] = doc.slice(start, end).split('### By day');
for (const [, date, tokens, cost] of savedDays
  .matchAll(/^\| (\d{4}-\d{2}-\d{2}) \| ([\d,]+) \| ([\d.]+) \|$/gm)) {
  days.set(date, { tokens: Number(tokens.replaceAll(',', '')), cost: Number(cost) });
}

// 2. Add or refresh days from the logs, for this project only.
const json = execSync('npx -y ccusage@20.1.6 claude daily --instances --json', {
  encoding: 'utf8',
  stdio: ['ignore', 'pipe', 'ignore'],
  env: { ...process.env, CCUSAGE_TELEMETRY_DISABLED: '1' },
});
const project = root.replace(/[^a-zA-Z0-9]/g, '-'); // how Claude Code names its log folders
for (const day of JSON.parse(json).projects[project] ?? []) {
  days.set(day.date, { tokens: day.totalTokens, cost: day.totalCost });
}

// 3. Add the days up into weeks that start on Monday.
const weeks = new Map();
const sortedDays = [...days].sort(([a], [b]) => a.localeCompare(b));
for (const [date, { tokens, cost }] of sortedDays) {
  const monday = new Date(`${date}T00:00:00Z`);
  monday.setUTCDate(monday.getUTCDate() - ((monday.getUTCDay() + 6) % 7));
  const key = monday.toISOString().slice(0, 10);
  const week = weeks.get(key) ?? { tokens: 0, cost: 0 };
  weeks.set(key, { tokens: week.tokens + tokens, cost: week.cost + cost });
}

const table = (heading, rows) =>
  [
    `| ${heading} | Tokens | Estimated cost (USD) |`,
    '|---|---|---|',
    ...rows.map(([k, v]) => `| ${k} | ${v.tokens.toLocaleString('en-US')} | ${v.cost.toFixed(2)} |`),
  ].join('\n');

const tables = `${START}\n### By week\n\n${table('Week starting', [...weeks])}\n\n### By day\n\n${table('Date', sortedDays)}\n`;
writeFileSync(docPath, doc.slice(0, start) + tables + doc.slice(end));
