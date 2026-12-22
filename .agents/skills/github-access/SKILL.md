---
name: github-access
description: >
  Work with GitHub repositories from OpenCode without gh CLI or API secrets:
  push/pull/delete branches with an already configured git credential helper,
  read Actions runs/jobs and PR pages as HTML or via the Orca browser,
  and avoid the known pitfalls (unauthenticated gh, anonymous API rate limit
  403, credential-manager-core warning). Use when the task involves GitHub
  (push, remote branches, PRs, Actions, CI status, "проверь CI", "слей PR",
  "удали ветку") and the user has not asked for something else.
---

# GitHub access from OpenCode

## Core rule

You almost never need a token. The machine already has `git` authenticated,
so:

- **Writes** (push, delete remote branch, fetch, merge locally): `git` uses the
  configured `credential.helper` (Windows: `manager` / `wincredman`). Just run
  `git push`. Never print, read or echo the token, and never ask the user to
  paste it in chat or in a file.
- **Reads** (PRs, Actions, releases, pages): `gh` CLI is usually **not logged
  in**, and anonymous `api.github.com` is rate-limited (`403 Forbidden`). Read
  the HTML page instead — `Invoke-WebRequest` or, better, the Orca browser
  (returns a rendered accessibility snapshot that is much easier to parse).

## Quick checks before doing anything

```powershell
git remote -v
git config --show-origin --get-all credential.helper
gh auth status        # expected to fail: not logged in — that is normal
```

If `git push` works, stop inventing workarounds.

## Push / fetch / delete remote branch

Use the remote name from `git remote -v` (in this repo it is `BeOK`):

```powershell
git push <remote> master                              # normal push
git fetch <remote> --prune                            # after merges
git push <remote> --delete "dependabot/..."           # remove stale branch
```

Ignore the harmless warning `git: 'credential-manager-core' is not a git
command` — the next helper in the chain (`manager`) handles it.

## Reading GitHub pages

### Actions runs list

`orca` is on `PATH` (`Get-Command orca`); if not, locate it under
`%LOCALAPPDATA%\Programs\orca\resources\bin\orca.exe`.

```powershell
$id = & orca tab create --url "https://github.com/<owner>/<repo>/actions" --json 2>$null | ConvertFrom-Json
$pg = $id.result.browserPageId
Start-Sleep -Seconds 4
$s = & orca snapshot --page $pg 2>$null | Out-String
($s -split "`n" | Select-String -Pattern 'listitem "' | Select-Object -First 6 | ForEach-Object { $_.Line.Trim() }) -join "`n"
& orca tab close --page $pg --json 2>$null | Out-Null
```

### Run ids without a browser (HTML scrape)

```powershell
$r = Invoke-WebRequest -Uri "https://github.com/<owner>/<repo>/actions" -Headers @{"User-Agent"="Mozilla/5.0"} -UseBasicParsing
[regex]::Matches($r.Content, '/<owner>/<repo>/actions/runs/(\d+)') |
  ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique -Descending | Select-Object -First 5
```

### Which job failed (HTML, no browser)

```powershell
$r = Invoke-WebRequest -Uri "https://github.com/<owner>/<repo>/actions/runs/<RUN_ID>" -Headers @{"User-Agent"="Mozilla/5.0"} -UseBasicParsing
[regex]::Matches($r.Content, '/<owner>/<repo>/actions/runs/\d+/job/(\d+)') |
  ForEach-Object { $_.Value } | Sort-Object -Unique
```

Then on the job page, decode the embedded JSON to get steps:

```powershell
$r = Invoke-WebRequest -Uri "https://github.com/<owner>/<repo>/actions/runs/<RUN_ID>/job/<JOB_ID>" -Headers @{"User-Agent"="Mozilla/5.0"} -UseBasicParsing
$dec = $r.Content -replace '\\u003c','<' -replace '\\u003e','>' -replace '\\"','"' -replace '\\n',"`n"
$dec = $dec -replace '&quot;','"' -replace '&#39;',"'" -replace '&amp;','&'
[regex]::Matches($dec, 'data-name="([^"]+)"\s*\n\s*data-number="\d+"\s*\n\s*data-conclusion="([^"]*)"') |
  ForEach-Object { $_.Groups[1].Value + " => " + $_.Groups[2].Value }
```

The step log itself is flattened in the same HTML; search it for `Error:`,
`Could not load`, `exit code 1`, `npm`, `dotnet` and print a short window
around the first hit (`[regex]::Replace($seg, '<[^>]+>', ' ') -replace '\s+', ' '`).

### Orca browser for interactive pages (PRs, merge button, logs)

Use when the HTML scrape is opaque: `orca tab create --url <url> --json` →
`orca snapshot --page <id>` → parse `- link "..."`, `- heading "..."`,
`- StaticText "..."` → `orca tab close --page <id>`. For a single-page app
(like Dependabot) expect to navigate with `orca goto` and wait a few seconds
before snapshotting.

## Pitfalls seen in this repo

- `gh` is not logged in → do not build flows around `gh pr`, `gh api`, `gh run`.
- Anonymous `api.github.com` → `403` rate limit; use HTML or Orca instead.
- GitHub **cannot delete PRs**, only close them. Closed PRs stay in history.
  To clear stale PRs: merge (if still needed) or close, then delete the
  remote **branch** (`git push --delete`).
- Pushes to `master` auto-mark PRs as **MERGED** only when the PR branch is
  merged; if you merge locally and push, the PR may show "closed", not
  "merged" — acceptable, but state it clearly.
- If a new commit breaks CI (e.g. Linux-only optional native deps in
  `package-lock.json` after a dependency bump), fix it on `master` before
  declaring victory; check the Actions run status.
- `.agents/` in the working tree is generated (e.g. FluentAssertions skill) —
  leave it untracked unless the user asks to commit it.
