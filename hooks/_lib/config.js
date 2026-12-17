// Shared config resolution for DotnetPilot hooks.
//
// `.planning/` lives under a user-scoped path: `~/.claude/projects/<flattened>/`.
// Legacy installs (and manual setups) keep `.planning/` inside the repo.
//
// Hooks look repo-local first, then fall back to user-scoped:
//   - Legacy users see zero change.
//   - New users have config picked up automatically after `/dotnet-pilot:project:init`.

const fs = require('fs');
const os = require('os');
const path = require('path');

function flattenCwd(cwd) {
  // Replicates Claude Code's memory-system transformation:
  //   D:\Projects\1Poc\dotnet-pilot  ->  D--Projects-1Poc-dotnet-pilot
  //   /home/user/projects/foo         ->  -home-user-projects-foo  (Linux)
  return cwd.replace(/:/g, '-').replace(/[\\/]/g, '-').replace(/^-+/, '');
}

function resolveConfigPath(cwd) {
  // Priority 1: repo-local .planning/config.json
  const local = path.join(cwd, '.planning', 'config.json');
  if (fs.existsSync(local)) return local;

  // Priority 2: user-scoped .planning/config.json (owned by dotnet-pilot-workflow)
  const flat = flattenCwd(cwd);
  const userScoped = path.join(os.homedir(), '.claude', 'projects', flat, '.planning', 'config.json');
  if (fs.existsSync(userScoped)) return userScoped;

  return null;
}

function loadConfig(cwd) {
  const p = resolveConfigPath(cwd);
  if (!p) return null;
  try {
    return JSON.parse(fs.readFileSync(p, 'utf8'));
  } catch {
    return null;
  }
}

function hookEnabled(cwd, hookKey) {
  const config = loadConfig(cwd);
  if (!config) return true; // default-on when no config
  return config.hooks?.[hookKey] !== false;
}

// Opt-in `hooks.*` booleans (e.g. stop_verify_block): default-OFF when the
// config or the key is absent — the inverse of hookEnabled.
function hookFlag(cwd, hookKey) {
  const config = loadConfig(cwd);
  return config?.hooks?.[hookKey] === true;
}

function resolvePlanningDir(cwd) {
  // Useful for hooks that read more than config.json (e.g., STATE.md).
  const local = path.join(cwd, '.planning');
  if (fs.existsSync(local)) return local;

  const flat = flattenCwd(cwd);
  const userScoped = path.join(os.homedir(), '.claude', 'projects', flat, '.planning');
  if (fs.existsSync(userScoped)) return userScoped;

  return null;
}

function projectModelEnabled(cwd) {
  const config = loadConfig(cwd);
  if (!config) return false;
  return config.enableProjectModel === true;
}

// Whether the statusline sync hook may wire ~/.claude/settings.json to point at
// the installed statusline. Default-OFF (like projectModelEnabled) because it
// mutates a user file that may already hold another statusLine — opt-in only.
function statuslineAutoEnable(cwd) {
  const config = loadConfig(cwd);
  if (!config) return false;
  return config.statusline?.auto_enable === true;
}

// Absolute path of the React/TypeScript frontend that pairs with this solution,
// from `frontend.path`. It may sit inside the repo or in a separate checkout;
// a relative value resolves against cwd. Null when none is configured.
function frontendRoot(cwd) {
  const configured = loadConfig(cwd)?.frontend?.path;
  if (typeof configured !== 'string' || !configured.trim()) return null;
  return path.resolve(cwd, configured.trim());
}

// True when `filePath` is `dir` itself or lies beneath it.
function isUnder(filePath, dir) {
  const rel = path.relative(dir, filePath);
  return !rel.startsWith('..') && !path.isAbsolute(rel);
}

// Machine-wide opt-out for the two SessionStart hooks that write under ~/.claude. The per-project
// `hooks.*` keys cannot serve here: a new machine has no project config before the first session.
function globalWritesDisabled() {
  const value = (process.env.DNP_NO_GLOBAL_WRITES || '').toLowerCase();
  return value === '1' || value === 'true';
}

module.exports = {
  globalWritesDisabled,
  frontendRoot,
  isUnder,
  flattenCwd,
  resolveConfigPath,
  loadConfig,
  hookEnabled,
  hookFlag,
  projectModelEnabled,
  statuslineAutoEnable,
  resolvePlanningDir,
};
