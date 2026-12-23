// Just enough of the root document for upgrades.js to run in Jint. The screen writes its parts as HTML text, so a part
// is found by the selector the script uses and the tests read the text it was given. Pictures are one pixel, set in
// pixelsOf by address. Test code only; nothing here ships.
var window = this;
var posted = [];
var timers = [];
var pixelsOf = {};
var sized = [];

var resized = [];

window.innerWidth = 1600;
window.innerHeight = 940;
window.addEventListener = function (type, callback) { if (type === 'resize') resized.push(callback); };
window.vuplex = { postMessage: function (message) { posted.push(message); } };
window.ExiledUi = { size: function (element, options) { sized.push(options); } };

function setTimeout(callback) {
  timers.push(callback);

  return timers.length;
}

function clearTimeout(id) {
  timers[id - 1] = null;
}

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
  this.children = [];
  this.parent = null;
  this.parts = {};
  this.listeners = [];
  this.painted = null;
  this.paints = 0;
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

Element.prototype.addEventListener = function (type, callback) { this.listeners.push(callback); };
Element.prototype.querySelector = function (selector) { return this.parts[selector] = this.parts[selector] || new Element(selector); };

Element.prototype.appendChild = function (child) {
  child.parent = this;
  this.children.push(child);

  return child;
};

Element.prototype.remove = function () {
  var gone = this;

  if (this.parent) this.parent.children = this.parent.children.filter(function (child) { return child !== gone; });
  this.parent = null;
};

Element.prototype.getContext = function () {
  var canvas = this;

  return {
    drawImage: function (image) { canvas.painted = pixelsOf[image.address]; },
    getImageData: function () { return { data: canvas.painted }; },
    createImageData: function (w, h) { return { data: new Array(w * h * 4).fill(0) }; },
    putImageData: function (image) { canvas.painted = image.data.map(Math.round); canvas.paints++; }
  };
};

function Image() {}

Object.defineProperty(Image.prototype, 'src', {
  set: function (address) {
    this.address = address;
    if (pixelsOf[address]) this.onload();
    else this.onerror();
  }
});

var document = {
  head: new Element('head'),
  body: new Element('body'),
  createElement: function (tag) { return new Element(tag); },
  getElementById: function (id) { return document.head.children.concat(document.body.children).filter(function (el) { return el.id === id; })[0] || null; }
};

function resizeTo(width, height) {
  window.innerWidth = width;
  window.innerHeight = height;
  resized.forEach(function (callback) { callback(); });
}

// The screen sits in the box that takes the UI size, and that box in the dark backdrop.
function screen() { return document.body.children[0] ? document.body.children[0].children[0].children[0] : null; }
function html(selector) { return screen().querySelector(selector).innerHTML; }
function canvas(name) { return screen().querySelector('canvas.' + name); }

// A click on whatever the selector finds. value is what a [data-t] row holds.
function click(selector, value) {
  var target = { closest: function (asked) { return asked === selector ? { getAttribute: function () { return value; } } : null; } };

  screen().listeners.forEach(function (callback) { callback({ target: target }); });
}
