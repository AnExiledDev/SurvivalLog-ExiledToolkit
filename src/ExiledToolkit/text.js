// window.ExiledText: how a mod's page shows its words in the game's language. The mod sends the words with
// PageWords (an object from each English line to the line to show); the page keeps only the English.
//   ExiledText.tr(words, "Saved {0}", name)        the line, with {0}, {1}, ... filled in
//   ExiledText.count(words, "{0} save", "{0} saves", n)   the line for a count, with the count as {0} (4,433)
//   ExiledText.countNamed(words, "saves", n)       the same for a page that reads its words by name
//   ExiledText.countNamedLine(words, "saves", n)   the line for that count with {0} still in it, for a page that
//                                                  styles the number itself (countLine takes the two English lines)
// A line the words lack shows in English, so a page works before its words arrive.
(function () {
  'use strict';
  var has = Object.prototype.hasOwnProperty;

  function fill(text, args) {
    return String(text).replace(/\{(\d+)\}/g, function (slot, i) { return i < args.length ? String(args[i]) : slot; });
  }

  // A whole count gets a comma between thousands, the same as Counted.Say in C#.
  function grouped(n) {
    return typeof n === 'number' && Math.floor(n) === n ? String(n).replace(/\B(?=(\d{3})+(?!\d))/g, ',') : String(n);
  }

  function line(words, en) {
    return words && has.call(words, en) ? words[en] : en;
  }

  // The same rules as Translation.CountForm in C#, so a page and the mod pick the same form. Not every web view the
  // game uses has Intl.PluralRules.
  function countForm(code, count) {
    var n = Math.abs(Math.floor(count)), ones = n % 10, tens = n % 100;
    var language = String(code || 'en').split(/[-_]/)[0].toLowerCase();
    var isFew = ones >= 2 && ones <= 4 && (tens < 12 || tens > 14);

    switch (language) {
      case 'ja': case 'ko': case 'zh': case 'vi': case 'th': case 'id': case 'ms': case 'lo': case 'my': case 'km':
        return 'other';
      case 'ru': case 'uk': case 'be':
        return ones === 1 && tens !== 11 ? 'one' : isFew ? 'few' : 'many';
      case 'pl':
        return n === 1 ? 'one' : isFew ? 'few' : 'many';
      case 'cs': case 'sk':
        return n === 1 ? 'one' : n >= 2 && n <= 4 ? 'few' : 'other';
      case 'fr': case 'pt': case 'hi':
        return n <= 1 ? 'one' : 'other';
      default:
        return n === 1 ? 'one' : 'other';
    }
  }

  function countLine(words, one, many, n) {
    var forms = words && words.$counts && has.call(words.$counts, many) ? words.$counts[many] : null;
    var text = forms ? forms[countForm(words.$code, n)] || forms.other : null;

    return text || line(words, n === 1 ? one : many);
  }

  function count(words, one, many, n) {
    return fill(countLine(words, one, many, n), [grouped(n)].concat(Array.prototype.slice.call(arguments, 4)));
  }

  window.ExiledText = {
    tr: function (words, en) {
      return fill(line(words, en), Array.prototype.slice.call(arguments, 2));
    },
    count: count,
    countLine: countLine,
    // PageWords sends a named count's one form as "name.one" and its many form as "name".
    countNamed: function (words, name) {
      return count.apply(null, [words, name + '.one', name].concat(Array.prototype.slice.call(arguments, 2)));
    },
    countNamedLine: function (words, name, n) {
      return countLine(words, name + '.one', name, n);
    },
    // A whole number with a comma between thousands, as the count functions show it.
    number: grouped,
  };
})();
