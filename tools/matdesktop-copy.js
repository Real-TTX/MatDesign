#!/usr/bin/env node
// Copies MatDesktop (src/MatDesktop, the toolkit for desktop programs: docs/DESKTOP.md) into a program (rule CODE-03: a program copies, nothing is loaded from elsewhere):
//   node tools/matdesktop-copy.js <folder of the program's project> [--dry] [--tokens-only | --winforms | --client | --no-client]
// It writes every .cs and .axaml file of src/MatDesktop into <folder>/MatDesktop/ (the folders kept: Client, Controls, Forms, Ribbon, Setup, Themes, Tokens, Tray, Windows) with the first line
//   // MatDesktop <version> – a copy from MatDesign, do not edit here          (an XML comment in an .axaml file)
// and matdesktop.version next to them (the version, then the SHA-256 of each file as copied, like sha256sum), removes the files of an older copy that the package no longer has,
// and says which package references the program's project still needs.
// --tokens-only copies only the files that need nothing but System: Tokens/MatTokens.g.cs, Tokens/MatColor.cs and Tokens/MatPalette.cs, for a tray that stays WinForms (AGENT-05).
// --winforms copies every file that needs nothing but System (the PLAIN list): the tokens and the colours, the icons of the sprite as segments (Tokens/MatIconPaths.g.cs), and also the texts (MatText), the version (MatVersion), the states (MatState),
// the order of the tray menu (Tray/MatTrayMenu.cs), the single instance and the definition of a ribbon (Ribbon/MatRibbonModel.cs, free of any user interface), the menu as data (MatNavModel.cs) and the rule of where a window starts (Windows/MatWindowPlacement.cs), so that a WinForms tray or setup
// does not write them again, the sign-in at a server with the store of its key (Client), and a form as data (Forms: MatFormModel, MatHsv, MatGradient, MatOrders). A test holds the list to the files that name no Avalonia.
// --client and --no-client are for a program of two projects, a core without a user interface (<App>.Core) and the program that references it: --client copies the sign-in and the store of the key
// (Client/*.cs, only System), a form as data (the four files of Forms that need only System) and MatDesktopInfo.cs into the core, --no-client copies everything else into the program. Run both, each with its folder: together they are the whole package, no file is
// in both (the same type in two assemblies would be a warning of the compiler), and each copy has a matdesktop.version of its own.
// The version is MatDesktopVersion in src/MatDesktop/MatDesktop.csproj. Generated files are copied as they are in the repository (run node tools/desktop.js first, CI holds them fresh).
// Exit code: 0 copied, 64 wrong arguments, 66 the folder is not a project folder.
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const args = process.argv.slice(2);
const dry = args.includes('--dry');
const tokensOnly = args.includes('--tokens-only');
const winforms = args.includes('--winforms');
const client = args.includes('--client');
const noClient = args.includes('--no-client');
const PARTS = ['--tokens-only', '--winforms', '--client', '--no-client'];
const USAGE = `usage: node tools/matdesktop-copy.js <folder of the program's project> [--dry] [${PARTS.join(' | ')}]`;
const parts = PARTS.filter(p => args.includes(p));
if (parts.length > 1) { console.error(`${parts.join(' and ')}: only one of them for a folder`); process.exit(64); }
const unknown = args.filter(a => a.startsWith('--') && a !== '--dry' && !PARTS.includes(a));
if (unknown.length > 0) { console.error(`unknown: ${unknown.join(' ')}\n${USAGE}`); process.exit(64); } // a mistyped switch would copy the whole package
const part = parts.length > 0 ? ` ${parts[0]}` : '';
const target = args.find(a => !a.startsWith('--'));
if (!target) { console.error(USAGE); process.exit(64); }

const source = path.join(__dirname, '..', 'src', 'MatDesktop');
const project = fs.readFileSync(path.join(source, 'MatDesktop.csproj'), 'utf8');
const version = (/<MatDesktopVersion>([^<]+)<\/MatDesktopVersion>/.exec(project) || [])[1];
if (!version) { console.error('MatDesktopVersion is missing in src/MatDesktop/MatDesktop.csproj'); process.exit(70); }

const folder = path.resolve(target);
const projects = fs.existsSync(folder) ? fs.readdirSync(folder).filter(f => f.endsWith('.csproj')) : [];
if (projects.length === 0) { console.error(`${folder} is not the folder of a .NET project (no .csproj in it).`); process.exit(66); }

const DASH = '–';
const LF = String.fromCharCode(10);
const MARK_CS = '// MatDesktop ';
const MARK_XAML = '<!-- MatDesktop ';
const TOKENS = ['Tokens/MatTokens.g.cs', 'Tokens/MatColor.cs', 'Tokens/MatPalette.cs'];
const FORMS = ['Forms/MatFormModel.cs', 'Forms/MatHsv.cs', 'Forms/MatGradient.cs', 'Forms/MatOrders.cs']; // a form as data
const PLAIN = [...TOKENS, 'Tokens/MatIconPaths.g.cs', 'MatText.cs', 'MatLanguage.cs', 'MatRestart.cs', 'MatDetached.cs', 'MatDisplay.cs', 'MatVersion.cs', 'MatState.cs', 'MatDesktopInfo.cs', 'MatSingleInstance.cs', 'Tray/MatTrayMenu.cs', 'Ribbon/MatRibbonModel.cs', 'MatNavModel.cs', 'Windows/MatWindowPlacement.cs', 'Setup/MatLegacyInstall.cs', 'Client/MatDeviceClient.cs', 'Client/MatTokenStore.cs', ...FORMS];
const isClient = file => file.startsWith('Client/') || FORMS.includes(file) || file === 'MatDesktopInfo.cs'; // what --client copies and --no-client leaves out
const destination = path.join(folder, 'MatDesktop');
const sha = text => crypto.createHash('sha256').update(text, 'utf8').digest('hex');

// the files of the package, relative with forward slashes, without what a build leaves
function walk(dir, prefix = '') {
  const list = [];
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    if (entry.isDirectory()) {
      if (entry.name !== 'bin' && entry.name !== 'obj') list.push(...walk(path.join(dir, entry.name), `${prefix}${entry.name}/`));
    } else if (/\.(cs|axaml)$/.test(entry.name)) {
      list.push(prefix + entry.name);
    }
  }
  return list;
}

const files = (tokensOnly ? TOKENS : winforms ? PLAIN : walk(source).filter(f => client ? isClient(f) : noClient ? !isClient(f) : true)).sort();
const header = file => file.endsWith('.axaml')
  ? `${MARK_XAML}${version} ${DASH} a copy from MatDesign, do not edit here -->`
  : `${MARK_CS}${version} ${DASH} a copy from MatDesign, do not edit here`;

if (!dry) { fs.mkdirSync(destination, { recursive: true }); }

const manifest = [`MatDesktop ${version} ${DASH} a copy from MatDesign src/MatDesktop (tools/matdesktop-copy.js${part})`];
for (const file of files) {
  const text = header(file) + LF + fs.readFileSync(path.join(source, file), 'utf8').split(String.fromCharCode(13) + LF).join(LF);
  manifest.push(`${sha(text)}  ${file}`);
  if (!dry) {
    fs.mkdirSync(path.dirname(path.join(destination, file)), { recursive: true });
    fs.writeFileSync(path.join(destination, file), text);
  }
  console.log(`${dry ? 'would copy' : 'copied'}  MatDesktop/${file}`);
}

// A file of an older copy (it has the mark) that the package does not have any more.
if (fs.existsSync(destination)) {
  for (const file of walk(destination).filter(f => !files.includes(f))) {
    const first = fs.readFileSync(path.join(destination, file), 'utf8').split(LF, 1)[0];
    if (first.startsWith(MARK_CS) || first.startsWith(MARK_XAML)) {
      if (!dry) { fs.unlinkSync(path.join(destination, file)); }
      console.log(`${dry ? 'would remove' : 'removed'} MatDesktop/${file} (no longer in the package)`);
    } else {
      console.warn(`kept    MatDesktop/${file}: not a file of the package (move it out of the folder)`);
    }
  }
}

if (!dry) { fs.writeFileSync(path.join(destination, 'matdesktop.version'), manifest.join(LF) + LF); }
const what = { '--tokens-only': ' (the tokens only)', '--winforms': ' (the part without Avalonia)', '--client': ' (the sign-in at a server and a form as data, for the core of a program)', '--no-client': ' (all but the sign-in at a server and a form as data, which the core has)' };
console.log(`MatDesktop ${version}${what[parts[0]] || ''} ${dry ? 'would be' : 'is'} in ${destination}`);

// What the program's project needs to compile the copy (the parts without Avalonia need nothing).
if (!tokensOnly && !winforms && !client) {
  const app = projects.map(p => fs.readFileSync(path.join(folder, p), 'utf8')).join(LF);
  const avalonia = (/<AvaloniaVersion>([^<]+)<\/AvaloniaVersion>/.exec(project) || [])[1];
  for (const match of project.matchAll(/<PackageReference Include="([^"]+)" Version="([^"]+)"/g)) {
    // Avalonia.Desktop, which every program has to start at all, brings Avalonia.FreeDesktop
    if (!app.includes(`Include="${match[1]}"`) && !(match[1] === 'Avalonia.FreeDesktop' && app.includes('Include="Avalonia.Desktop"'))) {
      console.warn(`the project needs <PackageReference Include="${match[1]}" Version="${match[2].replace('$(AvaloniaVersion)', avalonia)}" />`);
    }
  }
}
