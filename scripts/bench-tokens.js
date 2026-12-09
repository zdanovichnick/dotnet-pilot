#!/usr/bin/env node
// Compares how much text Claude reads to answer three questions about a solution, with and without
// the Roslyn MCP server:
//   outline     "what does this type expose?"   whole .cs file          vs get_class_outline
//   method      "show me this method"           whole .cs file          vs get_method_body
//   references  "where is this type used?"      grep lines / every matching file read in full
//                                                                       vs find_references
// Every .cs file outside bin/obj and Migrations/ is an outline case; every method name is a method case; every type
// declared in the solution is a references case. Tokens are estimated as characters / 4 for both
// sides, so the ratios hold even though absolute counts are approximate. The file baseline is the
// raw file text: the Read tool adds a line-number prefix to every line, so the real cost is higher.
//
//   node scripts/bench-tokens.js [--solution <path>] [--server <dll|command>] [--json <out.json>]
'use strict';

const fs = require('fs');
const path = require('path');
const { startServer, defaultServer } = require('./smoke-roslyn');
const { sourceFiles } = require('./bench-roslyn');

const ROOT = path.resolve(__dirname, '..');

function parseArgs(argv) {
  const opts = {};
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (a === '--solution') opts.solution = argv[++i];
    else if (a === '--server') opts.server = argv[++i];
    else if (a === '--json') opts.json = argv[++i];
    else throw new Error(`unknown argument: ${a}`);
  }
  opts.solution = path.resolve(opts.solution ?? path.join(ROOT, 'samples', 'SmokeSolution', 'SmokeSolution.slnx'));
  opts.server ??= defaultServer();
  return opts;
}

const tokens = text => Math.ceil(text.length / 4);
const median = xs => { const s = [...xs].sort((a, b) => a - b); const m = s.length >> 1; return s.length % 2 ? s[m] : (s[m - 1] + s[m]) / 2; };
const escape = s => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

function summarize(cases, baselineKey) {
  const base = cases.reduce((n, c) => n + c[baselineKey], 0);
  const roslyn = cases.reduce((n, c) => n + c.roslyn, 0);
  return {
    cases: cases.length,
    baselineTokens: base,
    roslynTokens: roslyn,
    ratio: base / roslyn,
    medianRatio: median(cases.map(c => c[baselineKey] / c.roslyn)),
  };
}

async function main() {
  const opts = parseArgs(process.argv.slice(2));
  if (!fs.existsSync(opts.solution)) throw new Error(`solution not found: ${opts.solution}`);
  const slnDir = path.dirname(opts.solution);
  const log = s => process.stderr.write(s + '\n');

  // Generated migrations are left out on both sides: they inflate the file baseline, and no agent reads them for usages.
  const files = sourceFiles(slnDir)
    .map(abs => path.relative(slnDir, abs).split(path.sep).join('/'))
    .filter(rel => !/(^|\/)Migrations\//.test(rel))
    .map(rel => ({ rel, text: fs.readFileSync(path.join(slnDir, rel), 'utf8') }));
  log(`solution: ${opts.solution}\n${files.length} .cs files`);

  const server = startServer(opts.server, opts.solution);
  const outline = [], method = [], references = [];
  try {
    await server.initialize();

    const types = [];
    for (const f of files) {
      const text = await server.callText('get_class_outline', { filePath: f.rel, className: '' });
      if (!text.startsWith('//')) continue;
      outline.push({ file: f.rel, file_: tokens(f.text), roslyn: tokens(text) });

      const seen = new Set();
      let typeName = null;
      for (const line of text.split('\n')) {
        const header = /^L\d+ .*?\b(?:class|record struct|record|struct|interface|enum|delegate) (\w+)/.exec(line);
        if (header) {
          typeName = header[1];
          types.push({ file: f.rel, name: typeName });
          continue;
        }
        const member = /^  L\d+ (.+)$/.exec(line);
        if (!member || /\{ (?:get|set|init)|\boperator\b|^\S+ event /.test(member[1])) continue;
        const call = /(\w+)(?:<[^()]*>)?\(/.exec(member[1]);
        if (!call || call[1] === typeName || seen.has(call[1])) continue;
        seen.add(call[1]);
        const body = await server.callText('get_method_body', { filePath: f.rel, methodName: call[1] });
        if (body.startsWith(`Method '`)) continue;
        method.push({ file: f.rel, name: call[1], file_: tokens(f.text), roslyn: tokens(body) });
      }
    }
    log(`${outline.length} outlines, ${method.length} methods, ${types.length} types`);

    const doneTypes = new Set();
    for (const t of types) {
      if (doneTypes.has(t.name)) continue;
      doneTypes.add(t.name);
      const re = new RegExp(`\\b${escape(t.name)}\\b`);
      const grepLines = [], matched = [];
      for (const f of files) {
        const lines = f.text.split(/\r?\n/);
        let hit = false;
        lines.forEach((l, i) => { if (re.test(l)) { hit = true; grepLines.push(`${f.rel}:${i + 1}:${l}`); } });
        if (hit) matched.push(f);
      }
      const refs = await server.callText('find_references', { filePath: t.file, symbolName: t.name });
      references.push({
        name: t.name,
        grep: tokens(grepLines.join('\n')),
        files_: matched.reduce((n, f) => n + tokens(f.text), 0),
        matchedFiles: matched.length,
        roslyn: tokens(refs),
      });
    }
  } finally {
    server.stop();
  }

  const result = {
    solution: path.relative(ROOT, opts.solution) || opts.solution,
    sourceFiles: files.length,
    estimate: 'characters / 4',
    outline: summarize(outline, 'file_'),
    method: summarize(method, 'file_'),
    referencesVsFiles: summarize(references, 'files_'),
    referencesVsGrep: summarize(references, 'grep'),
  };

  const n = x => x.toLocaleString('en-US');
  const r = x => `${x.toFixed(1)}×`;
  console.log(`\n${result.solution}: ${result.sourceFiles} .cs files · tokens ≈ characters / 4\n`);
  console.log('| Question | Cases | Without Roslyn | With Roslyn | Total ratio | Median ratio |');
  console.log('|---|---:|---:|---:|---:|---:|');
  const row = (label, s) => console.log(`| ${label} | ${s.cases} | ${n(s.baselineTokens)} | ${n(s.roslynTokens)} | ${r(s.ratio)} | ${r(s.medianRatio)} |`);
  row('Type API: whole file vs get_class_outline', result.outline);
  row('One method: whole file vs get_method_body', result.method);
  row('Usages: read matching files vs find_references', result.referencesVsFiles);
  row('Usages: grep lines vs find_references', result.referencesVsGrep);

  if (opts.json) fs.writeFileSync(opts.json, JSON.stringify({ ...result, cases: { outline, method, references } }, null, 2));
}

if (require.main === module) main().catch(err => { console.error(err.message); process.exit(1); });
