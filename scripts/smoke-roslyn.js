#!/usr/bin/env node
// Drives the Roslyn MCP server over stdio against samples/SmokeSolution and checks the findings
// that sample is built to produce (samples/SmokeSolution/README.md lists them).
//
//   node scripts/smoke-roslyn.js [--server <dll|command>] [--solution <path>] [--net11] [--verbose]
//
// --server defaults to the Release build of the server in this repo, falling back to Debug,
// then to `dnp-roslyn` on PATH. Exit code 0 when every check passes, 1 otherwise.
'use strict';

const { spawn } = require('child_process');
const fs = require('fs');
const path = require('path');

const ROOT = path.resolve(__dirname, '..');
const SERVER_BIN = path.join(ROOT, 'mcp', 'dotnet-pilot-mcp-roslyn', 'src', 'DotnetPilot.Mcp.Roslyn', 'bin');
const CALL_TIMEOUT_MS = 180_000;

function parseArgs(argv) {
  const opts = { verbose: false };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === '--server') opts.server = argv[++i];
    else if (argv[i] === '--solution') opts.solution = argv[++i];
    else if (argv[i] === '--net11') opts.net11 = true;
    else if (argv[i] === '--verbose') opts.verbose = true;
    else throw new Error(`unknown argument: ${argv[i]}`);
  }
  const sample = opts.net11 ? 'SmokeNet11' : 'SmokeSolution';
  opts.solution = path.resolve(opts.solution ?? path.join(ROOT, 'samples', sample, `${sample}.slnx`));
  if (!opts.server) {
    opts.server = ['Release', 'Debug']
      .map(c => path.join(SERVER_BIN, c, 'net10.0', 'DotnetPilot.Mcp.Roslyn.dll'))
      .find(p => fs.existsSync(p)) ?? 'dnp-roslyn';
  }
  return opts;
}

function startServer(server, solution) {
  const [cmd, args] = server.endsWith('.dll') ? ['dotnet', [server]] : [server, []];
  const child = spawn(cmd, [...args, '--solution', solution], { stdio: ['pipe', 'pipe', 'pipe'] });
  let buf = '';
  let stderr = '';
  let nextId = 0;
  const pending = new Map();

  child.stderr.on('data', d => { stderr += d; });
  child.stdout.on('data', d => {
    buf += d;
    let nl;
    while ((nl = buf.indexOf('\n')) >= 0) {
      const line = buf.slice(0, nl).trim();
      buf = buf.slice(nl + 1);
      if (!line) continue;
      const msg = JSON.parse(line);
      const waiter = pending.get(msg.id);
      if (waiter) { pending.delete(msg.id); waiter.resolve(msg); }
    }
  });
  child.on('exit', code => {
    for (const w of pending.values()) w.reject(new Error(`server exited (${code}): ${stderr.slice(-2000)}`));
    pending.clear();
  });
  child.on('error', err => {
    for (const w of pending.values()) w.reject(err);
    pending.clear();
  });

  const write = msg => child.stdin.write(JSON.stringify({ jsonrpc: '2.0', ...msg }) + '\n');
  const request = (method, params) => new Promise((resolve, reject) => {
    const id = ++nextId;
    const timer = setTimeout(() => { pending.delete(id); reject(new Error(`${method} timed out`)); }, CALL_TIMEOUT_MS);
    pending.set(id, {
      resolve: m => { clearTimeout(timer); resolve(m); },
      reject: e => { clearTimeout(timer); reject(e); },
    });
    write({ id, method, params });
  });

  return {
    async initialize() {
      await request('initialize', { protocolVersion: '2025-06-18', capabilities: {}, clientInfo: { name: 'dnp-smoke', version: '1' } });
      write({ method: 'notifications/initialized' });
    },
    async listTools() {
      const r = await request('tools/list', {});
      return r.result.tools;
    },
    async callText(name, args = {}) {
      const r = await request('tools/call', { name, arguments: args });
      if (r.error) throw new Error(`${name}: ${JSON.stringify(r.error)}`);
      return r.result.content.map(c => c.text).join('\n');
    },
    async call(name, args = {}) {
      const text = await this.callText(name, args);
      try { return JSON.parse(text); } catch { return text; }
    },
    stop() { child.kill(); },
  };
}

// Benign look-alikes (method-group use, typeof-only use, a filtered catch, a cancellable await)
// that find_dead_code and detect_antipatterns must leave alone; they prove precision, where the
// planted defects prove recall.
const CONTROLS_FILE = 'src/Smoke.Application/Controls.cs';

const EXPECTED_TOOLS = [
  'check_architecture_violations', 'check_di_completeness', 'detect_antipatterns',
  'detect_circular_dependencies', 'find_callers', 'find_dead_code', 'find_di_consumers',
  'find_di_registrations', 'find_implementations', 'find_references', 'find_symbol',
  'get_class_outline', 'get_ef_models', 'get_method_body', 'get_solution_structure', 'reload_solution',
];

async function run(opts) {
  const results = [];
  const check = (name, ok, detail) => results.push({ name, ok: Boolean(ok), detail });
  const server = startServer(opts.server, opts.solution);

  try {
    await server.initialize();

    const listed = await server.listTools();
    const tools = listed.map(t => t.name);
    const absent = EXPECTED_TOOLS.filter(t => !tools.includes(t));
    check('tools/list exposes all 16 tools', absent.length === 0, absent.length ? `missing: ${absent.join(', ')}` : `${tools.length} tools`);
    const sizeLimit = listed.find(t => t.name === 'find_references')?._meta?.['anthropic/maxResultSizeChars'];
    check('tools/list: solution-wide tools raise the result-size limit', sizeLimit === 200000, `find_references _meta: ${sizeLimit ?? '(none)'}`);

    const structure = await server.call('get_solution_structure');
    if (opts.net11) {
      const project = structure.projects?.find(p => p.name === 'SmokeNet11');
      check('get_solution_structure: SmokeNet11 targets net11.0', project?.targetFramework === 'net11.0', project?.targetFramework ?? JSON.stringify(structure));

      const symbol = await server.call('find_symbol', { symbolName: 'Pet' });
      const definition = symbol.definitions?.[0];
      check('find_symbol: Pet union resolves in Pet.cs', symbol.count === 1 && definition?.kind === 'NamedType' && definition?.file === 'Pet.cs', JSON.stringify(symbol));

      const outline = await server.callText('get_class_outline', { filePath: 'Pet.cs', className: 'Pet' });
      check('get_class_outline: Pet union lists its cases', outline.split('\n').includes('L5 public union Pet(Cat, Dog)'), outline);
      return results;
    }

    const projectNames = (structure.projects ?? []).map(p => p.name).sort();
    check('get_solution_structure: 5 projects', projectNames.length === 5, projectNames.join(', '));

    const di = await server.call('check_di_completeness');
    const missing = (di.missing ?? []).map(m => m.interface).sort();
    check('check_di_completeness: only IPaymentGateway is missing', missing.length === 1 && missing[0] === 'IPaymentGateway', `missing: ${missing.join(', ') || '(none)'}`);
    const captive = (di.captive ?? []).map(c => `${c.consumer}->${c.dependency}`);
    check('check_di_completeness: OrderCache captures IOrderRepository', captive.includes('OrderCache->IOrderRepository'), `captive: ${captive.join(', ') || '(none)'}`);
    const scans = di.scans ?? [];
    check('check_di_completeness: one Scrutor scan detected', scans.length === 1, `scans: ${scans.length}`);
    check('check_di_completeness: the scan is resolved', scans.length === 1 && scans[0].status === 'resolved', `status: ${scans[0]?.status ?? '(n/a)'}`);

    const arch = await server.call('check_architecture_violations', { style: '' });
    check('check_architecture_violations: no violations', arch.violationCount === 0, `violations: ${arch.violationCount}`);

    const cycles = await server.call('detect_circular_dependencies');
    check('detect_circular_dependencies: no cycles', cycles.cycleCount === 0, `cycles: ${cycles.cycleCount}`);

    const ef = await server.call('get_ef_models');
    const ctx = (ef.contexts ?? []).find(c => c.name === 'SmokeDbContext');
    const entities = (ctx?.entities ?? []).map(e => e.name).sort().join(',');
    check('get_ef_models: SmokeDbContext maps Order and OrderLine', entities === 'Order,OrderLine', entities || '(no context)');

    const symbol = await server.call('find_symbol', { symbolName: 'OrderService' });
    check('find_symbol: OrderService defined once', symbol.count === 1, `count: ${symbol.count}`);

    const callers = await server.call('find_callers', { filePath: 'src/Smoke.Application/OrderService.cs', methodName: 'PlaceAsync' });
    const callerFiles = (callers.callers ?? []).map(c => c.file).sort();
    check('find_callers: PlaceAsync called from the API and the test', callerFiles.includes('src/Smoke.Api/Program.cs') && callerFiles.includes('tests/Smoke.Tests/OrderServiceTests.cs'), callerFiles.join(', '));

    const dead = await server.call('find_dead_code', { scope: '' });
    const items = dead.items ?? [];
    const keys = items.map(i => `${i.file}:${i.line}:${i.name}`);
    check('find_dead_code: no duplicate items', new Set(keys).size === keys.length, `${keys.length} items, ${new Set(keys).size} distinct`);
    const di_classes = items.filter(i => i.name === 'DependencyInjection');
    check('find_dead_code: DependencyInjection classes are live', di_classes.length === 0, `${di_classes.length} reported`);
    const controlItems = items.filter(i => i.file === CONTROLS_FILE);
    check('find_dead_code: negative controls are not reported', controlItems.length === 0, controlItems.map(i => `${i.line}:${i.name}`).join(', ') || '(none)');

    const anti = await server.call('detect_antipatterns', { filePath: CONTROLS_FILE });
    check('detect_antipatterns: negative controls are scanned', anti.scannedFiles === 1, `scannedFiles: ${anti.scannedFiles}`);
    check('detect_antipatterns: negative controls are not reported', anti.issueCount === 0, (anti.issues ?? []).map(i => `${i.line}:${i.pattern}`).join(', ') || '(none)');
    check('detect_antipatterns: a clean result carries the not-analyzed note', typeof anti.note === 'string' && anti.note.includes('never follows calls'), String(anti.note ?? '(no note)').slice(0, 60));
    const deadNone = await server.call('find_dead_code', { scope: 'Smoke.Domain' });
    check('find_dead_code: a clean result carries the not-analyzed note', deadNone.deadCount === 0 && typeof deadNone.note === 'string' && deadNone.note.includes('never inspected'), `deadCount: ${deadNone.deadCount}`);
  } finally {
    server.stop();
  }
  return results;
}

async function main() {
  const opts = parseArgs(process.argv.slice(2));
  if (!fs.existsSync(opts.solution)) {
    console.error(`solution not found: ${opts.solution}`);
    process.exit(1);
  }
  console.log(`server:   ${opts.server}\nsolution: ${opts.solution}\n`);
  const results = await run(opts);
  for (const r of results) console.log(`${r.ok ? 'PASS' : 'FAIL'}  ${r.name}${opts.verbose || !r.ok ? `  (${r.detail})` : ''}`);
  const failed = results.filter(r => !r.ok).length;
  console.log(`\n${results.length - failed}/${results.length} passed`);
  process.exit(failed ? 1 : 0);
}

if (require.main === module) main().catch(err => { console.error(err.message); process.exit(1); });

module.exports = { startServer, defaultServer: () => parseArgs([]).server };
