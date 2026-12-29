#!/usr/bin/env node
// The single instance and the tray icon of MatDesktop on a real Linux desktop: Xvfb, openbox, Xfce's panel and a D-Bus of its own. The icon is read and used as the panel does it (StatusNotifierItem,
// com.canonical.dbusmenu). The job "tray" of .github/workflows/tray-linux.yml:
//
//   node tests/MatDesktop.TraySample/tray-linux.js <program> <folder for the pictures> [--app]
//
// <program> is MatDesktop.TraySample. With --app it is any program that has a copy of MatDesktop: then only what every program shows is checked (one program, one icon, and the icon again with a new panel).
// Needs xvfb openbox xfce4-panel dbus libglib2.0-bin python3-gi imagemagick x11-utils procps.
const { spawn, spawnSync } = require('child_process');
const fs = require('fs');
const os = require('os');
const path = require('path');

const PROGRAM = path.resolve(process.argv[2]);
const PICTURES = path.resolve(process.argv[3] || 'tray-linux');
const APP = process.argv.includes('--app');

if (!process.env.TRAY_INSIDE) {
  // A home, a runtime folder and a bus of its own, the environment set before the bus starts: what the bus starts (xfconf) gets it from there.
  const place = fs.mkdtempSync(path.join(os.tmpdir(), 'tray-'));
  for (const folder of ['home', 'run', 'temp']) fs.mkdirSync(path.join(place, folder), { mode: 0o700 });
  const env = { ...process.env, TRAY_INSIDE: place, HOME: path.join(place, 'home'), XDG_RUNTIME_DIR: path.join(place, 'run'), DISPLAY: ':7', LANG: 'C.UTF-8' };
  for (const name of ['XDG_CONFIG_HOME', 'XDG_DATA_HOME', 'XDG_CACHE_HOME', 'XDG_STATE_HOME', 'DBUS_SESSION_BUS_ADDRESS', 'WAYLAND_DISPLAY', 'TMPDIR']) delete env[name];
  if (APP) env.HOME = process.env.HOME; // where the program was installed
  process.exit(spawnSync('dbus-run-session', ['--', process.execPath, ...process.argv.slice(1)], { env, stdio: 'inherit' }).status ?? 1);
}

const sleep = ms => new Promise(done => setTimeout(done, ms));
const failures = [];
const check = (name, got, want) => {
  const ok = JSON.stringify(got) === JSON.stringify(want);
  console.log(`${String(Math.round(process.uptime())).padStart(4)} s  ${ok ? 'ok   ' : 'FAIL '} ${name}  got=${JSON.stringify(got)}${ok ? '' : ' want=' + JSON.stringify(want)}`);
  if (!ok) failures.push(name);
};
// What is wanted within the time, or what there was last.
const until = async (read, wanted, seconds = 15) => {
  for (const end = Date.now() + seconds * 1000; ;) {
    const got = read();
    if ((typeof wanted === 'function' ? wanted(got) : JSON.stringify(got) === JSON.stringify(wanted)) || Date.now() > end) return got;
    await sleep(200);
  }
};
const run = (program, ...args) => { const ran = spawnSync(program, args, { encoding: 'utf8', timeout: 15000 }); return (ran.stdout || '').trim(); };

// A process as a desktop starts it: `detached` is setsid, a session of the kernel of its own.
const started = [];
const start = (program, args = [], env = {}) => {
  const environment = { ...process.env, ...env };
  for (const name of Object.keys(environment)) if (environment[name] === undefined) delete environment[name];
  const child = spawn(program, args, { detached: true, env: environment, stdio: ['ignore', 'pipe', 'pipe'] });
  const process_ = { pid: child.pid, text: '', get runs() { return child.exitCode === null && child.signalCode === null; }, get code() { return child.exitCode; }, end: signal => child.kill(signal) };
  child.stdout.on('data', data => { process_.text += data; });
  child.stderr.on('data', data => { process_.text += data; });
  started.push(process_);
  return process_;
};
const lines = process_ => process_.text.split('\n').filter(Boolean);
const program = (args = [], env = {}) => start(PROGRAM, args, env);

// ---- the icon, as the panel sees it ----
const WATCHER = 'org.kde.StatusNotifierWatcher';
const ask = (to, at, method, ...args) => run('gdbus', 'call', '--session', '--timeout', '5', '--dest', to, '--object-path', at, '--method', method, ...args);
const panelRuns = () => ask(WATCHER, '/StatusNotifierWatcher', 'org.freedesktop.DBus.Peer.Ping') === '()';
const icons = process_ => ask(WATCHER, '/StatusNotifierWatcher', 'org.freedesktop.DBus.Properties.Get', WATCHER, 'RegisteredStatusNotifierItems').match(new RegExp(`org\\.kde\\.StatusNotifierItem-${process_.pid}-\\d+`, 'g')) || [];
const property = (item, name) => ask(item, '/StatusNotifierItem', 'org.freedesktop.DBus.Properties.Get', 'org.kde.StatusNotifierItem', name);
const entries = item => {
  const menu = (property(item, 'Menu').match(/'(\/[^']+)'/) || [])[1];
  if (!menu) return [];
  const layout = ask(item, menu, 'com.canonical.dbusmenu.GetLayout', '--', '0', '-1', '@as []');
  return [...layout.matchAll(/\((\d+), \{([^}]*)\}/g)].map(([, id, properties]) => ({ menu, id, text: (properties.match(/'label': <['"]([^'"]*)['"]>/) || [])[1] })).filter(entry => entry.text);
};
const click = (process_, text) => {
  const item = icons(process_)[0];
  const entry = item && entries(item).find(entry => entry.text === text);
  if (!entry) { check(`the menu offers ${text}`, item ? entries(item).map(entry => entry.text) : 'no icon', text); return; }
  ask(item, entry.menu, 'com.canonical.dbusmenu.Event', '--', entry.id, 'clicked', '<"">', '0');
};
const picture = name => { fs.mkdirSync(PICTURES, { recursive: true }); run('import', '-window', 'root', path.join(PICTURES, `${name}.png`)); };

// ---- the panel ----
const PANEL = `<?xml version="1.0" encoding="UTF-8"?>
<channel name="xfce4-panel" version="1.0">
  <property name="configver" type="int" value="2"/>
  <property name="panels" type="array"><value type="int" value="1"/>
    <property name="panel-1" type="empty">
      <property name="position" type="string" value="p=6;x=0;y=0"/><property name="length" type="uint" value="100"/>
      <property name="position-locked" type="bool" value="true"/><property name="size" type="uint" value="32"/>
      <property name="plugin-ids" type="array"><value type="int" value="1"/><value type="int" value="2"/></property>
    </property>
  </property>
  <property name="plugins" type="empty">
    <property name="plugin-1" type="string" value="systray"><property name="square-icons" type="bool" value="true"/></property>
    <property name="plugin-2" type="string" value="clock"/>
  </property>
</channel>
`;
const startPanel = async () => { start('xfce4-panel', ['--disable-wm-check']); return until(panelRuns, true, 25); };
const endPanel = async () => { run('pkill', '-x', 'xfce4-panel'); return until(panelRuns, false, 15); };

const finish = () => {
  if (failures.length > 0) {
    picture('failed');
    for (const process_ of started) console.log(`--- ${process_.pid} ${process_.runs ? 'runs' : 'ended with ' + process_.code}\n${process_.text.slice(-3000)}`);
  }
  for (const process_ of started) if (process_.runs) process_.end('SIGKILL');
  console.log(failures.length === 0 ? 'ALL OK' : `${failures.length} FAILED: ${failures.join(', ')}`);
  process.exit(failures.length === 0 ? 0 : 1);
};

(async () => {
  start('Xvfb', [':7', '-screen', '0', '1280x800x24', '-nolisten', 'tcp']);
  await until(() => spawnSync('xdpyinfo').status, 0, 10);
  start('openbox');
  const settings = path.join(process.env.HOME, '.config/xfce4/xfconf/xfce-perchannel-xml');
  fs.mkdirSync(settings, { recursive: true });
  fs.writeFileSync(path.join(settings, 'xfce4-panel.xml'), PANEL);
  check('a desktop with a notification area', await startPanel(), true);
  if (failures.length > 0) finish();

  // ---- one program, whoever starts it ----
  const first = program(APP ? [] : ['--first']);
  check('the program shows its icon', (await until(() => icons(first), all => all.length > 0, 40)).length, 1);
  if (failures.length > 0) finish();
  await sleep(2000);
  picture('1-icon');
  const second = program(['--show', 'a file.txt']);
  check('a start from another session of the kernel ends', (await until(() => second.runs, false, 20)), false);
  check('and the first one runs', first.runs, true);
  check('one icon', [icons(first).length, icons(second).length], [1, 0]);
  if (!APP) {
    check('its arguments arrived', await until(() => lines(first).filter(line => line.startsWith('second start')), all => all.length > 0), ['second start: --show|a file.txt']);
    const elsewhere = program(['elsewhere'], { TMPDIR: path.join(process.env.TRAY_INSIDE, 'temp') });
    check('a start with a temporary folder of its own ends, too', await until(() => elsewhere.runs, false), false);
    check('and is heard', await until(() => lines(first).includes('second start: elsewhere'), true), true);
  }
  if (second.runs) second.end('SIGKILL');

  // ---- a panel that starts anew ----
  for (const time of ['1', '2']) {
    check(`the panel ends (${time})`, await endPanel(), false);
    await sleep(1000);
    check(`and comes back (${time})`, await startPanel(), true);
    check(`with the icon (${time})`, (await until(() => icons(first), all => all.length > 0, 20)).length, 1);
  }
  await sleep(2000);
  check('the icon is there once', icons(first).length, 1);
  check('its menu is there, too', icons(first).length > 0 && entries(icons(first)[0]).length > 0, true);
  picture('2-new-panel');
  run('xfce4-panel', '--restart');
  await sleep(3000);
  check('a panel that starts itself anew has the icon', (await until(() => icons(first), all => all.length > 0, 20)).length, 1);
  check('the program ran all the time', first.runs, true);
  if (APP) finish();

  click(first, 'Open Tray Sample');
  check('a click in the menu arrives', await until(() => lines(first).includes('open'), true), true);

  // ---- another one takes over from the one that shows the icons, without a time in between ----
  await endPanel();
  const heard = watcher => lines(watcher).filter(line => line.includes(`StatusNotifierItem-${first.pid}-`)).length;
  const one = start('python3', [path.join(__dirname, 'watcher.py'), 'one']);
  check('something else that shows icons gets it', await until(() => heard(one), 1), 1);
  const two = start('python3', [path.join(__dirname, 'watcher.py'), 'two']);
  check('so does one that takes over from it', await until(() => heard(two), 1), 1);
  two.end('SIGKILL');
  check('and the one before it when it has the name again', await until(() => heard(one), 2), 2);
  one.end('SIGKILL');
  await until(panelRuns, false);
  await startPanel();
  check('the panel has it again', (await until(() => icons(first), all => all.length > 0, 20)).length, 1);

  // ---- an icon that the person hid ----
  click(first, 'Hide icon');
  check('a hidden icon goes', await until(() => icons(first).length, 0), 0);
  await endPanel();
  await startPanel();
  await sleep(3000);
  check('and a new panel does not bring it back', icons(first).length, 0);

  // ---- a program that ended, however ----
  first.end('SIGKILL');
  await until(() => first.runs, false);
  const next = program();
  check('after a program that was killed the next one is the first', await until(() => lines(next)[0], 'first'), 'first');
  check('with its icon', (await until(() => icons(next), all => all.length > 0, 20)).length, 1);

  // ---- two desktops of one person ----
  start('Xvfb', [':8', '-screen', '0', '1280x800x24', '-nolisten', 'tcp']);
  await until(() => spawnSync('xdpyinfo', ['-display', ':8']).status, 0, 10);
  const other = program([], { DISPLAY: ':8' });
  check('the other desktop has a program of its own', await until(() => lines(other)[0], 'first'), 'first');
  program(['to the other'], { DISPLAY: ':8.0' });
  program(['to the one'], { DISPLAY: ':7.0' });
  check('a start is heard on its desktop', await until(() => lines(other).filter(line => line.startsWith('second')), all => all.length > 0), ['second start: to the other']);
  check('and on the other', await until(() => lines(next).filter(line => line.startsWith('second')), all => all.length > 0), ['second start: to the one']);
  other.end('SIGKILL');

  // ---- a program that starts before the panel, and one that has put its icon away ----
  click(next, 'Quit');
  check('Quit ends it', await until(() => next.code, 0), 0);
  await endPanel();
  const early = program();
  await until(() => lines(early).includes('tray'), true);
  await sleep(1500);
  await startPanel();
  check('a panel that comes later gets the icon', (await until(() => icons(early), all => all.length > 0, 20)).length, 1);
  await sleep(2000);
  check('once', icons(early).length, 1);
  click(early, 'Dispose');
  check('an icon that is put away goes', await until(() => icons(early).length, 0), 0);
  await endPanel();
  await startPanel();
  await sleep(3000);
  check('and stays away, the program runs', [icons(early).length, early.runs], [0, true]);

  // ---- a system without a folder for the session ----
  early.end('SIGKILL');
  await until(() => early.runs, false);
  const bare = { XDG_RUNTIME_DIR: undefined };
  const alone = program([], bare);
  check('without XDG_RUNTIME_DIR it runs', await until(() => lines(alone)[0], 'first'), 'first');
  const late = program(['late'], bare);
  check('and once', await until(() => late.runs, false), false);
  check('and is heard', await until(() => lines(alone).filter(line => line.startsWith('second')), all => all.length > 0), ['second start: late']);
  finish();
})();
