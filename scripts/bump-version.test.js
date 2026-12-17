const test = require('node:test');
const assert = require('node:assert');
const fs = require('fs');
const os = require('os');
const path = require('path');
const { bump } = require('./bump-version');

const ROOT = path.join(__dirname, '..');
const FILES = ['.claude-plugin/plugin.json', '.claude-plugin/marketplace.json', 'statusline/dnp-statusline.js', 'commands/utility/help.md', 'CHANGELOG.md'];

function copyOfRepoFiles() {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'dnp-bump-'));
  for (const file of FILES) {
    fs.mkdirSync(path.dirname(path.join(dir, file)), { recursive: true });
    fs.copyFileSync(path.join(ROOT, file), path.join(dir, file));
  }
  return dir;
}

const read = (dir, file) => fs.readFileSync(path.join(dir, file), 'utf8');

test('bump writes the new version to every file that carries it', () => {
  const dir = copyOfRepoFiles();
  bump(dir, '99.1.2', '2030-01-02');

  assert.strictEqual(JSON.parse(read(dir, '.claude-plugin/plugin.json')).version, '99.1.2');
  assert.strictEqual(JSON.parse(read(dir, '.claude-plugin/marketplace.json')).plugins[0].version, '99.1.2');
  assert.match(read(dir, 'statusline/dnp-statusline.js'), /STATUSLINE_VERSION = '99\.1\.2'/);
  assert.match(read(dir, 'commands/utility/help.md'), /DotnetPilot v99\.1\.2 —/);
});

test('bump opens a dated CHANGELOG section under Unreleased', () => {
  const dir = copyOfRepoFiles();
  bump(dir, '99.1.2', '2030-01-02');

  assert.match(read(dir, 'CHANGELOG.md'), /## \[Unreleased\]\r?\n\r?\n## \[99\.1\.2\] - 2030-01-02/);
});

test('bump rejects a malformed version and changes nothing', () => {
  const dir = copyOfRepoFiles();
  const before = FILES.map(f => read(dir, f));

  assert.throws(() => bump(dir, '99.1', '2030-01-02'), /MAJOR\.MINOR\.PATCH/);
  assert.deepStrictEqual(FILES.map(f => read(dir, f)), before);
});

test('bump rejects a version that already has a CHANGELOG section and changes nothing', () => {
  const dir = copyOfRepoFiles();
  const released = read(dir, 'CHANGELOG.md').match(/## \[(\d+\.\d+\.\d+)\]/g)[1].slice(4, -1);
  const before = FILES.map(f => read(dir, f));

  assert.throws(() => bump(dir, released, '2030-01-02'), /already has a section/);
  assert.deepStrictEqual(FILES.map(f => read(dir, f)), before);
});
