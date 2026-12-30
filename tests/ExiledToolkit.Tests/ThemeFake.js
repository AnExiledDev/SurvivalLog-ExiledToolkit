// A root page with one frame, each with a head that holds style tags, and observers that run when flush() is called.
var window = this;
var watchers = [];

function MutationObserver(callback) { this.callback = callback; }
MutationObserver.prototype.observe = function (target) { this.target = target; watchers.push(this); };
MutationObserver.prototype.disconnect = function () { watchers.splice(watchers.indexOf(this), 1); };

function makeDoc() {
  var doc = { frames: [], listeners: {} };
  var head = doc.head = {
    childNodes: [],
    insertBefore: function (node, before) {
      var old = this.childNodes.indexOf(node);
      if (old >= 0) this.childNodes.splice(old, 1);
      var at = before ? this.childNodes.indexOf(before) : this.childNodes.length;
      this.childNodes.splice(at, 0, node);
      node.parentNode = this;
      node.isConnected = true;
      tell(this, [node], []);
    },
    removeChild: function (node) {
      this.childNodes.splice(this.childNodes.indexOf(node), 1);
      node.parentNode = null;
      node.isConnected = false;
      tell(this, [], [node]);
    }
  };
  doc.documentElement = {};
  doc.defaultView = { MutationObserver: MutationObserver };
  doc.addEventListener = function (type, handler) { this.listeners[type] = handler; };
  doc.createElement = function (tag) { return makeStyle(doc, '', ''); };
  doc.getElementsByTagName = function (tag) { return tag === 'iframe' ? doc.frames : head.childNodes.slice(); };
  return doc;
}

function makeStyle(doc, id, text) {
  return {
    tagName: 'STYLE', id: id, textContent: text, disabled: false, ownerDocument: doc, parentNode: null, attrs: {},
    setAttribute: function (name, value) { this.attrs[name] = value; },
    get nextSibling() { return this.parentNode.childNodes[this.parentNode.childNodes.indexOf(this) + 1] || null; },
    get previousSibling() { return this.parentNode.childNodes[this.parentNode.childNodes.indexOf(this) - 1] || null; }
  };
}

function tell(target, added, removed) {
  watchers.slice().forEach(function (w) {
    if (w.target === target) (w.queue = w.queue || []).push({ target: target, addedNodes: added, removedNodes: removed });
  });
}

function flush() {
  for (var turn = 0; turn < 10; turn++) {
    var due = watchers.filter(function (w) { return w.queue && w.queue.length; });
    if (!due.length) return turn;
    due.forEach(function (w) { var q = w.queue; w.queue = []; w.callback(q); });
  }
  return -1;
}

var document = makeDoc();
var page = makeDoc();
document.frames.push({ tagName: 'IFRAME', contentDocument: page });

function add(doc, id, text) {
  var style = makeStyle(doc, id, text);
  doc.head.insertBefore(style, null);
  return style;
}

// The text the page is drawn with: every style tag that is not turned off.
function shown(doc) {
  return doc.head.childNodes.filter(function (s) { return !s.disabled; }).map(function (s) { return s.textContent; }).join('\n');
}
