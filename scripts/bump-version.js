#!/usr/bin/env node
// Sets the plugin version in every file that carries it and opens the CHANGELOG section for it.
//
//   node scripts/bump-version.js 4.7.0
//
// The Roslyn server has its own version in its .csproj and is not touched here.

const fs = require('fs');
const path = require('path');

const SEMVER = /^\d+\.\d+\.\d+$/;

// [relative path, how the version appears in that file]. check-consistency.js fails when these disagree.
const TARGETS = [
  ['.claude-plugin/plugin.json', v => `"version": "${v}"`],
  ['.claude-plugin/marketplace.json', v => `"version": "${v}"`],
  ['statusline/dnp-statusline.js', v => `const STATUSLINE_VERSION = '${v}';`],
  ['commands/utility/help.md', v => `DotnetPilot v${v} —`],
];

function bump(root, next, date) {
  if (!SEMVER.test(next)) throw new Error(`"${next}" is not a MAJOR.MINOR.PATCH version`);
  const current = JSON.parse(fs.readFileSync(path.join(root, '.claude-plugin/plugin.json'), 'utf8')).version;
  if (current === next) throw new Error(`the plugin is already at ${next}`);

  const edits = TARGETS.map(([file, shape]) => {
    const full = path.join(root, file);
    const text = fs.readFileSync(full, 'utf8');
    const from = shape(current);
    if (text.split(from).length !== 2) throw new Error(`${file}: expected exactly one "${from}"`);
    return [full, text.replace(from, shape(next))];
  });

  const changelogPath = path.join(root, 'CHANGELOG.md');
  const changelog = fs.readFileSync(changelogPath, 'utf8');
  const heading = '## [Unreleased]';
  if (changelog.split(heading).length !== 2) throw new Error(`CHANGELOG.md: expected exactly one "${heading}"`);
  if (changelog.includes(`## [${next}]`)) throw new Error(`CHANGELOG.md already has a section for ${next}`);
  const eol = changelog.includes('\r\n') ? '\r\n' : '\n';
  edits.push([changelogPath, changelog.replace(heading, `${heading}${eol}${eol}## [${next}] - ${date}`)]);

  // Nothing is written until every file has been checked, so a failure leaves the tree unchanged.
  for (const [full, text] of edits) fs.writeFileSync(full, text);
  return { current, next };
}

module.exports = { bump };

if (require.main === module) {
  try {
    const { current, next } = bump(path.join(__dirname, '..'), process.argv[2] || '', new Date().toISOString().slice(0, 10));
    console.log(`${current} -> ${next}. Check CHANGELOG.md and the README "New in" block, then run node hooks/__tests__/check-consistency.js.`);
  } catch (e) {
    console.error(`bump-version: ${e.message}`);
    process.exit(1);
  }
}
