// window.ExiledLook: the look the mods' windows share, and the small helpers they draw with. The classes and what each
// one is for are in the README under "The shared look". It travels with a mod's own page script (WebPage.Look), so it is
// there when that script runs, and a second copy from another mod does nothing.
//   ExiledLook.dress(doc)                 puts the styles in a document (Root.html or a page's); again is free
//   ExiledLook.el(doc, 'div', 'ex-row', text)   an element with a class and text
//   ExiledLook.text(node, value), cls(node, value), show(node, isShown), bar(node, part), off(node, isOff)
//                                         write only when the value is new, so a refresh that changes nothing costs nothing
//   ExiledLook.list(parent, items, key, make, update)   one node per item, kept by key: new ones are made, gone ones
//                                         removed, moved ones moved, and update(node, item, i) runs on each
//   ExiledLook.grow(scroller, onMore)     calls onMore each time the end of a long list comes near
// Flat colours only. In the game the page draws slowly, so no shadows, filters, gradients or transitions here.
(function () {
  'use strict';
  if (window.ExiledLook) return;

  var STYLE_ID = 'exiled-look';
  var FONT = '"Noto Sans SC","Microsoft YaHei","PingFang SC",sans-serif';

  var CSS = [
    // ----- The window -----
    '.ex-mask{position:fixed;inset:0;display:flex;align-items:center;justify-content:center;background:#0000008c}',
    '.ex-ui{color:#f4efe6;font:13px/1.35 ' + FONT + ';user-select:none}',
    '.ex-ui *{box-sizing:border-box}',
    '.ex-win{display:flex;flex-direction:column;overflow:hidden;background:#17130f;border:1px solid #ffffff1c;border-radius:14px}',
    '.ex-head{display:flex;align-items:center;gap:12px;flex:none;min-height:56px;padding:8px 10px 8px 14px;border-bottom:1px solid #ffffff1c;background:#211b16}',
    '.ex-logo{display:flex;align-items:center;justify-content:center;width:38px;height:38px;flex:none;border-radius:10px;background:#0f0c0a;color:#ffc933}',
    '.ex-logo svg{width:24px;height:24px}',
    '.ex-logo img{width:32px;height:32px;object-fit:contain}',
    '.ex-title{font-size:17px;font-weight:700;line-height:1.2;white-space:nowrap}',
    '.ex-sub{color:#a9a196;font-size:12px;line-height:1.3}',
    '.ex-gap{flex:1;min-width:0}',
    '.ex-x{width:32px;height:32px;flex:none;padding:0;border:0;border-radius:8px;background:transparent;color:#a9a196;font:inherit;font-size:18px;line-height:1;cursor:pointer}',
    '.ex-x:hover{background:#40372d;color:#ff6b57}',
    '.ex-cols{display:flex;flex:1;min-height:0}',
    '.ex-side{display:flex;flex-direction:column;flex:none;gap:8px;min-height:0;padding:10px 4px 10px 12px;background:#1b2024;border-right:1px solid #ffffff1c}',
    '.ex-main{display:flex;flex-direction:column;flex:1;gap:8px;min-width:0;min-height:0;padding:10px 4px 0 12px}',
    '.ex-det{display:flex;flex-direction:column;flex:none;min-height:0;background:#2c251e;border-left:1px solid #ffffff1c}',
    '.ex-foot{display:flex;align-items:center;gap:12px;flex:none;min-height:34px;padding:5px 14px;border-top:1px solid #ffffff1c;background:#14100d;color:#a9a196;font-size:12px}',
    '.ex-say{flex:1;min-width:0;color:#ffc933;font-size:13px}',
    '.ex-say.bad{color:#ff8a78}',
    // ----- Figures along the top -----
    '.ex-figs{display:flex;gap:8px}',
    '.ex-fig{display:flex;align-items:center;gap:7px;height:36px;padding:0 12px;border-radius:9px;background:#17130f;color:#a9a196;font-size:12px;white-space:nowrap}',
    '.ex-fig b{color:#f4efe6;font-size:15px}',
    '.ex-fig img{width:22px;height:22px;object-fit:contain}',
    // ----- Choosing what to see -----
    '.ex-cats,.ex-chips{display:flex;flex:none;gap:4px;padding-right:8px}',
    '.ex-chips{flex-wrap:wrap;gap:6px}',
    '.ex-cat{flex:1 1 auto;min-width:min-content;height:52px;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:2px;padding:0 6px;border:0;border-bottom:2px solid #ffc933;border-radius:8px;background:#2c251e;color:#d9cfc0;font:inherit;font-size:11px;cursor:pointer}',
    '.ex-cat img{width:20px;height:20px;object-fit:contain}',
    '.ex-cat:hover,.ex-chip:hover{background:#40372d}',
    '.ex-cat.on{background:#51442f;color:#fff}',
    '.ex-chip{height:30px;padding:0 12px;border:0;border-radius:15px;background:#2c251e;color:#d9cfc0;font:inherit;white-space:nowrap;cursor:pointer}',
    '.ex-chip b{margin-left:6px;color:#a9a196}',
    '.ex-chip.warn b{color:#ff8a78}',
    '.ex-chip.on,.ex-chip.on b{background:#ffc933;color:#17110a}',
    '.ex-find{display:flex;align-items:center;flex:none;gap:6px;height:32px;margin-right:8px;padding:0 6px;border:1px solid #ffffff1c;border-radius:8px;background:#0e0b09}',
    '.ex-find input{flex:1;min-width:0;padding:0 4px;border:0;outline:none;background:transparent;color:#f4efe6;font:inherit}',
    '.ex-tabs{display:flex;flex:none;background:#17130f}',
    '.ex-tab{flex:1;height:36px;padding:0 8px;border:0;border-bottom:2px solid transparent;background:transparent;color:#a9a196;font:inherit;font-weight:700;white-space:nowrap;cursor:pointer}',
    '.ex-tab:hover{color:#f4efe6}',
    '.ex-tab.on{border-color:#ffc933;background:#2c251e;color:#f4efe6}',
    '.ex-tab b{margin-left:6px;padding:0 6px;border-radius:8px;background:#40372d;color:#f4efe6;font-size:11px}',
    '.ex-tab b.bad{background:#ff6b57;color:#17110a}',
    '.ex-tab b:empty{display:none}',
    // ----- Lists, cards and rows -----
    '.ex-scroll{flex:1;min-height:0;overflow-y:auto;padding-right:4px;contain:content}',
    '.ex-scroll::-webkit-scrollbar{width:6px;height:5px}',
    '.ex-scroll::-webkit-scrollbar-thumb{background:#5a4d3e;border-radius:3px}',
    '.ex-more{height:1px;flex:none}',
    '.ex-h{display:flex;align-items:center;gap:8px;font-size:14px;font-weight:700}',
    '.ex-h img{width:20px;height:20px;object-fit:contain}',
    '.ex-h em,.ex-soft{color:#a9a196;font-size:12px;font-style:normal;font-weight:400}',
    '.ex-grp{margin-bottom:8px;padding:8px 10px 10px;border-left:4px solid #c9a46a;border-radius:10px;background:#211b16}',
    '.ex-card{padding:10px;border:2px solid transparent;border-radius:10px;background:#211b16;contain:content}',
    '.ex-card.act{cursor:pointer}',
    '.ex-card.act:hover{background:#2c251e}',
    '.ex-card.on{border-color:#ffc933;background:#2c251e}',
    '.ex-row{display:flex;align-items:center;gap:8px;min-height:40px;padding:4px 8px;border-radius:8px;background:#1b1612}',
    '.ex-row.act{cursor:pointer}',
    '.ex-row.act:hover{background:#352d25}',
    '.ex-row>img{width:32px;height:32px;flex:none;object-fit:contain}',
    '.ex-two{flex:1;min-width:0}',
    '.ex-two>*{display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}',
    '.ex-two small{color:#a9a196;font-size:12px}',
    '.ex-line{display:flex;align-items:center;gap:8px;min-height:24px}',
    '.ex-line>span{flex:1;min-width:0;color:#d9cfc0}',
    '.ex-line>img{width:22px;height:22px;flex:none;object-fit:contain}',
    '.ex-note{margin:auto;padding:24px 16px;color:#a9a196;text-align:center}',
    // ----- Item tiles -----
    '.ex-tiles{display:flex;flex-wrap:wrap;gap:6px}',
    '.ex-ic{position:relative;width:54px;height:54px;flex:none;border:2px solid #5a5650;border-radius:10px;background:#0f0c0a;contain:strict}',
    '.ex-ic.act{cursor:pointer}',
    '.ex-ic.act:hover{background:#352d25}',
    '.ex-ic img{position:absolute;left:5px;top:5px;width:40px;height:40px;object-fit:contain}',
    '.ex-ic.good{border-color:#4f8e43}',
    '.ex-ic.warn{border-color:#a87420}',
    '.ex-ic.bad{border-color:#8f4337}',
    '.ex-ic.on{border-color:#fff;background:#51442f}',
    '.ex-ic.none{border-style:dashed;border-color:#40372d;background:transparent}',
    '.ex-ic em{position:absolute;right:1px;bottom:1px;max-width:48px;padding:0 3px;border-radius:5px;background:#14161a;color:#fff;font-size:11px;font-style:normal;font-weight:700;line-height:14px;white-space:nowrap;overflow:hidden}',
    '.ex-ic em:empty{display:none}',
    '.ex-ic.bad em{color:#ff8a78}',
    '.ex-ic.warn em{color:#ffb02e}',
    '.ex-ic.sm{width:42px;height:42px;border-radius:8px}',
    '.ex-ic.sm img{left:4px;top:2px;width:30px;height:30px}',
    '.ex-ic.sm em{right:0;bottom:0;padding:0 2px;font-size:10px;line-height:12px}',
    // ----- Details -----
    '.ex-dtop{display:flex;align-items:flex-start;gap:12px}',
    '.ex-plate{position:relative;width:76px;height:76px;flex:none;border-radius:14px;background:#0f0c0a}',
    '.ex-plate img{position:absolute;left:8px;top:8px;width:60px;height:60px;object-fit:contain}',
    '.ex-name{font-size:16px;font-weight:700;line-height:1.2}',
    '.ex-pill{display:inline-block;padding:2px 10px;border-radius:10px;background:#7f858d;color:#17110a;font-size:12px;font-weight:700;line-height:16px;white-space:nowrap}',
    '.ex-pill.good{background:#74d162}',
    '.ex-pill.warn{background:#ffb02e}',
    '.ex-pill.bad{background:#ff6b57}',
    '.ex-good{color:#74d162!important}',
    '.ex-warn{color:#ffb02e!important}',
    '.ex-bad{color:#ff8a78!important}',
    '.ex-bar{height:4px;overflow:hidden;border-radius:2px;background:#0f0c0a}',
    '.ex-bar i{display:block;height:100%;background:#74d162;transform:scaleX(0);transform-origin:left}',
    '.ex-bar.warn i{background:#ffb02e}',
    '.ex-bar.bad i{background:#ff6b57}',
    // ----- Buttons and inputs -----
    '.ex-btn{min-width:28px;height:28px;flex:none;padding:0 10px;border:0;border-radius:8px;background:#40372d;color:#f4efe6;font:inherit;font-weight:700;white-space:nowrap;cursor:pointer}',
    '.ex-btn:hover{background:#5a4d3e}',
    '.ex-btn.on{background:#ffc933;color:#17110a}',
    '.ex-btn.danger{color:#ff8a78}',
    '.ex-go{height:38px;padding:0 16px;border:0;border-radius:9px;background:#ffc933;color:#17110a;font:inherit;font-size:14px;font-weight:700;white-space:nowrap;cursor:pointer}',
    '.ex-go:hover{background:#ffd968}',
    '.ex-go.alt{background:#40372d;color:#f4efe6}',
    '.ex-go.alt:hover{background:#5a4d3e}',
    '.ex-ui button:disabled{opacity:.4;cursor:default}',
    '.ex-step{display:flex;align-items:center;gap:6px}',
    '.ex-step b{min-width:34px;text-align:center}',
    '.ex-in{height:30px;min-width:0;padding:0 8px;border:1px solid #ffffff1c;border-radius:8px;outline:none;background:#0e0b09;color:#f4efe6;font:inherit}',
    '.ex-in:focus,.ex-find:focus-within{border-color:#ffc933}',
    '.ex-sw{position:relative;width:38px;height:22px;flex:none;padding:0;border:0;border-radius:11px;background:#40372d;cursor:pointer}',
    '.ex-sw::after{content:"";position:absolute;left:3px;top:3px;width:16px;height:16px;border-radius:8px;background:#a9a196}',
    '.ex-sw.on{background:#ffc933}',
    '.ex-sw.on::after{left:19px;background:#17110a}'
  ].join('\n');

  function dress(doc) {
    if (!doc || !doc.head || doc.__exiledLook) return;

    var style = doc.createElement('style');

    style.id = STYLE_ID;
    style.textContent = CSS;
    doc.head.appendChild(style);
    doc.__exiledLook = true;
  }

  function el(doc, tag, className, text) {
    var node = doc.createElement(tag);

    if (className) node.className = className;
    if (text != null) node.textContent = text;

    return node;
  }

  // What was last written is kept on the node, so nothing is read back from the page.
  function put(node, name, value, write) {
    var kept = node.__exKept || (node.__exKept = {});

    if (kept[name] === value) return;

    kept[name] = value;
    write(value);
  }

  function text(node, value) {
    put(node, 'text', value == null ? '' : String(value), function (v) { node.textContent = v; });
  }

  function cls(node, value) {
    put(node, 'cls', value, function (v) { node.className = v; });
  }

  function show(node, isShown) {
    put(node, 'show', !!isShown, function (v) { node.style.display = v ? '' : 'none'; });
  }

  function off(node, isOff) {
    put(node, 'off', !!isOff, function (v) { node.disabled = v; });
  }

  function attr(node, name, value) {
    put(node, '@' + name, value == null ? null : String(value), function (v) {
      if (v === null) node.removeAttribute(name);
      else node.setAttribute(name, v);
    });
  }

  // A picture; one without a source is hidden, so it leaves no broken image behind.
  function img(node, src) {
    put(node, 'src', src || '', function (v) {
      if (v) node.src = v;

      node.style.display = v ? '' : 'none';
    });
  }

  // node is an ex-bar with its <i> in it. part goes from 0 to 1.
  function bar(node, part) {
    var clean = Math.round(Math.max(0, Math.min(1, Number(part) || 0)) * 100) / 100;

    put(node, 'bar', clean, function (v) { node.firstChild.style.transform = 'scaleX(' + v + ')'; });
  }

  function list(parent, items, key, make, update) {
    var old = parent.__exNodes || {};
    var now = {};
    var order = [];

    items.forEach(function (item, i) {
      var id = '$' + key(item, i);

      // Two items with one key would share a node, so the second gets a key of its own.
      while (now[id]) id += "'";

      now[id] = old[id] || make(item, i);
      order.push(now[id]);
      update(now[id], item, i);
    });

    Object.keys(old).forEach(function (id) { if (!now[id]) parent.removeChild(old[id]); });

    var last = parent.__exOrder || [];
    var isSame = last.length === order.length && last.every(function (node, i) { return node === order[i]; });

    if (!isSame) {
      // From the end, so a node only moves when the one after it is not already there.
      var before = parent.__exEnd || null;

      for (var i = order.length - 1; i >= 0; i--) {
        if (order[i].parentNode !== parent || order[i].nextSibling !== before) parent.insertBefore(order[i], before);

        before = order[i];
      }
    }

    parent.__exNodes = now;
    parent.__exOrder = order;
  }

  // Puts a marker after the items list() keeps in the scroller and calls onMore when it comes near.
  function grow(scroller, onMore) {
    var mark = el(scroller.ownerDocument || document, 'div', 'ex-more');

    scroller.appendChild(mark);
    scroller.__exEnd = mark;

    if (typeof IntersectionObserver === 'undefined') return { again: function () {}, stop: function () {} };

    var watch = new IntersectionObserver(function (seen) {
      if (seen.some(function (entry) { return entry.isIntersecting; })) onMore();
    }, { root: scroller, rootMargin: '400px' });

    watch.observe(mark);

    return {
      // The marker still in view after a round of new items gives no new event, so watch it afresh.
      again: function () { watch.unobserve(mark); watch.observe(mark); },
      stop: function () { watch.disconnect(); }
    };
  }

  window.ExiledLook = { version: 1, dress: dress, el: el, text: text, cls: cls, show: show, off: off, attr: attr, img: img, bar: bar, list: list, grow: grow };
})();
