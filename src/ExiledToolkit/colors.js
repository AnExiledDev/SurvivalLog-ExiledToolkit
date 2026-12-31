// Exiled's Toolkit: the color picker, run in the game's root web document. It stays at the right of the screen with
// nothing dark behind it, so the player sees the piece change while choosing.
//   data = { id, title, parts: [{ id, name }], lights, look, def, words }
// look and def are LightLook.Text on the C# side: "1-cord.1f3a24-ffcc88.ff0000-1-100-100-1" is the format, the parts, the
// light colors, the pattern, the speed, the brightness and whether it lights the room.
// It answers through vuplex.postMessage("slmod|toolkitcolors|<verb>"): set|id|look, closed|id, typing|1 or 0, ready.
(function () {
  if (window.__exiledtoolkitcolors) return;

  var PREFIX = 'slmod|toolkitcolors|';
  var MOST_LIGHTS = 6;
  var SPEED = [10, 300];
  var BRIGHTNESS = [10, 200];
  // A drag sends at most one change in this time, since each one redraws the piece.
  var SEND_MS = 80;
  var COPIED_MS = 1200;
  var SWATCHES = ['ffffff', 'ffe2b8', 'ffb65c', 'ff8a2b', 'ff4b3e', 'ff4f9a', 'b06bff', '5a6bff', '38b6ff', '2fe0c8', '4fdc6a', 'd6f04a', '8a5a35', '1f3a24', '55585e', '17181b'];
  var SETS = [
    ['ffd9a0'], ['ff3b30', '3ddc68', 'ffd23d', '3d8bff'], ['ff3b30', '3ddc68'], ['ff7ac8', '7ad7ff'], ['ff5f6d', 'ffc371'], ['7a5cff', '2fe0c8', '4fdc6a'],
    ['ff8a2b', '9b4dff'], ['e8f4ff', '7fc4ff'], ['ffb3d1', 'bfe3ff', 'd9ffcf', 'fff3b0'], ['ff3b3b', 'ff9a2b', 'ffe84a', '4fdc6a', '3d8bff', 'b04dff'],
  ];
  var CSS = [
    '#etk-colors{position:fixed;right:22px;top:0;height:100%;display:flex;align-items:center;z-index:2147483000;pointer-events:none}',
    '.xc{display:flex;flex-direction:column;width:326px;max-height:96vh;font-size:13px;pointer-events:auto}',
    '.xc .ex-head{flex:none}',
    '.xc .ex-title{min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}',
    '.xc .ex-x{flex:none}',
    '.xc button{font:inherit;color:inherit;cursor:pointer}',
    '.xc button:focus-visible{outline:2px solid #ffc933;outline-offset:2px}',
    '.xc .body{display:grid;gap:12px;min-height:0;overflow-y:auto;scrollbar-width:thin;scrollbar-color:#5a4d3e transparent;padding:12px 14px 14px}',
    '.xc .cap{display:flex;justify-content:space-between;margin-bottom:6px;color:#a9a196;font-size:12px}',
    '.xc .cap b{color:#f4efe6}',
    '.xc .parts,.xc .bulbs{display:flex;flex-wrap:wrap;gap:6px}',
    '.xc .parts:empty{display:none}',
    '.xc .tgt{display:flex;align-items:center;gap:7px;min-width:0;height:34px;padding:0 10px 0 5px;border:2px solid transparent;border-radius:9px;background:#2c251e}',
    '.xc .tgt i{width:22px;height:22px;flex:none;border-radius:6px;border:1px solid #ffffff40}',
    '.xc .tgt.bulb{padding:0 5px}',
    '.xc .tgt.bulb i{border-radius:50%}',
    '.xc .tgt:hover{background:#40372d}',
    '.xc .tgt.on{border-color:#ffc933;background:#51442f}',
    '.xc .tgt.add{width:36px;justify-content:center;padding:0;color:#ffc933;font-size:20px;line-height:1}',
    '.xc .sq{position:relative;height:150px;border-radius:9px;cursor:crosshair;touch-action:none}',
    '.xc .hue{position:relative;height:16px;margin-top:9px;border-radius:8px;cursor:pointer;touch-action:none;background:linear-gradient(90deg,#f00,#ff0,#0f0,#0ff,#00f,#f0f,#f00)}',
    '.xc .dot{position:absolute;width:16px;height:16px;margin:-8px 0 0 -8px;border:2px solid #fff;border-radius:50%;outline:1px solid #000a;pointer-events:none}',
    '.xc .hue .dot{top:50%}',
    '.xc .code{display:flex;align-items:center;gap:8px;margin-top:10px}',
    '.xc .code span{flex:1;color:#a9a196}',
    '.xc .code input{width:92px;height:30px;padding:0 8px;border:1px solid #ffffff1c;border-radius:8px;outline:none;background:#0e0b09;color:#f4efe6;font:inherit;text-align:center}',
    '.xc .code input:focus{border-color:#ffc933}',
    '.xc .code input.bad{border-color:#ff6b57}',
    '.xc .sws{display:grid;grid-template-columns:repeat(8,1fr);gap:6px;margin-top:10px}',
    '.xc .sws button{height:24px;padding:0;border:1px solid #ffffff30;border-radius:6px}',
    '.xc .sets{display:grid;grid-template-columns:repeat(5,1fr);gap:6px}',
    '.xc .sets button{display:flex;height:24px;padding:0;overflow:hidden;border:1px solid #ffffff30;border-radius:6px;background:none}',
    '.xc .sets i{flex:1}',
    '.xc .sets button:hover,.xc .sws button:hover{border-color:#fff}',
    '.xc .bar{position:relative;height:18px;cursor:pointer;touch-action:none}',
    '.xc .bar:before{content:"";position:absolute;left:0;right:0;top:7px;height:4px;border-radius:2px;background:#40372d}',
    '.xc .bar .dot{top:50%;background:#ffc933}',
    '.xc .two{display:grid;grid-template-columns:1fr 1fr;gap:14px}',
    '.xc .two.one{grid-template-columns:1fr}',
    '.xc .room{display:flex;align-items:center;justify-content:space-between;width:100%;height:36px;padding:0 10px;border:0;border-radius:9px;background:#2c251e;text-align:left}',
    '.xc .room i{position:relative;width:38px;height:20px;border-radius:10px;background:#5a4d3e}',
    '.xc .room i:after{content:"";position:absolute;left:3px;top:3px;width:14px;height:14px;border-radius:50%;background:#f4efe6}',
    '.xc .room.on i{background:#74d162}',
    '.xc .room.on i:after{left:21px}',
    '.xc .ends{display:grid;grid-template-columns:1fr 1fr;gap:6px}',
    '.xc .ends .ex-btn{height:32px}',
    '.xc .ex-btn:disabled{opacity:.45;cursor:default}',
    '.xc .rm{height:auto;padding:0;border:0;background:none;color:#ff8a78;font-size:12px}',
  ].join('\n');

  var box = null;
  var root = null;
  var data = null;
  var look = null;
  // What the color square edits: { part: id } or { bulb: index }.
  var target = null;
  // The color being edited. Kept apart from the look, since gray and black don't remember their hue.
  var hsv = null;
  var drag = null;
  var sendTimer = 0;
  // Colors the player copied, kept for the next piece.
  var copied = '';

  window.__exiledtoolkitcolors = { open: open, close: close };
  window.addEventListener('pointermove', function (event) { if (drag) moveTo(event); });
  window.addEventListener('pointerup', endDrag);
  window.addEventListener('pointercancel', endDrag);
  post('ready');

  // ===== What the C# side calls =====

  function open(next) {
    close();
    addStyle();
    data = next;
    look = read(next.look);
    target = look.parts.length ? { part: look.parts[0][0] } : { bulb: 0 };
    hsv = toHsv(targetColor());

    box = document.createElement('div');
    box.id = 'etk-colors';
    root = document.createElement('div');
    root.className = 'ex-ui ex-win xc';
    root.innerHTML = skeleton(next.words);
    root.addEventListener('click', onClick);
    root.addEventListener('pointerdown', onDown);
    box.appendChild(root);
    document.body.appendChild(box);

    var code = part('.hex');

    code.addEventListener('input', onCode);
    // A click on the box picks the whole code, so typing or pasting replaces it.
    var isFresh = false;
    code.addEventListener('focus', function () { isFresh = true; post('typing|1'); });
    code.addEventListener('click', function () { if (isFresh) code.select(); isFresh = false; });
    code.addEventListener('blur', function () { post('typing|0'); code.value = '#' + targetColor(); code.classList.remove('bad'); });
    code.addEventListener('keydown', function (event) {
      if (event.key === 'Enter' || event.key === 'Escape') code.blur();
      event.stopPropagation();
    });
    uiSize(root);
    render();
  }

  function close() {
    if (!root) return;

    flush();
    post('closed|' + data.id);
    box.remove();
    box = root = data = look = drag = null;
  }

  // ===== The look as text =====

  function read(text) {
    var fields = text.split('-');
    var names = fields[1] ? fields[1].split('.') : [];
    var parts = [];

    for (var i = 0; i < names.length; i += 2) parts.push([names[i], names[i + 1]]);

    return { parts: parts, lights: fields[2].split('.'), pattern: +fields[3], speed: +fields[4], brightness: +fields[5], room: fields[6] !== '0' };
  }

  function write(from) {
    return ['1', from.parts.map(function (one) { return one.join('.'); }).join('.'), from.lights.join('.'), from.pattern, from.speed, from.brightness, from.room ? '1' : '0'].join('-');
  }

  // ===== Drawing =====

  function skeleton(words) {
    var lights = data.lights;
    var cap = function (name, value) { return '<div class="cap"><span>' + esc(words[name]) + '</span>' + (value || '') + '</div>'; };
    var patterns = [0, 1, 2, 3, 4].map(function (at) { return '<button class="ex-chip" data-pattern="' + at + '">' + esc(words['p' + at]) + '</button>'; }).join('');
    var sets = SETS.map(function (set, at) { return '<button data-set="' + at + '">' + set.map(function (hex) { return '<i style="background:#' + hex + '"></i>'; }).join('') + '</button>'; }).join('');
    var swatches = SWATCHES.map(function (hex) { return '<button data-hex="' + hex + '" style="background:#' + hex + '"></button>'; }).join('');

    return '<div class="ex-head"><span class="ex-title">' + esc(data.title) + '</span><span class="ex-gap"></span><button class="ex-x" data-do="close" title="' + esc(words.close) + '">&#10005;</button></div><div class="body">'
      + (data.parts.length ? '<div>' + cap('parts') + '<div class="parts"></div></div>' : '')
      + (lights ? '<div>' + cap('lights', '<button class="rm" data-do="remove">' + esc(words.remove) + '</button>') + '<div class="bulbs"></div></div>' : '')
      + '<div><div class="sq" data-drag="sq"><i class="dot"></i></div><div class="hue" data-drag="hue"><i class="dot"></i></div>'
      + '<div class="code"><span>' + esc(words.hex) + '</span><input class="hex" maxlength="9" spellcheck="false"></div><div class="sws">' + swatches + '</div></div>'
      + (lights ? '<div>' + cap('sets') + '<div class="sets">' + sets + '</div></div><div>' + cap('pattern') + '<div class="ex-chips">' + patterns + '</div></div>'
        + '<div class="two"><div class="spd">' + cap('speed', '<b class="spv"></b>') + '<div class="bar" data-drag="speed"><i class="dot"></i></div></div><div>' + cap('brightness', '<b class="brv"></b>') + '<div class="bar" data-drag="brightness"><i class="dot"></i></div></div></div>'
        + '<button class="room" data-do="room"><span>' + esc(words.room) + '</span><i></i></button>' : '')
      + '<div class="ends">' + ['copy', 'paste', 'undo', 'default'].map(function (name) { return '<button class="ex-btn" data-do="' + name + '">' + esc(words[name]) + '</button>'; }).join('') + '</div></div>';
  }

  function render() {
    var words = data.words;
    var color = targetColor();

    if (data.parts.length) {
      part('.parts').innerHTML = data.parts.map(function (one) {
        return '<button class="tgt' + (target.part === one.id ? ' on' : '') + '" data-part="' + esc(one.id) + '"><i style="background:#' + partColor(one.id) + '"></i>' + esc(one.name) + '</button>';
      }).join('');
    }

    part('.sq').style.background = 'linear-gradient(0deg,#000,transparent),linear-gradient(90deg,#fff,transparent),#' + toHex([hsv[0], 1, 1]);
    place('.sq .dot', hsv[1], 1 - hsv[2]);
    place('.hue .dot', hsv[0]);

    var code = part('.hex');

    if (document.activeElement !== code) code.value = '#' + color;

    part('[data-do="paste"]').disabled = !copied;

    if (!data.lights) return;

    part('.bulbs').innerHTML = look.lights.map(function (hex, at) {
      return '<button class="tgt bulb' + (target.bulb === at ? ' on' : '') + '" data-bulb="' + at + '" title="' + esc(words.light.replace('{0}', at + 1)) + '"><i style="background:#' + hex + '"></i></button>';
    }).join('') + (look.lights.length < MOST_LIGHTS ? '<button class="tgt add" data-do="add" title="' + esc(words.add) + '">+</button>' : '');
    part('.rm').style.display = target.bulb !== undefined && look.lights.length > 1 ? '' : 'none';
    [0, 1, 2, 3, 4].forEach(function (at) { part('[data-pattern="' + at + '"]').classList.toggle('on', look.pattern === at); });
    part('.spd').style.display = look.pattern ? '' : 'none';
    part('.two').classList.toggle('one', !look.pattern);
    part('.spv').textContent = look.speed + '%';
    part('.brv').textContent = look.brightness + '%';
    place('[data-drag="speed"] .dot', (look.speed - SPEED[0]) / (SPEED[1] - SPEED[0]));
    place('[data-drag="brightness"] .dot', (look.brightness - BRIGHTNESS[0]) / (BRIGHTNESS[1] - BRIGHTNESS[0]));
    part('.room').classList.toggle('on', look.room);
  }

  function place(selector, x, y) {
    var dot = part(selector);

    dot.style.left = x * 100 + '%';
    if (y !== undefined) dot.style.top = y * 100 + '%';
  }

  // ===== The player's choices =====

  function onClick(event) {
    var hit = function (name) { var el = event.target.closest('[data-' + name + ']'); return el ? el.getAttribute('data-' + name) : null; };
    var value;

    if ((value = hit('part')) !== null) return aim({ part: value });
    if ((value = hit('bulb')) !== null) return aim({ bulb: +value });
    if ((value = hit('hex')) !== null) return paint(value);
    if ((value = hit('set')) !== null) { look.lights = SETS[+value].slice(); return change({ bulb: 0 }); }
    if ((value = hit('pattern')) !== null) { look.pattern = +value; return change(); }
    if ((value = hit('do')) !== null) act(value);
  }

  function act(what) {
    if (what === 'close') return close();

    if (what === 'copy') {
      var button = part('[data-do="copy"]');
      var words = data.words;

      copied = write(look);
      button.textContent = words.copied;
      setTimeout(function () { button.textContent = words.copy; }, COPIED_MS);

      return render();
    }

    if (what === 'add' && look.lights.length < MOST_LIGHTS) {
      look.lights.push(SWATCHES[(look.lights.length * 3 + 4) % 12]);

      return change({ bulb: look.lights.length - 1 });
    }

    if (what === 'remove' && target.bulb !== undefined && look.lights.length > 1) {
      look.lights.splice(target.bulb, 1);

      return change({ bulb: Math.min(target.bulb, look.lights.length - 1) });
    }

    if (what === 'room') { look.room = !look.room; return change(); }
    if (what === 'undo') return take(read(data.look));
    if (what === 'default') return take(read(data.def));
    if (what === 'paste' && copied) take(fitted(read(copied)));
  }

  // Another piece's colors on this one: its lights as they are, its part colors in order, and a part it has no color for
  // keeps its own.
  function fitted(from) {
    var lights = data.lights ? from : look;

    return {
      parts: look.parts.map(function (one, at) { return [one[0], from.parts[at] ? from.parts[at][1] : one[1]]; }),
      lights: lights.lights.slice(), pattern: lights.pattern, speed: lights.speed, brightness: lights.brightness, room: lights.room,
    };
  }

  function take(next) {
    look = next;
    change(target.bulb !== undefined ? { bulb: Math.min(target.bulb, look.lights.length - 1) } : target);
  }

  function change(nextTarget) {
    if (nextTarget) target = nextTarget;
    if (toHex(hsv) !== targetColor()) hsv = toHsv(targetColor());
    render();
    send();
  }

  function aim(nextTarget) {
    target = nextTarget;
    hsv = toHsv(targetColor());
    render();
  }

  function paint(hex) {
    setTarget(hex);
    change();
  }

  function onCode() {
    var code = part('.hex');
    var hex = code.value.trim().replace(/^#/, '').toLowerCase();

    if (/^[0-9a-f]{3}$/.test(hex)) hex = hex.replace(/./g, '$&$&');

    var isColor = /^[0-9a-f]{6}$/.test(hex);

    code.classList.toggle('bad', !isColor);
    if (isColor) paint(hex);
  }

  function onDown(event) {
    var el = event.target.closest('[data-drag]');

    if (!el) return;

    event.preventDefault();
    if (document.activeElement === part('.hex')) part('.hex').blur();
    drag = { what: el.getAttribute('data-drag'), el: el };
    moveTo(event);
  }

  function endDrag() {
    if (!drag) return;

    drag = null;
    flush();
  }

  function moveTo(event) {
    var area = drag.el.getBoundingClientRect();
    var x = clamp((event.clientX - area.left) / area.width);
    var y = clamp((event.clientY - area.top) / area.height);

    if (drag.what === 'speed') look.speed = pick(SPEED, x);
    else if (drag.what === 'brightness') look.brightness = pick(BRIGHTNESS, x);
    else {
      hsv = drag.what === 'hue' ? [Math.min(x, 0.9999), hsv[1], hsv[2]] : [hsv[0], x, 1 - y];
      setTarget(toHex(hsv));
    }

    render();
    send();
  }

  function pick(range, part) { return Math.round((range[0] + (range[1] - range[0]) * part) / 5) * 5; }

  function send() {
    if (!sendTimer) sendTimer = setTimeout(flush, SEND_MS);
  }

  function flush() {
    if (!sendTimer) return;

    clearTimeout(sendTimer);
    sendTimer = 0;
    if (look) post('set|' + data.id + '|' + write(look));
  }

  // ===== Colors =====

  function partColor(id) { return look.parts.filter(function (one) { return one[0] === id; })[0][1]; }

  function targetColor() { return target.part !== undefined ? partColor(target.part) : look.lights[target.bulb]; }

  function setTarget(hex) {
    if (target.part !== undefined) look.parts.forEach(function (one) { if (one[0] === target.part) one[1] = hex; });
    else look.lights[target.bulb] = hex;
  }

  function toHsv(hex) {
    var n = parseInt(hex, 16);
    var r = (n >> 16) / 255;
    var g = (n >> 8 & 255) / 255;
    var b = (n & 255) / 255;
    var max = Math.max(r, g, b);
    var span = max - Math.min(r, g, b);
    var h = !span ? (hsv ? hsv[0] : 0) : max === r ? ((g - b) / span + 6) % 6 / 6 : max === g ? ((b - r) / span + 2) / 6 : ((r - g) / span + 4) / 6;

    return [h, max ? span / max : 0, max];
  }

  function toHex(c) {
    var channel = function (n) {
      var k = (n + c[0] * 6) % 6;

      return Math.round((c[2] - c[2] * c[1] * Math.max(0, Math.min(k, 4 - k, 1))) * 255);
    };

    return ((1 << 24) + (channel(5) << 16) + (channel(3) << 8) + channel(1)).toString(16).slice(1);
  }

  // ===== Small things =====

  function clamp(x) { return Math.max(0, Math.min(1, x)); }

  function part(selector) { return root.querySelector(selector); }

  function esc(text) {
    return String(text).replace(/[&<>"]/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]; });
  }

  function addStyle() {
    window.ExiledLook.dress(document);
    if (document.getElementById('etk-colors-style')) return;

    var style = document.createElement('style');

    style.id = 'etk-colors-style';
    style.textContent = CSS;
    document.head.appendChild(style);
  }

  function uiSize(element, options) {
    if (window.ExiledUi) window.ExiledUi.size(element, options);
    else (window.__exiledUiWait = window.__exiledUiWait || []).push([element, options]);
  }

  function post(message) {
    if (window.vuplex) window.vuplex.postMessage(PREFIX + message);
  }
})();
