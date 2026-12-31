// Just enough of the root document for colors.js to run in Jint. The picker writes its parts as HTML text, so a part is
// found by the selector the script uses, and a click says which data attribute it landed on. Test code only.
var window = this;
var posted = [];
var timers = [];
var onWindow = {};

window.addEventListener = function (type, callback) { onWindow[type] = callback; };
window.vuplex = { postMessage: function (message) { posted.push(message); } };
window.ExiledUi = { size: function () {} };

function setTimeout(callback) { return timers.push(callback); }
function clearTimeout(id) { timers[id - 1] = null; }

function fireTimers() {
  var due = timers;

  timers = due.map(function () { return null; });
  due.forEach(function (callback) { if (callback) callback(); });
}

function Element(tag) {
  this.tag = tag;
  this.id = '';
  this.className = '';
  this.style = {};
  this.innerHTML = '';
  this.textContent = '';
  this.value = '';
  this.children = [];
  this.parent = null;
  this.parts = {};
  this.on = {};
}

Object.defineProperty(Element.prototype, 'classList', {
  get: function () {
    var el = this;
    var without = function (name) { return el.className.split(' ').filter(function (c) { return c && c !== name; }); };

    return {
      add: function (name) { el.className = without(name).concat([name]).join(' '); },
      remove: function (name) { el.className = without(name).join(' '); },
      toggle: function (name, isOn) { el.className = without(name).concat(isOn ? [name] : []).join(' '); }
    };
  }
});

Element.prototype.addEventListener = function (type, callback) { this.on[type] = callback; };
Element.prototype.querySelector = function (selector) { return this.parts[selector] = this.parts[selector] || new Element(selector); };
Element.prototype.getBoundingClientRect = function () { return { left: 100, top: 200, width: 200, height: 100 }; };
Element.prototype.blur = function () { document.activeElement = null; if (this.on.blur) this.on.blur(); };
Element.prototype.focus = function () { document.activeElement = this; if (this.on.focus) this.on.focus(); };

Element.prototype.appendChild = function (child) {
  child.parent = this;
  this.children.push(child);

  return child;
};

Element.prototype.remove = function () {
  var gone = this;

  if (this.parent) this.parent.children = this.parent.children.filter(function (child) { return child !== gone; });
};

var document = {
  head: new Element('head'),
  body: new Element('body'),
  activeElement: null,
  createElement: function (tag) { return new Element(tag); },
  getElementById: function (id) { return document.head.children.concat(document.body.children).filter(function (el) { return el.id === id; })[0] || null; }
};

function panel() { return document.body.children[0] ? document.body.children[0].children[0] : null; }
function find(selector) { return panel().querySelector(selector); }

// A target inside the element with this data attribute.
function inside(name, value) {
  var el = new Element('hit');

  el.getAttribute = function () { return value; };

  return { closest: function (asked) { return asked === '[data-' + name + ']' ? el : null; } };
}

function click(name, value) { panel().on.click({ target: inside(name, value) }); }
function press(what, x, y) { panel().on.pointerdown({ target: inside('drag', what), clientX: x, clientY: y, preventDefault: function () {} }); }
function move(x, y) { onWindow.pointermove({ clientX: x, clientY: y }); }
function release() { onWindow.pointerup({}); }

function type(text) {
  find('.hex').focus();
  find('.hex').value = text;
  find('.hex').on.input();
}

function key(name) { find('.hex').on.keydown({ key: name, stopPropagation: function () {} }); }
