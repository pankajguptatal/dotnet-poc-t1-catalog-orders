# Claude cost

The tables below update themselves: a Claude Code hook runs `scripts/update-claude-cost.mjs` when a session
starts and after replies, at most once an hour. Nobody has to run `/usage` by hand.

- **What it counts:** Claude Code usage for this project on this machine. Not included: claude.ai chats and
  other computers.
- **What the cost means:** an *estimate* at API list prices. On a Pro or Max subscription it is not the bill;
  use it to compare days and weeks. With an API key, the real charge is on the Claude Console cost page.
- **Tokens** include cached input, which is re-read on every request and is much cheaper than new input.
  That is why the number looks large.
- **Week 1 (21–24 Dec) is missing:** on 29 Dec the log folder held no Week 1 sessions.
- **How it works:** the script uses [`ccusage`](https://ccusage.com), a third-party tool that reads Claude
  Code's local logs. Saved days stay here after Claude Code deletes its old logs.
- **Refresh by hand:** `node scripts/update-claude-cost.mjs --force`

## Usage

<!-- usage:start -->
### By week

| Week starting | Tokens | Estimated cost (USD) |
|---|---|---|
| 2026-12-28 | 25,700,031 | 23.15 |

### By day

| Date | Tokens | Estimated cost (USD) |
|---|---|---|
| 2026-12-29 | 23,680,032 | 16.90 |
| 2026-12-30 | 2,019,999 | 6.25 |
<!-- usage:end -->
