#!/usr/bin/env node
// Times how long a semantic question about a solution takes three ways:
//   cli-cold   `dotnet build-server shutdown`, `dotnet build --no-incremental`, then a text scan of every .cs file
//   cli-warm   `dotnet build` with nothing changed (build servers up), then the same scan
//   mcp-cold   start the Roslyn MCP server, initialize, first tool call (opens the MSBuildWorkspace)
//   mcp-warm   the same tool calls again on the loaded server
//
//   node scripts/bench-roslyn.js [--solution <path>] [--symbol <name>] [--server <dll|command>]
//                                [--runs <n>] [--warm <n>] [--json <out.json>]
//
// --solution defaults to samples/SmokeSolution, --symbol to OrderService. Each cold scenario runs
// --runs times (default 3) in a fresh process; each warm query runs --warm times (default 20).
// Reports medians; the headline ratio is median cli-cold / median mcp-warm of the slowest query.
'use strict';

const { spawnSync } = require('child_process');
const fs = require('fs');
const os = require('os');
const path = require('path');
const { startServer, defaultServer } = require('./smoke-roslyn');

const ROOT = path.resolve(__dirname, '..');

function parseArgs(argv) {
  const opts = { runs: 3, warm: 20, symbol: 'OrderService' };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (a === '--solution') opts.solution = argv[++i];
    else if (a === '--symbol') opts.symbol = argv[++i];
    else if (a === '--server') opts.server = argv[++i];
    else if (a === '--runs') opts.runs = Number(argv[++i]);
    else if (a === '--warm') opts.warm = Number(argv[++i]);
    else if (a === '--json') opts.json = argv[++i];
    else throw new Error(`unknown argument: ${a}`);
  }
  opts.solution = path.resolve(opts.solution ?? path.join(ROOT, 'samples', 'SmokeSolution', 'SmokeSolution.slnx'));
  opts.server ??= defaultServer();
  return opts;
}

const now = () => Number(process.hrtime.bigint()) / 1e6;
const median = xs => { const s = [...xs].sort((a, b) => a - b); const m = s.length >> 1; return s.length % 2 ? s[m] : (s[m - 1] + s[m]) / 2; };
const pct = (xs, p) => { const s = [...xs].sort((a, b) => a - b); return s[Math.min(s.length - 1, Math.ceil(p * s.length) - 1)]; };
const stats = xs => ({ n: xs.length, median: median(xs), min: Math.min(...xs), max: Math.max(...xs), p95: pct(xs, 0.95) });

function dotnet(args, cwd) {
  const t = now();
  const r = spawnSync('dotnet', args, { cwd, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  const ms = now() - t;
  if (r.status !== 0) throw new Error(`dotnet ${args.join(' ')} failed (${r.status}):\n${(r.stdout + r.stderr).slice(-3000)}`);
  return ms;
}

function sourceFiles(dir, out = []) {
  for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
    if (e.isDirectory()) {
      if (!['bin', 'obj', '.git', '.vs', 'node_modules'].includes(e.name)) sourceFiles(path.join(dir, e.name), out);
    } else if (e.name.endsWith('.cs')) out.push(path.join(dir, e.name));
  }
  return out;
}

// What an agent without semantic tools does after the build: read every file and match the name as text.
function textScan(dir, symbol) {
  const t = now();
  const re = new RegExp(`\\b${symbol}\\b`, 'g');
  const files = sourceFiles(dir);
  let hits = 0;
  for (const f of files) hits += (fs.readFileSync(f, 'utf8').match(re) ?? []).length;
  return { ms: now() - t, files: files.length, hits };
}

async function resolveQueries(server, symbol) {
  const found = await server.call('find_symbol', { symbolName: symbol });
  const def = (found.symbols ?? found.results ?? found.definitions ?? [])[0];
  if (!def?.file) throw new Error(`find_symbol found no definition of ${symbol}: ${JSON.stringify(found).slice(0, 500)}`);
  return [
    { name: 'find_symbol', args: { symbolName: symbol } },
    { name: 'find_references', args: { filePath: def.file, symbolName: symbol } },
    { name: 'check_di_completeness', args: {} },
  ];
}

async function mcpCold(opts, queries) {
  const t0 = now();
  const server = startServer(opts.server, opts.solution);
  try {
    await server.initialize();
    const t1 = now();
    await server.call(queries[0].name, queries[0].args);
    const t2 = now();
    return { totalMs: t2 - t0, startMs: t1 - t0, firstCallMs: t2 - t1 };
  } finally {
    server.stop();
  }
}

async function mcpWarm(opts, queries) {
  const server = startServer(opts.server, opts.solution);
  try {
    await server.initialize();
    for (const q of queries) await server.call(q.name, q.args); // load the workspace and every compilation once
    const out = {};
    for (const q of queries) {
      const times = [];
      for (let i = 0; i < opts.warm; i++) {
        const t = now();
        await server.call(q.name, q.args);
        times.push(now() - t);
      }
      out[q.name] = stats(times);
    }
    return out;
  } finally {
    server.stop();
  }
}

async function main() {
  const opts = parseArgs(process.argv.slice(2));
  if (!fs.existsSync(opts.solution)) throw new Error(`solution not found: ${opts.solution}`);
  const slnDir = path.dirname(opts.solution);
  const log = s => process.stderr.write(s + '\n');

  log(`solution: ${opts.solution}\nserver:   ${opts.server}\nsymbol:   ${opts.symbol}\n`);

  const probe = startServer(opts.server, opts.solution);
  let queries;
  try { await probe.initialize(); queries = await resolveQueries(probe, opts.symbol); } finally { probe.stop(); }

  log('restore (untimed)…');
  dotnet(['restore', opts.solution, '-nologo', '-v:q'], slnDir);

  const cliCold = [];
  for (let i = 0; i < opts.runs; i++) {
    dotnet(['build-server', 'shutdown'], slnDir);
    const build = dotnet(['build', opts.solution, '--no-incremental', '--no-restore', '-nologo', '-v:q'], slnDir);
    const scan = textScan(slnDir, opts.symbol);
    cliCold.push({ buildMs: build, scanMs: scan.ms, totalMs: build + scan.ms, files: scan.files, hits: scan.hits });
    log(`cli-cold  #${i + 1}: ${(build + scan.ms).toFixed(0)} ms`);
  }

  const cliWarm = [];
  for (let i = 0; i < opts.runs; i++) {
    const build = dotnet(['build', opts.solution, '--no-restore', '-nologo', '-v:q'], slnDir);
    const scan = textScan(slnDir, opts.symbol);
    cliWarm.push({ buildMs: build, scanMs: scan.ms, totalMs: build + scan.ms });
    log(`cli-warm  #${i + 1}: ${(build + scan.ms).toFixed(0)} ms`);
  }

  const cold = [];
  for (let i = 0; i < opts.runs; i++) {
    cold.push(await mcpCold(opts, queries));
    log(`mcp-cold  #${i + 1}: ${cold.at(-1).totalMs.toFixed(0)} ms`);
  }

  log(`mcp-warm  ${opts.warm}× per query…`);
  const warm = await mcpWarm(opts, queries);

  const slowestWarm = Object.entries(warm).sort((a, b) => b[1].median - a[1].median)[0];
  const result = {
    machine: { os: `${os.type()} ${os.release()}`, cpu: os.cpus()[0]?.model, cores: os.cpus().length, node: process.version,
      sdk: spawnSync('dotnet', ['--version'], { cwd: slnDir, encoding: 'utf8' }).stdout.trim() },
    solution: path.relative(ROOT, opts.solution) || opts.solution,
    sourceFiles: cliCold[0].files,
    symbol: opts.symbol,
    cliCold: { build: stats(cliCold.map(r => r.buildMs)), scan: stats(cliCold.map(r => r.scanMs)), total: stats(cliCold.map(r => r.totalMs)) },
    cliWarm: { build: stats(cliWarm.map(r => r.buildMs)), total: stats(cliWarm.map(r => r.totalMs)) },
    mcpCold: { total: stats(cold.map(r => r.totalMs)), start: stats(cold.map(r => r.startMs)), firstCall: stats(cold.map(r => r.firstCallMs)) },
    mcpWarm: warm,
    headline: {
      query: slowestWarm[0],
      cliColdMs: median(cliCold.map(r => r.totalMs)),
      mcpWarmMs: slowestWarm[1].median,
      speedup: median(cliCold.map(r => r.totalMs)) / slowestWarm[1].median,
      vsCliWarm: median(cliWarm.map(r => r.totalMs)) / slowestWarm[1].median,
    },
  };

  const f = ms => ms >= 100 ? ms.toFixed(0) : ms.toFixed(1);
  console.log(`\n${result.solution}: ${result.sourceFiles} .cs files · ${result.machine.cpu} · SDK ${result.machine.sdk}\n`);
  console.log('| Scenario | Median ms | Min | Max |');
  console.log('|---|---:|---:|---:|');
  const row = (label, s) => console.log(`| ${label} | ${f(s.median)} | ${f(s.min)} | ${f(s.max)} |`);
  row('CLI cold: build-server shutdown + rebuild + text scan', result.cliCold.total);
  row('  of which text scan', result.cliCold.scan);
  row('CLI warm: no-op build + text scan', result.cliWarm.total);
  row('MCP cold: server start + workspace load + first query', result.mcpCold.total);
  for (const [name, s] of Object.entries(warm)) row(`MCP warm: ${name} (n=${s.n}, p95 ${f(s.p95)})`, s);
  const h = result.headline;
  console.log(`\nHeadline: ${f(h.cliColdMs)} ms → ${f(h.mcpWarmMs)} ms (${h.query}) = ${h.speedup.toFixed(0)}× vs cold rebuild, ${h.vsCliWarm.toFixed(0)}× vs no-op build`);

  if (opts.json) fs.writeFileSync(opts.json, JSON.stringify(result, null, 2));
}

if (require.main === module) main().catch(err => { console.error(err.message); process.exit(1); });

module.exports = { sourceFiles };
