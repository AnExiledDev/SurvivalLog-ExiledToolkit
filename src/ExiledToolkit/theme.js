// Exiled's Toolkit: the player's theme on every window and panel a mod draws, run in the game's root web document.
// Interface > HudButtonStyle picks the theme and Interface > ThemeWindows turns this on; the C# side calls set.
// Mods write their colours in their own style tags, so this makes a recoloured copy of each one, puts it right after
// the mod's and turns the mod's off. The mod's own tag is never changed. With no theme nothing here runs but one
// listener for pages that load, and every copy is gone.
(function () {
  if (window.__exiledtoolkittheme) return;

  var COPY_ATTR = 'data-etk-theme';
  // Style tags that already follow the theme by themselves.
  var OWN = { 'etk-dock-style': 1 };
  var MAX_CACHED = 80;
  // Crafting Hub sets each group's name in its own bright colour from script, too pale to read on paper.
  var HEADINGS = '\n.cc-wghead>span{color:#2a261a!important}.cc-wghead svg,.cc-wghead i{filter:brightness(.6)}';
  // Mods that add their lines to the game's dark panels, where a light theme's ink could not be read. They keep their
  // colours in a light theme, and take a dark one like every other mod.
  var ON_DARK_PANELS = /^(sl-event|etk-hud-|etk-phone-|etk-upgrades-|slet-gm-|fg-phone-|slfb-|slfq-|slip-|ip-|sl-growrack-|mso-hud-|slnb-hud-|slnb-phone-|slnlp-|slmr-|pb-shop-|slpackrat-bag-|slqa-|vs-|tc-|ch-menu-|exposure|slexp)/;

  // The greys and browns the mods share, dark to light, and what each theme uses for them.
  var STEPS = ['#000000', '#0e0b09', '#17130f', '#211b16', '#2c251e', '#40372d', '#5a4d3e', '#a9a196', '#d9cfc0', '#f4efe6', '#ffffff'];

  // ramp: STEPS in this theme. acc: what mods draw in amber, ink: text on it, sel: a picked row. good, warn, bad: the
  // state colours. radius: what a corner's size is multiplied by. light: dark text on a light window.
  var THEMES = {
    Lamplight: { ramp: ['#000000', '#120d08', '#1a130d', '#221a13', '#2c2117', '#43331f', '#5f4829', '#bfb29b', '#ddd0b8', '#ece3d2', '#fff8ea'],
      acc: '#f5b82e', ink: '#1c1510', sel: '#4a3711', good: '#8fd35f', warn: '#f59a3a', bad: '#ff7d6b', radius: 0.8 },
    FieldKit: { ramp: ['#000000', '#1f1e13', '#2f2e1e', '#3a3925', '#47462f', '#5b5a3c', '#737150', '#d0c8a8', '#e6dcbc', '#f6eed6', '#fffaea'],
      acc: '#f2c230', ink: '#1b1b14', sel: '#6a683f', good: '#b9e07a', warn: '#ffb04a', bad: '#ffab8a', radius: 0.45 },
    Signal: { ramp: ['#000000', '#0a0807', '#120f0c', '#1a1613', '#241f1a', '#332c25', '#4a4138', '#bdb4a6', '#d8d1c6', '#eeeeee', '#ffffff'],
      acc: '#f5b82e', ink: '#15120e', sel: '#3a2f16', good: '#74d162', warn: '#ff9f43', bad: '#ff8474', radius: 1 },
    Journal: { ramp: ['#fffaf0', '#f8f1dd', '#e8dcbb', '#f0e6c9', '#ddcfa6', '#d0c094', '#bfac7a', '#5b5239', '#453d29', '#2a261a', '#1d1a11'],
      acc: '#a3281a', ink: '#fff6e2', sel: '#ecd0a4', good: '#3f6b1e', warn: '#8a4a06', bad: '#a3281a', radius: 0.35, light: true },
    ScrapMetal: { ramp: ['#000000', '#171b1c', '#262b2c', '#2e3536', '#363c3d', '#4a5253', '#627071', '#b9c0bb', '#d6dbd5', '#eef0ea', '#ffffff'],
      acc: '#f08a35', ink: '#1c1208', sel: '#6b3f1f', good: '#a9d47c', warn: '#f5cf4a', bad: '#ff9a7d', radius: 0.25 },
    NightRadio: { ramp: ['#000000', '#020905', '#04120b', '#082015', '#0c2c1c', '#134429', '#1d633c', '#62bd85', '#86d9a4', '#a6f7c0', '#d8ffe5'],
      acc: '#5df08c', ink: '#03140a', sel: '#14532f', good: '#5df08c', warn: '#ffc04a', bad: '#ff7a5c', radius: 0 },
    ColdSnap: { ramp: ['#000000', '#0c151c', '#16232e', '#1f303d', '#28404f', '#335566', '#467286', '#a3bccc', '#cbdce7', '#e8f3fa', '#ffffff'],
      acc: '#8fd6f7', ink: '#0b1a24', sel: '#2f5872', good: '#8fe0b4', warn: '#ffc46b', bad: '#ff9b82', radius: 1.5 }
  };

  // The mods' colours with one fixed meaning.
  var MEANINGS = {
    '#ffc933': 'acc', '#ffd54f': 'acc', '#c9a46a': 'acc', '#17110a': 'ink', '#51442f': 'sel',
    '#74d162': 'good', '#ffb02e': 'warn', '#ff6b57': 'bad', '#ff8a78': 'bad'
  };

  var steps = STEPS.map(function (hex) { return { rgb: parts(hex), at: light(parts(hex)) }; });
  var name = '';
  var ramp = [];
  var colours = {};
  var cached = {};
  var cachedCount = 0;

  // ===== Colours =====

  function parts(hex) {
    return [1, 3, 5].map(function (i) { return parseInt(hex.substr(i, 2), 16); });
  }

  function hexOf(rgb) {
    return '#' + rgb.map(function (v) {
      var n = Math.max(0, Math.min(255, Math.round(v)));

      return (n < 16 ? '0' : '') + n.toString(16);
    }).join('');
  }

  function light(rgb) {
    return (0.299 * rgb[0] + 0.587 * rgb[1] + 0.114 * rgb[2]) / 255;
  }

  function blend(a, b, share) {
    return a.map(function (v, i) { return v + (b[i] - v) * share; });
  }

  // Hue in degrees and how far the colour is from grey, 0 to 1.
  function tint(rgb) {
    var max = Math.max(rgb[0], rgb[1], rgb[2]);
    var min = Math.min(rgb[0], rgb[1], rgb[2]);
    var d = max - min;

    if (!d) return { hue: 0, sat: 0, spread: 0 };

    var hue = max === rgb[0] ? ((rgb[1] - rgb[2]) / d + 6) % 6 : max === rgb[1] ? (rgb[2] - rgb[0]) / d + 2 : (rgb[0] - rgb[1]) / d + 4;

    return { hue: hue * 60, sat: d / max, spread: d / 255 };
  }

  // A grey or brown, moved to the same step between the theme's own colours.
  function onRamp(rgb) {
    var at = light(rgb);

    for (var i = 1; i < steps.length; i++) {
      if (at <= steps[i].at) return blend(ramp[i - 1], ramp[i], (at - steps[i - 1].at) / (steps[i].at - steps[i - 1].at));
    }

    return ramp[ramp.length - 1];
  }

  // A shade of amber as the same shade of the theme's main colour.
  function asAccent(rgb, theme) {
    var acc = parts(theme.acc);
    var by = light(rgb) - light(parts('#ffc933'));

    if (theme.light) return by < -0.45 ? blend(acc, ramp[2], 0.8) : acc;

    return by >= 0 ? blend(acc, [255, 255, 255], Math.min(0.5, by * 1.6)) : blend(acc, ramp[1], Math.min(0.92, -by * 1.35));
  }

  // On a light window a bright colour is darkened until it reads, and a dark tint becomes a pale one.
  function onLight(rgb) {
    var at = light(rgb);

    if (at < 0.3) return blend(rgb.map(function (v) { return Math.min(255, v * 2); }), ramp[2], 0.78);

    return rgb.map(function (v) { return v * Math.min(1, 0.3 / at); });
  }

  function recolour(rgb, alpha) {
    var theme = THEMES[name];
    var hex = hexOf(rgb);
    var meaning = MEANINGS[hex];

    if (meaning) return theme[meaning];
    // A see-through black is a shadow or a dimmed background, and stays one.
    if (alpha < 1 && light(rgb) < 0.02) return hex;

    var t = tint(rgb);

    if (t.spread < 0.2 || t.sat < 0.35) return hexOf(onRamp(rgb));
    if (t.hue >= 32 && t.hue <= 54) return hexOf(asAccent(rgb, theme));

    return theme.light ? hexOf(onLight(rgb)) : hex;
  }

  // One colour as written in a stylesheet, "#rgb", "#rgba", "#rrggbb", "#rrggbbaa" or "rgb(...)", in the theme.
  function themed(text) {
    if (colours.hasOwnProperty(text)) return colours[text];

    var out = text;

    if (text.charAt(0) === '#') {
      var full = text.slice(1).toLowerCase();

      if (full.length < 5) full = full.replace(/./g, '$&$&');
      if (full.length === 6 || full.length === 8) {
        var alpha = full.slice(6);

        out = recolour(parts('#' + full.slice(0, 6)), alpha ? parseInt(alpha, 16) / 255 : 1) + alpha;
      }
    } else {
      var numbers = text.match(/[\d.]+%?/g) || [];

      if (numbers.length >= 3 && numbers.slice(0, 3).join('').indexOf('%') < 0) {
        var a = numbers.length > 3 ? numbers[3] : '1';
        var share = a.indexOf('%') > 0 ? parseFloat(a) / 100 : parseFloat(a);

        out = 'rgba(' + parts(recolour(numbers.slice(0, 3).map(Number), share)).join(',') + ',' + a + ')';
      }
    }

    colours[text] = out;

    return out;
  }

  function corner(all, size) {
    var px = parseFloat(size);

    // Small corners would vanish, and big ones are pills and circles.
    if (px < 3 || px > 18) return all;

    return Math.min(18, Math.round(px * THEMES[name].radius)) + 'px';
  }

  // Only what follows a colon and ends in ; or } is a value. An id such as #fade in a selector ends in { and stays.
  function sheet(text) {
    if (cached.hasOwnProperty(text)) return cached[text];

    var out = text.replace(/([\w-]+)(\s*:)([^;{}]*)(?=[;}])/g, function (all, property, colon, value) {
      if (/radius$/.test(property)) return property + colon + value.replace(/([\d.]+)px/g, corner);
      if (value.indexOf('url(') >= 0) return all;

      return property + colon + value.replace(/#[0-9a-fA-F]{3,8}\b|rgba?\([\d.,%\s\/]+\)/g, themed);
    });

    if (cachedCount >= MAX_CACHED) {
      cached = {};
      cachedCount = 0;
    }

    cached[text] = out;
    cachedCount++;

    return out;
  }

  // ===== Pages =====

  // The game's style tags come with its pages and have no id. Every mod names its own.
  function isMods(node) {
    return !!node && node.tagName === 'STYLE' && !!node.id && !OWN[node.id];
  }

  function takesTheme(style) {
    return !!name && !(THEMES[name].light && ON_DARK_PANELS.test(style.id));
  }

  function dress(style) {
    var text = style.textContent;
    var copy = style.etkCopy;

    if (!takesTheme(style)) {
      if (copy && copy.parentNode) copy.parentNode.removeChild(copy);
      style.etkCopy = null;
      if (copy) style.disabled = false;
      return;
    }

    if (!copy) {
      copy = style.ownerDocument.createElement('style');
      copy.setAttribute(COPY_ATTR, style.id);
      style.etkCopy = copy;
    }

    var next = sheet(text) + (THEMES[name].light && text.indexOf('.cc-wghead') >= 0 ? HEADINGS : '');

    if (copy.textContent !== next) copy.textContent = next;
    if (copy.parentNode !== style.parentNode || copy.previousSibling !== style) style.parentNode.insertBefore(copy, style.nextSibling);
    if (!style.disabled) style.disabled = true;
  }

  function dressAll(doc) {
    var styles = Array.prototype.slice.call(doc.getElementsByTagName('style'));

    for (var i = 0; i < styles.length; i++) {
      try {
        if (isMods(styles[i])) dress(styles[i]);
      } catch (e) { /* the mod keeps its own colours */ }
    }
  }

  // A style tag taken out of the page takes its copy with it.
  function dropCopies(nodes) {
    for (var i = 0; i < nodes.length; i++) {
      var copy = nodes[i].etkCopy;

      if (copy && copy.parentNode && !nodes[i].isConnected) copy.parentNode.removeChild(copy);
    }
  }

  function touchesStyles(record) {
    if (isMods(record.target) || isMods(record.target.parentNode)) return true;

    for (var i = 0; i < record.addedNodes.length; i++) {
      if (isMods(record.addedNodes[i])) return true;
    }

    return false;
  }

  // A page's head hardly ever changes, so watching it costs nothing while playing.
  function watch(doc) {
    if (doc.etkThemeWatch || !doc.head) return;

    var Observer = (doc.defaultView || window).MutationObserver;

    doc.etkThemeWatch = new Observer(function (records) {
      var isDue = false;

      for (var i = 0; i < records.length; i++) {
        dropCopies(records[i].removedNodes);
        isDue = isDue || touchesStyles(records[i]);
      }

      if (isDue) dressAll(doc);
    });
    doc.etkThemeWatch.observe(doc.head, { childList: true, subtree: true, characterData: true });
  }

  function visit(doc) {
    dressAll(doc);

    if (name) {
      watch(doc);
    } else if (doc.etkThemeWatch) {
      doc.etkThemeWatch.disconnect();
      doc.etkThemeWatch = null;
    }

    var frames = doc.getElementsByTagName('iframe');

    for (var i = 0; i < frames.length; i++) enter(frames[i]);
  }

  function enter(frame) {
    try {
      var doc = frame.contentDocument;

      if (doc && doc.documentElement) visit(doc);
    } catch (e) { /* a page of another site has no mods in it */ }
  }

  // ===== What the C# side calls =====

  // A theme's name, or nothing for every mod's own colours.
  function set(next) {
    next = THEMES.hasOwnProperty(next) ? next : '';

    if (next === name) return;

    name = next;
    ramp = name ? THEMES[name].ramp.map(parts) : [];
    colours = {};
    cached = {};
    cachedCount = 0;
    visit(document);
  }

  // load does not bubble, but it can be caught on the way down.
  document.addEventListener('load', function (event) {
    if (name && event.target && event.target.tagName === 'IFRAME') enter(event.target);
  }, true);

  window.__exiledtoolkittheme = { set: set, sheet: function (text) { return name ? sheet(text) : text; } };
})();
