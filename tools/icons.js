#!/usr/bin/env node
// Builds src/MatUi/wwwroot/img/matui-icons.svg: one <symbol id="mat-i-<name>"> per icon.
//   node tools/icons.js
// Icons are 24x24 stroke icons (Feather / Lucide style): `fill: none; stroke: currentColor` come from the .mat-icon class, so an icon
// follows the text colour and the theme. Add an icon here, run the script, commit both files. No icon font, no CDN, no emoji.
const fs = require('fs');
const path = require('path');

const base = JSON.parse(fs.readFileSync(path.join(__dirname, 'icons.base.json'), 'utf8'));

const extra = {
  // list and toolbar
  'sort': "<path d='M11 5h10'/><path d='M11 9h7'/><path d='M11 13h4'/><path d='m3 17 3 3 3-3'/><path d='M6 18V4'/>",
  'sliders': "<line x1='4' y1='21' x2='4' y2='14'/><line x1='4' y1='10' x2='4' y2='3'/><line x1='12' y1='21' x2='12' y2='12'/><line x1='12' y1='8' x2='12' y2='3'/><line x1='20' y1='21' x2='20' y2='16'/><line x1='20' y1='12' x2='20' y2='3'/><line x1='1' y1='14' x2='7' y2='14'/><line x1='9' y1='8' x2='15' y2='8'/><line x1='17' y1='16' x2='23' y2='16'/>",
  'list': "<line x1='8' y1='6' x2='21' y2='6'/><line x1='8' y1='12' x2='21' y2='12'/><line x1='8' y1='18' x2='21' y2='18'/><line x1='3' y1='6' x2='3.01' y2='6'/><line x1='3' y1='12' x2='3.01' y2='12'/><line x1='3' y1='18' x2='3.01' y2='18'/>",
  'grid': "<rect x='3' y='3' width='7' height='7'/><rect x='14' y='3' width='7' height='7'/><rect x='14' y='14' width='7' height='7'/><rect x='3' y='14' width='7' height='7'/>",
  // small tiles (an app grid like a phone's home screen): nine squares 3 x 3, beside 'grid' (big tiles, 2 x 2) and 'list'
  'grid-small': "<rect x='3.5' y='3.5' width='3' height='3' rx='.5'/><rect x='10.5' y='3.5' width='3' height='3' rx='.5'/><rect x='17.5' y='3.5' width='3' height='3' rx='.5'/><rect x='3.5' y='10.5' width='3' height='3' rx='.5'/><rect x='10.5' y='10.5' width='3' height='3' rx='.5'/><rect x='17.5' y='10.5' width='3' height='3' rx='.5'/><rect x='3.5' y='17.5' width='3' height='3' rx='.5'/><rect x='10.5' y='17.5' width='3' height='3' rx='.5'/><rect x='17.5' y='17.5' width='3' height='3' rx='.5'/>",
  'more-horizontal': "<circle cx='12' cy='12' r='1'/><circle cx='19' cy='12' r='1'/><circle cx='5' cy='12' r='1'/>",
  'more-vertical': "<circle cx='12' cy='12' r='1'/><circle cx='12' cy='5' r='1'/><circle cx='12' cy='19' r='1'/>",
  'chevron-down': "<polyline points='6 9 12 15 18 9'/>",
  'chevron-up': "<polyline points='18 15 12 9 6 15'/>",
  'arrow-down': "<line x1='12' y1='5' x2='12' y2='19'/><polyline points='19 12 12 19 5 12'/>",
  'arrow-right': "<line x1='5' y1='12' x2='19' y2='12'/><polyline points='12 5 19 12 12 19'/>",
  'minus': "<line x1='5' y1='12' x2='19' y2='12'/>",
  'eye-off': "<path d='M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19m-6.72-1.07a3 3 0 1 1-4.24-4.24'/><line x1='1' y1='1' x2='23' y2='23'/>",
  'help-circle': "<circle cx='12' cy='12' r='10'/><path d='M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3'/><line x1='12' y1='17' x2='12.01' y2='17'/>",
  'bell': "<path d='M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9'/><path d='M13.73 21a2 2 0 0 1-3.46 0'/>",
  'tag': "<path d='M20.59 13.41l-7.17 7.17a2 2 0 0 1-2.83 0L2 12V2h10l8.59 8.59a2 2 0 0 1 0 2.82z'/><line x1='7' y1='7' x2='7.01' y2='7'/>",
  'star': "<polygon points='12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2'/>",
  'user-circle': "<circle cx='12' cy='12' r='10'/><circle cx='12' cy='10' r='3'/><path d='M7 20.66V19a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v1.66'/>",
  'check-square': "<polyline points='9 11 12 14 22 4'/><path d='M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11'/>",
  // docs and areas of the MatDesign site
  'book': "<path d='M4 19.5A2.5 2.5 0 0 1 6.5 17H20'/><path d='M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z'/>",
  'code': "<polyline points='16 18 22 12 16 6'/><polyline points='8 6 2 12 8 18'/>",
  'type': "<polyline points='4 7 4 4 20 4 20 7'/><line x1='9' y1='20' x2='15' y2='20'/><line x1='12' y1='4' x2='12' y2='20'/>",
  'palette': "<circle cx='13.5' cy='6.5' r='.5' fill='currentColor'/><circle cx='17.5' cy='10.5' r='.5' fill='currentColor'/><circle cx='8.5' cy='7.5' r='.5' fill='currentColor'/><circle cx='6.5' cy='12.5' r='.5' fill='currentColor'/><path d='M12 2C6.5 2 2 6.5 2 12s4.5 10 10 10c.926 0 1.648-.746 1.648-1.688 0-.437-.18-.835-.437-1.125-.29-.289-.438-.652-.438-1.125a1.64 1.64 0 0 1 1.668-1.668h1.996c3.051 0 5.555-2.503 5.555-5.554C21.965 6.012 17.461 2 12 2z'/>",
  // a colour: taken from the screen, and as a thing
  'pipette': "<path d='m12 9-8.414 8.414A2 2 0 0 0 3 18.828v1.344a2 2 0 0 1-.586 1.414A2 2 0 0 1 3.828 21h1.344a2 2 0 0 0 1.414-.586L15 12'/><path d='m18 9 .4.4a1 1 0 1 1-3 3l-3.8-3.8a1 1 0 1 1 3-3l.4.4 3.4-3.4a1 1 0 1 1 3 3z'/><path d='m2 22 .414-.414'/>",
  'droplet': "<path d='M12 22a7 7 0 0 0 7-7c0-2-1-3.9-3-5.5s-3.5-4-4-6.5c-.5 2.5-2 4.9-4 6.5C6 11.1 5 13 5 15a7 7 0 0 0 7 7z'/>",
  'sidebar': "<rect x='3' y='3' width='18' height='18' rx='2'/><line x1='9' y1='3' x2='9' y2='21'/>",
  'message-square': "<path d='M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z'/>",
  'toggle': "<rect x='1' y='5' width='22' height='14' rx='7'/><circle cx='16' cy='12' r='3'/>",
  'table': "<path d='M9 3H5a2 2 0 0 0-2 2v4m6-6h10a2 2 0 0 1 2 2v4M9 3v18m0 0h10a2 2 0 0 0 2-2V9M9 21H5a2 2 0 0 1-2-2V9m0 0h18'/>",
  'wrench': "<path d='M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z'/>",
  'smartphone': "<rect x='5' y='2' width='14' height='20' rx='2' ry='2'/><line x1='12' y1='18' x2='12.01' y2='18'/>",
  'accessibility': "<circle cx='12' cy='4.5' r='1.5'/><path d='M5 8l7 1.5L19 8'/><path d='M12 9.5V14'/><path d='M9 21l3-7 3 7'/>",
  'mail': "<path d='M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z'/><polyline points='22,6 12,13 2,6'/>",
  'mail-m': "<rect x='2.5' y='4.5' width='19' height='15' rx='3'/><path d='M6.5 16V9.2l5.5 4.6 5.5-4.6V16'/>",
  // glyphs of the app logos (one per app, see the registry)
  'briefcase': "<rect x='2' y='7' width='20' height='14' rx='2' ry='2'/><path d='M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16'/>",
  'bar-chart': "<line x1='12' y1='20' x2='12' y2='10'/><line x1='18' y1='20' x2='18' y2='4'/><line x1='6' y1='20' x2='6' y2='16'/>",
  'archive': "<polyline points='21 8 21 21 3 21 3 8'/><rect x='1' y='3' width='22' height='5'/><line x1='10' y1='12' x2='14' y2='12'/>",
  'hard-drive': "<line x1='22' y1='12' x2='2' y2='12'/><path d='M5.45 5.11L2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.45-6.89A2 2 0 0 0 16.76 4H7.24a2 2 0 0 0-1.79 1.11z'/><line x1='6' y1='16' x2='6.01' y2='16'/><line x1='10' y1='16' x2='10.01' y2='16'/>",
  'tv': "<rect x='2' y='7' width='20' height='15' rx='2' ry='2'/><polyline points='17 2 12 7 7 2'/>",
  'paperclip': "<path d='m16 6-8.414 8.586a2 2 0 0 0 2.829 2.829l8.414-8.586a4 4 0 1 0-5.657-5.657l-8.379 8.551a6 6 0 1 0 8.485 8.485l8.379-8.551'/>",
  'progress-play': "<circle cx='12' cy='12' r='9.4' stroke-opacity='.3' stroke-width='3.2'/><path d='M12 2.6A9.4 9.4 0 1 1 3.06 14.9' stroke-width='3.2'/><polygon points='9.12 7.29 9.12 16.71 16.98 12' fill='currentColor' stroke-width='1' stroke-linejoin='round'/>",
  'dollar': "<line x1='12' y1='1' x2='12' y2='23'/><path d='M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6'/>",
  'gamepad': "<line x1='6' y1='12' x2='10' y2='12'/><line x1='8' y1='10' x2='8' y2='14'/><line x1='15' y1='13' x2='15.01' y2='13'/><line x1='18' y1='11' x2='18.01' y2='11'/><rect x='2' y='6' width='20' height='12' rx='2'/>",
  'file-text': "<path d='M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z'/><polyline points='14 2 14 8 20 8'/><line x1='16' y1='13' x2='8' y2='13'/><line x1='16' y1='17' x2='8' y2='17'/>",
  'list-checks': "<path d='M3 7.5l3 3 5-5'/><path d='M14 8h7'/><path d='M3 16.5l3 3 5-5'/><path d='M14 17h7'/>",
  'vote': "<path d='M4 14h16v5.5a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 19.5z'/><path d='M7 14V5a1.5 1.5 0 0 1 1.5-1.5h7A1.5 1.5 0 0 1 17 5v9'/><path d='m9.5 8.8 2 2 3.5-3.6'/><path d='M2.5 14h19'/>",
  'commit-graph': "<circle cx='8' cy='5' r='2.5'/><circle cx='8' cy='19' r='2.5'/><circle cx='17' cy='8' r='2.5'/><path d='M8 7.5v9'/><path d='M17 10.5c0 3.5-3 5-9 5'/>",
  'floor-plan': "<path d='M10 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2h-3'/><path d='M13 3v8h8'/><path d='M16 21v-6'/>",
  // rating (FORM-22): the shapes besides the star; the script fills them with the accent
  'heart': "<path d='M20.84 4.61a5.5 5.5 0 0 0-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 0 0-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 0 0 0-7.78z'/>",
  'circle': "<circle cx='12' cy='12' r='9'/>",
  // the open folder of the tree view (LIST-17); the closed one is `folder`
  'folder-open': "<path d='m6 14 1.5-2.9A2 2 0 0 1 9.24 10H20a2 2 0 0 1 1.94 2.5l-1.54 6a2 2 0 0 1-1.95 1.5H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h3.9a2 2 0 0 1 1.69.9l.81 1.2a2 2 0 0 0 1.67.9H18a2 2 0 0 1 2 2v2'/>",
  // desktop programs (DESK-09): the icons a desktop program drew for itself until now, so that MatDesktop takes them from the sprite (Lucide shapes)
  'clipboard': "<rect x='8' y='2' width='8' height='4' rx='1'/><path d='M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2'/>",
  'paste': "<rect x='8' y='2' width='8' height='4' rx='1'/><path d='M8 4H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2'/><path d='M16 4h2a2 2 0 0 1 2 2v4'/><path d='M21 14H11'/><path d='m15 10-4 4 4 4'/>",
  'pin': "<line x1='12' y1='17' x2='12' y2='22'/><path d='M5 17h14v-1.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V6h1a2 2 0 0 0 0-4H8a2 2 0 0 0 0 4h1v4.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24Z'/>",
  'keyboard': "<rect x='2' y='4' width='20' height='16' rx='2'/><path d='M6 8h.01'/><path d='M10 8h.01'/><path d='M14 8h.01'/><path d='M18 8h.01'/><path d='M8 12h.01'/><path d='M12 12h.01'/><path d='M16 12h.01'/><path d='M7 16h10'/>",
  'power': "<path d='M18.36 6.64a9 9 0 1 1-12.73 0'/><line x1='12' y1='2' x2='12' y2='12'/>",
  // a picture in a viewer: zoom to its original size and back to fit (Lucide zoom-in and zoom-out)
  'zoom-in': "<circle cx='11' cy='11' r='8'/><line x1='21' y1='21' x2='16.65' y2='16.65'/><line x1='11' y1='8' x2='11' y2='14'/><line x1='8' y1='11' x2='14' y2='11'/>",
  'zoom-out': "<circle cx='11' cy='11' r='8'/><line x1='21' y1='21' x2='16.65' y2='16.65'/><line x1='8' y1='11' x2='14' y2='11'/>",
  // office documents, the commands of the ribbon of MatDesktop (DESK-09): Lucide shapes; line-spacing, page-break, orientation, margins, footnote, slide-add and transition are drawn in
  // the same style (looked at on a contact sheet, light and dark, at 24 and 16 px)
  // office documents (MatRibbon): the characters of a text
  'bold': "<path d='M6 12h9a4 4 0 0 1 0 8H7a1 1 0 0 1-1-1V5a1 1 0 0 1 1-1h7a4 4 0 0 1 0 8'/>",
  'italic': "<line x1='19' x2='10' y1='4' y2='4'/><line x1='14' x2='5' y1='20' y2='20'/><line x1='15' x2='9' y1='4' y2='20'/>",
  'underline': "<path d='M6 4v6a6 6 0 0 0 12 0V4'/><line x1='4' x2='20' y1='20' y2='20'/>",
  'strikethrough': "<path d='M16 4H9a3 3 0 0 0-2.83 4'/><path d='M14 12a4 4 0 0 1 0 8H6'/><line x1='4' x2='20' y1='12' y2='12'/>",
  'subscript': "<path d='m4 5 8 8'/><path d='m12 5-8 8'/><path d='M20 19h-4c0-1.5.44-2 1.5-2.5S20 15.33 20 14c0-.47-.17-.93-.48-1.29a2.11 2.11 0 0 0-2.62-.44c-.42.24-.74.62-.9 1.07'/>",
  'superscript': "<path d='m4 19 8-8'/><path d='m12 19-8-8'/><path d='M20 12h-4c0-1.5.442-2 1.5-2.5S20 8.334 20 7.002c0-.472-.17-.93-.484-1.29a2.105 2.105 0 0 0-2.617-.436c-.42.239-.738.614-.899 1.06'/>",
  'font-colour': "<path d='M4 20h16'/><path d='m6 16 6-12 6 12'/><path d='M8 12h8'/>",
  'highlight': "<path d='m9 11-6 6v3h9l3-3'/><path d='m22 12-4.6 4.6a2 2 0 0 1-2.8 0l-5.2-5.2a2 2 0 0 1 0-2.8L14 4'/>",
  'font-grow': "<path d='m14 11 4-4 4 4'/><path d='M18 16V7'/><path d='m2 16 4.039-9.69a.5.5 0 0 1 .923 0L11 16'/><path d='M3.304 13h6.392'/>",
  'font-shrink': "<path d='m14 12 4 4 4-4'/><path d='M18 16V7'/><path d='m2 16 4.039-9.69a.5.5 0 0 1 .923 0L11 16'/><path d='M3.304 13h6.392'/>",
  'clear-format': "<path d='M4 7V4h16v3'/><path d='M5 20h6'/><path d='M13 4 8 20'/><path d='m15 15 5 5'/><path d='m20 15-5 5'/>",
  'change-case': "<path d='m2 16 4.039-9.69a.5.5 0 0 1 .923 0L11 16'/><path d='M22 9v7'/><path d='M3.304 13h6.392'/><circle cx='18.5' cy='12.5' r='3.5'/>",
  'format-painter': "<path d='m14.622 17.897-10.68-2.913'/><path d='M18.376 2.622a1 1 0 1 1 3.002 3.002L17.36 9.643a.5.5 0 0 0 0 .707l.944.944a2.41 2.41 0 0 1 0 3.408l-.944.944a.5.5 0 0 1-.707 0L8.354 7.348a.5.5 0 0 1 0-.707l.944-.944a2.41 2.41 0 0 1 3.408 0l.944.944a.5.5 0 0 0 .707 0z'/><path d='M9 8c-1.804 2.71-3.97 3.46-6.583 3.948a.507.507 0 0 0-.302.819l7.32 8.883a1 1 0 0 0 1.185.204C12.735 20.405 16 16.792 16 15'/>",
  'symbol': "<path d='M3 20h4.5a.5.5 0 0 0 .5-.5v-.282a.52.52 0 0 0-.247-.437 8 8 0 1 1 8.494-.001.52.52 0 0 0-.247.438v.282a.5.5 0 0 0 .5.5H21'/>",
  // office documents (MatRibbon): paragraphs and lists
  'align-left': "<path d='M21 5H3'/><path d='M15 12H3'/><path d='M17 19H3'/>",
  'align-center': "<path d='M21 5H3'/><path d='M17 12H7'/><path d='M19 19H5'/>",
  'align-right': "<path d='M21 5H3'/><path d='M21 12H9'/><path d='M21 19H7'/>",
  'align-justify': "<path d='M3 5h18'/><path d='M3 12h18'/><path d='M3 19h18'/>",
  'list-ordered': "<path d='M11 5h10'/><path d='M11 12h10'/><path d='M11 19h10'/><path d='M4 4h1v5'/><path d='M4 9h2'/><path d='M6.5 20H3.4c0-1 2.6-1.925 2.6-3.5a1.5 1.5 0 0 0-2.6-1.02'/>",
  'indent': "<path d='M21 5H11'/><path d='M21 12H11'/><path d='M21 19H11'/><path d='m3 8 4 4-4 4'/>",
  'outdent': "<path d='M21 5H11'/><path d='M21 12H11'/><path d='M21 19H11'/><path d='m7 8-4 4 4 4'/>",
  'line-spacing': "<path d='m3 8 3-3 3 3'/><path d='m3 16 3 3 3-3'/><path d='M6 5v14'/><path d='M13 6h8'/><path d='M13 12h8'/><path d='M13 18h8'/>",
  'pilcrow': "<path d='M13 4v16'/><path d='M17 4v16'/><path d='M19 4H9.5a4.5 4.5 0 0 0 0 9H13'/>",
  'sort-asc': "<path d='m3 16 4 4 4-4'/><path d='M7 20V4'/><path d='M20 8h-5'/><path d='M15 10V6.5a2.5 2.5 0 0 1 5 0V10'/><path d='M15 14h5l-5 6h5'/>",
  'sort-desc': "<path d='m3 16 4 4 4-4'/><path d='M7 4v16'/><path d='M15 4h5l-5 6h5'/><path d='M15 20v-3.5a2.5 2.5 0 0 1 5 0V20'/><path d='M20 18h-5'/>",
  'wrap-text': "<path d='m16 16-3 3 3 3'/><path d='M3 12h14.5a1 1 0 0 1 0 7H13'/><path d='M3 19h6'/><path d='M3 5h18'/>",
  // office documents (MatRibbon): the clipboard, the history and the file
  'cut': "<circle cx='6' cy='6' r='3'/><path d='M8.12 8.12 12 12'/><path d='M20 4 8.12 15.88'/><circle cx='6' cy='18' r='3'/><path d='M14.8 14.8 20 20'/>",
  'undo': "<path d='M9 14 4 9l5-5'/><path d='M4 9h10.5a5.5 5.5 0 0 1 5.5 5.5a5.5 5.5 0 0 1-5.5 5.5H11'/>",
  'redo': "<path d='m15 14 5-5-5-5'/><path d='M20 9H9.5A5.5 5.5 0 0 0 4 14.5A5.5 5.5 0 0 0 9.5 20H13'/>",
  'save-as': "<path d='M13.33 13H8a1 1 0 00-1 1v7'/><path d='M14.363 17.634a2 2 0 00-.506.854l-.837 2.87a.5.5 0 00.62.62l2.87-.837a2 2 0 00.854-.506l4.013-4.009a1 1 0 10-3.004-3.004z'/><path d='M7 3v4a1 1 0 001 1h7'/><path d='M9 21H5a2 2 0 01-2-2V5a2 2 0 012-2h10.2a2 2 0 011.4.6l3.8 3.8a2 2 0 01.6 1.4v.3'/>",
  'print': "<path d='M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2'/><path d='M6 9V3a1 1 0 0 1 1-1h10a1 1 0 0 1 1 1v6'/><rect x='6' y='14' width='12' height='8' rx='1'/>",
  'export': "<path d='M4.226 20.925A2 2 0 0 0 6 22h12a2 2 0 0 0 2-2V8a2.4 2.4 0 0 0-.706-1.706l-3.588-3.588A2.4 2.4 0 0 0 14 2H6a2 2 0 0 0-2 2v3.127'/><path d='M14 2v5a1 1 0 0 0 1 1h5'/><path d='m5 11-3 3'/><path d='m5 17-3-3h10'/>",
  'replace': "<path d='M14 4a1 1 0 0 1 1-1'/><path d='M15 10a1 1 0 0 1-1-1'/><path d='M21 4a1 1 0 0 0-1-1'/><path d='M21 9a1 1 0 0 1-1 1'/><path d='m3 7 3 3 3-3'/><path d='M6 10V5a2 2 0 0 1 2-2h2'/><rect x='3' y='14' width='7' height='7' rx='1'/>",
  'file-new': "<path d='M6 22a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h8a2.4 2.4 0 0 1 1.704.706l3.588 3.588A2.4 2.4 0 0 1 20 8v12a2 2 0 0 1-2 2z'/><path d='M14 2v5a1 1 0 0 0 1 1h5'/><path d='M9 15h6'/><path d='M12 18v-6'/>",
  'share': "<circle cx='18' cy='5' r='3'/><circle cx='6' cy='12' r='3'/><circle cx='18' cy='19' r='3'/><line x1='8.59' x2='15.42' y1='13.51' y2='17.49'/><line x1='15.41' x2='8.59' y1='6.51' y2='10.49'/>",
  'spell-check': "<path d='m20 15-5.5 5.5L12 18'/><path d='m4 16 6-12 5.115 10.23'/><path d='M6 12h8'/>",
  'comment': "<path d='M22 17a2 2 0 0 1-2 2H6.828a2 2 0 0 0-1.414.586l-2.202 2.202A.71.71 0 0 1 2 21.286V5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2z'/><path d='M12 8v6'/><path d='M9 11h6'/>",
  // office documents (MatRibbon): the page
  'page-break': "<path d='M5 9V4a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v5'/><path d='M5 15v5a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2v-5'/><path d='M3 12h3'/><path d='M10.5 12h3'/><path d='M18 12h3'/>",
  'orientation': "<path d='M8 16H5a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v8'/><rect x='8' y='12' width='14' height='10' rx='2'/>",
  'margins': "<rect x='4' y='2' width='16' height='20' rx='2'/><path d='M8 2v20'/><path d='M16 2v20'/><path d='M4 6h16'/><path d='M4 18h16'/>",
  'columns': "<rect width='18' height='18' x='3' y='3' rx='2'/><path d='M12 3v18'/>",
  'header': "<rect width='18' height='18' x='3' y='3' rx='2'/><path d='M3 9h18'/>",
  'footer': "<rect width='18' height='18' x='3' y='3' rx='2'/><path d='M3 15h18'/>",
  'page-number': "<path d='M4 12V4a2 2 0 0 1 2-2h8a2.4 2.4 0 0 1 1.706.706l3.588 3.588A2.4 2.4 0 0 1 20 8v12a2 2 0 0 1-2 2'/><path d='M14 2v5a1 1 0 0 0 1 1h5'/><path d='M10 16h2v6'/><path d='M10 22h4'/><rect x='2' y='16' width='4' height='6' rx='2'/>",
  'toc': "<path d='M16 5H3'/><path d='M16 12H3'/><path d='M16 19H3'/><path d='M21 5h.01'/><path d='M21 12h.01'/><path d='M21 19h.01'/>",
  'footnote': "<path d='m3 18 4-12 4 12'/><path d='M4.5 14h5'/><path d='M15 4h1.5v6'/><path d='M15 10h3'/><path d='M14 20h7'/>",
  'ruler': "<path d='M21.3 15.3a2.4 2.4 0 0 1 0 3.4l-2.6 2.6a2.4 2.4 0 0 1-3.4 0L2.7 8.7a2.41 2.41 0 0 1 0-3.4l2.6-2.6a2.41 2.41 0 0 1 3.4 0Z'/><path d='m14.5 12.5 2-2'/><path d='m11.5 9.5 2-2'/><path d='m8.5 6.5 2-2'/><path d='m17.5 15.5 2-2'/>",
  // office documents (MatRibbon): tables and sheets
  'row-insert': "<rect width='13' height='7' x='8' y='3' rx='1'/><path d='m2 9 3 3-3 3'/><rect width='13' height='7' x='8' y='14' rx='1'/>",
  'column-insert': "<rect width='7' height='13' x='3' y='8' rx='1'/><path d='m15 2-3 3-3-3'/><rect width='7' height='13' x='14' y='8' rx='1'/>",
  'merge-cells': "<path d='M12 21v-6'/><path d='M12 9V3'/><path d='M3 15h18'/><path d='M3 9h18'/><rect width='18' height='18' x='3' y='3' rx='2'/>",
  'split-cells': "<path d='M12 15V9'/><path d='M3 15h18'/><path d='M3 9h18'/><rect width='18' height='18' x='3' y='3' rx='2'/>",
  'borders': "<path d='M12 3v18'/><path d='M3 12h18'/><rect x='3' y='3' width='18' height='18' rx='2'/>",
  'fill': "<path d='M11 7 6 2'/><path d='M18.992 12H2.041'/><path d='M21.145 18.38A3.34 3.34 0 0 1 20 16.5a3.3 3.3 0 0 1-1.145 1.88c-.575.46-.855 1.02-.855 1.595A2 2 0 0 0 20 22a2 2 0 0 0 2-2.025c0-.58-.285-1.13-.855-1.595'/><path d='m8.5 4.5 2.148-2.148a1.205 1.205 0 0 1 1.704 0l7.296 7.296a1.205 1.205 0 0 1 0 1.704l-7.592 7.592a3.615 3.615 0 0 1-5.112 0l-3.888-3.888a3.615 3.615 0 0 1 0-5.112L5.67 7.33'/>",
  'sum': "<path d='M18 7V5a1 1 0 0 0-1-1H6.5a.5.5 0 0 0-.4.8l4.5 6a2 2 0 0 1 0 2.4l-4.5 6a.5.5 0 0 0 .4.8H17a1 1 0 0 0 1-1v-2'/>",
  'freeze': "<path d='m10 20-1.25-2.5L6 18'/><path d='M10 4 8.75 6.5 6 6'/><path d='m14 20 1.25-2.5L18 18'/><path d='m14 4 1.25 2.5L18 6'/><path d='m17 21-3-6h-4'/><path d='m17 3-3 6 1.5 3'/><path d='M2 12h6.5L10 9'/><path d='m20 10-1.5 2 1.5 2'/><path d='M22 12h-6.5L14 15'/><path d='m4 10 1.5 2L4 14'/><path d='m7 21 3-6-1.5-3'/><path d='m7 3 3 6h4'/>",
  'percent': "<line x1='19' x2='5' y1='5' y2='19'/><circle cx='6.5' cy='6.5' r='2.5'/><circle cx='17.5' cy='17.5' r='2.5'/>",
  'currency': "<path d='M4 10h12'/><path d='M4 14h9'/><path d='M19 6a7.7 7.7 0 0 0-5.2-2A7.9 7.9 0 0 0 6 12c0 4.4 3.5 8 7.8 8 2 0 3.8-.8 5.2-2'/>",
  'decimals-more': "<path d='M10 18h10'/><path d='m17 21 3-3-3-3'/><path d='M3 11h.01'/><rect x='15' y='3' width='5' height='8' rx='2.5'/><rect x='6' y='3' width='5' height='8' rx='2.5'/>",
  'decimals-less': "<path d='m13 21-3-3 3-3'/><path d='M20 18H10'/><path d='M3 11h.01'/><rect x='6' y='3' width='5' height='8' rx='2.5'/>",
  'calculator': "<rect width='16' height='20' x='4' y='2' rx='2'/><line x1='8' x2='16' y1='6' y2='6'/><line x1='16' x2='16' y1='14' y2='18'/><path d='M16 10h.01'/><path d='M12 10h.01'/><path d='M8 10h.01'/><path d='M12 14h.01'/><path d='M8 14h.01'/><path d='M12 18h.01'/><path d='M8 18h.01'/>",
  'chart-column': "<path d='M3 3v16a2 2 0 0 0 2 2h16'/><path d='M18 17V9'/><path d='M13 17V5'/><path d='M8 17v-3'/>",
  'chart-bar': "<path d='M3 3v16a2 2 0 0 0 2 2h16'/><path d='M7 16h8'/><path d='M7 11h12'/><path d='M7 6h3'/>",
  'chart-line': "<path d='M3 3v16a2 2 0 0 0 2 2h16'/><path d='m19 9-5 5-4-4-3 3'/>",
  'chart-pie': "<path d='M21 12c.552 0 1.005-.449.95-.998a10 10 0 0 0-8.953-8.951c-.55-.055-.998.398-.998.95v8a1 1 0 0 0 1 1z'/><path d='M21.21 15.89A10 10 0 1 1 8 2.83'/>",
  // office documents (MatRibbon): pictures, shapes and slides
  'shapes': "<path d='M8.3 10a.7.7 0 0 1-.626-1.079L11.4 3a.7.7 0 0 1 1.198-.043L16.3 8.9a.7.7 0 0 1-.572 1.1Z'/><rect x='3' y='14' width='7' height='7' rx='1'/><circle cx='17.5' cy='17.5' r='3.5'/>",
  'text-box': "<path d='M12 20h-1a2 2 0 0 1-2-2 2 2 0 0 1-2 2H6'/><path d='M13 8h7a2 2 0 0 1 2 2v4a2 2 0 0 1-2 2h-7'/><path d='M5 16H4a2 2 0 0 1-2-2v-4a2 2 0 0 1 2-2h1'/><path d='M6 4h1a2 2 0 0 1 2 2 2 2 0 0 1 2-2h1'/><path d='M9 6v12'/>",
  'crop': "<path d='M6 2v14a2 2 0 0 0 2 2h14'/><path d='M18 22V8a2 2 0 0 0-2-2H2'/>",
  'presentation': "<path d='M2 3h20'/><path d='M21 3v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V3'/><path d='m7 21 5-5 5 5'/>",
  'present': "<path d='M15.033 9.44a.647.647 0 0 1 0 1.12l-4.065 2.352a.645.645 0 0 1-.968-.56V7.648a.645.645 0 0 1 .967-.56z'/><path d='M12 17v4'/><path d='M8 21h8'/><rect x='2' y='3' width='20' height='14' rx='2'/>",
  'slide-add': "<rect x='2' y='5' width='20' height='14' rx='2'/><path d='M12 9v6'/><path d='M9 12h6'/>",
  'transition': "<rect x='2' y='8' width='14' height='12' rx='2'/><path d='M7 4h13a2 2 0 0 1 2 2v9'/><path d='m8 11 3 3-3 3'/>",
  // office documents (MatRibbon): the small button at the label of a group that opens its dialog (Lucide arrow-down-right)
  'arrow-down-right': "<path d='m7 7 10 10'/><path d='M17 7v10H7'/>",
  'animation': "<path d='m21.64 3.64-1.28-1.28a1.21 1.21 0 0 0-1.72 0L2.36 18.64a1.21 1.21 0 0 0 0 1.72l1.28 1.28a1.2 1.2 0 0 0 1.72 0L21.64 5.36a1.2 1.2 0 0 0 0-1.72'/><path d='m14 7 3 3'/><path d='M5 6v4'/><path d='M19 14v4'/><path d='M10 2v2'/><path d='M7 8H3'/><path d='M21 16h-4'/><path d='M11 3H9'/>",
};

const all = { ...base, ...extra };
const names = Object.keys(all).sort();

for (const [name, inner] of Object.entries(all)) {
  if (!/^[a-z0-9-]+$/.test(name)) throw new Error(`Bad icon name: ${name}`);
  if (/[<>]/.test(inner.replace(/<[^>]+>/g, ''))) throw new Error(`Icon ${name} has stray markup`);
}

const symbols = names.map(n => `  <symbol id="mat-i-${n}" viewBox="0 0 24 24">${all[n]}</symbol>`).join('\n');
const svg = `<svg xmlns="http://www.w3.org/2000/svg" class="mat-sprite" width="0" height="0" aria-hidden="true" focusable="false">\n${symbols}\n</svg>\n`;

const target = path.join(__dirname, '..', 'src', 'MatUi', 'wwwroot', 'img', 'matui-icons.svg');
fs.mkdirSync(path.dirname(target), { recursive: true });
fs.writeFileSync(target, svg);
fs.writeFileSync(path.join(__dirname, '..', 'src', 'MatUi', 'wwwroot', 'img', 'matui-icons.json'), JSON.stringify(names, null, 1) + '\n');
console.log(`${names.length} icons written to ${path.relative(process.cwd(), target)}`);
