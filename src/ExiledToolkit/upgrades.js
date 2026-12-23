// Exiled's Toolkit: the upgrade screen, run in the game's root web document above every page. It knows nothing about
// the furniture it shows: names, stats, costs and the picture all come with the data from the C# side.
//   data = { title, sub, yours, words, picture: null or { w, h, layers: [{ name, src, depth, x, y, w, h }] },
//            show: [layer names], stats: [{ id, name, value }],
//            tracks: [{ id, name, icon, done, steps, last, next: null or step }] }
//   step = { name, text, show, stats: { id: value }, worse: [stat ids], cost: [{ icon, name, need, have }],
//            rules: [{ text, met }] }
// It answers through vuplex.postMessage("slmod|toolkitupgrades|<verb>").
(function () {
  if (window.__exiledtoolkitupgrades) return;

  var PREFIX = 'slmod|toolkitupgrades|';
  // A picture pixel this solid hides what is behind it. Softer ones are blended on top.
  var SOLID = 200;
  // The game may take a while to answer, or never does when the piece is gone. The button works again after this.
  var ANSWER_MS = 4000;
  // The window size, in page pixels, that the screen fits with a margin around it, and the most it grows on a bigger one.
  var ROOM = { width: 1600, height: 940 };
  var BIGGEST = 1.15;
  var TICK = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6"><path d="M5 12.5l4.5 4.5L19 7.5"/></svg>';
  var LOCK = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="5" y="11" width="14" height="9" rx="2"/><path d="M8 11V8a4 4 0 018 0v3"/></svg>';
  var CSS = [
    '#etk-upgrades{position:fixed;inset:0;z-index:2147483000;display:flex;align-items:center;justify-content:center;background:rgba(0,0,0,.45);user-select:none}',
    '.xu { --gold:#e8b04b; --ok:#7fae62; --leaf:#8cc45f; --red:#e05555; --txt:#f1ece2; --dim:#b0a794; --dark:#847b6c; --bd:rgba(232,176,75,.18); --cell:rgba(255,255,255,.035); }',
    '.xu, .xu * { box-sizing: border-box; }',
    '.xu { width: 1560px; height: 900px; display: flex; flex-direction: column; color: var(--txt); font: 15px/1.45 "Segoe UI","Microsoft YaHei",sans-serif; background: linear-gradient(168deg,rgba(38,30,21,.985),rgba(20,16,11,.99)); border: 1px solid var(--bd); border-radius: 10px; box-shadow: 0 24px 80px rgba(0,0,0,.6); overflow: hidden; }',
    '.xu button { font: inherit; color: inherit; background: none; border: 0; padding: 0; text-align: left; cursor: pointer; }',
    '.xu button:focus-visible { outline: 2px solid var(--gold); outline-offset: 2px; }',
    '.xu-top { height: 56px; flex: none; display: flex; align-items: center; gap: 14px; padding: 0 18px 0 22px; border-bottom: 1px solid var(--bd); position: relative; }',
    '.xu-top::after { content:""; position: absolute; left: 0; right: 0; bottom: -1px; height: 1px; background: linear-gradient(90deg,var(--gold),transparent 60%); }',
    '.xu-top h1 { font-size: 20px; margin: 0; font-weight: 600; } .xu-top .sub { color: var(--dim); }',
    '.xu-prog { margin-left: auto; display: flex; align-items: center; gap: 12px; color: var(--dim); }',
    '.xu-bar { width: 190px; height: 8px; border-radius: 4px; background: rgba(255,255,255,.08); overflow: hidden; } .xu-bar i { display: block; height: 100%; background: linear-gradient(90deg,var(--ok),var(--leaf)); transition: width .5s; }',
    '.xu .xu-x { width: 34px; height: 34px; border-radius: 6px; display: grid; place-items: center; font-size: 20px; color: var(--dim); } .xu .xu-x:hover { background: rgba(224,85,85,.25); color: #fff; }',
    '.xu-main { flex: 1; min-height: 0; display: grid; grid-template-columns: 540px 1fr 450px; }',
    '.xu-pic { position: relative; border-right: 1px solid var(--bd); display: flex; flex-direction: column; background: radial-gradient(ellipse 75% 55% at 50% 46%,rgba(232,176,75,.13),transparent 75%); min-height: 0; }',
    '.xu-pic .stage { position: relative; flex: 1; min-height: 0; }',
    '.xu-pic canvas { position: absolute; inset: 8px 0 0; width: 100%; height: calc(100% - 12px); object-fit: contain; }',
    '.xu-pic canvas.next { opacity: 0; } .xu-pic.pv canvas.next { animation: xu-pv 2.6s ease-in-out infinite; }',
    '@keyframes xu-pv { 0%,18% { opacity: 0; } 45%,82% { opacity: 1; } 100% { opacity: 0; } }',
    '.xu-pic.done canvas.now { animation: xu-done .9s ease-out; } @keyframes xu-done { 0% { filter: brightness(2.1) saturate(1.3); } 100% { filter: none; } }',
    '.xu-pic .tag { position: absolute; left: 16px; top: 14px; padding: 4px 11px; border-radius: 13px; font-size: 13px; background: rgba(232,176,75,.16); color: var(--gold); border: 1px solid var(--bd); }',
    '.xu-stats { flex: none; display: grid; grid-template-columns: repeat(3,1fr); gap: 1px; background: var(--bd); border-top: 1px solid var(--bd); }',
    '.xu-stats div { background: #1d1710; padding: 9px 14px; min-width: 0; } .xu-stats span { display: block; color: var(--dim); font-size: 13px; } .xu-stats b { font-size: 16px; font-weight: 600; } .xu-stats .ch b { color: var(--leaf); } .xu-stats .ch.worse b { color: var(--gold); } .xu-stats s { color: var(--dark); text-decoration: none; font-weight: 400; }',
    '.xu-list { padding: 14px 16px; display: grid; gap: 8px; align-content: start; overflow: auto; }',
    '.xu .trk { display: grid; grid-template-columns: 50px 1fr auto; gap: 14px; align-items: center; padding: 11px 14px 11px 11px; border-radius: 8px; border: 1px solid transparent; background: var(--cell); width: 100%; min-height: 92px; transition: background .15s, border-color .15s; }',
    '.xu .trk:hover { background: rgba(255,255,255,.06); } .xu .trk.sel { border-color: var(--gold); background: rgba(232,176,75,.1); }',
    '.xu .trk .ic { width: 50px; height: 50px; border-radius: 8px; background: rgba(0,0,0,.28); display: grid; place-items: center; color: var(--gold); } .xu .trk .ic svg { width: 30px; height: 30px; }',
    '.xu .trk .nm { font-size: 17px; font-weight: 600; } .xu .trk .nx { color: var(--dim); font-size: 14px; }',
    '.xu .trk .pips { display: flex; gap: 5px; margin-top: 7px; } .xu .trk .pips i { width: 34px; height: 5px; border-radius: 3px; background: rgba(255,255,255,.12); } .xu .trk .pips i.on { background: var(--leaf); } .xu .trk .pips i.nxt { background: rgba(232,176,75,.55); }',
    '.xu .chip { font-size: 13px; padding: 3px 11px; border-radius: 12px; white-space: nowrap; border: 1px solid transparent; }',
    '.xu .chip.go { background: rgba(127,174,98,.2); color: #b5dc95; border-color: rgba(127,174,98,.45); } .xu .chip.no { color: var(--dim); background: rgba(255,255,255,.05); } .xu .chip.lk { color: #eda0a0; background: rgba(224,85,85,.12); } .xu .chip.mx { color: var(--gold); background: rgba(232,176,75,.12); }',
    '.xu-det { border-left: 1px solid var(--bd); padding: 20px 22px; display: flex; flex-direction: column; min-height: 0; background: rgba(0,0,0,.16); }',
    '.xu-det h2 { margin: 0; font-size: 22px; font-weight: 600; } .xu-det .lv { color: var(--gold); font-size: 14px; } .xu-det p { margin: 8px 0 0; color: #d9d2c4; }',
    '.xu-det h3 { font-size: 13px; font-weight: 600; color: var(--dim); margin: 20px 0 8px; }',
    '.xu .chg { display: grid; grid-template-columns: 1fr auto; gap: 7px 14px; padding: 11px 14px; border-radius: 8px; background: var(--cell); } .xu .chg em { font-style: normal; color: var(--dim); } .xu .chg b { text-align: right; font-weight: 600; } .xu .chg b u { text-decoration: none; color: var(--leaf); } .xu .chg b u.worse { color: var(--gold); }',
    '.xu .mats { display: grid; grid-template-columns: 1fr 1fr; gap: 8px; } .xu .mat { display: flex; align-items: center; gap: 9px; padding: 6px 9px 6px 6px; border-radius: 8px; background: var(--cell); border: 1px solid rgba(127,174,98,.35); min-width: 0; } .xu .mat.lack { border-color: rgba(224,85,85,.5); }',
    '.xu .mat img { width: 46px; height: 46px; object-fit: contain; flex: none; } .xu .mat span { display: block; font-size: 13px; line-height: 1.25; color: #d9d2c4; } .xu .mat b { font-size: 14px; color: #b5dc95; } .xu .mat.lack b { color: #f08c8c; }',
    '.xu .lock { display: flex; gap: 9px; align-items: center; padding: 8px 12px; border-radius: 8px; background: rgba(224,85,85,.1); color: #f0b0b0; margin-bottom: 6px; } .xu .lock.ok { background: rgba(127,174,98,.1); color: #b5dc95; } .xu .lock svg { width: 17px; height: 17px; flex: none; }',
    '.xu-foot { margin-top: auto; padding-top: 16px; }',
    '.xu .gbtn { width: 100%; height: 50px; border-radius: 8px; text-align: center; font-size: 17px; font-weight: 600; background: linear-gradient(180deg,#7fae62,#54793b); color: #fff; } .xu .gbtn:hover { filter: brightness(1.12); } .xu .gbtn:active { transform: translateY(1px); } .xu .gbtn:disabled { background: rgba(255,255,255,.07); color: var(--dark); cursor: default; filter: none; }',
    '.xu-foot small { display: block; text-align: center; color: var(--dark); margin-top: 8px; font-size: 13px; }',
    '@media (prefers-reduced-motion: reduce) { .xu-pic.pv canvas.next { animation: none; opacity: 1; } .xu-pic.done canvas.now { animation: none; } }',
  ].join('\n');

  var backdrop = null;
  var root = null;
  var data = null;
  // The id of the track the player has picked.
  var picked = null;
  // Set from the click on Upgrade until the game answers, so a second click can't buy the step after it.
  var waiting = 0;
  // The last picture's parts, kept while the same picture is shown.
  var picture = null;

  window.__exiledtoolkitupgrades = { open: open, update: update, close: close };
  window.addEventListener('resize', fitWindow);
  post('ready');

  // ===== What the C# side calls =====

  function open(next) {
    remove();
    addStyle();
    picked = null;
    backdrop = document.createElement('div');
    backdrop.id = 'etk-upgrades';
    root = document.createElement('div');
    root.className = 'xu';
    root.innerHTML = '<div class="xu-top"></div><div class="xu-main"><section class="xu-pic"><div class="stage"><canvas class="now"></canvas><canvas class="next"></canvas><div class="tag"></div></div><div class="xu-stats"></div></section><section class="xu-list"></section><section class="xu-det"></section></div>';
    root.addEventListener('click', onClick);
    fitWindow();

    // The player's own UI size goes on this box, on top of the zoom that fits the screen to the window.
    var sized = document.createElement('div');

    sized.appendChild(root);
    backdrop.appendChild(sized);
    document.body.appendChild(backdrop);
    uiSize(sized);
    show(next);
  }

  // hasBought: an upgrade was just paid for, so the picture flashes.
  function update(next, hasBought) {
    if (!root) return;

    show(next);
    if (hasBought) flash();
  }

  function close() {
    if (!root) return;

    remove();
    post('closed');
  }

  // Shrinks the whole screen to fit a small window, both ways, since nothing outside it can be scrolled to.
  function fitWindow() {
    if (root) root.style.zoom = String(Math.min(window.innerWidth / ROOM.width, window.innerHeight / ROOM.height, BIGGEST));
  }

  // ===== Drawing =====

  function show(next) {
    stopWaiting();
    data = next;
    render();
  }

  function render() {
    var words = data.words;
    var track = pickedTrack();
    var step = track.next;
    var done = data.tracks.reduce(function (sum, one) { return sum + one.done; }, 0);
    var all = data.tracks.reduce(function (sum, one) { return sum + one.steps; }, 0);

    part('.xu-top').innerHTML = '<h1>' + esc(data.title) + '</h1><span class="sub">' + esc(data.sub) + '</span><div class="xu-prog"><span>' + esc(fill(words.progress, done, all)) + '</span><div class="xu-bar"><i style="width:' + (done / all * 100) + '%"></i></div></div><button class="xu-x" aria-label="' + esc(words.close) + '">&times;</button>';
    part('.xu-stats').innerHTML = data.stats.map(function (stat) { return statHtml(stat, step); }).join('');
    part('.xu-list').innerHTML = data.tracks.map(function (one) { return trackHtml(one, one === track); }).join('');
    part('.xu-det').innerHTML = step ? stepHtml(track, step) : finishedHtml(track);
    part('.xu-pic').classList.toggle('pv', !!(step && data.picture));
    part('.tag').textContent = step ? fill(words.preview, step.name) : data.yours;
    drawPictures(step);
  }

  function statHtml(stat, step) {
    var next = step && step.stats[stat.id];
    var isWorse = !!step && step.worse.indexOf(stat.id) >= 0;
    var value = next ? '<s>' + esc(stat.value) + ' &rarr;</s> ' + esc(next) : esc(stat.value);

    return '<div class="' + (next ? 'ch' : '') + (isWorse ? ' worse' : '') + '"><span>' + esc(stat.name) + '</span><b>' + value + '</b></div>';
  }

  function trackHtml(track, isPicked) {
    var words = data.words;
    var step = track.next;
    var state = stateOf(step);
    var label = { mx: words.max, lk: words.locked, no: words.lack, go: words.ready }[state];
    var pips = '';

    for (var i = 0; i < track.steps; i++) pips += '<i class="' + (i < track.done ? 'on' : i === track.done ? 'nxt' : '') + '"></i>';

    return '<button class="trk' + (isPicked ? ' sel' : '') + '" data-t="' + esc(track.id) + '"><span class="ic">' + track.icon + '</span><span><span class="nm">' + esc(track.name) + '</span><br><span class="nx">' + esc(step ? fill(words.next, step.name) : words.maxed) + '</span><span class="pips">' + pips + '</span></span><span class="chip ' + state + '">' + esc(label) + '</span></button>';
  }

  function finishedHtml(track) {
    return '<span class="lv">' + esc(track.name) + '</span><h2>' + esc(data.words.maxed) + '</h2><p>' + esc(track.last) + '</p>';
  }

  function stepHtml(track, step) {
    var words = data.words;
    var state = stateOf(step);
    var changed = data.stats.filter(function (stat) { return step.stats[stat.id]; });
    var html = '<span class="lv">' + esc(track.name) + ' ' + esc(fill(words.step, track.done + 1, track.steps)) + '</span><h2>' + esc(step.name) + '</h2><p>' + esc(step.text) + '</p>';

    if (changed.length) {
      html += '<h3>' + esc(words.changes) + '</h3><div class="chg">' + changed.map(function (stat) {
        var isWorse = step.worse.indexOf(stat.id) >= 0;

        return '<em>' + esc(stat.name) + '</em><b>' + esc(stat.value) + ' &rarr; <u class="' + (isWorse ? 'worse' : '') + '">' + esc(step.stats[stat.id]) + '</u></b>';
      }).join('') + '</div>';
    }

    if (step.cost.length) {
      html += '<h3>' + esc(words.materials) + '</h3><div class="mats">' + step.cost.map(function (cost) {
        return '<div class="mat' + (cost.have < cost.need ? ' lack' : '') + '"><img src="' + esc(cost.icon) + '" alt=""><div><span>' + esc(cost.name) + '</span><b>' + cost.have + ' / ' + cost.need + '</b></div></div>';
      }).join('') + '</div>';
    }

    if (step.rules.length) {
      html += '<h3>' + esc(words.needs) + '</h3>' + step.rules.map(function (rule) {
        return '<div class="lock' + (rule.met ? ' ok' : '') + '">' + (rule.met ? TICK : LOCK) + '<span>' + esc(rule.text) + '</span></div>';
      }).join('');
    }

    var label = state === 'lk' ? words.locked : state === 'no' ? words.lack : words.buy;

    return html + '<div class="xu-foot"><button class="gbtn"' + (state !== 'go' || waiting ? ' disabled' : '') + '>' + esc(label) + '</button><small>' + esc(words.paid) + '</small></div>';
  }

  function stateOf(step) {
    if (!step) return 'mx';
    if (step.rules.some(function (rule) { return !rule.met; })) return 'lk';

    return step.cost.some(function (cost) { return cost.have < cost.need; }) ? 'no' : 'go';
  }

  function flash() {
    var box = part('.xu-pic');

    box.classList.remove('done');
    // Reading a size makes the browser notice the class is gone, so the animation starts again.
    void box.offsetWidth;
    box.classList.add('done');
  }

  // ===== The picture =====

  function drawPictures(step) {
    if (!data.picture) return;

    var key = JSON.stringify(data.picture);

    if (!picture || picture.key !== key) picture = makePicture(data.picture, key);

    picture.draw(part('canvas.now'), data.show);
    if (step) picture.draw(part('canvas.next'), step.show);
  }

  // Every part has a depth picture, so any mix of parts stacks correctly.
  function makePicture(info, key) {
    var loaded = {};

    function get(layer) {
      if (!loaded[layer.name]) loaded[layer.name] = Promise.all([loadImage(layer.src), loadImage(layer.depth)]).then(function (images) { return readLayer(layer, images); });

      return loaded[layer.name];
    }

    function draw(canvas, names) {
      // Parts load at their own speed, so an older drawing must not land on top of a newer one.
      var wanted = key + names.join(' ');

      // Already there, or on its way.
      if (canvas.__wanted === wanted) return;

      canvas.__wanted = wanted;

      Promise.all(info.layers.filter(function (layer) { return names.indexOf(layer.name) >= 0; }).map(get)).then(function (parts) {
        if (canvas.__wanted !== wanted) return;

        canvas.width = info.w;
        canvas.height = info.h;
        paint(canvas.getContext('2d'), info, parts);
      }).catch(function (error) { post('diag|the picture could not be drawn: ' + (error && error.message || error)); });
    }

    return { key: key, draw: draw };
  }

  function loadImage(src) {
    return new Promise(function (resolve, reject) {
      var image = new Image();

      image.onload = function () { resolve(image); };
      image.onerror = function () { reject(new Error('missing ' + src)); };
      image.src = src;
    });
  }

  function readLayer(layer, images) {
    var colour;
    var far;

    try {
      colour = pixels(images[0], layer);
      far = pixels(images[1], layer);
    } catch (error) {
      // A web view that doesn't let a page read its own pictures still gets them, drawn back to front.
      return { layer: layer, image: images[0], colour: null, depth: null };
    }

    var depth = new Uint16Array(layer.w * layer.h);

    for (var i = 0; i < depth.length; i++) depth[i] = far[i * 4] * 256 + far[i * 4 + 1];

    return { layer: layer, image: images[0], colour: colour, depth: depth };
  }

  function pixels(image, layer) {
    var canvas = document.createElement('canvas');

    canvas.width = layer.w;
    canvas.height = layer.h;

    var context = canvas.getContext('2d', { willReadFrequently: true });

    context.drawImage(image, 0, 0);

    return context.getImageData(0, 0, layer.w, layer.h).data;
  }

  function paint(context, info, parts) {
    if (parts.some(function (one) { return !one.colour; })) {
      parts.forEach(function (one) { context.drawImage(one.image, one.layer.x, one.layer.y); });

      return;
    }

    var image = context.createImageData(info.w, info.h);
    var out = image.data;
    var near = new Uint16Array(info.w * info.h).fill(65535);

    // The nearest solid pixel at each spot, then the soft edges in front of it.
    each(function (one, from, to) {
      if (one.colour[from * 4 + 3] <= SOLID || one.depth[from] >= near[to]) return;

      near[to] = one.depth[from];
      for (var c = 0; c < 3; c++) out[to * 4 + c] = one.colour[from * 4 + c];
      out[to * 4 + 3] = 255;
    });

    each(function (one, from, to) {
      var alpha = one.colour[from * 4 + 3];

      if (!alpha || alpha > SOLID || one.depth[from] > near[to]) return;

      var top = alpha / 255;
      var under = out[to * 4 + 3] / 255;
      var both = top + under * (1 - top);

      for (var c = 0; c < 3; c++) out[to * 4 + c] = (one.colour[from * 4 + c] * top + out[to * 4 + c] * under * (1 - top)) / both;
      out[to * 4 + 3] = both * 255;
    });

    context.putImageData(image, 0, 0);

    function each(visit) {
      parts.forEach(function (one) {
        var layer = one.layer;

        for (var y = 0, from = 0; y < layer.h; y++) {
          for (var x = 0, to = (y + layer.y) * info.w + layer.x; x < layer.w; x++, from++, to++) visit(one, from, to);
        }
      });
    }
  }

  // ===== Clicks =====

  function onClick(event) {
    var row = event.target.closest('[data-t]');

    if (row) {
      picked = row.getAttribute('data-t');
      render();
    } else if (event.target.closest('.xu-x')) {
      close();
    } else if (event.target.closest('.gbtn')) {
      buy();
    }
  }

  function buy() {
    var track = pickedTrack();

    if (waiting || stateOf(track.next) !== 'go') return;

    waiting = setTimeout(function () { waiting = 0; if (root) render(); }, ANSWER_MS);
    render();
    post('buy|' + track.id + '|' + track.done);
  }

  function stopWaiting() {
    if (waiting) clearTimeout(waiting);
    waiting = 0;
  }

  // ===== Small helpers =====

  function pickedTrack() {
    var track = data.tracks.filter(function (one) { return one.id === picked; })[0] || data.tracks[0];

    picked = track.id;

    return track;
  }

  function remove() {
    stopWaiting();
    if (backdrop) backdrop.remove();
    backdrop = root = data = picture = null;
  }

  function part(selector) { return root.querySelector(selector); }

  function fill(text) {
    var values = arguments;

    return text.replace(/\{(\d)\}/g, function (all, at) { return values[+at + 1]; });
  }

  function esc(text) {
    return String(text).replace(/[&<>"]/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]; });
  }

  function addStyle() {
    if (document.getElementById('etk-upgrades-style')) return;

    var style = document.createElement('style');

    style.id = 'etk-upgrades-style';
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
