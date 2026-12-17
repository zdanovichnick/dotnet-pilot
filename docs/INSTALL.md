# Installing DotnetPilot: every option

The [README](../README.md#install) has the short path for Claude Code. This page has the rest:
installing from the terminal, updates, local development, and the Codex and Cursor packages.

Every app needs the Roslyn companion first: `dotnet tool install -g DotnetPilot.Mcp.Roslyn`
(.NET 10 SDK).

## Claude Code

<details>
<summary>Install from the terminal instead</summary>

```sh
claude plugin marketplace add zdanovichnick/dotnet-pilot
claude plugin install dotnet-pilot@dotnet-pilot-marketplace
```

Start a new Claude Code session in your solution directory afterwards.

</details>

<details>
<summary>Updates and local development</summary>

In `/plugin`, open the installed DotnetPilot plugin and choose **Update now**, then run
`/reload-plugins`. Enable auto-update for `dotnet-pilot-marketplace` in the marketplace
settings if you want automatic updates.

To refresh the marketplace manually:

```text
/plugin marketplace update dotnet-pilot-marketplace
/reload-plugins
```

From the terminal, `claude plugin update dotnet-pilot@dotnet-pilot-marketplace` does the
same; restart Claude Code to apply it.

For a session using a local clone, run in your terminal:

```sh
claude --plugin-dir "/absolute/path/to/dotnet-pilot"
```

</details>

## Codex

Use a recent **Codex CLI**, Git, and Node.js 18+. Run in your terminal:

```sh
git clone https://github.com/zdanovichnick/dotnet-pilot.git
cd dotnet-pilot
node scripts/build-host-plugins.js
codex plugin marketplace add ./dist/plugins/codex
codex plugin add dotnet-pilot@dotnet-pilot-marketplace
```

Already cloned this repository? Run the last three commands from its root.

Start a **new local chat in your .NET solution directory**, then invoke:

```text
$dnp-project-init
$dnp-dotnet-health-check
```

Use `$dotnet-pilot` to browse workflows. If skill names are namespaced, select the
corresponding DotnetPilot skill in the picker. Keep the clone and generated marketplace
folder available for updates.

**Verified:** all 12 [smoke checks](HOST-PLUGINS.md#interactive-smoke-checks) pass in
Codex CLI on Windows. The desktop app has not been tested yet. See the
[Codex setup guide](HOST-PLUGINS.md#install-in-codex).
Use the CLI or desktop app for plugins; the Codex IDE extension does not support them.

## Cursor

> On 30 November 2026 the vendor announced that Cursor is now the Grok Build desktop app
> ([announcement](https://grok.com/news/cursor-is-now-grok-build)). It says the core app experience
> is unchanged and that CLI and API automations calling `agent` keep working. It does not say
> whether the plugin format, the `~/.cursor/plugins/local` path or the `.cursor-plugin` manifest
> change, so this package and these steps still describe Cursor and have not been re-run on Grok
> Build. If your install does not find the plugin, check the Grok Build changelog first.

Use Git and Node.js 18+. Build the package in your terminal:

```sh
git clone https://github.com/zdanovichnick/dotnet-pilot.git
cd dotnet-pilot
node scripts/build-host-plugins.js
```

Already cloned? Run only the build command from its root. Then install the generated
folder using the instructions for your operating system.

<details open>
<summary>Windows — PowerShell</summary>

```powershell
$cursorPlugins = Join-Path $env:USERPROFILE ".cursor/plugins/local"
New-Item -ItemType Directory -Path $cursorPlugins -Force | Out-Null
Copy-Item -LiteralPath "./dist/plugins/cursor/dotnet-pilot" -Destination $cursorPlugins -Recurse
```

</details>

<details>
<summary>macOS / Linux</summary>

```sh
mkdir -p "$HOME/.cursor/plugins/local"
cp -R ./dist/plugins/cursor/dotnet-pilot "$HOME/.cursor/plugins/local/"
```

</details>

Restart Cursor, open your .NET solution directory, and check **Customize** for DotnetPilot
and its Roslyn MCP server. Choose these commands from the command picker:

```text
/dnp-project-init
/dnp-dotnet-health-check
```

**Verified:** the [smoke checks](HOST-PLUGINS.md#interactive-smoke-checks) pass in
Cursor CLI (`cursor-agent`) on Windows, except that step 11's migration was not run there. Its
result is carried over from Codex, which runs the same workflow text. The desktop app has not
been tested yet. See the [Cursor setup guide](HOST-PLUGINS.md#install-in-cursor) for updates.

<details>
<summary>Codex / Cursor: download a package instead of building</summary>

Open the [plugin package builds](https://github.com/zdanovichnick/dotnet-pilot/actions/workflows/host-plugins.yml),
choose a successful run, and download `dotnet-pilot-codex` or `dotnet-pilot-cursor`
from **Artifacts**. Extract the archive, including its dot-prefixed folders.

For **Codex**, register the extracted marketplace directory, then install:

```sh
codex plugin marketplace add "/absolute/path/to/extracted/dotnet-pilot-codex"
codex plugin add dotnet-pilot@dotnet-pilot-marketplace
```

That directory must contain `.agents/plugins/marketplace.json` and `dotnet-pilot/`.

For **Cursor**, copy the extracted `dotnet-pilot/` folder to
`~/.cursor/plugins/local/dotnet-pilot`, then restart Cursor.

This route skips Git and Node.js for package building. The .NET SDK and Roslyn companion
are still required. These are local packages; public marketplace submissions are pending.

</details>
