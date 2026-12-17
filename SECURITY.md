# Security

## Reporting a vulnerability

Report it privately through GitHub: open the repository's **Security** tab and choose
**Report a vulnerability**. Do not open a public issue for it. Include the plugin version
(`/dotnet-pilot:utility:help`), the `dnp-roslyn` version (`dnp-roslyn version`), your operating
system and the steps to reproduce.

Only the latest released version gets fixes.

## What is in scope

DotnetPilot runs on a developer's machine with that developer's permissions. These parts matter most:

- **`dnp-git-autoapprove`** answers the permission prompt for a single `git` or `gh` command on its
  allowlist. A command that should have prompted and did not is a vulnerability.
- **The SessionStart hooks** write to `~/.claude/CLAUDE.md`, `~/.claude/settings.json` and
  `~/.claude/dnp-statusline.js`. A write outside those files, or one that damages a file it could
  not parse, is a vulnerability.
- **`dnp-roslyn`** loads the solution with MSBuild, which runs the build logic of the projects it
  opens. Open only solutions you trust, as you would in an IDE.
- **Skill and agent text** that would lead an assistant to leak a secret, or to run a destructive
  command without asking, is a vulnerability.

The plugin sends no telemetry and makes no network requests.
