// Exiled's Toolkit: the upgrade screen, run in the game's root web document above every page. It knows nothing about
// the furniture it shows: names, stats, costs and the picture all come with the data from the C# side.
//   data = { title, sub, yours, words, picture: null or { w, h, layers: [{ name, src, depth, x, y, w, h }] },
//            show: [layer names], stats: [{ id, name, value }],
//            tracks: [{ id, name, icon, done, steps, last, next: null or step }] }
//   step = { name, text, show, stats: { id: value }, worse: [stat ids], cost: [{ icon, name, need, have, make }],
//            queued, rules: [{ text, met }] }
// make: a crafting mod can make it. queued: that mod was asked for this step's missing materials.
// It answers through vuplex.postMessage("slmod|toolkitupgrades|<verb>").
(function () {
  if (window.__exiledtoolkitupgrades) return;

  var PREFIX = 'slmod|toolkitupgrades|';
  // A picture pixel this solid hides what is behind it. Softer ones are blended on top.
  var SOLID = 200;
  // The game may take a while to answer, or never does when the piece is gone. The button works again after this.
  var ANSWER_MS = 4000;
  // The window size, in page pixels, that the screen fits with a margin around it, and the most it grows on a bigger one.
  var ROOM = { width: 1420, height: 816 };
  var BIGGEST = 1.15;
  var TICK = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6"><path d="M5 12.5l4.5 4.5L19 7.5"/></svg>';
  var LOCK = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="5" y="11" width="14" height="9" rx="2"/><path d="M8 11V8a4 4 0 018 0v3"/></svg>';
  var CSS = [
    '#etk-upgrades{z-index:2147483000}',
    '.xu{width:1380px;height:780px;font-size:14px;line-height:1.4}',
    '.xu button{font:inherit;color:inherit;border:0;text-align:left;cursor:pointer}',
    '.xu button:focus-visible{outline:2px solid #ffc933;outline-offset:2px}',
    '.xu-top{flex:none}',
    '.xu-prog{display:flex;align-items:center;gap:12px;color:#a9a196}',
    '.xu-prog .ex-bar{width:190px}',
    '.xu .xu-x{text-align:center}',
    '.xu-main{flex:1;min-height:0;display:grid;grid-template-columns:480px minmax(0,1fr) 410px}',
    '.xu-pic{position:relative;display:flex;flex-direction:column;min-height:0;background:#1b2024;border-right:1px solid #ffffff1c}',
    '.xu-pic .stage{position:relative;flex:1;min-height:0}',
    '.xu-pic canvas{position:absolute;inset:8px 0 0;width:100%;height:calc(100% - 12px);object-fit:contain}',
    // The preview fades in and out a few times and stays: a fade that never ends would redraw the screen all along.
    '.xu-pic canvas.next{opacity:0}',
    '.xu-pic.pv canvas.next{animation:xu-pv 2.6s ease-in-out 3,xu-stay .5s ease-out 7.8s forwards}',
    '@keyframes xu-pv{0%,18%{opacity:0}45%,82%{opacity:1}100%{opacity:0}}',
    '@keyframes xu-stay{from{opacity:0}to{opacity:1}}',
    // A lit copy of the picture's box fades away after a purchase.
    '.xu-pic .lit{position:absolute;inset:0;background:#ffc933;opacity:0;pointer-events:none}',
    '.xu-pic.done .lit{animation:xu-done .9s ease-out}',
    '@keyframes xu-done{0%{opacity:.35}100%{opacity:0}}',
    '.xu-pic .tag{position:absolute;left:14px;top:12px;max-width:calc(100% - 28px);padding:4px 11px;border-radius:13px;font-size:13px;font-weight:700;background:#2c251e;color:#ffc933}',
    '.xu-stats{flex:none;display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:6px;padding:10px 12px 12px}',
    '.xu-stats div{padding:7px 10px;border-radius:9px;background:#0f0c0a;min-width:0}',
    '.xu-stats span{display:block;color:#a9a196;font-size:12px}',
    '.xu-stats b{font-size:15px}',
    '.xu-stats .ch b{color:#74d162}',
    '.xu-stats .ch.worse b{color:#ffb02e}',
    '.xu-stats s{color:#a9a196;text-decoration:none;font-weight:400}',
    '.xu-list{padding:12px;display:grid;gap:8px;align-content:start;min-height:0;overflow:auto}',
    '.xu .trk{display:grid;grid-template-columns:50px minmax(0,1fr) auto;gap:12px;align-items:center;width:100%;min-height:88px;padding:10px 12px 10px 10px;border:2px solid transparent;border-radius:10px;background:#211b16}',
    '.xu .trk:hover{background:#2c251e}',
    '.xu .trk.sel{border-color:#ffc933;background:#51442f}',
    '.xu .trk .ic{width:50px;height:50px;border-radius:10px;background:#0f0c0a;display:grid;place-items:center;color:#ffc933}',
    '.xu .trk .ic svg{width:30px;height:30px}',
    '.xu .trk .nm{display:block;font-size:16px;font-weight:700}',
    '.xu .trk .nx{display:block;color:#a9a196;font-size:13px}',
    '.xu .trk.sel .nx{color:#d9cfc0}',
    '.xu .pips{display:flex;gap:5px;margin-top:7px}',
    '.xu .pips i{width:32px;height:5px;border-radius:3px;background:#0f0c0a}',
    '.xu .pips i.on{background:#74d162}',
    '.xu .pips i.nxt{background:#ffc933}',
    '.xu .side{display:flex;flex-direction:column;align-items:flex-end;gap:7px}',
    '.xu .needs{display:flex;gap:4px}',
    '.xu .needs i{display:flex;align-items:center;justify-content:center;width:32px;height:32px;border-radius:7px;border:1px solid #74d16266;background:#0f0c0a}',
    '.xu .needs i.lack{border-color:#ff6b57}',
    '.xu .needs img{width:26px;height:26px;object-fit:contain}',
    '.xu-det{display:flex;flex-direction:column;min-height:0;padding:14px 4px 14px 16px;background:#2c251e;border-left:1px solid #ffffff1c}',
    '.xu-det .body{flex:1;min-height:0;overflow:auto;padding-right:10px}',
    '.xu-det h2{margin:0;font-size:20px}',
    '.xu-det .lv{color:#ffc933;font-size:13px;font-weight:700}',
    '.xu-det p{margin:6px 0 0;color:#d9cfc0}',
    '.xu-det h3{margin:16px 0 7px;font-size:14px;font-weight:700}',
    '.xu .chg{display:grid;grid-template-columns:minmax(0,1fr) auto;gap:6px 14px;padding:10px 12px;border-radius:8px;background:#1b1612}',
    '.xu .chg em{font-style:normal;color:#a9a196}',
    '.xu .chg b{text-align:right}',
    '.xu .chg b u{text-decoration:none;color:#74d162}',
    '.xu .chg b u.worse{color:#ffb02e}',
    '.xu .mats{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:7px}',
    '.xu .mat{display:flex;align-items:center;gap:9px;min-width:0;padding:5px 8px 5px 5px;border-radius:8px;background:#1b1612}',
    '.xu .mat img{width:44px;height:44px;object-fit:contain;flex:none}',
    '.xu .mat div{min-width:0}',
    '.xu .mat span{display:block;font-size:13px;line-height:1.25;color:#d9cfc0}',
    '.xu .mat b{color:#74d162}',
    '.xu .mat.lack b{color:#ff8a78}',
    '.xu .lock{display:flex;gap:9px;align-items:center;margin-bottom:6px;padding:8px 12px;border-radius:8px;background:#1b1612;color:#ff8a78}',
    '.xu .lock.ok{color:#74d162}',
    '.xu .lock svg{width:17px;height:17px;flex:none}',
    '.xu-foot{flex:none;padding:12px 12px 0 0}',
    '.xu .gbtn{width:100%;height:44px;border-radius:9px;text-align:center;font-size:16px;font-weight:700;background:#ffc933;color:#17130f}',
    '.xu .gbtn:hover{background:#ffd75e}',
    '.xu .gbtn:disabled{background:#40372d;color:#d9cfc0;opacity:1;cursor:default}',
    '.xu .xu-make{width:100%;min-height:40px;margin-top:8px;padding:6px 10px;border:2px solid #ffc933;border-radius:9px;text-align:center;font-weight:700;background:transparent;color:#ffc933}',
    '.xu .xu-make:hover{background:#51442f}',
    '.xu .xu-make:disabled{border-color:#74d16288;background:transparent;color:#74d162;opacity:1;cursor:default}',
    '.xu-foot small{display:block;margin-top:7px;text-align:center;color:#a9a196;font-size:12px}',
    '@media (prefers-reduced-motion:reduce){.xu-pic.pv canvas.next{animation:none;opacity:1}.xu-pic.done .lit{animation:none}}',
  ].join('\n');

  var backdrop = null;
  var root = null;
  var data = null;
  // The id of the track the player has picked.
  var picked = null;
  // Set from the click on Upgrade until the game answers, so a second click can't buy the step after it.
  var waiting = 0;
  // The track and step in the right column.
  var shownStep = '';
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
    backdrop.className = 'ex-mask';
    root = document.createElement('div');
    root.className = 'ex-ui ex-win xu';
    root.innerHTML = '<div class="ex-head xu-top"></div><div class="xu-main"><section class="xu-pic"><div class="stage"><canvas class="now"></canvas><canvas class="next"></canvas><div class="lit"></div><div class="tag"></div></div><div class="xu-stats"></div></section><section class="xu-list ex-scroll"></section><section class="xu-det"></section></div>';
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

    write('.xu-top', '<span class="ex-title">' + esc(data.title) + '</span><span class="ex-sub">' + esc(data.sub) + '</span><span class="ex-gap"></span><div class="xu-prog"><span>' + esc(fill(words.progress, done, all)) + '</span><div class="ex-bar"><i style="transform:scaleX(' + done / all + ')"></i></div></div><button class="ex-x xu-x" aria-label="' + esc(words.close) + '">X</button>');
    write('.xu-stats', data.stats.map(function (stat) { return statHtml(stat, step); }).join(''));
    write('.xu-list', data.tracks.map(function (one) { return trackHtml(one, one === track); }).join(''));
    writeDetail(track, step);
    part('.xu-pic').classList.toggle('pv', !!(step && data.picture));
    part('.tag').textContent = step ? fill(words.preview, step.name) : data.yours;
    drawPictures(step);
  }

  // Keeps the player's place when the same step is drawn again, as after a click on Upgrade.
  function writeDetail(track, step) {
    var isSame = shownStep === track.id + ' ' + track.done;
    var top = isSame && step ? part('.xu-det .body').scrollTop : 0;

    shownStep = track.id + ' ' + track.done;
    write('.xu-det', step ? stepHtml(track, step) : finishedHtml(track));

    if (top) part('.xu-det .body').scrollTop = top;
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
    var isQueued = state === 'no' && step.queued;
    var label = isQueued ? words.queued : { mx: words.max, lk: words.locked, no: words.lack, go: words.ready }[state];
    var color = { mx: '', lk: ' bad', no: ' warn', go: ' good' }[state];
    var pips = '';

    for (var i = 0; i < track.steps; i++) pips += '<i class="' + (i < track.done ? 'on' : i === track.done ? 'nxt' : '') + '"></i>';

    return '<button class="trk' + (isPicked ? ' sel' : '') + '" data-t="' + esc(track.id) + '"><span class="ic">' + track.icon + '</span><span><span class="nm">' + esc(track.name) + '</span><span class="nx">' + esc(step ? fill(words.next, step.name) : words.maxed) + '</span><span class="pips">' + pips + '</span></span><span class="side"><span class="ex-pill' + color + '">' + esc(label) + '</span>' + needsHtml(step) + '</span></button>';
  }

  // The next step's materials as small pictures, red for the ones the player is short of.
  function needsHtml(step) {
    if (!step || !step.cost.length) return '';

    return '<span class="needs">' + step.cost.map(function (cost) {
      return '<i' + (cost.have < cost.need ? ' class="lack"' : '') + '><img src="' + esc(cost.icon) + '" alt=""></i>';
    }).join('') + '</span>';
  }

  function finishedHtml(track) {
    return '<div class="body ex-scroll"><span class="lv">' + esc(track.name) + '</span><h2>' + esc(data.words.maxed) + '</h2><p>' + esc(track.last) + '</p></div>';
  }

  function stepHtml(track, step) {
    var words = data.words;
    var state = stateOf(step);
    var changed = data.stats.filter(function (stat) { return step.stats[stat.id]; });
    var html = '<div class="body ex-scroll"><span class="lv">' + esc(track.name) + ' ' + esc(fill(words.step, track.done + 1, track.steps)) + '</span><h2>' + esc(step.name) + '</h2><p>' + esc(step.text) + '</p>';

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

    return html + '</div><div class="xu-foot"><button class="gbtn"' + (state !== 'go' || waiting ? ' disabled' : '') + '>' + esc(label) + '</button>' + makeHtml(step) + '<small>' + esc(words.paid) + '</small></div>';
  }

  // The button that has a crafting mod make what the step is short of, and the materials it can't make.
  function makeHtml(step) {
    var words = data.words;
    var lacking = step.cost.filter(function (cost) { return cost.have < cost.need; });
    var others = lacking.filter(function (cost) { return !cost.make; });

    if (others.length === lacking.length) return '';

    var note = others.length ? '<small>' + esc(fill(words.notMade, others.map(function (cost) { return cost.name; }).join(words.listComma))) + '</small>' : '';

    return '<button class="xu-make"' + (step.queued || waiting ? ' disabled' : '') + '>' + esc(step.queued ? words.making : words.make) + '</button>' + note;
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
    if (!step) return;

    var next = part('canvas.next');
    var shown = JSON.stringify(step.show);

    if (next.__step !== shown) replay(next);

    next.__step = shown;
    picture.draw(next, step.show);
  }

  // Another step's preview fades in and out from the start, as the first one did.
  function replay(canvas) {
    if (!canvas.getAnimations) return;

    canvas.getAnimations().forEach(function (animation) {
      animation.cancel();
      animation.play();
    });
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
    } else if (event.target.closest('.xu-make')) {
      make();
    }
  }

  function buy() {
    var track = pickedTrack();

    if (!waiting && stateOf(track.next) === 'go') ask('buy', track);
  }

  function make() {
    var track = pickedTrack();

    if (!waiting && track.next && !track.next.queued) ask('make', track);
  }

  // Both buttons stay off until the game answers.
  function ask(verb, track) {
    waiting = setTimeout(function () { waiting = 0; if (root) render(); }, ANSWER_MS);
    render();
    post(verb + '|' + track.id + '|' + track.done);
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
    shownStep = '';
  }

  function part(selector) { return root.querySelector(selector); }

  // Leaves a part alone when what it shows hasn't changed.
  function write(selector, html) {
    var box = part(selector);

    if (box.__written === html) return;

    box.__written = html;
    box.innerHTML = html;
  }

  function fill(text) {
    var values = arguments;

    return text.replace(/\{(\d)\}/g, function (all, at) { return values[+at + 1]; });
  }

  function esc(text) {
    return String(text).replace(/[&<>"]/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]; });
  }

  function addStyle() {
    window.ExiledLook.dress(document);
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
