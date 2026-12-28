// Exiled's Toolkit: the editor New Loop Plus' Talents tab and More Rewards' Rewards tab share, run in the game's
// root web document. It is sent with each tab's own script, ahead of it. A tab calls ExiledEditor.make(T) once and
// gets its own copy of the effect list, the effect and icon pickers, the level and text editors and the helpers they
// use. T is the tab's side: its state (st), its styles, names and messages, and the parts each tab draws its own way.
// The tab fills T before anything is drawn, and sets T.levelsAddUp before it calls make, since a few effects are
// worded differently there. T.words holds the tab's words, which Exiled's Toolkit sends (WebPage.EditorTab).
// T.listView makes the list draw a page of rows at a time and rewrite only the rows that changed; a tab without it
// writes its whole list from T.rowsHtml each time.
// A newer copy of this script replaces an older one; an older one never replaces a newer one.
(function () {
  if (window.ExiledEditor && window.ExiledEditor.version >= 4) return;

  window.ExiledEditor = { version: 4, make };

  function make(T) {
      const MAX_LEVELS = 10;

      const MAX_GIVES = 10;

      const GAME_PREFIX = 'game:';

      const REWARD_ICONS = 'rewards';

      // The icon picker's groups are the folders the game keeps its images in; these are the ones worth a friendlier name.
      const ICON_GROUPS = {
        rewards: 'Rewards',
        Food: 'Food',
        Material: 'Materials',
        Consumable: 'Consumables',
        Furniture: 'Furniture',
        Electrical: 'Electrical',
        Structure: 'Structures',
        Vehicle: 'Vehicles',
        RobotModule: 'Robot modules',
        Literature: 'Books',
        Renovation: 'Renovation',
        Camp: 'Camp',
        icon: 'Other'
      };

      const TOAST_MS = 2600;

      const INT_FIELD = /^(IntValue\d|Buff(Satiety|Morale|Stamina|Health|Vitality)Max|ItemEndBuff0\d|BuffEndBuff0\d|PonitEnd|ExposureValue|BuffAction)$/;

      const STAT_MAX = /^Buff(Stamina|Satiety|Morale|Health|Vitality)Max$/;

      const NO_SCRIPT = ['', 'Buff_Empty'];

      const VARS = '--hl:#ffc933;--hl-glow:#0000;--tm:#ece6da;--td:#a9a196;--tmeta:#8b8276;--bl:#ffffff1c;--bd2:#ffffff12;';

      function scopedCss() {
        return T.CSS.map(line => {
          const scopes = T.SCOPES[line.charAt(0)];
          const brace = line.indexOf('{');
          const selectors = line.slice(2, brace).split(',').map(s => s.trim());
          const scoped = [];

          for (const scope of scopes) {
            for (const s of selectors) scoped.push(s.charAt(0) === '&' ? scope + s.slice(1) : scope + ' ' + s);
          }

          return scoped.join(',') + line.slice(brace);
        }).join('\n');
      }

      function injectStyle() {
        if (document.getElementById(T.STYLE_ID)) return;

        const style = document.createElement('style');

        style.id = T.STYLE_ID;
        style.textContent = scopedCss();
        document.head.appendChild(style);
      }

      const isObj = v => v !== null && typeof v === 'object' && !Array.isArray(v);

      const isArr = Array.isArray;

      const isNum = v => typeof v === 'number' && isFinite(v);

      const clone = v => v === undefined ? undefined : JSON.parse(JSON.stringify(v));

      const round2 = v => Math.round(v * 100) / 100;

      const fmt = v => String(round2(isNum(v) ? v : 0));

      const range = n => Array.from({ length: Math.max(0, n) }, (_, i) => i);

      // The words come from Exiled's Toolkit, keyed by their English. CHINESE has the Chinese of every line, for the
      // game's files and the Chinese screen. packWords() has a translation pack's words, which the Toolkit sends
      // again when the player picks another pack. They come first on screen, but a file never gets them, since the
      // game reads only English and Chinese. The tab's words (T.words) have the same two parts, zh and pack, and
      // come before the editor's.
      const CHINESE = window.__exiledEditorChinese || {};
      const NONE = {};
      const hasKey = (o, k) => Object.prototype.hasOwnProperty.call(o, k);
      const tabWords = () => T.words || NONE;
      const zhOf = en => {
        const tab = tabWords().zh || NONE;

        return hasKey(tab, en) ? tab[en] : hasKey(CHINESE, en) ? CHINESE[en] : en;
      };

      let packOfEditor = null, packOfTab = null, packBoth = NONE;

      function packWords() {
        const editor = window.__exiledEditorWords || NONE, tab = tabWords().pack || NONE;

        if (editor !== packOfEditor || tab !== packOfTab) {
          packOfEditor = editor;
          packOfTab = tab;
          packBoth = Object.assign({}, editor, tab);

          if (editor.$counts || tab.$counts) packBoth.$counts = Object.assign({}, editor.$counts, tab.$counts);
        }

        return packBoth;
      }

      const both = en => [en, zhOf(en)];

      // A line for the game's files, in English or Chinese. {0} is the first value after the line. A number is rounded,
      // and {0|hour} writes "1 hour" or "2 hours" in English.
      function say(zh, en, ...args) {
        return (zh ? zhOf(en) : en).replace(/\{(\d)(?:\|([^}]+))?\}/g, (slot, i, word) => {
          const a = args[+i];

          if (typeof a === 'string') return a;

          return word && !zh ? plural(a, word) : fmt(a);
        });
      }

      // Joins a list for a file with a line like "{0}, {1}", since Chinese joins a list with a different comma.
      const sayList = (zh, en, list) => list.length ? list.reduce((a, b) => say(zh, en, a, b)) : '';

      // On screen a pack's word comes first, then the Chinese or the English. An older tab still passes the Chinese.
      function L(en, zh) {
        const pack = packWords();

        if (hasKey(pack, en)) return pack[en];

        return T.st.lang === 'zh' ? (zh === undefined ? zhOf(en) : zh) : en;
      }

      let screenLang = null, screenPack = null, screenTab = null, screenMap = {};

      function screenWords() {
        const pack = packWords(), tab = tabWords().zh || NONE;

        if (screenLang !== T.st.lang || screenPack !== pack || screenTab !== tab) {
          screenLang = T.st.lang;
          screenPack = pack;
          screenTab = tab;
          screenMap = screenLang === 'zh' ? Object.assign({}, CHINESE, tab, pack) : pack;
        }

        return screenMap;
      }

      // A screen line with {0}, {1}, ... filled in, and one for a count, which shows n as {0} unless shown is given.
      const Lf = (en, ...args) => window.ExiledText.tr(screenWords(), en, ...args);
      const Ln = (one, many, n, shown) => window.ExiledText.tr(null, window.ExiledText.countLine(screenWords(), one, many, n), shown === undefined ? window.ExiledText.number(n) : shown);
      // A list on screen, "a, b, c" in English and "a、b、c" in Chinese, the same as JoinTexts.List in C#.
      const listOn = list => list.join(L(', '));

      const ESCAPES = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };

      const esc = s => String(s == null ? '' : s).replace(/[&<>"']/g, c => ESCAPES[c]);

      const isEmptyVal = v => v == null || v === 0 || v === '' || v === false || (isArr(v) && v.length === 0);

      const zeroOf = v => isArr(v) ? [] : typeof v === 'string' ? '' : typeof v === 'boolean' ? false : 0;

      const allKeys = (a, b) => Array.from(new Set(Object.keys(a).concat(Object.keys(b))));

      // The file and the game leave zeros, empty text and false out, so those all count as "not set".
      function sameVal(a, b) {
        if (isEmptyVal(a) && isEmptyVal(b)) return true;

        if (isNum(a) && isNum(b)) return Math.abs(a - b) < 1e-6;

        return JSON.stringify(a) === JSON.stringify(b);
      }

      function h(html) {
        const t = document.createElement('template');

        t.innerHTML = html.trim();

        return t.content.firstElementChild;
      }

      // Text in the file is "plain" or { en, zh }; inside the tab it is always { en, zh }, or null when there is none.
      function normText(v) {
        if (typeof v === 'string') return v ? { en: v, zh: v } : null;

        if (!isObj(v)) return null;

        const en = typeof v.en === 'string' ? v.en : '';
        const zh = typeof v.zh === 'string' ? v.zh : '';

        return en || zh ? { en, zh } : null;
      }

      const textIn = (t, lang) => t ? (t[lang] || t.en || t.zh || '') : '';

      const shown = (own, fallback, lang) => textIn(own, lang) || textIn(fallback, lang);

      const CATS = [
        ['prep', 'Before the disaster'],
        ['body', 'Body and needs'],
        ['morale', 'Morale'],
        ['items', 'Items and supplies'],
        ['skills', 'Skills'],
        ['speed', 'Speed'],
        ['explore', 'Exploring'],
        ['home', 'Home and power'],
        ['farm', 'Farming'],
        ['defense', 'Traps and defense'],
        ['money', 'Money and trade'],
        ['food', 'Food and cooking'],
        ['events', 'Wishes and events'],
        ['camps', 'Camps and aid'],
        ['status', 'Statuses'],
        ['loop', 'Loop'],
        ['raw', 'Other game scripts']
      ].map(c => ({ id: c[0], en: c[1], zh: zhOf(c[1]) }));

      // Item groups the game's airdrop rewards use, named after those rewards.
      const GROUP_TALENTS = { 201: 3066, 202: 3067, 203: 3068, 204: 3069, 205: 3070, 206: 3071, 207: 3072, 208: 3073, 228: 3074, 222: 3077, 223: 3078, 224: 3079, 227: 3080 };

      const SKILL_TALENTS = [['Production', 4020], ['Plant', 4021], ['Cooking', 4022], ['Trap', 4023], ['Explore', 4024], ['Defense', 4025]];

      const XP_SKILLS = [['Production', 'Production'], ['Cook', 'Cooking'], ['Plant', 'Plant'], ['Trap', 'Trap'], ['Explore', 'Explore'], ['Defense', 'Defense']];

      const WORK = [['Production', 'Crafting'], ['Cook', 'Cooking'], ['Interact', 'Searching and using things'], ['Chore', 'Chores']];

      const STATS = [['Stamina', 'Stamina'], ['Satiety', 'Satiety'], ['Morale', 'Morale'], ['Health', 'Health'], ['Vitality', 'Life']].map(s => ({ v: s[0], en: s[1], zh: zhOf(s[1]) }));

      const ROBOTS = [['HK', 'HK-1 sorting robot'], ['TB', 'GR-3 farming robot'], ['WX', 'FX-5 repair robot']];

      const robotScript = v => 'EndlessRobotGrant_' + v;

      // "an HK-1 sorting robot" but "a GR-3 farming robot": the article follows how the letter is said.
      function robotName(v, zh, withArticle) {
        const r = ROBOTS.find(x => x[0] === v) || [v, v];
        const name = zh ? zhOf(r[1]) : r[1];

        if (!withArticle || zh) return name;

        return (/^[AEFHILMNORSX]/.test(name) ? 'an ' : 'a ') + name;
      }

      // The game's food types, by the number in a food field's name (BuffSatietyFood4Add_Ratio is fish).
      const FOOD_TYPES = [[1, 'Staple food'], [2, 'Meat'], [3, 'Eggs and dairy'], [4, 'Fish'], [5, 'Vegetables'], [6, 'Fruit'],
        [7, 'Snacks'], [8, 'Seasoning'], [9, 'Soft drinks'], [10, 'Liquor'], [11, 'Mushrooms']].map(f => ({ v: f[0], en: f[1], zh: zhOf(f[1]) }));

      const FOOD_STATS = STATS.filter(s => s.v === 'Satiety' || s.v === 'Morale');

      const FOOD_FIELD = /^(EF_BuffMorale|BuffSatiety)Food(\d+)Add_Ratio$/;

      const foodField = (stat, food) => (stat === 'Morale' ? 'EF_BuffMoraleFood' : 'BuffSatietyFood') + food + 'Add_Ratio';

      const foodKeys = v => Object.keys(v).filter(k => FOOD_FIELD.test(k) && isNum(v[k]) && v[k] !== 0);

      const POTS = [['Small', 'Small Flowerpot'], ['Medium', 'Medium Flowerpot'], ['Large', 'Large Flowerpot']].map(p => ({ v: p[0], en: p[1], zh: zhOf(p[1]), script: 'AE_SkipTillSoil' + p[0] + 'Pot' }));

      const DISH_TIERS = [{ v: 2, en: 'Medium' }, { v: 3, en: 'High' }];

      // The device groups AE_PowerCostByGroup can raise, by its IntValue0.
      const POWER_GROUPS = [{ v: 2, en: 'Defense turrets (each shot)' }, { v: 1, en: 'Fridges and freezers' }];

      const recipeUnknown = (v, zh) => say(zh, 'Recipes {0}', String(v));

      // Filled from the game's reward names once the data arrives.
      const named = { groups: [], skills: [], xp: [], work: [], robots: [], crafts: [], cooks: [] };

      // The recipes the game's rewards teach, named after the reward's card ("Unlocks the Oven crafting recipe.").
      function recipeOptions(skill) {
        const seen = new Set();
        const out = [];

        T.st.game.forEach(t => t.levels.forEach(l => {
          const v = l.values || {};
          const recipes = v.StrValue1;

          if (l.script !== 'UnlockCraftRecipe' || v.StrValue0 !== skill || typeof recipes !== 'string' || seen.has(recipes)) return;

          const desc = normText(l.desc) || { en: '' };
          const name = normText(t.name) || { en: '' };
          const en = desc.en.replace(/^Unlocks (the )?/, '').replace(/ (crafting|cooking) recipes?\.?$/, '');
          const zh = (desc.zh.match(/【[^】]+】/g) || []).map(s => s.slice(1, -1)).join('、'); // text-rules: reads the recipe names out of the game's Chinese card

          seen.add(recipes);
          out.push({ v: recipes, en: en && en !== desc.en ? en : name.en || recipeUnknown(recipes, false), zh: zh || name.zh || recipeUnknown(recipes, true) });
        }));

        return out;
      }

      // New Loop Plus keys a reward by its talent id (3066), More Rewards by its first level's row (30661).
      const rewardOf = tid => T.st.byId[tid] || T.st.byId[tid * 10 + 1];

      function nameOptions() {
        named.groups = Object.keys(GROUP_TALENTS).map(Number).filter(g => rewardOf(GROUP_TALENTS[g])).map(g => {
          const t = rewardOf(GROUP_TALENTS[g]);

          return { v: g, en: t.name.en.replace(/^Airdrop - /, ''), zh: t.name.zh.split('\u00b7').pop() };
        });

        const skillLabel = (name, tid) => {
          const t = T.st.byId[tid];

          if (!t) return { en: name, zh: name };

          return { en: t.name.en.replace(/ Memory$/, '') || name, zh: t.name.zh.replace(/记忆$/, '') || name }; // text-rules: takes the word for Memory off the game's Chinese reward name
        };

        named.skills = SKILL_TALENTS.map(s => Object.assign({ v: s[0] }, skillLabel(s[0], s[1])));
        named.xp = XP_SKILLS.map(s => {
          const from = SKILL_TALENTS.find(k => k[0] === s[1]);

          return Object.assign({ v: s[0], script: 'AE_' + s[0] + 'ExpMultiplier' }, skillLabel(s[1], from ? from[1] : 0));
        });
        named.work = WORK.map(w => ({ v: w[0], en: w[1], zh: zhOf(w[1]), script: 'AE_' + w[0] + 'SpeedMultiplier' }));
        named.robots = ROBOTS.map(r => ({ v: r[0], en: r[1], zh: zhOf(r[1]), script: robotScript(r[0]) }));
        named.crafts = recipeOptions('Production');
        named.cooks = recipeOptions('Cooking');
      }

      // A number that can change per level. scale and add turn the file's raw value into what the player reads (0.1 -> 10%).
      // stack is how the levels of a tab whose levels add up (More Rewards) combine: 'sum' adds the raw values, 'times'
      // multiplies them (what is left to pay after a discount), 'max' keeps the highest (a level a skill is raised to),
      // and 'each' is a limit every level checks on its own, so it has no total.
      // en is the label and unit the unit, in English ("kg"). A unit that starts with # is a Chinese counting word that
      // English leaves out. An older tab passes the Chinese label after the English one and the unit as [en, zh].
      function num(key, en, ...rest) {
        const [zh, unit, def, o] = isArr(rest[1]) && typeof rest[1][0] === 'string' ? rest : [zhOf(en)].concat(rest);

        return Object.assign({ type: 'num', key, en, zh, unit: unitPair(unit), def, step: 1, scale: 1, add: 0, min: 0, stack: 'sum' }, o);
      }

      const unitPair = u => typeof u !== 'string' ? u : u.charAt(0) === '#' ? ['', zhOf(u)] : [u, zhOf(u)];

      // The label's Chinese, for the builders below: an older tab passes it after the English.
      const withZh = (en, rest) => typeof rest[0] === 'string' ? rest : [zhOf(en)].concat(rest);

      const pct = (key, en, ...rest) => {
        const [zh, def, o] = withZh(en, rest);

        return num(key, en, zh, ['%', '%'], def, Object.assign({ step: 5, scale: 100 }, o));
      };

      // One value for the whole reward. A virtual pick is not a field: it chooses the script (a skill) or the field (a stat).
      function pick(key, en, ...rest) {
        const [zh, options, def, o] = withZh(en, rest);

        return Object.assign({ type: 'pick', key, en, zh, options, def, virtual: false }, o);
      }

      // A field the effect needs at a fixed value; an effect row with another value is some other effect.
      const hide = (key, def) => ({ type: 'hide', key, def });

      const optionsOf = p => p.options().map(o => hasKey(o, 'zh') ? o : Object.assign(o, { zh: zhOf(o.en) }));

      const isOptionOn = o => !o.script || T.st.scripts.has(o.script);

      const availableOptions = p => optionsOf(p).filter(isOptionOn);

      const groupUnknown = (v, zh) => say(zh, 'Group {0}', String(v));

      function opt(p, v, zh) {
        const o = optionsOf(p).find(x => x.v === v);

        if (o) return zh ? o.zh : o.en;

        return p.unknown ? p.unknown(v, zh) : String(v == null ? '' : v);
      }

      const itemCount = (n, zh) => say(zh, n === 1 ? '{0} item' : '{0} items', n);

      const plural = (n, word) => fmt(n) + ' ' + word + (n === 1 ? '' : 's');

      const numericBuffKeys = v => Object.keys(v).filter(k => /^Buff/.test(k) && isNum(v[k]) && v[k] !== 0);

      const FX = [];

      // An effect whose number is a result (a limit of 800, 2x as long) has a sum version for a tab whose levels add
      // up, where each level gives its own raise. An effect is a game one named game:<script> unless it says otherwise,
      // and a tab that adds an effect with an id already in the list replaces it.
      function fx(o) {
        const own = T.levelsAddUp && o.sum ? Object.assign({}, o, o.sum) : o;
        const made = Object.assign({ id: GAME_PREFIX + o.script, src: 'game', usedBy: [], finishes: [], params: [], modes: 'both', pickable: true, raw: false }, own, { scripts: o.scripts || [o.script] });
        const at = FX.findIndex(f => f.id === made.id);

        if (!hasKey(made, 'zh')) made.zh = zhOf(made.en);

        if (typeof made.what === 'string') made.what = both(made.what);

        made.line = fromTemplate(made.line, made.params);
        made.desc = fromTemplate(made.desc, made.params);

        if (at >= 0) FX[at] = made;
        else FX.push(made);
      }

      // A line or desc can be text instead of a function: the English, with its Chinese looked up, or [en, zh]. {0} is
      // the first number or pick the player sees, {1} the second, and {0|hour} writes "1 hour" or "2 hours" in English
      // (the s goes on the last word, so {0|more time} writes "2 more times").
      const fromTemplate = (t, params) => typeof t === 'string' || isArr(t) ? (v, zh) => fill(t, v, zh, params) : t;

      function fill(text, v, zh, params) {
        const shownParams = params.filter(p => p.type !== 'hide');
        const t = isArr(text) ? text[zh ? 1 : 0] : zh ? zhOf(text) : text;

        return t.replace(/\{(\d)(?:\|([^}]+))?\}/g, (_, i, word) => {
          const p = shownParams[+i];

          if (!p) return '';

          if (p.type === 'pick') return opt(p, v[p.key], zh);

          return word && !zh ? plural(v[p.key], word) : fmt(v[p.key]);
        });
      }

      // A drop or a cut stored as a negative fraction (-0.25 reads as 25%).
      const neg = (key, en, ...rest) => {
        const [zh, def, o] = withZh(en, rest);

        return pct(key, en, zh, def, Object.assign({ scale: -100 }, o));
      };

      // A whole number the game keeps in seconds, shown in hours.
      const hours = (key, en, ...rest) => {
        const [zh, def, o] = withZh(en, rest);

        return num(key, en, zh, both('h'), def, Object.assign({ scale: 1 / 3600 }, o));
      };

      fx({ id: 'game:countdown', src: 'game', cat: 'prep', script: 'PreDisaster_AddCountDownTime',
        en: 'More time before the disaster', what: 'Adds hours to the countdown before the disaster hits.',
        params: [num('IntValue0', 'Extra time', 'h', [1, 2, 3, 4, 7], { scale: 1 / 3600 })],
        line: (v, zh) => say(zh, '+{0}h', v.IntValue0),
        desc: (v, zh) => say(zh, 'Gives you {0|hour} of extra time before the disaster hits.', v.IntValue0)});
      fx({ id: 'game:gold', src: 'game', cat: 'prep', script: 'PreDisaster_AddGold',
        en: 'Starting money', what: 'Extra money before the disaster.',
        params: [num('IntValue0', 'Extra money', '$', [100, 200, 300, 400, 600], { step: 50 })],
        line: v => '+$' + fmt(v.IntValue0),
        desc: (v, zh) => say(zh, 'Start with an extra ${0} before the disaster hits.', v.IntValue0)});
      fx({ id: 'game:weight', src: 'game', cat: 'prep', script: 'PreDisaster_AddWeight',
        en: 'Carry more when shopping', what: 'More carry weight on pre-disaster shopping trips.',
        params: [num('IntValue0', 'Extra weight', 'kg', [0.5, 1, 1.5, 2, 3], { step: 0.5, scale: 1 / 1200 })],
        line: v => '+' + fmt(v.IntValue0) + 'kg',
        desc: (v, zh) => say(zh, 'Carry {0}kg more weight.', v.IntValue0)});
      fx({ id: 'game:short-life-discount', src: 'game', cat: 'prep', script: 'PreDisaster_AddDiscount',
        en: 'Discount on short-life supplies', what: 'Cheaper supplies that spoil soon.',
        params: [pct('FloatValue1', 'Discount', [10, 15, 20, 25, 30], { scale: -100, add: 100, stack: 'times' }), num('FloatValue0', 'Shelf life under', 'days', [5, 5, 5, 5, 5], { stack: 'each' })],
        line: v => '-' + fmt(v.FloatValue1) + '%',
        desc: (v, zh) => say(zh, 'Get a {0}% discount when purchasing supplies with a shelf life of less than {1|day}.', v.FloatValue1, v.FloatValue0)});
      fx({ id: 'game:bulk-discount', src: 'game', cat: 'prep', script: 'BigVolume_Discount',
        en: 'Discount on big items', what: 'Cheaper supplies that take a lot of space.',
        params: [pct('FloatValue1', 'Discount', [5, 10, 15, 20, 25], { scale: -100, add: 100, stack: 'times' }), num('FloatValue0', 'Size at least', '', [6, 6, 6, 6, 6], { stack: 'each' })],
        line: v => '-' + fmt(v.FloatValue1) + '%',
        desc: (v, zh) => say(zh, 'Get a {0}% discount on supplies of size {1} or more.', v.FloatValue1, v.FloatValue0)});
      fx({ id: 'game:drive', src: 'game', cat: 'prep', script: 'VehicleTimeReduce',
        en: 'Drive and travel faster', what: 'Unlocks buying a vehicle and cuts travel time.',
        params: [pct('FloatValue0', 'Less travel time', [10, 20, 30, 30, 30])],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Unlocks buying a vehicle and cuts travel time by {0}%.', v.FloatValue0)});
      fx({ id: 'game:cabinet-food', src: 'game', cat: 'prep', script: 'PreDisaster_AddRandomItem',
        en: 'Food left in the cupboards', what: 'Random food waiting in your home\'s cupboards.',
        params: [hide('IntValue0', 301), num('IntValue1', 'Food items', 'items', [2, 3, 4, 5, 8])],
        line: (v, zh) => itemCount(v.IntValue1, zh),
        desc: (v, zh) => say(zh, 'Your home\'s cupboards hold {0} random food items.', v.IntValue1)});
      fx({ id: 'game:loan', src: 'game', cat: 'money', script: 'LoanMaxBonus',
        en: 'Higher loan limit', what: 'Borrow more before the disaster (the base limit is 500).',
        params: [num('IntValue0', 'Loan limit', '', [800, 1200, 1800], { step: 100, add: 500 })],
        line: v => fmt(v.IntValue0),
        desc: (v, zh) => say(zh, 'Loan limit increased to {0} (from 500).', v.IntValue0),
        sum: {
          params: [num('IntValue0', 'Loan limit raise', '', [300], { step: 100 })],
          line: v => '+' + fmt(v.IntValue0),
          desc: (v, zh) => say(zh, 'Raises the loan limit by {0} (from 500).', v.IntValue0)
        } });
      fx({ id: 'game:furniture', src: 'game', cat: 'home', script: 'AE_FurnitureDiscount',
        en: 'Furniture discount', what: 'Cheaper furniture.',
        params: [pct('FloatValue0', 'Discount', [5, 10, 15])],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, '{0}% off furniture.', v.FloatValue0)});
      fx({ id: 'game:sleep-stamina', src: 'game', cat: 'body', script: 'PostDisaster_AddEnergyEfficiency',
        en: 'More Stamina from sleep', what: 'Sleep restores Stamina faster.',
        params: [pct('FloatValue0', 'Stamina from sleep', [10, 20, 30, 40, 50])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Increases Stamina recovery while sleeping by {0}%.', v.FloatValue0)});
      fx({ id: 'game:medicine', src: 'game', cat: 'body', script: 'PostDisaster_MedicalMaster',
        en: 'Stronger medicine', what: 'Medical items work better and treat worse illness.',
        params: [pct('FloatValue0', 'Medicine effect', [10, 20, 30, 40, 50])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Medical items are {0}% more effective.', v.FloatValue0)});
      fx({ id: 'game:eat-satiety', src: 'game', cat: 'body', script: 'Efficient_Nutrition',
        en: 'More Satiety from food', what: 'Every meal fills you more.',
        params: [pct('FloatValue0', 'Satiety from food', [15, 20, 25])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Food gives {0}% more Satiety.', v.FloatValue0)});
      fx({ id: 'game:staple-satiety', src: 'game', cat: 'body', script: 'Buff_304310_ComfortFood',
        en: 'More Satiety from staple food', what: 'Staple foods fill you more.',
        params: [pct('FloatValue0', 'Satiety from staples', [12, 18, 24], { step: 2 })],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Eating Staple Foods grants {0}% more Satiety.', v.FloatValue0)});
      fx({ id: 'game:sleep-satiety', src: 'game', cat: 'body', script: 'Deep_Sleep',
        en: 'Less hunger while sleeping', what: 'Satiety drops slower while you sleep.',
        params: [pct('FloatValue0', 'Slower Satiety drop', [15, 25, 35], { scale: -100 })],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Satiety drops {0}% slower while sleeping.', v.FloatValue0)});
      // The game heals Life through BuffVitalityStart; a reward made on BuffHealthStart keeps that field.
      fx({ id: 'game:heal-now', src: 'game', cat: 'body', script: 'Buff_Default_StartNotify',
        en: 'Restore Life at once', what: 'Restores Life the moment the reward is taken.',
        params: [num('heal', 'Life restored', '#points', [45, 60, 80], { step: 5, dyn: g => g.field })],
        init: (g, tpl) => { g.field = !isEmptyVal(tpl.BuffHealthStart) && isEmptyVal(tpl.BuffVitalityStart) ? 'BuffHealthStart' : 'BuffVitalityStart'; },
        test: v => numericBuffKeys(v).every(k => k === 'BuffVitalityStart' || k === 'BuffHealthStart'),
        zeroOthers: (k, g) => /^Buff/.test(k) && k !== g.field,
        line: v => '+' + fmt(v.heal),
        desc: (v, zh) => say(zh, 'Restore {0} Life at once.', v.heal)});
      fx({ id: 'game:stat-max', src: 'game', cat: 'body', script: 'Buff_Default',
        en: 'Raise a stat\'s maximum', what: 'Raises the cap of Stamina, Satiety, Morale, Health or Life.',
        params: [
          pick('stat', 'Stat', () => STATS, 'Stamina', { virtual: true, from: v => { const k = numericBuffKeys(v).find(x => STAT_MAX.test(x)); return k ? k.slice(4, -3) : 'Stamina'; } }),
          num('BuffMax', 'Extra maximum', '', [5, 10, 15, 20, 30], { step: 5, dyn: g => 'Buff' + g.pick.stat + 'Max' })
        ],
        test: v => { const keys = numericBuffKeys(v); return keys.length === 1 && STAT_MAX.test(keys[0]); },
        zeroOthers: (k, g) => /^Buff/.test(k) && k !== 'Buff' + g.pick.stat + 'Max',
        line: v => '+' + fmt(v.BuffMax),
        desc: (v, zh, p) => say(zh, 'Max {0} +{1}.', opt(p[0], v.stat, zh), v.BuffMax)});
      fx({ id: 'game:cold', src: 'game', cat: 'body', script: 'AE_ColdDebuffReduce',
        en: 'Resist the cold', what: 'Cold snaps take less Satiety, Morale and Vitality.',
        params: [pct('FloatValue0', 'Less cold damage', [25, 40, 50])],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Cold snaps take {0}% less Satiety, Morale and Vitality.', v.FloatValue0)});
      fx({ id: 'game:morale-drop', src: 'game', cat: 'morale', script: 'PostDisaster_PsychologicalAdjustment',
        en: 'Morale drops slower', what: 'Morale falls slower on its own.',
        params: [pct('FloatValue0', 'Slower Morale drop', [10, 20, 30, 40, 45], { scale: -100 })],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Morale drops {0}% slower on its own.', v.FloatValue0)});
      fx({ id: 'game:airdrop', src: 'game', cat: 'items', script: 'AddItemToBag_307510',
        en: 'Airdrop next day', what: 'A radio call brings random items of one kind the next day.',
        params: [pick('IntValue0', 'What drops', () => named.groups, 201, { unknown: groupUnknown }), num('IntValue1', 'How many', 'items', [1, 2, 3])],
        line: (v, zh) => itemCount(v.IntValue1, zh),
        desc: (v, zh, p) => say(zh, 'A radio call brings {0} random {1} the next day.', v.IntValue1, opt(p[0], v.IntValue0, zh))});
      fx({ id: 'game:scavenge', src: 'game', cat: 'items', script: 'Survival_Context',
        en: 'Random items each day', what: 'Random items now, then more every day for a while.',
        params: [num('IntValue1', 'Items each day', 'items', [2, 3, 4])],
        line: (v, zh) => say(zh, '{0}/day', v.IntValue1),
        desc: (v, zh) => say(zh, 'Get {0} random items at once, then {0} more each day for a few days.', v.IntValue1)});
      fx({ id: 'game:skill-start', src: 'game', cat: 'skills', script: 'EndlessProficiencyGrant', modes: 'endless',
        en: 'Start with a skill level', what: 'A skill starts higher. Endless mode only.',
        params: [pick('StrValue0', 'Skill', () => named.skills, 'Production'), num('IntValue0', 'Levels', 'Lv', [1, 2], { stack: 'max' })],
        line: (v, zh) => say(zh, '+{0} Lv', v.IntValue0),
        desc: (v, zh, p) => say(zh, '{0} skill starts {1|level} higher.', opt(p[0], v.StrValue0, zh), v.IntValue0)});
      fx({ id: 'game:skill-xp', src: 'game', cat: 'skills', script: 'AE_CookExpMultiplier', scripts: XP_SKILLS.map(s => 'AE_' + s[0] + 'ExpMultiplier'),
        en: 'Learn a skill faster', what: 'More experience for one skill.',
        params: [
          pick('skill', 'Skill', () => named.xp, 'Cook', { virtual: true, from: (v, script) => { const m = /^AE_(.*)ExpMultiplier$/.exec(script); return m ? m[1] : 'Cook'; } }),
          pct('FloatValue0', 'More experience', [25, 50, 75])
        ],
        scriptOf: g => 'AE_' + g.pick.skill + 'ExpMultiplier',
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh, p) => say(zh, '{0} experience +{1}%.', opt(p[0], v.skill, zh), v.FloatValue0)});
      fx({ id: 'game:work-speed', src: 'game', cat: 'speed', script: 'AE_ProductionSpeedMultiplier', scripts: WORK.map(w => 'AE_' + w[0] + 'SpeedMultiplier'),
        en: 'Work faster', what: 'One kind of work takes less time.',
        params: [
          pick('work', 'Work', () => named.work, 'Production', { virtual: true, from: (v, script) => { const m = /^AE_(.*)SpeedMultiplier$/.exec(script); return m ? m[1] : 'Production'; } }),
          pct('FloatValue0', 'Faster by', [10, 20, 30])
        ],
        scriptOf: g => 'AE_' + g.pick.work + 'SpeedMultiplier',
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh, p) => say(zh, '{0} {1}% faster.', opt(p[0], v.work, zh), v.FloatValue0)});
      fx({ id: 'game:night-move', src: 'game', cat: 'speed', script: 'DayNightMovement',
        en: 'Move faster at night', what: 'Faster walking at night.',
        params: [pct('FloatValue0', 'Faster by', [30, 40, 50])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Move {0}% faster at night.', v.FloatValue0)});
      fx({ id: 'game:power-use', src: 'game', cat: 'home', script: 'AE_PowerCostReduce',
        en: 'Use less power', what: 'Every powered device draws less.',
        params: [pct('FloatValue0', 'Less power', [10, 15, 20])],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Powered devices use {0}% less power.', v.FloatValue0)});
      fx({ id: 'game:solar', src: 'game', cat: 'home', script: 'AE_PowerSolarEfficiency',
        en: 'Better solar panels', what: 'Solar panels make more power.',
        params: [pct('FloatValue0', 'More power', [20, 30, 40])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Solar panel output increased by {0}%.', v.FloatValue0)});
      fx({ id: 'game:fridge', src: 'game', cat: 'home', script: 'AE_FridgeColdEnhance',
        en: 'Fridge keeps food longer', what: 'Food in the fridge spoils slower.',
        params: [pct('FloatValue0', 'Slower spoiling', [15, 30, 45])],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Food in the fridge spoils {0}% slower.', v.FloatValue0)});
      fx({ id: 'game:repair', src: 'game', cat: 'home', script: 'Buff_305510',
        en: 'Repair doors and windows better', what: 'Each repair restores more.',
        params: [pct('FloatValue0', 'More per repair', [15, 30, 45, 60, 75])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Repairs to windows and doors restore {0}% more.', v.FloatValue0)});
      fx({ id: 'game:harvest', src: 'game', cat: 'farm', script: 'AE_HarvestWindowExtend',
        en: 'Longer harvest window', what: 'Ripe crops wait longer before they rot.',
        params: [pct('FloatValue0', 'Longer by', [30, 60, 100], { step: 10 })],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Harvest window extended by {0}%.', v.FloatValue0)});
      fx({ id: 'game:no-till', src: 'game', cat: 'farm', script: 'AE_SkipTillSoil',
        en: 'No tilling', what: 'Plant without tilling the soil first. No numbers.',
        params: [],
        line: 'No tilling',
        desc: 'Plant without tilling the soil first.' });
      fx({ id: 'game:bite', src: 'game', cat: 'defense', script: 'AE_TowerBiteDamageReduce',
        en: 'Defenses take less bite damage', what: 'Bites hurt your defense structures less.',
        params: [pct('FloatValue0', 'Less damage', [30, 40, 50])],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Bite damage taken by defense structures reduced by {0}%.', v.FloatValue0)});
      fx({ id: 'game:trap-catch', src: 'game', cat: 'defense', script: 'AE_TrapCaptureMultiplier',
        en: 'Traps catch more', what: 'Better odds of a catch.',
        params: [pct('FloatValue0', 'Better odds', [10, 20, 30])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Traps catch {0}% more often.', v.FloatValue0)});
      fx({ id: 'game:trade', src: 'game', cat: 'money', script: 'AE_StrangerTradeAppraisalBonus',
        en: 'Better trades with strangers', what: 'Strangers value what you offer higher.',
        params: [pct('FloatValue0', 'Higher value', [10, 20, 30])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Items you offer strangers are valued {0}% higher.', v.FloatValue0)});
      fx({ id: 'game:drone-trips', src: 'game', cat: 'money', script: 'AE_StrangerTradeDroneExtraTrip',
        en: 'More drone trades a day', what: 'The trade drone can trade more times each day.',
        params: [num('FloatValue0', 'More trades', '#times', [1, 2], { min: 0 })],
        line: v => '+' + fmt(v.FloatValue0),
        desc: (v, zh) => say(zh, 'The trade drone can make {0|more trade} a day.', v.FloatValue0)});
      fx({ id: 'game:brew-speed', src: 'game', cat: 'food', script: 'AE_BrewSpeedUp',
        en: 'Faster brewing', what: 'Brewing takes less time.',
        params: [pct('FloatValue0', 'Less time', [10, 20, 30])],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Brewing takes {0}% less time.', v.FloatValue0)});
      fx({ id: 'game:brew-yield', src: 'game', cat: 'food', script: 'AE_BrewBottleYield',
        en: 'More bottles per brew', what: 'Each bottle needs less Satiety, so a brew gives more bottles.',
        params: [pct('FloatValue0', 'Less per bottle', [10, 20, 30])],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Each bottle needs {0}% less Satiety when brewing.', v.FloatValue0)});
      fx({ id: 'game:settle-discount', src: 'game', cat: 'money', script: 'SettlementDiscount',
        en: 'Cheaper end-of-day rewards', what: 'Rewards bought at settlement cost less.',
        params: [pct('FloatValue0', 'Discount', [15, 20, 25])],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, '{0}% off rewards bought at settlement.', v.FloatValue0)});
      fx({ id: 'game:savings', src: 'game', cat: 'money', script: 'Savings_Plan',
        en: 'More Survival Points each day', what: 'Each day pays more Survival Points.',
        params: [pct('FloatValue0', 'More points', [5, 10, 15])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Daily Survival Points +{0}%.', v.FloatValue0)});
      fx({ id: 'game:backpack-life', src: 'game', cat: 'items', script: 'AE_BackpackShelfLife',
        en: 'Backpack keeps food longer', what: 'Items in your backpack spoil slower.',
        params: [num('FloatValue0', 'Shelf life', 'x', [2, 3, 4], { add: 1, min: 1, step: 0.5 })],
        line: (v, zh) => say(zh, '{0}x', v.FloatValue0),
        desc: (v, zh) => say(zh, 'Items in your backpack keep {0}x as long.', v.FloatValue0),
        sum: {
          params: [pct('FloatValue0', 'Longer shelf life', [100], { step: 25 })],
          line: v => '+' + fmt(v.FloatValue0) + '%',
          desc: (v, zh) => say(zh, 'Items in your backpack keep {0}% longer.', v.FloatValue0)
        } });
      fx({ id: 'game:quick-rest', src: 'game', cat: 'body', script: 'QuickRest',
        en: 'Rest restores Stamina faster', what: 'Resting brings Stamina back faster.',
        params: [pct('FloatValue0', 'Faster by', [10, 20, 30])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Resting restores Stamina {0}% faster.', v.FloatValue0)});
      fx({ id: 'game:press-nutrition', src: 'game', cat: 'food', script: 'AE_CompressValueRate',
        en: 'Ration Press keeps more nutrition', what: 'The Ration Press keeps more of the food\'s nutrition (normally 60%).',
        params: [pct('FloatValue0', 'More kept', [5, 10, 20])],
        line: v => '+' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'The Ration Press keeps {0}% of the food\'s nutrition, up from 60%.', 60 + v.FloatValue0)});
      fx({ id: 'game:exposure', src: 'game', cat: 'explore', script: 'AE_ExposureReduceMultiplier',
        en: 'Exposure builds slower', what: 'Exposure builds up slower while exploring.',
        params: [pct('FloatValue0', 'Slower by', [10, 20, 30], { scale: -100 })],
        line: v => '-' + fmt(v.FloatValue0) + '%',
        desc: (v, zh) => say(zh, 'Exposure builds up {0}% slower while exploring.', v.FloatValue0)});
      fx({ id: 'game:robot', src: 'game', cat: 'home', script: robotScript('HK'), scripts: ROBOTS.map(r => robotScript(r[0])),
        en: 'Start with a robot', what: 'A robot and all its crafting blueprints from the start of the run. No numbers.',
        params: [pick('robot', 'Robot', () => named.robots, 'HK', { virtual: true, from: (v, script) => { const m = /^EndlessRobotGrant_(.*)$/.exec(script); return m ? m[1] : 'HK'; } })],
        scriptOf: g => robotScript(g.pick.robot),
        line: (v, zh) => say(zh, '{0} robot', robotName(v.robot, zh).split(' ')[0]),
        desc: (v, zh) => say(zh, 'Start the run with {0} and all its crafting blueprints.', robotName(v.robot, zh, true)) });

      // Food and cooking.
      fx({ cat: 'food', script: 'AE_BrewTierEase', en: 'Better liquor from the same brew',
        what: 'Liquor quality lines drop, so the same ingredients make better liquor.',
        params: [num('FloatValue0', 'Lines drop by', '', [0.05, 0.1, 0.15], { step: 0.05 })],
        line: '-{0}',
        desc: 'Liquor quality lines drop by {0}, so the same ingredients make better liquor.' });
      fx({ cat: 'food', script: 'AE_ColdChainKeeper', en: 'Cold storage keeps food longer',
        what: 'Food in cold storage spoils slower.',
        params: [pct('FloatValue0', 'Slower spoiling', [25, 50])],
        line: '-{0}%',
        desc: 'Food in cold storage spoils {0}% slower.' });
      fx({ cat: 'food', script: 'AE_CookDishNourish', en: 'Your dishes restore more',
        what: 'Dishes you cook restore more when you eat them.',
        params: [pct('FloatValue0', 'More recovery', [5, 10, 15])],
        line: '+{0}%',
        desc: 'Dishes you cook restore {0}% more when you eat them.' });
      fx({ cat: 'food', script: 'AE_CookEatPerfectMorale', en: 'Morale from Perfect dishes',
        what: 'Eating a Perfect quality dish restores extra Morale.',
        params: [num('FloatValue0', 'Extra Morale', '#points', [3, 6, 9])],
        line: '+{0}',
        desc: 'Eating a Perfect quality dish restores {0} extra Morale.' });
      fx({ cat: 'food', script: 'AE_CookRottenPenaltyReduce', en: 'Smaller penalty for spoiled ingredients',
        what: 'Cooking with spoiled ingredients costs less dish quality.',
        params: [pct('FloatValue0', 'Smaller by', [30, 60, 100], { step: 10 })],
        line: '-{0}%',
        desc: 'The quality penalty for cooking with spoiled ingredients is {0}% smaller.' });
      fx({ cat: 'food', script: 'AE_CookTagQualityBonus', en: 'Better creative dishes',
        what: 'Creative dishes (cooked from a mix of ingredients instead of a recipe) come out better.',
        params: [num('FloatValue0', 'More quality', '', [5, 10, 15], { scale: 100 })],
        line: '+{0}',
        desc: 'Creative dishes (cooked from a mix of ingredients instead of a recipe) get +{0} quality.' });
      fx({ cat: 'food', script: 'AE_CookTagTierFloor', en: 'Lowest tier for creative dishes',
        what: 'Creative dishes never come out below the tier you pick.',
        params: [pick('FloatValue0', 'At least', () => DISH_TIERS, 2)],
        line: '{0} or better',
        desc: 'Creative dishes always come out at {0} quality or better.' });
      fx({ cat: 'food', script: 'AE_PerfectQualityMultiplier', en: 'More Perfect dishes',
        what: 'Better odds of cooking a Perfect dish.',
        params: [pct('FloatValue0', 'Better odds', [15, 30, 45])],
        line: '+{0}%',
        desc: '+{0}% chance to cook a Perfect dish.' });
      fx({ cat: 'food', script: 'AE_FuelSavingMultiplier', en: 'Stoves burn less fuel',
        what: 'Cooking on a fuel stove burns less fuel.',
        params: [pct('FloatValue0', 'Less fuel', [20, 40, 60])],
        line: '-{0}%',
        desc: 'Cooking on a fuel stove burns {0}% less fuel.' });
      fx({ cat: 'food', script: 'AE_TiredOfFoodExtraEats', en: 'Eat a food more before tiring of it',
        what: 'You can eat the same food more times before you get tired of it.',
        params: [num('FloatValue0', 'Extra times', '#times', [1, 2, 3])],
        line: '+{0}',
        desc: 'You can eat the same food {0|more time} before you get tired of it.' });
      fx({ cat: 'food', script: 'AE_ExpiredFoodEase', en: 'Shorter sickness from expired food',
        what: 'Sickness from eating expired food ends sooner.',
        params: [pct('FloatValue0', 'Shorter by', [20, 40, 60])],
        line: '-{0}%',
        desc: 'Sickness from eating expired food is {0}% shorter.' });
      fx({ cat: 'food', script: 'AE_StorageShelfLife', en: 'Food keeps longer',
        what: 'All food keeps longer before it goes bad.',
        params: [pct('FloatValue0', 'Longer by', [10, 20, 30])],
        line: '+{0}%',
        desc: 'Food shelf life +{0}%.' });
      fx({ cat: 'food', script: 'Buff_EnergyFood_304410', en: 'Stamina from non-staple food',
        what: 'Eating anything that is not a staple food gives a few points of Stamina.',
        params: [num('FloatValue0', 'At least', '#points', [2, 4, 6]), num('FloatValue1', 'At most', '#points', [4, 8, 12])],
        line: '+{0} to {1}',
        desc: 'Eating non-staple food gives {0} to {1} Stamina.' });
      fx({ cat: 'food', script: 'Buff_FlavorFood_304510', en: 'Morale from Delicacy food',
        what: 'Eating food with the Delicacy tag gives a few points of Morale.',
        params: [num('FloatValue0', 'At least', '#points', [2, 4, 6]), num('FloatValue1', 'At most', '#points', [4, 8, 12])],
        line: '+{0} to {1}',
        desc: 'Eating food with the Delicacy tag gives {0} to {1} extra Morale.' });
      fx({ cat: 'food', script: 'Buff_HealthFood_304610', en: 'Health from All-Natural food',
        what: 'Eating food with the All-Natural tag gives a few points of Health.',
        params: [num('FloatValue0', 'At least', '#points', [1, 2, 3]), num('FloatValue1', 'At most', '#points', [3, 6, 9])],
        line: '+{0} to {1}',
        desc: 'Eating food with the All-Natural tag gives {0} to {1} extra Health.' });
      fx({ cat: 'food', script: 'Buff_NutritionFood_304710', en: 'Life from fruit, vegetables and fish',
        what: 'Eating fruit, vegetables or fish gives a few points of Life.',
        params: [num('FloatValue0', 'At least', '#points', [2, 4, 6]), num('FloatValue1', 'At most', '#points', [3, 6, 9])],
        line: '+{0} to {1}',
        desc: 'Eating fruit, vegetables or fish gives {0} to {1} Life.' });
      fx({ cat: 'food', script: 'Eats_Anything', en: 'Shorter Appetite Loss from disliked food',
        what: 'Appetite Loss from eating food you dislike wears off sooner.',
        params: [neg('FloatValue0', 'Shorter by', [70, 85, 100])],
        line: '-{0}%',
        desc: 'Appetite Loss from food you dislike is {0}% shorter.' });
      fx({ cat: 'food', script: 'Buff_306110', en: 'More Satiety for 3 days',
        what: 'For 3 days, food fills you more.',
        params: [pct('FloatValue0', 'More Satiety', [100, 200, 300], { step: 25 })],
        line: '+{0}%',
        desc: 'For 3 days, food gives {0}% more Satiety.' });
      // One food type and one stat. Carnivore and Vegetarian change eight fields at once and stay raw.
      fx({ cat: 'food', script: 'AE_FoodTypeBonus', en: 'More from one food type',
        what: 'One kind of food gives more Satiety or Morale.',
        params: [
          pick('food', 'Food', () => FOOD_TYPES, 1, { virtual: true, from: v => { const k = foodKeys(v)[0]; return k ? Number(FOOD_FIELD.exec(k)[2]) : 1; } }),
          pick('stat', 'Stat', () => FOOD_STATS, 'Satiety', { virtual: true, from: v => { const k = foodKeys(v)[0]; return k && /^EF_/.test(k) ? 'Morale' : 'Satiety'; } }),
          pct('ratio', 'More', [25, 50, 75], { dyn: g => foodField(g.pick.stat, g.pick.food) })
        ],
        test: v => { const keys = foodKeys(v); return keys.length === 1 && v[keys[0]] > 0; },
        zeroOthers: (k, g) => FOOD_FIELD.test(k) && k !== foodField(g.pick.stat, g.pick.food),
        line: '+{2}%',
        desc: 'Eating {0} gives {2}% more {1}.' });
      fx({ id: 'game:cook-recipe', cat: 'food', script: 'UnlockCraftRecipe', en: 'Learn a cooking recipe',
        what: 'Learn to cook a dish.',
        params: [hide('StrValue0', 'Cooking'), pick('StrValue1', 'Recipe', () => named.cooks, '2016', { unknown: recipeUnknown })],
        line: '{0}',
        desc: 'Learn to cook: {0}.' });

      // Items and carrying.
      fx({ cat: 'items', script: 'UnlockCraftRecipe', en: 'Learn crafting recipes',
        what: 'Learn to craft one or more items.',
        params: [hide('StrValue0', 'Production'), pick('StrValue1', 'Recipes', () => named.crafts, '305;337', { unknown: recipeUnknown })],
        line: '{0}',
        desc: 'Learn to craft: {0}.' });
      fx({ cat: 'items', script: 'AE_BurdenFlat', en: 'Carry more weight',
        what: 'Your backpack holds more weight.',
        params: [num('FloatValue0', 'Extra weight', 'kg', [0.5, 0.75, 1], { step: 0.25, scale: 1 / 1200 })],
        line: '+{0}kg',
        desc: 'Your backpack holds {0}kg more.' });
      fx({ cat: 'items', script: 'AE_HeavyLoad', en: 'Carry more weight (percent)',
        what: 'Your backpack holds more weight, by a percent of what it held.',
        params: [pct('FloatValue0', 'More weight', [15, 25])],
        line: '+{0}%',
        desc: 'Your backpack holds {0}% more weight.' });
      fx({ cat: 'items', script: 'AE_HeavyCarryEase', en: 'Move faster when overloaded',
        what: 'Carrying too much slows you down less.',
        params: [pct('FloatValue0', 'Smaller slowdown', [50, 75, 100])],
        line: '-{0}%',
        desc: 'Carrying too much slows you down {0}% less.' });

      // Farming.
      fx({ cat: 'farm', script: 'AE_FertilizerMultiplier', en: 'Stronger fertilizer',
        what: 'Fertilizer works better.',
        params: [pct('FloatValue0', 'Stronger by', [20, 40, 60])],
        line: '+{0}%',
        desc: 'Fertilizer works {0}% better.' });
      fx({ cat: 'farm', script: 'AE_FlowerGrowthSpeed', en: 'Flowers grow faster',
        what: 'Flowers you plant grow faster.',
        params: [pct('FloatValue0', 'Faster by', [15, 30, 45])],
        line: '+{0}%',
        desc: 'Flowers you plant grow {0}% faster.' });
      fx({ cat: 'farm', script: 'AE_FlowerSeedDiscoverBonus', en: 'Find flower seeds',
        what: 'Better odds of finding flower seeds when you harvest plants.',
        params: [pct('FloatValue0', 'Better odds', [5, 10, 15])],
        line: '+{0}%',
        desc: '+{0}% chance to find flower seeds when you harvest plants.' });
      fx({ cat: 'farm', script: 'AE_RareSeedDiscoverBonus', en: 'Find Boston ivy seeds',
        what: 'Better odds of finding Boston ivy seeds when you harvest plants.',
        params: [pct('FloatValue0', 'Better odds', [5, 10, 15])],
        line: '+{0}%',
        desc: '+{0}% chance to find Boston ivy seeds when you harvest plants.' });
      fx({ cat: 'farm', script: 'AE_PlantColdResistanceBonus', en: 'Plants handle cold better',
        what: 'Plants hold up better in frost.',
        params: [num('FloatValue0', 'Cold resistance', '', [1, 2, 3])],
        line: '+{0}',
        desc: 'Plant cold resistance +{0}.' });
      fx({ cat: 'farm', script: 'AE_PlantLightNeedReduce', en: 'Plants need less light',
        what: 'Plants grow fine with less light.',
        params: [num('FloatValue0', 'Less light needed', '', [1, 2, 3])],
        line: '-{0}',
        desc: 'Plant light requirement -{0}.' });
      fx({ cat: 'farm', script: 'AE_PlantDroughtRateReduce', en: 'Fewer dry crops',
        what: 'Crops are less likely to dry out.',
        params: [pct('FloatValue0', 'Less likely', [20, 40, 60])],
        line: '-{0}%',
        desc: 'Crops are {0}% less likely to dry out.' });
      fx({ cat: 'farm', script: 'AE_PlantPestRateReduce', en: 'Fewer pests',
        what: 'Crops are less likely to get pests.',
        params: [pct('FloatValue0', 'Less likely', [20, 40, 60])],
        line: '-{0}%',
        desc: 'Crops are {0}% less likely to get pests.' });
      fx({ cat: 'farm', script: 'AE_PlantWeedRateReduce', en: 'Fewer weeds',
        what: 'Crops are less likely to grow weeds.',
        params: [pct('FloatValue0', 'Less likely', [20, 40, 60])],
        line: '-{0}%',
        desc: 'Crops are {0}% less likely to grow weeds.' });
      fx({ cat: 'farm', script: 'AE_PlantExtraSeed', en: 'Extra seed from harvests',
        what: 'A harvest can give a seed of a random crop you can already plant.',
        params: [pct('FloatValue0', 'Chance', [10, 20, 30])],
        line: '{0}%',
        desc: 'Each harvest has a {0}% chance to give 1 extra seed of a random crop you can already plant.' });
      fx({ cat: 'farm', script: 'AE_PlantPerfectRateBonus', en: 'Bigger harvests',
        what: 'Better odds of extra yield when you harvest plants.',
        params: [pct('FloatValue0', 'Better odds', [15, 30, 45])],
        line: '+{0}%',
        desc: '+{0}% chance of extra yield when you harvest plants.' });
      fx({ cat: 'farm', script: 'AE_PlantSeedDropMultiplier', en: 'More seeds',
        what: 'Better odds of getting seeds.',
        params: [pct('FloatValue0', 'Better odds', [10, 20, 30])],
        line: '+{0}%',
        desc: '+{0}% chance to get seeds.' });
      fx({ cat: 'farm', script: 'AE_PlantSlowGrowHighYield', en: 'Slow growth, big harvest',
        what: 'Crops take longer to grow, then give more at harvest and more planting experience.',
        params: [
          pct('FloatValue0', 'More yield', [60, 120, 180]),
          pct('FloatValue1', 'Longer growth', [50, 100, 150]),
          pct('FloatValue2', 'More experience', [50, 100, 150])
        ],
        line: '+{0}%',
        desc: 'Crops take {1}% longer to grow, give {0}% more at harvest and {2}% more planting experience.' });
      fx({ id: 'game:pot-no-till', cat: 'farm', script: 'AE_SkipTillSoilSmallPot', scripts: POTS.map(p => p.script),
        en: 'No tilling in flowerpots',
        what: 'One size of flowerpot needs no tilling after a harvest, so you can replant right away. No numbers.',
        params: [pick('pot', 'Flowerpot', () => POTS, 'Small', { virtual: true, from: (v, script) => { const m = /^AE_SkipTillSoil(.*)Pot$/.exec(script); return m ? m[1] : 'Small'; } })],
        scriptOf: g => 'AE_SkipTillSoil' + g.pick.pot + 'Pot',
        line: '{0}',
        desc: '{0}s need no tilling after a harvest and can be replanted right away.' });
      fx({ cat: 'farm', script: 'AE_WitheredCompostBonus', en: 'Fertilizer from withered plants',
        what: 'Harvesting a withered plant gives extra fertilizer.',
        params: [hide('IntValue0', 15501), num('IntValue1', 'Extra fertilizer', '#count', [1, 2])],
        line: '+{0}',
        desc: 'Harvesting a withered plant gives {0} extra fertilizer.' });
      fx({ cat: 'farm', script: 'AE_VaseLifeExtend', en: 'Vase flowers last longer',
        what: 'Flowers in vases stay fresh longer.',
        params: [pct('FloatValue0', 'Longer by', [25, 50, 75])],
        line: '+{0}%',
        desc: 'Flowers in vases stay fresh {0}% longer.' });
      fx({ cat: 'farm', script: 'AE_VaseMoraleBonus', en: 'More Morale from vase flowers',
        what: 'Floral Fragrance from flower arranging gives more Morale.',
        params: [pct('FloatValue0', 'More Morale', [10, 20, 30])],
        line: '+{0}%',
        desc: 'Floral Fragrance from flower arranging gives {0}% more Morale.' });

      // Home and power.
      fx({ cat: 'home', script: 'AE_DeviceHeatBonus', en: 'Heaters warm more',
        what: 'Each running air conditioner or electric heater raises the temperature more.',
        params: [num('FloatValue0', 'Extra warmth', '', [1, 2, 3])],
        line: '+{0}',
        desc: 'Each running Air Conditioning or Electric Heater raises the temperature by {0} more.' });
      fx({ cat: 'home', script: 'AE_GeneratorFuelSaving', en: 'Generators burn less fuel',
        what: 'Generators burn less fuel.',
        params: [pct('FloatValue0', 'Less fuel', [15, 30, 45])],
        line: '-{0}%',
        desc: 'Generators burn {0}% less fuel.' });
      fx({ cat: 'home', script: 'AE_GeneratorFuelSlotBonus', en: 'More generator fuel slots',
        what: 'Diesel generators hold more fuel.',
        params: [num('FloatValue0', 'Extra slots', '#slots', [1, 2, 3])],
        line: '+{0}',
        desc: 'Diesel generators get {0|more fuel slot}.' });
      fx({ cat: 'home', script: 'AE_PowerConsumerSaving', en: 'Furniture uses less power while running',
        what: 'Furniture draws less power while you use it.',
        params: [pct('FloatValue0', 'Less power', [15, 30, 45])],
        line: '-{0}%',
        desc: 'Furniture uses {0}% less power while in use.' });
      fx({ cat: 'home', script: 'AE_PowerGeneratorEfficiency', en: 'Diesel generators make more power',
        what: 'Diesel generators make more power.',
        params: [pct('FloatValue0', 'More power', [15, 30, 45])],
        line: '+{0}%',
        desc: 'Diesel generators make {0}% more power.' });
      fx({ cat: 'home', script: 'AE_PowerStorageMultiplier', en: 'Store more power',
        what: 'Your batteries hold more power.',
        params: [pct('FloatValue0', 'More storage', [50, 100, 150], { step: 25 })],
        line: '+{0}%',
        desc: 'Max power capacity +{0}%.' });
      fx({ cat: 'home', script: 'AE_PowerCostByGroup', en: 'Some devices use more power',
        what: 'One kind of device uses more power. The game uses this for the Power Hog and Costly Cold statuses.',
        params: [pick('IntValue0', 'Devices', () => POWER_GROUPS, 2), neg('FloatValue0', 'More power use', [60])],
        line: '+{1}%',
        desc: '{0} use {1}% more power.' });
      fx({ cat: 'home', script: 'AE_HomePackageMax', en: 'More furniture packages at the entryway',
        what: 'The entryway can hold more furniture packages.',
        params: [num('FloatValue0', 'Extra packages', '#count', [1, 2, 3])],
        line: '+{0}',
        desc: 'The Entryway holds {0|more furniture package}.' });
      fx({ cat: 'home', script: 'AE_PersonalColdResist', en: 'Feel warmer',
        what: 'Thermal Comfort moves up a step (Cold, Chilly, Warming, Comfortable), up to Comfortable.',
        params: [num('FloatValue0', 'Steps warmer', '#tier', [1, 2])],
        line: '+{0}',
        desc: 'Thermal Comfort is {0|step} warmer, up to Comfortable.' });
      fx({ cat: 'home', script: 'AE_EndlessBasementTemp', modes: 'endless', en: 'Warmer basement',
        what: 'The basement is warmer.',
        params: [num('FloatValue0', 'Warmer by', '#degrees', [1, 2, 3])],
        line: '+{0}',
        desc: 'The basement is {0|degree} warmer.' });
      fx({ cat: 'home', script: 'AE_EndlessIndoorTemp', modes: 'endless', en: 'Warmer indoors',
        what: 'Every indoor area is warmer.',
        params: [num('FloatValue0', 'Warmer by', '#degrees', [1, 2, 3])],
        line: '+{0}',
        desc: 'Every indoor area is {0|degree} warmer.' });
      fx({ cat: 'home', script: 'AE_EndlessCookHeat', modes: 'endless', en: 'Stoves warm the room',
        what: 'A stove in use warms the area it stands in.',
        params: [num('FloatValue0', 'Warmer by', '#degrees', [2, 4, 6])],
        line: '+{0}',
        desc: 'A stove in use warms the area it stands in by {0|degree}.' });

      // Traps and defense.
      fx({ cat: 'defense', script: 'AE_IvyShieldBonus', en: 'Stronger vine shields',
        what: 'Vines give your defense structures a stronger shield.',
        params: [pct('FloatValue0', 'Stronger by', [15, 30, 45])],
        line: '+{0}%',
        desc: 'Vines give defense structures a {0}% stronger shield.' });
      fx({ cat: 'defense', script: 'AE_MolotovDamageBonus', en: 'Molotovs burn harder',
        what: 'Molotov Cocktails deal more burn damage.',
        params: [pct('FloatValue0', 'More damage', [25, 50, 75])],
        line: '+{0}%',
        desc: 'Molotov Cocktail burn damage +{0}%.' });
      fx({ cat: 'defense', script: 'AE_MolotovRadiusBonus', en: 'Wider Molotov fire',
        what: 'Molotov Cocktails burn a wider area.',
        params: [pct('FloatValue0', 'Wider by', [20, 40, 60])],
        line: '+{0}%',
        desc: 'Molotov Cocktail burn range +{0}%.' });
      fx({ cat: 'defense', script: 'AE_TowerBackupPower', en: 'Defenses run during outages',
        what: 'Electric traps and chainsaws keep running at half speed when the power is out. No numbers.',
        params: [],
        line: 'Half speed in outages',
        desc: 'Electric traps and chainsaws keep running at half speed during power outages.' });
      fx({ cat: 'defense', script: 'AE_TowerDeviceDamageBonus', en: 'Defenses hit harder',
        what: 'Spikes, electric traps, chainsaws and other defense structures deal more damage.',
        params: [pct('FloatValue0', 'More damage', [15, 30, 45])],
        line: '+{0}%',
        desc: 'Spikes, electric traps, chainsaws and other defense structures deal {0}% more damage.' });
      fx({ cat: 'defense', script: 'AE_TowerDeviceMaxDurability', en: 'Tougher defenses',
        what: 'Defense structures have more max Durability.',
        params: [pct('FloatValue0', 'More Durability', [30, 60, 90])],
        line: '+{0}%',
        desc: 'Defense structures get {0}% more max Durability.' });
      fx({ cat: 'defense', script: 'AE_TowerDeviceSpeedBonus', en: 'Defenses attack faster',
        what: 'Defense structures wait less between attacks.',
        params: [pct('FloatValue0', 'Shorter wait', [15, 30, 45])],
        line: '-{0}%',
        desc: 'Defense structures wait {0}% less between attacks.' });
      fx({ cat: 'defense', script: 'AE_TowerHitSlowEnhance', en: 'Stronger stun and slow',
        what: 'When a defense hits a zombie, its stun and slow work better.',
        params: [pct('FloatValue0', 'Stronger by', [15, 30, 45])],
        line: '+{0}%',
        desc: 'Stun and slow from defense hits are {0}% stronger.' });
      fx({ cat: 'defense', script: 'AE_TowerWaveKillMorale', en: 'Morale from kills',
        what: 'After each wave of defense, recover Morale for every 5 kills, up to 10 a wave.',
        params: [num('FloatValue0', 'Morale per 5 kills', '#points', [1, 2, 3], { scale: 5 })],
        line: '+{0}',
        desc: 'After each wave, recover {0} Morale for every 5 kills, up to 10 a wave.' });
      fx({ cat: 'defense', script: 'AE_TrapBaitCapacityBonus', en: 'Bigger bait bay',
        what: 'The Auto Trap Cage holds more bait (normally 8 slots).',
        params: [num('FloatValue0', 'Extra slots', '#slots', [1, 2])],
        line: '+{0}',
        desc: 'The Auto Trap Cage bait bay gets {0|more slot} (normally 8).' });
      fx({ cat: 'defense', script: 'AE_TrapBaitMultiplier', en: 'Better bait',
        what: 'Bait works better in every trap.',
        params: [pct('FloatValue0', 'Better by', [30, 60, 90])],
        line: '+{0}%',
        desc: 'Bait works {0}% better in every trap.' });
      fx({ cat: 'defense', script: 'AE_TrapDurabilityBonus', en: 'Tougher traps',
        what: 'Traps have more max Durability.',
        params: [pct('FloatValue0', 'More Durability', [20, 40, 60])],
        line: '+{0}%',
        desc: 'Trap max Durability +{0}%.' });
      fx({ cat: 'defense', script: 'AE_TrapIntervalReduce', en: 'Traps catch sooner',
        what: 'Traps wait less between catches.',
        params: [pct('FloatValue0', 'Shorter wait', [5, 10, 15])],
        line: '-{0}%',
        desc: 'Traps wait {0}% less between catches.' });
      fx({ cat: 'defense', script: 'AE_TrapNightCapture', en: 'Better catches at night',
        what: 'From 7 PM to 7 AM, traps are more likely to catch prey.',
        params: [pct('FloatValue0', 'More likely', [15, 30])],
        line: '+{0}%',
        desc: 'From 7 PM to 7 AM, traps are {0}% more likely to catch prey.' });
      fx({ cat: 'defense', script: 'AE_TrapPreySeedBonus', en: 'Seeds from trapped prey',
        what: 'Better odds of finding seeds when you collect trapped prey.',
        params: [pct('FloatValue0', 'Better odds', [5, 10, 15])],
        line: '+{0}%',
        desc: '+{0}% chance to find seeds when you collect trapped prey.' });
      // The game starts a rat's chance to bolt at 70%, and each 0.1 also keeps rats in storage 0.5 seconds longer.
      fx({ cat: 'defense', script: 'AE_RatCatchEase', en: 'Catch rats by hand',
        what: 'Rats are less likely to bolt when you grab them, and rats in storage stay longer.',
        params: [pct('FloatValue0', 'Less likely to bolt', [10, 20, 30])],
        line: '-{0}%',
        desc: (v, zh) => say(zh, 'Rats are easier to catch by hand: the chance a rat bolts drops from 70% to {0}%, and rats in storage stay {1}s longer.', Math.max(0, 70 - v.FloatValue0), v.FloatValue0 / 20)});
      fx({ cat: 'defense', script: 'AE_EndlessTrapCost', modes: 'endless', en: 'Traps wear less',
        what: 'Each catch uses less trap Durability.',
        params: [pct('FloatValue0', 'Less wear', [30, 60, 90])],
        line: '-{0}%',
        desc: 'Each catch uses {0}% less trap Durability.' });
      fx({ cat: 'defense', script: 'AE_EndlessEarlyWaveCut', modes: 'endless', en: 'Weaker early hordes',
        what: 'For the first 10 days, zombies in hordes have less health.',
        params: [pct('FloatValue0', 'Less health', [50, 75, 90])],
        line: '-{0}%',
        desc: 'For the first 10 days, zombies in hordes have {0}% less health.' });

      // Money and trade.
      const WISH_BONUSES = [[303311, 'Wish Reward I'], [303321, 'Wish Reward II'], [303331, 'Wish Reward III']].map((w, i) => ({ v: w[0], en: w[1], zh: zhOf(w[1]) }));

      fx({ cat: 'money', script: 'AE_DroneForagingExtraTrip', en: 'More drone foraging trips',
        what: 'The drone can go foraging more times each day.',
        params: [num('FloatValue0', 'Extra trips', '#times', [1, 2])],
        line: '+{0}',
        desc: 'The drone can go foraging {0|more time} each day.' });
      fx({ cat: 'money', script: 'AE_StrangerTradeBonusGift', en: 'Gifts from trades',
        what: 'A trade can come with a small free gift.',
        params: [pct('FloatValue0', 'Chance', [15, 30, 45])],
        line: '{0}%',
        desc: 'Each trade has a {0}% chance to come with a small gift.' });
      fx({ cat: 'money', script: 'AE_StrangerTradeDealMorale', en: 'Morale from trades',
        what: 'Each trade restores some Morale.',
        params: [num('FloatValue0', 'Extra Morale', '#points', [2, 4, 6])],
        line: '+{0}',
        desc: 'Each trade restores {0} extra Morale.' });
      fx({ cat: 'money', script: 'AE_MoraleToPointBoost', en: 'Better Morale to points rate',
        what: 'At the end of each day, Morale turns into Survival Points at a better rate (normally 5 Morale for 1 point).',
        params: [num('FloatValue0', 'Less Morale per point', '', [1, 2, 3])],
        line: (v, zh) => fmt(Math.max(1, 5 - v.FloatValue0)) + ':1',
        desc: (v, zh) => say(zh, 'At the end of each day, {0} Morale turns into 1 Survival Point, down from 5.', Math.max(1, 5 - v.FloatValue0))});
      fx({ cat: 'money', script: 'AE_StockpileDailyPoints', en: 'Survival Points from stored food',
        what: 'Each day, food stored at home pays Survival Points, up to 3 a day.',
        params: [num('FloatValue0', 'Points per 500 Satiety', '#points', [1, 2, 3], { scale: 500 })],
        line: '+{0}',
        desc: 'Each day, get {0} Survival Points for every 500 Satiety of food stored at home, up to 3 a day.' });
      fx({ cat: 'money', script: 'AE_PioneerCrisisBelief', en: 'Planning Points from crises',
        what: 'Each crisis you get through gives Planning Points.',
        params: [num('IntValue0', 'Planning Points', '#points', [5, 10, 15])],
        line: '+{0}',
        desc: 'Get {0} Planning Points for each crisis you get through.' });
      fx({ cat: 'money', script: 'Annual_Bonus_0', en: 'Points now, fewer later',
        what: 'Extra Survival Points each day for 5 days, then 1 fewer each day for the next 5.',
        params: [hide('IntValue1', 302611), num('IntValue0', 'Extra points a day', '#points', [3, 6, 9])],
        line: '+{0}',
        desc: 'Get {0} extra Survival Points each day for the next 5 days, then 1 fewer each day for the 5 days after.' });
      fx({ cat: 'money', script: 'CrisisSettlementBonus', en: 'Points during a crisis',
        what: 'During a crisis, each day pays extra Survival Points.',
        params: [num('IntValue0', 'Extra points', '#points', [3, 6, 9])],
        line: '+{0}',
        desc: 'During a crisis, get {0} extra Survival Points at the end of each day.' });
      fx({ cat: 'money', script: 'Daily_Closing_Plan', en: 'Flat Survival Points each day',
        what: 'Each day pays a few more Survival Points.',
        params: [num('IntValue0', 'Extra points', '#points', [1, 2])],
        line: '+{0}',
        desc: 'Get {0} more Survival Points at the end of each day.' });
      fx({ cat: 'money', script: 'Health_Reward', en: 'Points for a healthy day',
        what: 'A day that ends with no bad statuses pays extra Survival Points.',
        params: [num('IntValue0', 'Extra points', '#points', [2, 4, 6])],
        line: '+{0}',
        desc: 'Get {0} extra Survival Points at the end of a day with no bad statuses.' });
      fx({ cat: 'money', script: 'Task_Bonus', en: 'Points for missions',
        what: 'Each mission you finish pays extra Survival Points.',
        params: [num('IntValue0', 'Extra points', '#points', [1, 2, 3])],
        line: '+{0}',
        desc: 'Get {0} extra Survival Points each time you finish a mission.' });
      // Each status in WISH_BONUSES gives 1 point for 24 hours. The game gives one per level of Wish Reward.
      fx({ cat: 'money', script: 'PostDisaster_AddWishRewardBuff', en: 'A point for each wish',
        what: 'Fulfilling a wish gives 1 extra Survival Point. The game has one of these per level of Wish Reward.',
        params: [pick('IntValue0', 'Bonus', () => WISH_BONUSES, 303311)],
        line: '+1',
        desc: 'Fulfilling a wish gives 1 extra Survival Point ({0}).' });
      fx({ cat: 'money', script: 'Buff_305810', en: 'Trade Life for points',
        what: 'Lose some Life right away to get Survival Points.',
        params: [hide('FloatValue0', -20), num('IntValue0', 'Survival Points', '#points', [5, 10, 15]), num('FloatValue1', 'Life lost', '#points', [20], { scale: -1 })],
        line: '+{0}',
        desc: 'Lose {1} Life to get {0} Survival Points.' });
      fx({ cat: 'money', script: 'Buff_305910', en: 'Trade supplies for points',
        what: 'Lose some random supplies right away to get Survival Points.',
        params: [num('IntValue0', 'Survival Points', '#points', [8, 16, 24]), num('IntValue1', 'Items lost', '#items', [3, 6, 9])],
        line: '+{0}',
        desc: 'Lose {1} random supply items to get {0} Survival Points.' });
      fx({ cat: 'money', script: 'Buff_305410', en: 'Double crisis rewards',
        what: 'Every reward for getting through a crisis is doubled. No numbers.',
        params: [],
        line: 'x2',
        desc: 'Rewards for getting through a crisis are doubled.' });

      // Camps and aid, all Endless mode.
      fx({ cat: 'camps', script: 'AE_EndlessAidCooldown', modes: 'endless', en: 'Ask for aid more often',
        what: 'Asking for aid has a shorter cooldown (normally 12 days).',
        params: [num('FloatValue0', 'Days shorter', '#days', [1, 2, 3])],
        line: '-{0}',
        desc: (v, zh) => say(zh, 'Asking for aid has a {0|day} cooldown, down from 12.', Math.max(0, 12 - v.FloatValue0))});
      fx({ cat: 'camps', script: 'AE_EndlessAidForecast', modes: 'endless', en: 'Aid requests announced early',
        what: 'Camp aid requests show up a day early, with whether they need supplies or defense. No numbers.',
        params: [],
        line: '1 day early',
        desc: 'Camp aid requests are announced a day early, with whether they need supplies or defense.' });
      fx({ cat: 'camps', script: 'AE_EndlessAidRetreat', modes: 'endless', en: 'Reinforcements draw more zombies',
        what: 'Reinforcements you call for draw away more zombies.',
        params: [pct('FloatValue0', 'More zombies', [50, 100, 150], { step: 25 })],
        line: '+{0}%',
        desc: 'Reinforcements you call for draw away {0}% more zombies.' });
      fx({ cat: 'camps', script: 'AE_EndlessCampAidRound', modes: 'endless', en: 'Camps can call for aid more',
        what: 'The Recycling Yard, East Camp and Rooftop Nursery can each call for aid more times.',
        params: [num('FloatValue0', 'Extra calls', '#times', [1, 2, 3])],
        line: '+{0}',
        desc: 'The Recycling Yard, East Camp and Rooftop Nursery can each call for aid {0|more time}.' });
      fx({ cat: 'camps', script: 'AE_EndlessCampDailyCap', modes: 'endless', en: 'Higher daily camp rewards',
        what: 'Camps can pay more each day (normally up to 3 points).',
        params: [num('FloatValue0', 'Higher cap', '#points', [1, 2, 3])],
        line: '+{0}',
        desc: (v, zh) => say(zh, 'Daily camp rewards are capped at {0|point}, up from 3.', 3 + v.FloatValue0)});
      fx({ cat: 'camps', script: 'AE_EndlessCampDailyDouble', modes: 'endless', en: 'Double camp rewards',
        what: 'Daily camp rewards double while 4 or more camps you helped are still standing. No numbers.',
        params: [],
        line: 'x2',
        desc: 'Daily camp rewards are doubled while 4 or more camps you have helped remain.' });
      fx({ cat: 'camps', script: 'AE_EndlessCampEvacPoint', modes: 'endless', en: 'More points for camp evacuations',
        what: 'Helping a camp evacuate pays more Survival Points (normally 10).',
        params: [num('FloatValue0', 'Extra points', '#points', [10, 20, 30])],
        line: '+{0}',
        desc: (v, zh) => say(zh, 'Helping a camp evacuate pays {0|Survival Point}, up from 10.', 10 + v.FloatValue0)});
      fx({ cat: 'camps', script: 'AE_EndlessCampRestock', modes: 'endless', en: 'Camps restock more',
        what: 'Stable camps restock more items each day.',
        params: [num('FloatValue0', 'Extra items', '#items', [1, 2, 3])],
        line: '+{0}',
        desc: 'Stable camps restock {0|more item} each day.' });
      fx({ cat: 'camps', script: 'AE_EndlessCrisisPoint', modes: 'endless', en: 'Points for each crisis',
        what: 'Each crisis you get through pays extra Survival Points.',
        params: [num('FloatValue0', 'Extra points', '#points', [5, 10, 15])],
        line: '+{0}',
        desc: 'Get {0} extra Survival Points each time you get through a crisis.' });
      fx({ cat: 'camps', script: 'AE_EndlessEarlyDailyPoint', modes: 'endless', en: 'Points in the first 10 days',
        what: 'For the first 10 days, each day pays extra Survival Points.',
        params: [num('FloatValue0', 'Extra points', '#points', [3, 5, 8])],
        line: '+{0}',
        desc: 'For the first 10 days, get {0} extra Survival Points at the end of each day.' });
      fx({ cat: 'camps', script: 'AE_EndlessFallDefer', modes: 'endless', en: 'Sites fall later',
        what: 'Every exploration site falls 5 days later, and shows a countdown 5 days before it falls. No numbers.',
        params: [],
        line: '5 days later',
        desc: 'All exploration sites fall 5 days later, with a countdown shown 5 days before they fall.' });
      fx({ cat: 'camps', script: 'AE_EndlessPledgeReduce', modes: 'endless', en: 'Smaller swarms from defense pledges',
        what: 'Zombie swarms drawn in by a defense pledge are smaller.',
        params: [pct('FloatValue0', 'Smaller by', [25, 50, 75])],
        line: '-{0}%',
        desc: 'Zombie swarms drawn in by a defense pledge are {0}% smaller.' });

      // Wishes and events.
      fx({ cat: 'events', script: 'Clear_Requirements', en: 'More general wishes',
        what: 'Wishes more often ask for a general kind of thing, like food or tools.',
        params: [pct('FloatValue0', 'More likely', [20, 40, 60])],
        line: '+{0}%',
        desc: '+{0}% chance that a wish asks for a general kind of thing, like food or tools.' });
      fx({ cat: 'events', script: 'Focused_Wish', en: 'More wishes',
        what: 'Wish events show up more often.',
        params: [neg('FloatValue0', 'More likely', [20, 40, 60])],
        line: '+{0}%',
        desc: 'Wish events are {0}% more likely.' });
      fx({ cat: 'events', script: 'Fortune_Favors_The_Bold', en: 'More random events',
        what: 'Random events show up more often.',
        params: [pct('FloatValue0', 'More likely', [30, 60, 90])],
        line: '+{0}%',
        desc: 'Random events are {0}% more likely.' });
      fx({ cat: 'events', script: 'Sustained_Action', en: 'Longer missions',
        what: 'Mission events last longer.',
        params: [pct('FloatValue0', 'Longer by', [50, 100, 150], { step: 25 })],
        line: '+{0}%',
        desc: 'Mission events last {0}% longer.' });
      fx({ cat: 'events', script: 'Efficient_Action', en: 'More from events',
        what: 'Finishing an event gives bigger stat rewards.',
        params: [pct('FloatValue0', 'More reward', [50, 100, 150], { step: 25 })],
        line: '+{0}%',
        desc: 'Finishing an event gives {0}% more stat rewards.' });
      fx({ cat: 'events', script: 'Excess_Return', en: 'Stats from fulfilled wishes',
        what: 'Fulfilling a wish gives extra Satiety, Morale, Stamina, Health and Life.',
        params: [
          num('FloatValue0', 'Satiety', '#points', [10, 20, 30]),
          num('FloatValue1', 'Morale', '#points', [10, 20, 30]),
          num('FloatValue2', 'Stamina', '#points', [10, 20, 30]),
          num('FloatValue3', 'Health', '#points', [10, 20, 30]),
          num('FloatValue4', 'Life', '#points', [10, 20, 30])
        ],
        line: '+{0}',
        desc: 'After you fulfill a wish: Satiety +{0}, Morale +{1}, Stamina +{2}, Health +{3}, Life +{4}.' });
      fx({ cat: 'events', script: 'Buff_306210_WishBoost', en: 'A wish every day for 3 days',
        what: 'For 3 days, a wish event shows up every day. No numbers.',
        params: [],
        line: '3 days',
        desc: 'For 3 days, a wish event shows up every day.' });
      fx({ cat: 'events', script: 'Buff_306310_AntiAnorexia', en: 'No Appetite Loss for 3 days',
        what: 'For 3 days you can\'t get Appetite Loss, but no wishes show up. No numbers.',
        params: [],
        line: '3 days',
        desc: 'For 3 days you can\'t get Appetite Loss, but no wishes show up.' });
      fx({ id: 'game:Buff_Gratitude-wish', cat: 'events', script: 'Buff_Gratitude', en: 'Wish status lasts longer',
        what: 'The status you get after fulfilling a wish lasts longer.',
        params: [hide('IntValue0', 1009), hide('IntValue1', 1017), hours('FloatValue0', 'Longer by', [2, 4, 6, 9, 12])],
        // The game's Chinese card says h too.
        line: ['+{0}h', '+{0}h'],
        desc: 'The status you get after fulfilling a wish lasts {0|hour} longer.' });
      fx({ id: 'game:Buff_Gratitude-appetite', cat: 'food', script: 'Buff_Gratitude', en: 'Shorter Appetite Loss',
        what: 'Appetite Loss wears off sooner.',
        params: [hide('IntValue0', 200), hours('FloatValue0', 'Shorter by', [1, 2, 3, 4, 5], { scale: -1 / 3600 })],
        line: '-{0}h',
        desc: 'Appetite Loss is {0|hour} shorter.' });
      fx({ cat: 'events', script: 'ExtendSatisfaction', en: 'Contentment lasts longer',
        what: 'The Contentment status lasts longer.',
        params: [hide('IntValue0', 1009), pct('FloatValue0', 'Longer by', [50, 100, 150], { step: 25 })],
        line: '+{0}%',
        desc: 'Contentment lasts {0}% longer.' });
      fx({ id: 'game:ExtendSatisfaction-fail', cat: 'events', script: 'ExtendSatisfaction', en: 'Shorter penalty for a failed wish',
        what: 'The bad status from a failed wish ends sooner.',
        params: [hide('IntValue0', 1010), neg('FloatValue0', 'Shorter by', [50, 75, 100])],
        line: '-{0}%',
        desc: 'The penalty for a failed wish is {0}% shorter.' });

      // Body and needs.
      fx({ cat: 'body', script: 'Accelerate_Recovery', en: 'Shorter illnesses',
        what: 'Illnesses wear off sooner.',
        params: [hide('IntValue0', 1), neg('FloatValue0', 'Shorter by', [25, 50, 75])],
        line: '-{0}%',
        desc: 'Illnesses are {0}% shorter.' });
      fx({ cat: 'body', script: 'Anti_Corrosion_Training', en: 'Safer expired food',
        what: 'Expired food is less likely to make you sick.',
        params: [neg('FloatValue0', 'Less likely by', [25, 50, 75])],
        line: '-{0}%',
        desc: 'Expired food is {0}% less likely to make you sick.' });
      fx({ cat: 'body', script: 'BlackoutAdaptation', en: 'Less Stamina used in outages',
        what: 'You use less Stamina while the power is out.',
        params: [hide('IntValue0', 30002), neg('FloatValue0', 'Less Stamina used', [15])],
        line: '-{0}%',
        desc: 'Use {0}% less Stamina during power outages.' });
      fx({ cat: 'body', script: 'Buff_300210_EnergyMetabolism', en: 'Slower hunger',
        what: 'Satiety drops more slowly.',
        params: [neg('FloatValue0', 'Slower by', [10, 20, 30])],
        line: '-{0}%',
        desc: 'Satiety drops {0}% slower.' });

      const CRISIS_CALM = [{ v: 305311, en: 'Calm in Crisis: 50% less Morale used' }, { v: 305611, en: 'Steady Focus: 30% less Stamina used' }];

      fx({ cat: 'body', script: 'Buff_305310', en: 'A boost when a crisis starts',
        what: 'When a crisis starts, you get a status for 1 day. Pick which one.',
        params: [pick('IntValue0', 'Status', () => CRISIS_CALM, 305311, { unknown: (v, zh) => say(zh, 'Status {0}', String(v)) })],
        line: '{0}',
        desc: 'When a crisis starts, get 1 day of {0}.' });
      fx({ cat: 'body', script: 'Buff_306410_DiseaseImmunity', en: 'No diseases for 3 days',
        what: 'For 3 days you can\'t get sick, but Life doesn\'t recover. The numbers stay as the game set them.',
        params: [],
        line: '3 days',
        desc: 'Immune to all diseases for 3 days, but Life doesn\'t recover.' });
      fx({ cat: 'body', script: 'Buff_306510', en: 'More Stamina from rest',
        what: 'For 3 days, resting gives more Stamina. It can also make Satiety drop faster.',
        params: [pct('FloatValue1', 'More Stamina from rest', [100], { step: 25 }), pct('FloatValue2', 'Satiety drops faster', [30])],
        line: '+{0}%',
        desc: (v, zh) => v.FloatValue2
          ? say(zh, 'For 3 days, resting gives {0}% more Stamina, but Satiety drops {1}% faster.', v.FloatValue1, v.FloatValue2)
          : say(zh, 'For 3 days, resting gives {0}% more Stamina.', v.FloatValue1) });
      fx({ cat: 'body', script: 'ColdAlertness', en: 'Less Stamina used when chilly',
        what: 'During a cold wave, you use less Stamina while your room is slightly cold.',
        params: [neg('FloatValue0', 'Less Stamina used', [15])],
        line: '-{0}%',
        desc: 'During a cold wave, use {0}% less Stamina in a slightly cold room.' });
      fx({ cat: 'body', script: 'DebuffFreeVigor', en: 'More Stamina with no bad statuses',
        what: 'You gain more Stamina while you have no bad statuses.',
        params: [pct('FloatValue0', 'More Stamina', [15])],
        line: '+{0}%',
        desc: 'Gain {0}% more Stamina while you have no bad statuses.' });
      fx({ cat: 'body', script: 'Fight_Fire_With_Fire', en: 'Trade Life to cure diseases',
        what: 'Lose some Life right away and get rid of every disease.',
        params: [hide('IntValue0', 1), num('FloatValue0', 'Life lost', '#points', [10], { scale: -1 })],
        line: '-{0}',
        desc: 'Lose {0} Life to get rid of every disease right away.' });
      fx({ cat: 'body', script: 'LightTravel', en: 'Faster with a light bag',
        what: 'While your bag is light, you walk 15% faster and use less Stamina.',
        params: [hide('IntValue1', 319011), num('IntValue0', 'Bag weighs under', 'g', [1000], { step: 100, stack: 'each' }), neg('FloatValue0', 'Less Stamina used', [10])],
        line: '-{1}%',
        desc: 'When your bag weighs under {0}g, walk 15% faster and use {1}% less Stamina.' });
      fx({ cat: 'body', script: 'Living_With_Illness', en: 'Lose less Life while sick',
        what: 'While you are sick, Life and Health drop more slowly. The reward card only names Life.',
        params: [hide('IntValue0', 1), neg('FloatValue0', 'Life drops slower', [25, 50, 75]), neg('FloatValue1', 'Health drops slower', [25, 50, 75])],
        line: '-{0}%',
        desc: 'While sick, Life drops {0}% slower and Health drops {1}% slower.' });
      fx({ cat: 'body', script: 'Process_Adapt', en: 'Starving hurts less',
        what: 'While Starving, you lose less Life and Health.',
        params: [hide('IntValue0', 1002), neg('FloatValue1', 'Less Life lost', [25, 50, 75]), neg('FloatValue0', 'Less Health lost', [25, 50, 75])],
        line: '-{0}%',
        desc: 'While Starving, lose {0}% less Life and {1}% less Health.' });
      fx({ cat: 'body', script: 'NightHibernation', en: 'Slower at night, slower hunger',
        what: 'You walk slower at night, but Satiety drops more slowly.',
        params: [neg('FloatValue1', 'Satiety drops slower', [10]), neg('FloatValue0', 'Walk slower at night', [20])],
        line: '-{0}%',
        desc: 'You walk {1}% slower at night, but Satiety drops {0}% slower.' });
      fx({ cat: 'body', script: 'Patience_Training', en: 'Slower hunger while Hungry',
        what: 'While Hungry, Satiety drops more slowly, but your max Satiety is lower.',
        params: [hide('IntValue0', 1001), hide('IntValue1', 1002), neg('FloatValue0', 'Slower while Hungry', [30]), num('BuffSatietyMax', 'Max Satiety lost', '#points', [10], { scale: -1 })],
        line: '-{0}%',
        desc: 'While Hungry, Satiety drops {0}% slower, but max Satiety is {1} lower.' });
      fx({ cat: 'body', script: 'PostDisaster_HealthRecovery', en: 'Faster Health recovery',
        what: 'Health recovers on its own faster.',
        params: [pct('FloatValue0', 'Faster by', [30, 60, 90])],
        line: '+{0}%',
        desc: 'Health recovers {0}% faster.' });
      fx({ cat: 'body', script: 'PostDisaster_VitalityRecovery', en: 'Faster Life recovery',
        what: 'Life recovers on its own faster.',
        params: [pct('FloatValue0', 'Faster by', [30, 60, 90])],
        line: '+{0}%',
        desc: 'Life recovers {0}% faster.' });
      fx({ cat: 'body', script: 'SleepEnergyManagement', en: 'More Stamina from night sleep',
        what: 'Sleeping at night gives more Stamina, and sleeping in the day gives less.',
        params: [pct('FloatValue1', 'More at night', [50]), neg('FloatValue0', 'Less in the day', [50])],
        line: '+{0}%',
        desc: 'Sleeping at night gives {0}% more Stamina, and sleeping in the day gives {1}% less.' });
      fx({ cat: 'body', script: 'StarvingFocus', en: 'Less Stamina used at low Satiety',
        what: 'When Satiety is very low, you use less Stamina.',
        params: [num('IntValue0', 'Satiety below', '%', [10], { stack: 'each' }), neg('FloatValue0', 'Less Stamina used', [20])],
        line: '-{1}%',
        desc: 'When Satiety is below {0}%, use {1}% less Stamina.' });

      // Morale.
      fx({ cat: 'morale', script: 'Buff_300410_EmotionManagement', en: 'Slower Morale drop',
        what: 'Morale drops more slowly.',
        params: [neg('FloatValue0', 'Slower by', [10, 20, 30])],
        line: '-{0}%',
        desc: 'Morale drops {0}% slower.' });
      fx({ cat: 'morale', script: 'Endurance_Training', en: 'Hunger hurts Morale less',
        what: 'Being Hungry costs less Morale.',
        params: [hide('IntValue0', 1001), neg('FloatValue0', 'Less Morale lost', [25, 50, 75])],
        line: '-{0}%',
        desc: 'Being Hungry costs {0}% less Morale.' });
      fx({ cat: 'morale', script: 'HearthComfort', en: 'More Morale in a warm house',
        what: 'During a cold wave, you gain more Morale while your house is heated.',
        params: [pct('FloatValue0', 'More Morale', [20])],
        line: '+{0}%',
        desc: 'During a cold wave, gain {0}% more Morale while your house is heated.' });
      fx({ cat: 'morale', script: 'AE_StockpileComfort', en: 'Morale from a full pantry',
        what: 'Each day, if your stored food adds up to 500 Satiety or more, you get extra Morale.',
        params: [num('FloatValue0', 'Extra Morale', '#points', [5])],
        line: '+{0}',
        desc: 'When your stored food adds up to 500 Satiety or more, get {0} extra Morale at the end of each day.' });
      fx({ cat: 'morale', script: 'Multitask', en: 'Morale from steady work',
        what: 'For 3 days, every full hour spent doing things gives Morale. Stopping only pauses the count.',
        params: [hide('BuffInterval', 3600), num('BuffMoraleInterval', 'Morale each hour', '#points', [3])],
        line: '+{0}',
        desc: 'For 3 days, get {0} Morale for every full hour spent doing things. Stopping only pauses the count.' });
      fx({ cat: 'morale', script: 'Passive_Abundance', en: 'Abundance from a full home',
        what: 'While your home has lots of supplies, you get the Abundance status, and Morale and Stamina keep recovering.',
        params: [hide('IntValue0', 314220), num('IntValue1', 'Starts at', '#items', [150], { step: 10, stack: 'each' }), num('IntValue3', 'Ends below', '#items', [100], { step: 10, stack: 'each' })],
        line: '{0}+',
        desc: 'With {0} or more items at home you get Abundance. It ends when you have fewer than {1}.' });

      // Statuses the game puts on you. Each one's "what" names the status.
      fx({ cat: 'status', script: 'BagOverweight', en: 'Walk slower (Encumbered)',
        what: 'The Encumbered status: you walk slower.',
        params: [neg('FloatValue0', 'Slower by', [40])],
        line: '-{0}%',
        desc: 'Walk {0}% slower.' });
      fx({ cat: 'status', script: 'BloodSeal', en: 'Lose Life when the disaster starts (Sold Blood)',
        what: 'The Sold Blood status: you lose Life right after the disaster starts. The heavier marks also give Blood Donor Weakness.',
        params: [num('BuffVitalityStart', 'Life lost', '#points', [5, 15, 25], { scale: -1 })],
        line: '-{0}',
        desc: 'Lose {0} Life right after the disaster starts.' });
      fx({ cat: 'status', script: 'BloodWeak', en: 'Slower recovery (Blood Donor Weakness)',
        what: 'The Blood Donor Weakness status: every stat recovers more slowly.',
        params: [neg('FloatValue0', 'Slower by', [25, 30])],
        line: '-{0}%',
        desc: 'All stats recover {0}% slower.' });
      fx({ cat: 'status', script: 'Buff20011', en: 'Stamina doesn\'t drop (Energy Drink)',
        what: 'The Energy Drink rush: Stamina doesn\'t drop for a while. The numbers stay as the game set them.',
        params: [],
        line: 'No Stamina drop',
        desc: 'Stamina doesn\'t drop.' });
      fx({ cat: 'status', script: 'Buff20012', en: 'Stamina drops twice as fast (Energy Drink side effects)',
        what: 'The Energy Drink side effects: Stamina drops twice as fast for a while. The numbers stay as the game set them.',
        params: [],
        line: 'x2 Stamina drop',
        desc: 'Stamina drops twice as fast.' });
      fx({ cat: 'status', script: 'Buff_1300_Satiated', en: 'Work faster, eat more (Well-Fed)',
        what: 'The Well-Fed status: you work faster and Morale and Stamina recover faster, but Satiety drops faster.',
        params: [pct('FloatValue3', 'Work faster', [10]), pct('FloatValue0', 'Satiety drops faster', [30]), pct('FloatValue1', 'Morale recovers faster', [20]), pct('FloatValue2', 'Stamina recovers faster', [20])],
        line: '+{0}%',
        desc: 'Work {0}% faster, but Satiety drops {1}% faster. Morale recovers {2}% faster and Stamina {3}% faster.' });
      fx({ cat: 'status', script: 'Buff_CondOnOtherBuff', en: 'No losses from the outbreak',
        what: 'Fever Reducing and Anti-Infection give you this status. While you have it, the disease outbreak costs you no stats. The numbers stay as the game set them.',
        params: [],
        line: 'No outbreak losses',
        desc: 'The disease outbreak costs you no stats.' });
      fx({ cat: 'status', script: 'Child_Dismay', en: 'Gain less (Depressed)',
        what: 'The Depressed status: you gain less Satiety and Stamina.',
        params: [neg('FloatValue0', 'Less Satiety gained', [10]), neg('FloatValue1', 'Less Stamina gained', [10])],
        line: '-{0}%',
        desc: 'Gain {0}% less Satiety and {1}% less Stamina.' });
      fx({ cat: 'status', script: 'Child_Dying', en: 'Gain less, walk slower (Critical)',
        what: 'The Critical status: lower max Stamina, less Satiety, Morale and Stamina gained, and slower walking.',
        params: [num('IntValue0', 'Max Stamina lost', '#points', [10], { scale: -1 }), neg('FloatValue0', 'Less Satiety gained', [10]),
          neg('FloatValue1', 'Less Morale gained', [10]), neg('FloatValue2', 'Less Stamina gained', [10]), neg('BuffSpeed', 'Walk slower', [30])],
        line: '-{1}%',
        desc: 'Max Stamina {0} lower. Gain {1}% less Satiety, {2}% less Morale and {3}% less Stamina. Walk {4}% slower.' });
      fx({ cat: 'status', script: 'Child_ExtremeFatigue', en: 'Lose Life, walk slower (Exhausted)',
        what: 'The Exhausted status: less Satiety, Morale and Life gained, Life lost every hour, and slower walking.',
        params: [hide('IntValue0', 3600), neg('FloatValue0', 'Less Satiety gained', [10]), neg('FloatValue1', 'Less Morale gained', [10]),
          neg('FloatValue3', 'Less Life gained', [10]), num('FloatValue4', 'Life lost each hour', '#points', [2], { scale: -1 }), neg('BuffSpeed', 'Walk slower', [30])],
        line: '-{3}',
        desc: 'Gain {0}% less Satiety, {1}% less Morale and {2}% less Life. Lose {3} Life every hour. Walk {4}% slower.' });
      fx({ cat: 'status', script: 'Child_ExtremeHunger', en: 'Lose Life, walk slower (Starving)',
        what: 'The Starving status: you lose Life every 2 hours and walk slower.',
        params: [hide('IntValue0', 7200), num('FloatValue2', 'Life lost every 2 hours', '#points', [6], { scale: -1 }), neg('BuffSpeed', 'Walk slower', [30])],
        line: '-{0}',
        desc: 'Lose {0} Life every 2 hours. Walk {1}% slower.' });
      fx({ cat: 'status', script: 'Child_Fatigue', en: 'Gain less (Fatigued)',
        what: 'The Fatigued status: you gain less Satiety, Morale and Life.',
        params: [neg('FloatValue0', 'Less Satiety gained', [10]), neg('FloatValue1', 'Less Morale gained', [10]), neg('FloatValue3', 'Less Life gained', [10])],
        line: '-{0}%',
        desc: 'Gain {0}% less Satiety, {1}% less Morale and {2}% less Life.' });
      fx({ cat: 'status', script: 'Child_Obesity', en: 'Walk slower, get hungry faster (Overweight)',
        what: 'The Overweight status: you walk slower and Satiety drops faster, but eating also gives Morale.',
        params: [neg('FloatValue0', 'Walk slower', [50]), pct('FloatValue1', 'Morale from eating', [20]), pct('FloatValue2', 'Satiety drops faster', [50])],
        line: '-{0}%',
        desc: 'Walk {0}% slower. Eating gives Morale equal to {1}% of the Satiety it gives. Satiety drops {2}% faster.' });
      fx({ cat: 'status', script: 'Child_Subhealth', en: 'Lower max Life and Stamina (Weakened)',
        what: 'The Weakened status: max Life and max Stamina are lower.',
        params: [num('IntValue0', 'Max Life lost', '#points', [10], { scale: -1 }), num('IntValue1', 'Max Stamina lost', '#points', [10], { scale: -1 })],
        line: '-{0}',
        desc: 'Max Life {0} lower and max Stamina {1} lower.' });
      fx({ cat: 'status', script: 'Energetic', en: 'More Morale gained',
        what: 'You gain more Morale.',
        params: [pct('FloatValue0', 'More Morale', [50])],
        line: '+{0}%',
        desc: 'Gain {0}% more Morale.' });
      fx({ cat: 'status', script: 'Excited', en: 'Higher Morale target (Excited)',
        what: 'The Excited status. It adds this number to a Morale target the game keeps. What that target changes is not known yet.',
        params: [num('IntValue0', 'Morale target', '#points', [30])],
        line: '+{0}',
        desc: 'Morale target +{0}.' });
      fx({ cat: 'status', script: 'ExpiredFood', en: 'A food poisoning symptom',
        what: 'The Food Poisoning status: you get one symptom at random, such as Diarrhea, Stomachache, Vomiting, Fever or Poisoned. The numbers stay as the game set them.',
        params: [],
        line: '1 symptom',
        desc: 'Get one food poisoning symptom at random.' });
      fx({ cat: 'status', script: 'FullStomach', en: 'Less Satiety from some food',
        what: 'One kind of food gives less Satiety. Which kind is not known yet.',
        params: [neg('FloatValue0', 'Less Satiety', [50])],
        line: '-{0}%',
        desc: 'That food gives {0}% less Satiety.' });
      fx({ cat: 'status', script: 'FurnitureDurabilityMax', en: 'Tougher furniture (Durable)',
        what: 'The Durable status: furniture has more max durability.',
        params: [num('IntValue0', 'Extra durability', '', [50, 100, 200], { step: 10 })],
        line: '+{0}',
        desc: 'Furniture max durability +{0}.' });
      fx({ cat: 'status', script: 'IvyShield', en: 'Vine shield (Vine Transplant)',
        what: 'The Vine Transplant status: thorny vines form a shield, and zombies that bite it take damage. Its other two numbers stay as the game set them.',
        params: [num('IntValue0', 'Shield', '#points', [300], { step: 50 })],
        line: '{0}',
        desc: 'A {0} point vine shield.' });
      fx({ cat: 'status', script: 'Life_Movement', en: 'Max Life and more gains (Athlete)',
        what: 'The Athlete status: higher max Life, and you gain more Health and Stamina.',
        params: [num('IntValue0', 'Max Life', '#points', [10]), pct('FloatValue0', 'More Health', [100], { step: 25 }), pct('FloatValue1', 'More Stamina', [50], { step: 25 })],
        line: '+{0}',
        desc: 'Max Life +{0}. Gain {1}% more Health and {2}% more Stamina.' });
      fx({ cat: 'status', script: 'PoorAppetite', en: 'Appetite Loss',
        what: 'The Appetite Loss status, as the game sets it. No numbers.',
        params: [],
        line: 'Appetite Loss',
        desc: 'You get Appetite Loss.' });
      fx({ cat: 'status', script: 'Sweets', en: 'Health lost when you sleep (Sweets)',
        what: 'The Sweets status: if you sleep while you have it, you lose Health.',
        params: [num('FloatValue0', 'Health lost', '#points', [3], { scale: -1 })],
        line: '-{0}',
        desc: 'Lose {0} Health when you sleep.' });
      fx({ cat: 'status', script: 'RiotTrampling', en: 'Lose Morale and Stamina at once',
        what: 'You lose Morale and Stamina right away. The game has no text for it.',
        params: [num('BuffMoraleStart', 'Morale lost', '#points', [10], { scale: -1 }), num('BuffStaminaStart', 'Stamina lost', '#points', [20], { scale: -1 })],
        line: '-{0}',
        desc: 'Lose {0} Morale and {1} Stamina right away.' });
      fx({ cat: 'money', script: 'PostDisaster_AddSurvivalPointsByLayer', en: 'Survival Points each day',
        what: 'You get extra Survival Points at the end of each day. The Wish Reward statuses give it.',
        params: [num('IntValue0', 'Extra points', '#points', [1, 2, 3])],
        line: '+{0}',
        desc: 'Get {0|extra Survival Point} at the end of each day.' });
      fx({ cat: 'status', script: 'SymptomForcedAction', en: 'Lose Satiety and Stamina (Vomiting)',
        what: 'The Vomiting status: you lose Satiety and Stamina every 3 hours and sometimes stop to throw up.',
        params: [hide('BuffInterval', 10800), num('BuffSatietyInterval', 'Satiety lost', '#points', [3], { scale: -1 }), num('BuffStaminaInterval', 'Stamina lost', '#points', [3], { scale: -1 })],
        line: '-{0}',
        desc: 'Lose {0} Satiety and {1} Stamina every 3 hours.' });
      fx({ cat: 'status', script: 'SymptomForcedToiletAction', en: 'Lose Satiety (Diarrhea)',
        what: 'The Diarrhea status: you lose Satiety every 3 hours and sometimes have to run to the toilet.',
        params: [hide('BuffInterval', 10800), num('BuffSatietyInterval', 'Satiety lost', '#points', [3], { scale: -1 })],
        line: '-{0}',
        desc: 'Lose {0} Satiety every 3 hours.' });

      // The game's watchers for low stats: each adds a status when the stat falls to one level and takes it off once
      // the stat is back up to another.
      [
        ['Passive_Hunger', 1001, 30, 'Hungry at low Satiety',
          'Adds the Hungry status when Satiety falls low, and takes it off once Satiety is back up.',
          'Hungry starts when Satiety is {0} or lower and ends when it is back to {1} or higher.'],
        ['Passive_Dismay', 1003, 30, 'Depressed at low Morale',
          'Adds the Depressed status when Morale falls low, and takes it off once Morale is back up.',
          'Depressed starts when Morale is {0} or lower and ends when it is back to {1} or higher.'],
        ['Passive_Fatigue', 1004, 10, 'Fatigued at low Stamina',
          'Adds the Fatigued status when Stamina falls low, and takes it off once Stamina is back up.',
          'Fatigued starts when Stamina is {0} or lower and ends when it is back to {1} or higher.'],
        ['Passive_Subhealth', 1006, 30, 'Weakened at low Health',
          'Adds the Weakened status when Health falls low, and takes it off once Health is back up.',
          'Weakened starts when Health is {0} or lower and ends when it is back to {1} or higher.'],
        ['Passive_Dying', 1007, 15, 'Critical at low Life',
          'Adds the Critical status when Life falls low, and takes it off once Life is back up.',
          'Critical starts when Life is {0} or lower and ends when it is back to {1} or higher.']
      ].forEach(w => {
        fx({ cat: 'status', script: w[0], en: w[3], what: w[4],
          params: [hide('IntValue0', w[1]), num('IntValue1', 'Starts at or below', '', [w[2]], { stack: 'each' }), num('IntValue2', 'Ends at or above', '', [w[2]], { stack: 'each' })],
          line: '{0} or less',
          desc: w[5] });
      });
      [
        ['Passive_ExtremeHunger', 1002, 'Starving at 0 Satiety',
          'Adds the Starving status when Satiety hits 0, and takes it off once it is above 0. The numbers stay as the game set them.',
          'Starving starts when Satiety hits 0 and ends once it is above 0.'],
        ['Passive_ExtremeFatigue', 1005, 'Exhausted at 0 Stamina',
          'Adds the Exhausted status when Stamina hits 0, and takes it off once it is above 0. The numbers stay as the game set them.',
          'Exhausted starts when Stamina hits 0 and ends once it is above 0.']
      ].forEach(w => {
        fx({ cat: 'status', script: w[0], en: w[2], what: w[3],
          params: [hide('IntValue0', w[1])],
          line: 'at 0',
          desc: w[4] });
      });
      fx({ cat: 'status', script: 'Passive_Obesity', en: 'Overweight at high Satiety',
        what: 'Adds the Overweight status while Satiety stays high, and takes it off once Satiety stays lower.',
        params: [hide('IntValue0', 1008), num('IntValue1', 'Starts at or above', '', [70], { stack: 'each' }), num('IntValue3', 'Ends below', '', [70], { stack: 'each' })],
        line: '{0} or more',
        desc: 'Overweight starts when Satiety stays at {0} or higher and ends when it stays below {1}.' });
      fx({ cat: 'status', script: 'Passive_Satiated', en: 'Well-Fed at high Satiety',
        what: 'Adds the Well-Fed status when Satiety is high, and takes it off once Satiety drops.',
        params: [hide('IntValue0', 1300), num('IntValue1', 'Starts at or above', '', [80], { stack: 'each' }), num('IntValue3', 'Ends below', '', [60], { stack: 'each' })],
        line: '{0} or more',
        desc: 'Well-Fed starts when Satiety is {0} or higher and ends when it is below {1}.' });
      fx({ cat: 'status', script: 'Passive_ColdFever', en: 'Chance of High Temperature in the cold',
        what: 'Staying out in the cold during a cold wave can give you High Temperature.',
        params: [hide('IntValue0', 1110), pct('FloatValue0', 'Chance', [50])],
        line: '{0}%',
        desc: '{0}% chance to get High Temperature from the cold.' });
      fx({ cat: 'status', script: 'Passive_ColdSickness', en: 'Chance of Wind Chill in the cold',
        what: 'Going without heat during a cold wave can give you Wind Chill.',
        params: [hide('IntValue0', 1116), pct('FloatValue0', 'Chance', [60])],
        line: '{0}%',
        desc: '{0}% chance to get Wind Chill from the cold.' });
      fx({ cat: 'status', script: 'Passive_Warmth', en: 'Cold wave statuses from room heat',
        what: 'During a cold wave, sets your cold status from how warm your room is: Warm, Comfortable, Slight Chill or Freezing. Heating takes off Freezing and Wind Chill. The numbers stay as the game set them.',
        params: [],
        line: 'Cold wave',
        desc: 'During a cold wave, your status follows how warm your room is.' });
      const FX_BY_ID = {};

      const picksOf = f => f.params.filter(p => p.type === 'pick');

      const numsOf = f => f.params.filter(p => p.type === 'num');

      const hidesOf = f => f.params.filter(p => p.type === 'hide');

      const fieldName = (g, p) => p.dyn ? p.dyn(g) : p.key;

      const display = (p, raw) => (isNum(raw) ? raw : 0) * p.scale + p.add;

      function toRaw(p, field, shownValue) {
        const raw = (shownValue - p.add) / p.scale;

        return INT_FIELD.test(field) ? Math.round(raw) : Math.round(raw * 1e6) / 1e6;
      }

      // A level past the effect's own defaults keeps climbing by the last step. Where levels add up, every level starts
      // at the first value, since the levels below it already count; only a number the highest level sets climbs.
      function defaultAt(p, i) {
        const def = T.levelsAddUp && p.stack !== 'max' ? p.def.slice(0, 1) : p.def;
        const last = def[def.length - 1];
        const step = def.length > 1 ? last - def[def.length - 2] : 0;
        const v = i < def.length ? def[i] : last + step * (i - def.length + 1);

        return Math.max(p.min, round2(v));
      }

      function match(script, values) {
        const found = FX.find(f => f.pickable && T.isAvailable(f) && f.scripts.indexOf(script) >= 0 &&
          hidesOf(f).every(p => sameVal(values[p.key], p.def)) && (!f.test || f.test(values)));

        return found || rawFx(script);
      }

      const rawCache = {};

      const FIELD_RANK = k => /^(IntValue|FloatValue)\d/.test(k) ? 0 : /^Buff/.test(k) ? 1 : 2;

      function prettyScript(script) {
        return script.replace(/^(AE_|PostDisaster_|PreDisaster_|Buff_)/, '').replace(/_?\d{4,}_?/g, ' ').replace(/([a-z])([A-Z])/g, '$1 $2').replace(/_/g, ' ').trim() || script;
      }

      // The boxes of an effect with no name are numbered from 1 in the order they show.
      const rawLabel = i => ({ en: say(false, 'Number {0}', i + 1), zh: say(true, 'Number {0}', i + 1) });

      const RAW_NOTE = both('This effect has no name yet. Its boxes hold the numbers as the game stores them, and the game\'s card text says what they do.');

      const unitText = (p, zh) => p.unit ? p.unit[zh ? 1 : 0] : '';

      // A reward level's card text and the reward's line of values per level, both languages, for the percent check.
      const cardText = (t, l) => [normText(l.desc), normText(t.levelText)].map(x => x ? x.en + ' ' + x.zh : '').join(' ');

      // A fraction is shown as a percent when every card that sets it writes it as one (0.3 where the card says 30%).
      function readsAsPercent(k, uses) {
        const set = uses.filter(u => isNum(u.l.values[k]) && u.l.values[k] !== 0);

        if (INT_FIELD.test(k) || !set.length) return false;

        // The number has to stand alone, so 5% never matches inside "15%".
        return set.every(u => new RegExp('(^|[^0-9.])' + fmt(Math.abs(u.l.values[k] * 100)).replace(/\./g, '\\.') + '%').test(u.text));
      }

      // A game script with no friendly name: its numbers are the raw fields the game's rewards set, and its "what" is
      // the first of those rewards' card text.
      function rawFx(script) {
        if (rawCache[script]) return rawCache[script];

        const users = T.st.game.filter(t => t.levels.some(l => l.script === script));
        const uses = [].concat.apply([], users.map(t => t.levels.filter(l => l.script === script).map(l => ({ l, text: cardText(t, l) }))));
        const seen = new Set();

        uses.forEach(u => Object.keys(u.l.values).forEach(k => { if (isNum(u.l.values[k])) seen.add(k); }));

        const keys = Array.from(seen).sort((a, b) => FIELD_RANK(a) - FIELD_RANK(b) || (a < b ? -1 : a > b ? 1 : 0)).slice(0, 4);
        const firstLevels = users.length ? users[0].levels.filter(l => l.script === script) : [];
        const params = keys.map((k, i) => {
          const all = uses.map(u => u.l.values[k]).filter(isNum);
          const label = rawLabel(i);
          const def = firstLevels.length ? firstLevels.map(l => isNum(l.values[k]) ? l.values[k] : 0) : [0];

          if (readsAsPercent(k, uses)) return pct(k, label.en, label.zh, def.map(v => round2(v * 100)), { min: -Infinity });

          return num(k, label.en, label.zh, ['', ''], def, { step: all.every(v => Math.floor(v) === v) ? 1 : 0.05, min: -Infinity });
        });
        const card = uses.length ? normText(uses[0].l.desc) : null;
        const name = prettyScript(script);
        const made = {
          id: 'raw:' + script, src: 'game', cat: 'raw', script, scripts: [script], raw: true, pickable: true, modes: 'both',
          usedBy: [], finishes: [], en: name, zh: name,
          what: card ? [card.en || card.zh, card.zh || card.en] : both('A game effect with no name yet. No reward in the game uses it.'),
          params,
          line: (v, zh) => sayList(zh, '{0}, {1}', params.map(p => fmt(v[p.key]) + unitText(p, zh))),
          desc: (v, zh) => sayList(zh, '{0}, {1}', params.map(p => say(zh, '{0}: {1}', zh ? p.zh : p.en, fmt(v[p.key]) + unitText(p, zh))))
        };

        rawCache[script] = made;

        return made;
      }

      // Up to three game rewards that run this effect, as their cards word it: the text at the first level that runs
      // it, then the reward's values per level, or the last level's text when the reward has no such line.
      function gameCards(f) {
        const ids = Array.from(new Set(f.finishes.concat(f.usedBy))).filter(id => T.st.byId[id]).slice(0, 3);

        return ids.map(id => {
          const t = T.st.byId[id];
          const runs = t.levels.filter(l => f.scripts.indexOf(l.script) >= 0);
          const firstLevel = runs[0] || t.levels[0] || {};
          const lastLevel = runs.length > 1 ? runs[runs.length - 1] : null;
          const desc = normText(firstLevel.desc);
          const last = lastLevel ? normText(lastLevel.desc) : null;

          return {
            name: normText(t.name),
            desc,
            byLevel: normText(t.levelText),
            last: last && desc && (last.en !== desc.en || last.zh !== desc.zh) ? last : null,
            lastAt: lastLevel ? t.levels.indexOf(lastLevel) + 1 : 0
          };
        }).filter(c => c.desc);
      }

      function gameCardsHtml(f) {
        const lang = T.st.lang;
        const cards = gameCards(f);
        const extra = c => {
          if (c.byLevel) return Lf('By level: {0}', textIn(c.byLevel, lang));

          if (c.last) return Lf('Level {0}: {1}', c.lastAt, textIn(c.last, lang));

          return '';
        };

        if (!cards.length) return '';

        return '<h4>' + L('What the game says') + '</h4>' + cards.map(c => '<div class="fxd-gc">' +
          '<div class="n">' + esc(textIn(c.name, lang)) + '</div><div class="d">' + esc(textIn(c.desc, lang)) + '</div>' +
          (extra(c) ? '<div class="m">' + esc(extra(c)) + '</div>' : '') + '</div>').join('');
      }

      const cat = { list: [], icons: [], defaultIcon: { icon: '', unityIcon: '' } };

      // The talents' own images, for a plugin that sends no icon list of its own.
      function talentIcons() {
        const seen = new Set();
        const icons = [];

        T.st.game.forEach(t => {
          if (!t.icon || seen.has(t.icon)) return;

          seen.add(t.icon);
          icons.push({ icon: t.icon, unityIcon: t.unityIcon, group: REWARD_ICONS });
        });

        return icons;
      }

      function fxIcon(f) {
        if (f.icon) return f.icon;

        const tid = f.usedBy[0] || f.finishes[0];
        const t = tid ? T.st.byId[tid] : null;

        return t && t.icon ? t.icon : cat.defaultIcon.icon;
      }

      const fxName = (f, zh) => hasKey(packWords(), f.en) ? packWords()[f.en] : zh ? f.zh : f.en;

      const fromRoot = path => String(path || '').replace(/^(\.\.\/)+/, '');

      // A New Loop Plus effect runs no game script, so it has no game row to start from: ''.
      const scriptOfGive = give => give.effect.indexOf(GAME_PREFIX) === 0 ? give.effect.slice(GAME_PREFIX.length) : '';

      // Fields the effect does not show but this reward sets apart from the row the plugin copies; kept as they are.
      function fixedFrom(g, v0) {
        const f = g.fx;
        const covered = new Set(numsOf(f).map(p => fieldName(g, p)).concat(hidesOf(f).map(p => p.key), picksOf(f).filter(p => !p.virtual).map(p => p.key)));
        const tpls = [T.tplValues(g.script, g.tid, 1), T.firstTpl(g.script)];
        const keys = new Set(Object.keys(v0));
        const fixed = {};

        tpls.forEach(t => Object.keys(t).forEach(k => keys.add(k)));
        keys.forEach(k => {
          if (covered.has(k)) return;

          if (f.zeroOthers && f.zeroOthers(k, g) && isEmptyVal(v0[k])) return;

          if (!tpls.some(t => !sameVal(t[k], v0[k]))) return;

          const tpl = tpls.find(t => k in t);

          fixed[k] = k in v0 ? clone(v0[k]) : zeroOf(tpl ? tpl[k] : 0);
        });

        return fixed;
      }

      // A give the tab may edit is one it would write back exactly as it found it.
      function roundTrips(g, vals, count) {
        const out = T.writeGive(g, count);

        return range(count).every(i => {
          const made = T.effectValues(out, g.tid, i);
          const want = vals[Math.min(i, vals.length - 1)];

          return allKeys(made, want).every(k => sameVal(made[k], want[k]));
        });
      }

      const isEditable = e => !e.frozen;

      const isAutoOn = e => e.autoText && e.gives.length > 0 && e.gives.every(g => !g.fx.raw) && !e.givesLocked;

      const showsAuto = e => isAutoOn(e) && e.touched;

      function valsOf(g, i) {
        const v = Object.assign({}, g.pick);

        numsOf(g.fx).forEach(p => {
          const per = g.per[p.key];

          v[p.key] = per[Math.min(i, per.length - 1)];
        });

        return v;
      }

      const autoLine = (g, i, zh) => g.fx.line(valsOf(g, i), zh);

      function autoLevelText(e, zh) {
        return range(e.levels.length).map(i => sayList(zh, '{0}, {1}', e.gives.map(g => autoLine(g, i, zh)))).join(' / ');
      }

      // Where levels add up, a level's card also says what the player has in total, after each effect's own sentence.
      function autoDesc(e, i, zh) {
        const withTotals = i > 0 && addsUp(e);

        return sayList(zh, '{0} {1}', e.gives.map(g => {
          const desc = g.fx.desc(valsOf(g, i), zh, g.fx.params);

          return withTotals ? withTotal(g, i, zh, desc) : desc;
        }));
      }

      // The card text a tab wrote before cards named their totals, so a tab can still tell it made that text itself.
      const plainDesc = (e, i, zh) => sayList(zh, '{0} {1}', e.gives.map(g => g.fx.desc(valsOf(g, i), zh, g.fx.params)));

      function withTotal(g, i, zh, desc) {
        const total = g.fx.line(totalVals(g, i), zh);

        if (total === autoLine(g, i, zh)) return desc;

        return say(zh, '{0} In total: {1}.', desc, total);
      }

      // A tab sets T.levelsAddUp when each level is a reward of its own that adds to the ones below it (More Rewards).
      // Then a level's total is that level and every level before it, combined the way each number stacks.
      function addsUp(e) {
        if (!T.levelsAddUp || e.givesLocked || !e.gives.length) return false;

        return e.gives.every(g => !g.fx.raw) && e.gives.some(g => numsOf(g.fx).length > 0);
      }

      // The game combines the raw values in the file, so the total is worked out on those and shown like the levels.
      function totalVals(g, i) {
        const v = Object.assign({}, g.pick);

        numsOf(g.fx).forEach(p => {
          const per = g.per[p.key];
          const shownAt = range(i + 1).map(j => per[Math.min(j, per.length - 1)]);
          const raws = shownAt.map(x => (x - p.add) / p.scale);

          if (p.stack === 'each') v[p.key] = shownAt[i];
          else if (p.stack === 'max') v[p.key] = shownAt.reduce((a, b) => Math.max(a, b));
          else if (p.stack === 'times') v[p.key] = round2(display(p, raws.reduce((a, b) => a * b, 1)));
          else v[p.key] = round2(display(p, raws.reduce((a, b) => a + b, 0)));
        });

        return v;
      }

      const totalText = (e, i, zh) => sayList(zh, '{0}, {1}', e.gives.map(g => g.fx.line(totalVals(g, i), zh)));

      const baseText = (e, key) => e.base ? e.base[key] : null;

      const nameOf = (e, lang) => shown(e.name, baseText(e, 'name'), lang) || ('#' + e.id);

      function descOf(e, i, lang) {
        const l = e.levels[i];

        if (showsAuto(e)) return autoDesc(e, i, lang === 'zh');

        if (!l) return '';

        return textIn(l.desc, lang) || textIn(e.description, lang) || textIn(l.gameDesc, lang);
      }

      const hasLevelDescs = e => e.levels.some(l => !!l.desc);

      const entryOf = id => T.st.entries.find(e => e.id === id && !e.removed) || null;

      const entryOrGhost = id => entryOf(id) || T.ghostOf(id);

      function levelCount(id) {
        const e = entryOrGhost(id);

        return e ? e.levels.length : 0;
      }

      function markChanged(e) {
        e.touched = true;
        T.st.dirty = true;
      }

      function givesChanged(e) {
        e.givesTouched = true;
        markChanged(e);

        if (!e.autoManual && !e.autoText) e.autoText = e.gives.every(g => !g.fx.raw);
      }

      // Turns a game reward that is not in the file into one that is, so it can be edited.
      function adopt(id) {
        const e = T.ghostOf(id);

        if (!e) return null;

        delete T.st.ghosts[id];
        T.st.entries.push(e);
        markChanged(e);

        return e;
      }

      // Reset drops this tab's changes to a game reward; a reward of your own is deleted. Either way it leaves the file.
      function resetOrDelete(e) {
        if (e.rawIndex >= 0) e.removed = true;
        else T.st.entries.splice(T.st.entries.indexOf(e), 1);

        T.st.dirty = true;
      }

      const nextStep = arr => {
        const n = arr.length;
        const last = arr[n - 1];

        return n > 1 ? last + (last - arr[n - 2]) : last;
      };

      function setGive(e, f, gi) {
        const g = T.makeGive(f, '', e.id, null, e.levels.length);

        if (gi >= 0 && gi < e.gives.length) e.gives[gi] = g;
        else e.gives.push(g);

        givesChanged(e);

        return g;
      }

      // A pick that chooses the script (a skill) or the field (a stat) starts the effect's row afresh.
      function setPick(e, g, key, value) {
        const p = picksOf(g.fx).find(x => x.key === key);

        if (!p) return;

        g.pick[key] = value;

        if (p.virtual) {
          g.script = g.fx.scriptOf ? g.fx.scriptOf(g) : g.script;
          g.fixed = {};

          if (g.fx.init) g.fx.init(g, T.tplValues(g.script, g.tid, 1));
        }

        givesChanged(e);
      }

      function writeText(own, fallback) {
        const fb = fallback || { en: '' };
        const en = (own && own.en) || fb.en || (own && own.zh) || '';
        const zh = (own && own.zh) || fb.zh || (own && own.en) || '';

        return en || zh ? { en, zh } : undefined;
      }

      function saved(ok, msg) {
        if (ok && T.st.pending) {
          T.st.file = T.st.pending;
          T.buildEntries(T.st.sel);
        }

        T.st.pending = null;
        T.toast(esc(msg || ''));
        T.render();
      }

      function discard() {
        T.buildEntries(T.st.sel);
        T.render();
      }

      function send(msg) {
        try { window.vuplex.postMessage(T.PREFIX + msg); } catch (e) {}
      }

      const numText = v => String(Math.round((isNum(v) ? v : 0) * 10000) / 10000);

      const unitOf = p => p.unit ? L(p.unit[0], p.unit[1]) : '';

      const tag = (cls, en, zh) => '<span class="tg ' + cls + '">' + L(en, zh) + '</span>';

      const isGhost = e => !!e && !entryOf(e.id);

      // The list: every reward or only the changed ones, then only those the search finds. They come in number order,
      // or in the order the tab sets with T.compareIds, so Up, Down and Enter in the search box follow the rows
      // the way they are drawn.
      const byNumber = (a, b) => a - b;

      // The rewards the view holds before the search: every reward, or only the file's.
      const viewIds = () => T.st.view === 'all' ? T.allIds() : T.st.entries.filter(e => !e.removed).map(e => e.id);

      function listIds() {
        const ids = viewIds();
        const words = searchWords();
        const found = words.length ? ids.filter(id => matchesSearch(id, words)) : ids;

        return found.slice().sort(T.compareIds || byNumber);
      }

      // ---- Searching the list ----

      const searchWords = () => String(T.st.q || '').toLowerCase().split(/\s+/).filter(w => w);

      // A search looks through the reward's number, its name, every level's text and what it gives, in both languages.
      // An unchanged reward keeps its text, so typing does not put 400 of them together on every key.
      const searchTexts = new WeakMap();

      function searchText(id) {
        const e = entryOrGhost(id);

        if (!e) return String(id);

        const kept = searchTexts.get(e);

        if (kept) return kept;

        const text = searchTextOf(id, e);

        if (isGhost(e)) searchTexts.set(e, text);

        return text;
      }

      function searchTextOf(id, e) {
        const parts = [String(id), nameOf(e, 'en'), nameOf(e, 'zh')];

        range(e.levels.length).forEach(i => parts.push(descOf(e, i, 'en'), descOf(e, i, 'zh')));
        e.gives.forEach(g => parts.push(fxName(g.fx, false), fxName(g.fx, true)));

        if (T.searchExtra) parts.push(T.searchExtra(e));

        return parts.join(' ').toLowerCase();
      }

      function matchesSearch(id, words) {
        const text = searchText(id);

        return words.every(w => text.indexOf(w) >= 0);
      }

      const SEARCH_ICON = '<svg width="15" height="15" viewBox="0 0 16 16" aria-hidden="true"><circle cx="6.5" cy="6.5" r="5" fill="none" stroke="currentColor" stroke-width="2"/><path d="M10.5 10.5l4.5 4.5" stroke="currentColor" stroke-width="2"/></svg>';

      function searchHtml() {
        const q = T.st.q || '';

        return '<div class="srch">' + SEARCH_ICON +
          '<input data-a="rq" value="' + esc(q) + '" placeholder="' + esc(L('Search names and descriptions')) + '" spellcheck="false" autocomplete="off">' +
          '<span class="clr' + (q ? '' : ' is-hid') + '" data-a="rqx" title="' + esc(L('Clear the search')) + '">&#x2715;</span></div>';
      }

      // Shown in place of the rows when the search finds nothing.
      function noMatchHtml() {
        const q = esc(T.st.q || '');
        const all = T.st.view !== 'all' ? '<br><span class="gbtn dim" data-a="view" data-v="all">' + L('Search all rewards') + '</span>' : '';

        return '<div class="nomatch">' + Lf('Nothing matches "{0}".', '<b>' + q + '</b>') + all + '</div>';
      }

      // Typing in the search box redraws only the list, so the box keeps its focus and what is typed in it.
      function refreshList() {
        const root = T.st.root;
        const list = root ? root.querySelector('[data-list]') : null;
        const clr = root ? root.querySelector('.srch .clr') : null;

        if (clr) clr.classList.toggle('is-hid', !T.st.q);

        if (!list) return;

        if (T.listView) {
          // A search shows its first finds, not the reward that is open.
          drawList(Object.assign(T.listView(), { at: -1 }), true);

          return;
        }

        list.innerHTML = T.rowsHtml();
        list.scrollTop = 0;
      }

      // ---- Drawing only what changed ----

      const ROWS_AT_ONCE = 40;
      const ICONS_AT_ONCE = 90;
      const MORE_WITHIN = 600;

      const setHidden = (el, isHidden) => { if (el.hidden !== isHidden) el.hidden = isHidden; };

      function setHtml(el, html) {
        if (el.__html === html) return false;

        el.__html = html;
        el.innerHTML = html;

        return true;
      }

      // Fills a box with named parts, each in an element of its own. Only a part whose HTML is new is written. A part
      // that stays the same gets its fields put back, so a number that was typed but not accepted does not stay in the box.
      function drawParts(host, parts) {
        const kept = host.__parts || (host.__parts = new Map());
        const isUsed = new Set();
        let at = host.firstChild;

        parts.forEach(p => {
          if (!p.html) return;

          let el = kept.get(p.key);

          if (!el) {
            el = host.ownerDocument.createElement('div');
            kept.set(p.key, el);
          }

          isUsed.add(p.key);

          if (!setHtml(el, p.html)) resetFields(el);

          if (el === at) at = at.nextSibling;
          else host.insertBefore(el, at);
        });

        kept.forEach((el, key) => {
          if (isUsed.has(key)) return;

          host.removeChild(el);
          kept.delete(key);
        });
      }

      function resetFields(el) {
        el.querySelectorAll('input,select').forEach(f => {
          if (f.type === 'checkbox') {
            if (f.checked !== f.defaultChecked) f.checked = f.defaultChecked;
          } else if (f.tagName === 'SELECT') {
            const at = Array.prototype.findIndex.call(f.options, o => o.defaultSelected);

            if (f.selectedIndex !== Math.max(0, at)) f.selectedIndex = Math.max(0, at);
          } else if (f.value !== f.defaultValue) f.value = f.defaultValue;
        });
      }

      // Draws the first rows of a long list, and more as it is scrolled. Each row is one element. A redraw writes only
      // the rows that changed, and a row that is only picked or unpicked gets a new class and nothing else.
      // options: isNew starts again from the top, upTo is a row that has to be drawn, page is how many come at a time.
      function drawPaged(el, count, htmlAt, options) {
        const o = options || {};
        const old = el.__rows || [];
        const page = o.page || ROWS_AT_ONCE;
        const wanted = Math.min(count, Math.max(page, o.isNew ? 0 : old.length, (o.upTo || 0) + 1));
        const rows = range(wanted).map(htmlAt);

        writeRows(el, old, rows);
        el.__rows = rows;
        el.__more = { count, htmlAt, page };

        if (!el.__isPaged) {
          el.__isPaged = true;
          el.addEventListener('scroll', onPagedScroll, { passive: true });
        }

        if (o.isNew && el.__isScrolled) {
          el.scrollTop = 0;
          el.__isScrolled = false;
        }
      }

      function onPagedScroll(ev) {
        const el = ev.currentTarget;
        const more = el.__more;
        const at = el.__rows.length;

        el.__isScrolled = true;

        if (at >= more.count || el.scrollTop + el.clientHeight < el.scrollHeight - MORE_WITHIN) return;

        const rows = range(Math.min(more.page, more.count - at)).map(i => more.htmlAt(at + i));

        el.insertAdjacentHTML('beforeend', rows.join(''));
        el.__rows = el.__rows.concat(rows);
      }

      function writeRows(el, old, rows) {
        const changed = [];

        if (old.length === rows.length) rows.forEach((r, i) => { if (r !== old[i]) changed.push(i); });

        if (old.length === rows.length && !changed.length) return;

        if (old.length === rows.length && changed.length <= ROWS_AT_ONCE / 4) {
          const nodes = changed.map(i => el.children[i]);

          changed.forEach((i, n) => patchRow(nodes[n], old[i], rows[i]));

          return;
        }

        el.innerHTML = rows.join('');
      }

      function patchRow(node, was, now) {
        const end = now.indexOf('>');
        const cls = /class="([^"]*)"/.exec(now.slice(0, end));

        if (cls && was.slice(was.indexOf('>')) === now.slice(end)) node.className = cls[1];
        else node.outerHTML = now;
      }

      // The tab's window: a head, the notes under it, the list with its search box on the left and the open reward on
      // the right. v holds what the tab wants in each: top, notes, wait (in place of the rest while nothing is
      // read yet), hasSearch, chips, list (as T.listView gives it), ed (parts for drawParts) and edKey, which changes
      // when something else is opened, so the right side starts at its top again.
      function drawTab(v) {
        const root = T.st.root;
        let box = root.__box;

        if (!box) box = root.__box = buildTab(root);

        setHtml(box.top, v.top);
        setHtml(box.notes, v.notes || '');
        setHtml(box.wait, v.wait || '');
        setHidden(box.wait, !v.wait);
        setHidden(box.main, !!v.wait);

        if (v.wait) return;

        if (box.lang !== T.st.lang) {
          box.lang = T.st.lang;
          box.search.innerHTML = searchHtml();
        }

        const input = box.search.querySelector('input');

        if (input.value !== T.st.q) input.value = T.st.q;

        box.search.querySelector('.clr').classList.toggle('is-hid', !T.st.q);
        setHidden(box.search, !v.hasSearch);
        setHtml(box.chips, v.chips);

        const isNewList = box.listKey !== v.list.key;

        drawList(v.list, isNewList);
        drawParts(box.ed, v.ed);

        if (isNewList) showSelectedRow();

        if (box.edKey !== v.edKey) {
          box.edKey = v.edKey;
          box.ed.scrollTop = 0;
        }
      }

      function buildTab(root) {
        const c = T.cls;

        root.classList.add('is-win');
        root.innerHTML = '<div class="' + c + '-top"></div><div></div><div class="' + c + '-wait"></div>' +
          '<div class="' + c + '-main"><div class="' + c + '-side"><div></div><div class="' + c + '-chips"></div><div class="col-h"></div>' +
          '<div class="' + c + '-list" data-list></div></div><div class="ed"></div></div>';

        const [top, notes, wait, main] = root.children;
        const [search, chips, head, list] = main.firstChild.children;

        return { top, notes, wait, main, search, chips, head, list, ed: main.lastChild, lang: null };
      }

      // list: key (changes when the list shows something else), head, count, rowAt and at, the picked row or -1.
      function drawList(list, isNew) {
        const box = T.st.root.__box;

        box.listKey = list.key;
        setHtml(box.head, list.head);
        drawPaged(box.list, list.count, list.rowAt, { isNew, upTo: list.at });
      }

      function clearSearch() {
        const input = T.st.root ? T.st.root.querySelector('[data-a="rq"]') : null;

        T.st.q = '';

        if (input) input.value = '';

        refreshList();
        focusSearch();
      }

      function focusSearch() {
        const input = T.st.root ? T.st.root.querySelector('[data-a="rq"]') : null;

        if (!input) return;

        input.focus();
        input.setSelectionRange(input.value.length, input.value.length);
      }

      // Scrolls the list just enough to show the selected row below its sticky heading. Measured on screen, since the
      // row's offsetTop counts from whichever parent is positioned, which is not always the list.
      function showSelectedRow() {
        const list = T.st.root ? T.st.root.querySelector('[data-list]') : null;
        const row = list ? list.querySelector('.is-sel') : null;

        if (!row) return;

        const head = list.querySelector('.col-h');
        const listBox = list.getBoundingClientRect();
        const rowBox = row.getBoundingClientRect();
        const top = listBox.top + (head ? head.offsetHeight : 0);

        if (rowBox.top < top) list.scrollTop -= top - rowBox.top;
        else if (rowBox.bottom > listBox.bottom) list.scrollTop += rowBox.bottom - listBox.bottom;
      }

      // The list and the editor reach down to the bottom of the Mod Manager pane, whatever its size, so nothing sits
      // under its footer and the pane never scrolls on its own. Call after each redraw.
      const MIN_FIT_H = 300;

      // The attributes that tell one field from another, so the cursor can go back to the same one after a redraw.
      const FOCUS_ATTRS = ['data-a', 'data-k', 'data-c', 'data-v'];

      const MIN_WIN_H = 480;
      const BELOW_WIN = 8;

      function fitHeight() {
        const root = T.st.root;
        const pane = root ? root.closest('.pane') : null;

        if (pane && root.classList.contains('is-win')) {
          const top = root.getBoundingClientRect().top - pane.getBoundingClientRect().top + pane.scrollTop;

          root.style.setProperty('--win-h', Math.max(MIN_WIN_H, Math.floor(pane.clientHeight - top - BELOW_WIN)) + 'px');

          return;
        }

        const ed = root ? root.querySelector('.ed') : null;

        if (!pane || !ed) return;

        const edTop = ed.getBoundingClientRect().top - pane.getBoundingClientRect().top + pane.scrollTop;
        const padBottom = parseFloat(getComputedStyle(root).paddingBottom) || 0;

        root.style.setProperty('--fit-h', Math.max(MIN_FIT_H, Math.floor(pane.clientHeight - edTop - padBottom)) + 'px');
      }

      // Refits when the pane changes size: the game window, or the Mod Manager showing its restart panel.
      function watchHeight() {
        const pane = T.st.root ? T.st.root.closest('.pane') : null;
        const view = pane ? pane.ownerDocument.defaultView : null;

        unwatchHeight();

        if (!view || typeof view.ResizeObserver !== 'function') return;

        T.st.fitWatch = new view.ResizeObserver(fitHeight);
        T.st.fitWatch.observe(pane);
      }

      function unwatchHeight() {
        if (T.st.fitWatch) T.st.fitWatch.disconnect();

        T.st.fitWatch = null;
      }

      // A field's change fires when the mouse goes down on something else. A redraw right then swaps out
      // what is under the mouse and the click is lost, so the redraw waits until the press is over.
      function renderAfterChange() {
        T.st.isRenderDue = true;

        if (!T.st.isPressing) setTimeout(renderIfDue, 0);
      }

      function renderIfDue() {
        if (!T.st.isRenderDue) return;

        const focus = focusedField();

        T.st.isRenderDue = false;
        T.render();
        refocus(focus);
      }

      // The field with the cursor, as a query that finds it again after a redraw.
      function focusedField() {
        const root = T.st.root;
        const el = root && root.ownerDocument ? root.ownerDocument.activeElement : null;

        if (!el || !el.hasAttribute || !el.hasAttribute('data-a') || !root.contains(el)) return null;

        const attrs = FOCUS_ATTRS.filter(n => el.hasAttribute(n)).map(n => '[' + n + '=' + JSON.stringify(el.getAttribute(n)) + ']');

        return { query: el.tagName.toLowerCase() + attrs.join(''), start: el.selectionStart, end: el.selectionEnd };
      }

      function refocus(focus) {
        const el = focus && T.st.root ? T.st.root.querySelector(focus.query) : null;

        if (!el) return;

        el.focus();

        if (typeof focus.start === 'number' && typeof el.setSelectionRange === 'function') el.setSelectionRange(focus.start, focus.end);
      }

      function watchPresses() {
        const root = T.st.root;

        if (!root || T.st.pressRoot === root) return;

        T.st.pressRoot = root;
        root.addEventListener('mousedown', () => { T.st.isPressing = true; }, true);
        root.ownerDocument.addEventListener('mouseup', endPress, true);
      }

      // The click comes right after mouseup, so the timer lets it land first.
      function endPress() {
        T.st.isPressing = false;

        if (T.st.isRenderDue) setTimeout(renderIfDue, 0);
      }

      // In the search box, Up and Down pick the row above or below and Enter picks the first one found.
      function onSearchKey(ev) {
        if (ev.target.getAttribute('data-a') !== 'rq') return;

        // The Mod Manager's Esc only takes the cursor out of the box, so a search with text in it stops the key here.
        if (ev.key === 'Escape') {
          if (!T.st.q) return;

          ev.preventDefault();
          ev.stopPropagation();
          clearSearch();

          return;
        }

        const ids = listIds();
        let next = 0;

        if (ev.key === 'Enter') next = ids[0];
        else if (ev.key === 'ArrowDown' || ev.key === 'ArrowUp') {
          const at = ids.indexOf(T.st.sel);

          next = ids[at < 0 ? 0 : Math.max(0, Math.min(ids.length - 1, at + (ev.key === 'ArrowDown' ? 1 : -1)))];
        } else return;

        ev.preventDefault();

        if (!next) return;

        select(next);
        T.render();
        focusSearch();
        showSelectedRow();
      }

      // Unsaved edits light up SAVE. Text edits do not redraw the tab, so they call this. Typing a number lights
      // it too, since the number is only written when you leave the field.
      function refreshSaved(isTyping) {
        const btn = T.st.root ? T.st.root.querySelector('[data-a="save"]') : null;

        if (btn) btn.classList.toggle('is-due', !!T.st.dirty || !!isTyping);
      }

      // The switch above the card: it shows the reward as the game would, in English or Chinese.
      function pvBarHtml() {
        const mini = (v, label) => '<span data-a="pvl" data-v="' + v + '"' + (T.st.pvLang === v ? ' class="is-on"' : '') + '>' + label + '</span>';

        return '<div class="pv-bar">' + L('As the game shows it') + '<span class="mini">' + mini('en', 'EN') + mini('zh', '中文') + '</span></div>'; // text-rules: the button names the language in that language
      }

      // The open reward, as the parts drawParts takes.
      function editorParts(e) {
        const ghost = isGhost(e);
        const parts = [
          { key: 'bar', html: pvBarHtml() },
          { key: 'pv', html: T.previewHtml(e) },
          { key: 'why', html: T.whyHtml(e, ghost) }
        ];

        if (ghost) return parts.concat({ key: 'ghost', html: ghostHtml(e) });

        if (!e.frozen) {
          parts.push(
            { key: 'look', html: e.fresh ? T.lookHtml(e) : '' },
            { key: 'gives', html: T.givesHtml(e) },
            ...(T.levelParts ? T.levelParts(e) : [{ key: 'levels', html: T.levelsHtml(e) }]),
            { key: 'text', html: T.textHtml(e) });
        }

        return parts.concat({ key: 'acts', html: T.actionsHtml(e) });
      }

      const editorHtml = e => editorParts(e).map(p => p.html).join('');

      function hasNoScript(e) {
        const base = e.base;

        return !e.fresh && !e.gives.length && !!base && base.levels.length > 0 && NO_SCRIPT.indexOf(base.levels[0].script) >= 0;
      }

      function ghostHtml(e) {
        const names = listOn(e.gives.map(g => esc(fxName(g.fx, T.st.lang === 'zh'))));

        return (names ? '<div class="nnote">' + Lf('It gives: {0}', '<b>' + names + '</b>') + '</div>' : '') +
          ghostLevelsHtml(e) +
          '<div class="ed-acts">' +
          '<span class="gbtn" data-a="edit">' + L('Change this reward') + '</span>' +
          '<span class="gbtn dim" data-a="copy">' + L('Copy into a new reward') + '</span>' +
          '</div>';
      }

      // Each level's cost and text, so a reward you have not changed still shows what every level does. A click on a
      // row puts that level on the card above.
      function ghostLevelsHtml(e) {
        if (e.levels.length < 2) return '';

        const total = e.levels.reduce((sum, l) => sum + l.cost, 0);
        const sums = addsUp(e);
        const zh = T.st.lang === 'zh';
        const rows = e.levels.map((l, i) => '<tr data-a="lv" data-v="' + i + '"' + (i === T.st.lv ? ' class="is-on"' : '') + '>' +
          '<td class="l">Lv.' + (i + 1) + '</td>' +
          '<td class="c">' + numText(l.cost) + '</td>' +
          (sums ? '<td class="t">' + esc(totalText(e, i, zh)) + '</td>' : '') +
          '<td>' + esc(descOf(e, i, T.st.lang)) + '</td>' +
          '</tr>').join('');
        const head = '<tr><th>' + L('Level') + '</th><th>' + L('Cost') + '</th>' +
          (sums ? '<th>' + L('In total') + '</th><th>' + L('Card text') + '</th>' : '<th>' + L('What it does') + '</th>') + '</tr>';

        return '<div class="lvs is-ghost"><b>' + L('Levels') + '</b>' +
          '<span class="total">' + Ln('To max level: {0} point', 'To max level: {0} points', total, '<b>' + numText(total) + '</b>') + '</span></div>' +
          '<table class="lt glv">' + head + rows + '</table>' + (sums ? totalNoteHtml(e) : '');
      }

      // The note under a levels table whose levels add up, with a line for each number on the reward that combines
      // another way.
      function totalNoteHtml(e) {
        const stacks = e ? e.gives.reduce((all, g) => all.concat(numsOf(g.fx).map(p => p.stack)), []) : [];
        const lines = [L('Each level adds to the ones below it. In total is what the player has from that level and every level before it.')];

        if (stacks.indexOf('times') >= 0) lines.push(L('Discounts multiply: two levels of 10% off make 19% off.'));

        if (stacks.indexOf('max') >= 0) lines.push(L('Skill levels at the start do not add up: the highest level counts.'));

        return '<div class="nnote">' + lines.join(' ') + '</div>';
      }

      function pickHtml(e, g, gi, p) {
        if (!T.canEditGives(e)) return '<span class="gv-w">' + esc(opt(p, g.pick[p.key], T.st.lang === 'zh')) + '</span>';

        const options = availableOptions(p);
        const current = g.pick[p.key];

        if (!options.some(o => o.v === current)) options.unshift({ v: current, en: opt(p, current, false), zh: opt(p, current, true) });

        return '<select class="nsel" data-a="pk" data-c="' + gi + '" data-k="' + esc(p.key) + '">' +
          options.map(o => '<option value="' + esc(JSON.stringify(o.v)) + '"' + (o.v === current ? ' selected' : '') + '>' + esc(L(o.en, o.zh)) + '</option>').join('') +
          '</select>';
      }

      function stepper(key, value, unit, isReadOnly) {
        return '<span class="stp' + (isReadOnly ? ' is-ro' : '') + '">' +
          '<b data-a="dec" data-k="' + key + '">&minus;</b>' +
          '<input data-a="val" data-k="' + key + '" value="' + numText(value) + '"' + (isReadOnly ? ' disabled' : '') + '>' +
          '<i>' + esc(unit) + '</i>' +
          '<b data-a="inc" data-k="' + key + '">+</b></span>';
      }

      // The description is per level when any level has its own; otherwise one text covers them all.
      function descTarget(e) {
        const l = e.levels[Math.min(T.st.lv, e.levels.length - 1)];

        return hasLevelDescs(e) ? { own: l.desc, game: l.gameDesc, perLevel: true } : { own: e.description, game: l ? l.gameDesc : null, perLevel: false };
      }

      // Only the preview and the footer change while the player types, so the input keeps its focus.
      function refreshPreview() {
        const pv = T.st.root ? T.st.root.querySelector('.pv') : null;
        const e = entryOrGhost(T.st.sel);

        const isPart = pv && pv.parentNode.__html !== undefined;

        if (isPart && e) setHtml(pv.parentNode, T.previewHtml(e));
        else if (pv && e) pv.replaceWith(h(T.previewHtml(e)));

        T.footer();
      }

      const talentName = id => T.st.byId[id] ? textIn(T.st.byId[id].name, T.st.lang) : '#' + id;

      const winEl = () => document.querySelector('#slmm .win') || T.st.root;

      // What a search in the picker looks through, kept while the picker is open.
      let haystacks = new Map();

      function haystack(f) {
        if (!haystacks.has(f)) haystacks.set(f, haystackOf(f));

        return haystacks.get(f);
      }

      function haystackOf(f) {
        const names = f.usedBy.concat(f.finishes).map(id => T.st.byId[id] ? T.st.byId[id].name.en + ' ' + T.st.byId[id].name.zh : '');

        return [f.en, f.zh, f.what[0], f.what[1], f.scripts.join(' ')].concat(names).join(' ').toLowerCase();
      }

      function matchesQuery(f, words) {
        if (!words.length) return true;

        const hay = haystack(f);

        return words.every(w => hay.indexOf(w) >= 0);
      }

      function pickerLists() {
        const p = T.st.picker;
        const words = p.q.toLowerCase().split(/\s+/).filter(Boolean);
        const byQuery = cat.list.filter(f => matchesQuery(f, words));
        const bySrc = byQuery.filter(f => p.src === 'all' || f.src === p.src);
        const shown = bySrc.filter(f => p.cat === 'all' || f.cat === p.cat);

        return { byQuery, bySrc, shown };
      }

      // An effect with no picks gives the same thing twice, so the reward may only have it once.
      function isOnOtherGive(e, f) {
        return picksOf(f).length === 0 && e.gives.some((g, gi) => g.fx === f && !(T.st.picker.mode === 'replace' && gi === T.st.picker.gi));
      }

      function closePicker() {
        if (T.st.pickerEl && T.st.pickerEl.parentNode) T.st.pickerEl.parentNode.removeChild(T.st.pickerEl);

        T.st.pickerEl = null;
        T.st.picker = null;
      }

      function renderPicker(full) {
        const el = T.st.pickerEl;
        const e = entryOf(T.st.sel);

        if (!el || !e) return;

        const isNew = full || !el.__slots;

        if (isNew) buildPicker(el, e);

        const p = T.st.picker;
        const slots = el.__slots;
        const lists = pickerLists();
        const shows = [p.q, p.src, p.cat].join('\n');

        if (!lists.shown.some(f => f.id === p.selId)) p.selId = lists.shown.length ? lists.shown[0].id : '';

        if (!isNew) slots.src.innerHTML = h(T.pickerHead(e)).querySelector('.fxp-src').innerHTML;

        const items = pickerItems(lists.shown);
        const at = items.findIndex(f => f.id === p.selId);

        setHtml(slots.rail, h(railHtml(lists.bySrc)).innerHTML);
        drawPaged(slots.list, items.length || 1, i => items.length ? itemHtml(e, items[i]) : noEffectHtml(), { isNew: slots.shows !== shows, upTo: at });

        if (setHtml(slots.detail, h(T.detailHtml(e, lists.shown)).innerHTML) && !isNew) slots.detail.scrollTop = 0;

        setHtml(slots.foot, Ln('{0} effect', '{0} effects', lists.shown.length) + '<span class="sp"></span>' + L('Double-click or Enter adds &middot; Esc closes'));

        // Opened to replace an effect, the list starts at that one.
        if (isNew && at > 0) slots.list.children[at].scrollIntoView({ block: 'center' });

        slots.shows = shows;
      }

      function buildPicker(el, e) {
        haystacks = new Map();
        el.innerHTML = '<div class="fxp-card">' + T.pickerHead(e) +
          '<div class="fxp-bd"><div class="fxp-rail"></div><div class="fxp-list"></div><div class="fxd"></div></div><div class="fxp-ft"></div></div>';

        const body = el.querySelector('.fxp-bd');
        const input = el.querySelector('.fxp-q input');

        el.__slots = { src: el.querySelector('.fxp-src'), rail: body.children[0], list: body.children[1], detail: body.children[2], foot: el.querySelector('.fxp-ft') };

        if (!input) return;

        input.focus();
        input.setSelectionRange(input.value.length, input.value.length);
      }

      function railHtml(bySrc) {
        const p = T.st.picker;
        const item = (v, label, n) => '<div class="ri' + (p.cat === v ? ' is-on' : '') + (n === 0 ? ' is-zero' : '') + '" data-a="cat" data-v="' + v + '"><span>' + label + '</span><b>' + n + '</b></div>';

        return '<div class="fxp-rail"><div class="rh">' + L('Kind') + '</div>' +
          item('all', L('Everything'), bySrc.length) +
          CATS.map(c => item(c.id, L(c.en, c.zh), bySrc.filter(f => f.cat === c.id).length)).join('') +
          '</div>';
      }

      function cardMeta(e, f) {
        if (e.gives.some(g => g.fx === f)) return '<span class="tg ex">' + L('Added') + '</span>';

        if (f.finishes.length) return Lf('Finishes {0}', esc(talentName(f.finishes[0])));

        if (!f.usedBy.length) return L('No reward uses it yet');

        const user = esc(talentName(f.usedBy[0]));

        return f.usedBy.length > 1 ? Lf('Used by {0} +{1}', user, f.usedBy.length - 1) : Lf('Used by {0}', user);
      }

      const noEffectHtml = () => '<div class="fxp-none">' + L('Nothing matches. Try fewer words, or another kind on the left.') + '</div>';

      // The picker's list, with each kind's heading ahead of its effects.
      const pickerItems = shown => CATS.reduce((all, c) => {
        const mine = shown.filter(f => f.cat === c.id);

        return mine.length ? all.concat({ heading: c }, mine) : all;
      }, []);

      function itemHtml(e, f) {
        if (f.heading) return '<div class="ch">' + L(f.heading.en, f.heading.zh) + '</div>';

        const cls = ['fxc'];

        if (f.id === T.st.picker.selId) cls.push('is-sel');

        if (e.gives.some(g => g.fx === f)) cls.push('is-added');

        return '<div class="' + cls.join(' ') + '" data-a="card" data-v="' + esc(f.id) + '">' +
          '<img src="' + esc(fxIcon(f)) + '" alt="">' +
          '<div><div class="fxc-n">' + esc(fxName(f, T.st.lang === 'zh')) + '</div>' +
          '<div class="fxc-w">' + esc(L(f.what[0], f.what[1])) + '</div>' +
          '<div class="fxc-m">' + T.srcTag(f) + cardMeta(e, f) + '</div></div></div>';
      }

      const listHtml = (e, shown) => '<div class="fxp-list">' + (shown.length ? pickerItems(shown).map(f => itemHtml(e, f)).join('') : noEffectHtml()) + '</div>';

      function paramRow(p, count) {
        if (p.type === 'pick') {
          return '<tr><td>' + esc(Lf('{0} (one of)', L(p.en, p.zh))) + '</td><td>' + esc(listOn(availableOptions(p).map(o => L(o.en, o.zh)))) + '</td></tr>';
        }

        const values = range(count).map(i => fmt(defaultAt(p, i)));
        const isSameEachLevel = T.levelsAddUp && count > 1 && values.every(v => v === values[0]);
        const unit = unitOf(p);
        const text = isSameEachLevel ? (unit ? Lf('{0} {1} each level', values[0], unit) : Lf('{0} each level', values[0])) : (values.join(' / ') + ' ' + unit).trim();

        return '<tr><td>' + esc(L(p.en, p.zh)) + '</td><td>' + esc(text) + '</td></tr>';
      }

      function readsHtml(e, f, count) {
        try {
          const g = T.makeGive(f, '', e.id, null, count);
          const zh = T.st.lang === 'zh';
          const desc = g.fx.desc(valsOf(g, 0), zh, f.params);

          return '<div class="fxd-rd"><div class="l">' + esc(readsLine(g, count, zh)) + '</div><div class="d">' + esc(desc) + '</div></div>';
        } catch (err) {
          return '';
        }
      }

      // What a new effect gives at each level. Where levels add up, it also gives the totals.
      function readsLine(g, count, zh) {
        const perLevel = range(count).map(i => autoLine(g, i, zh));
        const totals = range(count).map(i => g.fx.line(totalVals(g, i), zh));

        if (!T.levelsAddUp || g.fx.raw || totals.join() === perLevel.join()) return perLevel.join(' / ');

        if (perLevel.every(x => x === perLevel[0])) return Lf('Each level: {0}. In total: {1}', perLevel[0], totals.join(' / '));

        return Lf('Levels: {0}. In total: {1}', perLevel.join(' / '), totals.join(' / '));
      }

      function chooseButton(e, f) {
        if (isOnOtherGive(e, f)) return '<span class="gbtn is-dis">' + L('Already on this reward') + '</span>';

        if (T.st.picker.mode === 'replace') return '<span class="gbtn" data-a="choose">' + L('Use this instead') + '</span>';

        return '<span class="gbtn" data-a="choose">' + Lf('Add to {0}', esc(nameOf(e, T.st.lang))) + '</span>';
      }

      function choose() {
        const e = entryOf(T.st.sel);
        const f = T.st.picker ? cat.list.find(x => x.id === T.st.picker.selId) : null;

        if (!e || !f || isOnOtherGive(e, f)) return;

        const isReplace = T.st.picker.mode === 'replace';

        setGive(e, f, isReplace ? T.st.picker.gi : -1);
        closePicker();
        T.render();
        T.toast(Lf(isReplace ? 'Now gives {0}' : 'Added {0}', '<b>' + esc(fxName(f, T.st.lang === 'zh')) + '</b>'));
      }

      function onPickerDouble(ev) {
        if (ev.target.closest('[data-a="card"]')) choose();
      }

      function onPickerKey(ev) {
        if (ev.key === 'Escape') {
          ev.preventDefault();
          ev.stopPropagation();
          closePicker();
        } else if (ev.key === 'Enter') {
          ev.preventDefault();
          ev.stopPropagation();
          choose();
        }
      }

      // One group at a time: the game has some 2300 item images, too many to load at once.
      function iconChipsHtml() {
        const groups = [];

        cat.icons.forEach(ic => { if (groups.indexOf(ic.group) < 0) groups.push(ic.group); });

        if (groups.indexOf(T.st.iconGroup) < 0) T.st.iconGroup = groups[0] || REWARD_ICONS;

        return groups.length > 1 ? '<div class="icg">' + groups.map(g => '<span data-a="icg" data-v="' + esc(g) + '"' + (g === T.st.iconGroup ? ' class="is-on"' : '') + '>' + esc(iconGroupName(g)) + '</span>').join('') + '</div>' : '';
      }

      const iconHtml = i => '<img data-a="ic" data-v="' + i + '" src="' + esc(cat.icons[i].icon) + '" loading="lazy" alt="" onerror="this.style.display=\'none\'">';
      const iconsShown = () => range(cat.icons.length).filter(i => cat.icons[i].group === T.st.iconGroup);

      const iconsHtml = () => iconChipsHtml() + '<div class="icl">' + iconsShown().map(iconHtml).join('') + '</div>';

      // The open icon picker: its groups, and a page of images that grows as it is scrolled.
      function fillIcons(el) {
        el.innerHTML = iconChipsHtml() + '<div class="icl"></div>';

        const shown = iconsShown();

        drawPaged(el.lastChild, shown.length, i => iconHtml(shown[i]), { page: ICONS_AT_ONCE });
      }

      function iconGroupName(group) {
        const known = ICON_GROUPS[group];

        return known ? L(known) : group;
      }

      function showIconGroup(group) {
        if (!T.st.iconsEl) return;

        T.st.iconGroup = group;
        fillIcons(T.st.iconsEl);
      }

      function closeIcons() {
        if (T.st.iconsEl && T.st.iconsEl.parentNode) T.st.iconsEl.parentNode.removeChild(T.st.iconsEl);

        T.st.iconsEl = null;
        document.removeEventListener('mousedown', onDocDown, true);
      }

      // The icon button toggles the picker itself, so a press on it is left to the click.
      function onDocDown(ev) {
        const t = ev.target;

        if (!T.st.iconsEl || T.st.iconsEl.contains(t) || (t.closest && t.closest('.look-ic'))) return;

        closeIcons();
      }

      function closeOverlays() {
        let wasOpen = !!(T.st.pickerEl || T.st.iconsEl);

        closePicker();
        closeIcons();

        if (T.closeMenus && T.closeMenus()) wasOpen = true;

        return wasOpen;
      }

      function closeToast() {
        clearTimeout(T.st.toastTimer);

        if (T.st.toastEl && T.st.toastEl.parentNode) T.st.toastEl.parentNode.removeChild(T.st.toastEl);

        T.st.toastEl = null;
      }

      function clampLevel() {
        T.st.lv = Math.max(0, Math.min(T.st.lv, levelCount(T.st.sel) - 1));
      }

      function select(id) {
        T.st.sel = id;
        T.st.lv = 0;
      }

      function setText(t, lang, value) {
        const o = t ? { en: t.en, zh: t.zh } : { en: '' };

        o[lang] = value;

        return normText(o);
      }

      // The editor shows a reward only while the view holds it. One the search hides stays open, so typing never
      // swaps what you are editing. One the view does not hold is swapped for the first row, or for nothing when the
      // list is empty.
      function keepSelectionInView() {
        if (T.st.sel && entryOrGhost(T.st.sel) && viewIds().indexOf(T.st.sel) >= 0) return;

        select(listIds()[0] || 0);
      }

      function afterRemove() {
        keepSelectionInView();
        clampLevel();
      }

      function onInput(ev) {
        const t = ev.target;
        const a = t.getAttribute('data-a');

        if (a === 'q' && T.st.picker) {
          T.st.picker.q = t.value;
          renderPicker(false);

          return;
        }

        if (a === 'rq') {
          T.st.q = t.value;
          refreshList();

          return;
        }

        if (a === 'val') {
          refreshSaved(true);

          return;
        }

        const e = entryOf(T.st.sel);

        if (a !== 'txt' || !e) return;

        const key = t.getAttribute('data-k');

        T.editText(e, key, t.value);
        refreshPreview();
        refreshSaved();

        if (key.indexOf('name:') === 0) {
          const nm = T.st.root.querySelector('.ab.is-sel .nm');

          if (nm) nm.textContent = nameOf(e, T.st.lang);
        }
      }

      function hideTab() {
        closeOverlays();
        unwatchHeight();
      }

      // Esc closes a picker first, then clears the search.
      function escapeTab() {
        if (closeOverlays()) return true;

        if (!T.st.q) return false;

        T.st.q = '';
        T.render();

        return true;
      }


    // The styles both tabs use. {c} is the tab's class name, and the tab's own lines go in at '@extra'.
    const CSS_BASE = [
      'N &{' + VARS + 'position:relative;box-sizing:border-box;overflow:hidden;color:var(--tm);font-size:13px;line-height:1.35;background:#17130f;border:1px solid #ffffff1c;border-radius:14px}',
      'N &.is-win{display:flex;flex-direction:column;height:var(--win-h,628px)}',
      'N [hidden]{display:none!important}',
      'B input,textarea,select{user-select:text}',
      'N .{c}-top{display:flex;align-items:center;gap:8px;min-height:56px;box-sizing:border-box;padding:8px 12px 8px 14px;background:#211b16;border-bottom:1px solid #ffffff1c;flex:none}',
      'N .{c}-head{flex:1;min-width:0;margin-right:8px}',
      'N .{c}-title{font-size:17px;font-weight:700;color:#f4efe6}',
      'N .{c}-sub{color:var(--td);font-size:12px;line-height:1.35}',
      'N .{c}-top .key-btn{height:32px;box-sizing:border-box;padding:0 14px;display:inline-flex;align-items:center;border:0;border-radius:8px;background:#40372d;color:#f4efe6;font:inherit;font-weight:700;letter-spacing:0;text-shadow:none;box-shadow:none;white-space:nowrap;cursor:pointer}',
      'N .{c}-top .key-btn:hover{background:#5a4d3e}',
      'N .{c}-top .key-btn.is-due{background:#ffc933;color:#201a10}',
      'N .{c}-top .key-btn.is-due:hover{background:#ffd75e}',
      'N .{c}-bar{display:flex;align-items:center;flex-wrap:wrap;gap:8px;padding:10px 12px 0}',
      'N .srch{flex:1;min-width:180px;height:32px;box-sizing:border-box;display:flex;align-items:center;gap:8px;border:1px solid #ffffff1c;border-radius:8px;background:#0e0b09;padding:0 6px 0 10px;color:var(--tmeta)}',
      'N .srch:focus-within{border-color:#c9a46a}',
      'N .srch svg{flex:none}',
      'N .srch input{flex:1;min-width:0;height:100%;background:none;border:0;outline:none;color:#f4efe6;font:inherit;padding:0}',
      'N .srch input::placeholder{color:#8b8276}',
      'N .srch .clr{cursor:pointer;width:22px;height:22px;line-height:22px;text-align:center;border-radius:6px;color:var(--td)}',
      'N .srch .clr:hover{color:#fff;background:#40372d}',
      'N .srch .clr.is-hid{visibility:hidden}',
      'N .nomatch{padding:24px 16px;text-align:center;color:var(--td);line-height:1.6}',
      'N .nomatch b{color:#f4efe6}',
      'N .nomatch .gbtn{margin-top:10px}',
      'B .sp{flex:1}',
      'N .{c}-chips{display:flex;flex-wrap:wrap;gap:6px}',
      'N .{c}-chips span{height:30px;box-sizing:border-box;display:inline-flex;align-items:center;gap:6px;padding:0 12px;border-radius:15px;background:#2c333a;color:#d9cfc0;cursor:pointer;white-space:nowrap}',
      'N .{c}-chips span:hover{background:#3a434c}',
      'N .{c}-chips span b{color:#f4efe6}',
      'N .{c}-chips span.is-on,.{c}-chips span.is-on b{background:#ffc933;color:#201a10}',
      'N .{c}-probs{margin:10px 12px 0;padding:8px 12px;border-radius:8px;background:#3a211c;color:#ffb3a6;font-size:12px;line-height:1.5;flex:none;max-height:110px;overflow-y:auto}',
      'N .{c}-bad{margin:10px 12px 0;padding:8px 12px;border-radius:8px;background:#3a211c;color:#ffb3a6;line-height:1.45;flex:none}',
      'N .{c}-wait{padding:60px;text-align:center;color:var(--td)}',
      'N .{c}-main{display:grid;grid-template-columns:minmax(260px,32%) minmax(0,1fr);gap:12px;align-items:start;padding:10px 0 0 12px}',
      'N &.is-win .{c}-main{display:flex;flex:1;min-height:0;gap:0;align-items:stretch;padding:0}',
      'N .{c}-side{width:32%;min-width:264px;max-width:340px;flex:none;box-sizing:border-box;display:flex;flex-direction:column;gap:8px;padding:10px 4px 0 12px;background:#1b2024;border-right:1px solid #ffffff1c}',
      'N .{c}-side .srch{flex:none;margin-right:8px}',
      'N .{c}-list{position:relative;height:var(--fit-h,610px);overflow-y:auto;overflow-x:hidden}',
      'N &.is-win .{c}-list{flex:1;min-height:0;height:auto;padding:0 4px 8px 0;contain:content}',
      'B ::-webkit-scrollbar{width:6px;height:6px}',
      'B ::-webkit-scrollbar-track,::-webkit-scrollbar-corner{background:transparent}',
      'B ::-webkit-scrollbar-thumb{background:#5a4d3e;border-radius:3px}',
      'N .col-h{display:flex;align-items:baseline;gap:8px;padding:8px 4px 6px;color:#f4efe6;font-weight:700;font-size:14px}',
      'N .col-h small{margin-left:auto;font-weight:400;font-size:12px;color:var(--td)}',
      'N .ab{display:grid;grid-template-columns:46px minmax(0,1fr) auto;gap:10px;align-items:center;margin-bottom:6px;padding:7px 10px 7px 7px;min-height:60px;box-sizing:border-box;border-radius:8px;background:#262d33;border:1px solid transparent;cursor:pointer;contain:content}',
      'N .ab:hover{background:#303940}',
      'N .ab.is-sel{background:#51442f;border-color:#ffc933}',
      'N .ab img{width:46px;height:46px;object-fit:contain}',
      'N .ab .nm{font-weight:700;color:#f4efe6}',
      'N .ab .ds{margin-top:1px;font-size:12px;color:#aeb4b8}',
      'N .ab .mt{display:flex;flex-wrap:wrap;gap:3px 8px;align-items:center;margin-top:3px;font-size:12px;color:#aeb4b8}',
      'N .ab .lvn{color:#d9cfc0}',
      'N .ab.is-out img,.ab.is-off .nm,.ab.is-off img{opacity:.45}',
      'N .ab .setting-toggle{display:block}',
      'B .tg{display:inline-block;white-space:nowrap;font-size:11px;font-weight:400;line-height:16px;padding:0 7px;border-radius:8px;background:#ffffff17;color:#d9cfc0}',
      'B .tg.cut{background:#5a2a22;color:#ffb3a6}',
      'B .tg.fin,.tg.src-{c}{background:#4d3f1b;color:#ffd75e}',
      'B .tg.new{background:#27432a;color:#9be38c}',
      'B .tg.is-chg{background:#ffc933;color:#201a10}',
      'B .tg.ex{color:var(--td)}',
      'N .new-btn{height:32px;box-sizing:border-box;padding:0 14px;display:inline-flex;align-items:center;border-radius:8px;background:#40372d;color:#f4efe6;cursor:pointer;font-weight:700;white-space:nowrap}',
      'N .new-btn:hover{background:#5a4d3e}',
      'N .ed{min-width:0;height:var(--fit-h,610px);box-sizing:border-box;overflow-y:auto;overflow-x:hidden;padding:0 10px 14px 0}',
      'N &.is-win .ed{flex:1;height:auto;padding:12px 10px 14px 14px;contain:content}',
      'N .pv{display:grid;grid-template-columns:92px minmax(0,1fr);gap:14px;padding:12px;border-radius:10px;background:#2c251e}',
      'N .pv>img,.pv>div:first-child>img{width:92px;height:92px;box-sizing:border-box;padding:8px;object-fit:contain;border-radius:10px;background:#0f0c0a}',
      'N .pv-name{font-size:18px;font-weight:700;color:#f4efe6;display:flex;flex-wrap:wrap;align-items:baseline;gap:2px 12px;overflow-wrap:anywhere}',
      'N .pv-name .lvb{font-size:13px;color:#ffc933;white-space:nowrap}',
      'N .pv-lt{color:#ffc933;margin-top:2px}',
      'N .pv-lt b{color:#f4efe6}',
      'N .pv-desc{font-size:14px;margin-top:6px;line-height:1.5;min-height:42px}',
      'N .pv-desc.is-empty{color:var(--td)}',
      'N .pv-cost{margin-top:6px;color:var(--td)}',
      'N .pv-cost b{color:#ffc933;font-size:15px}',
      'N .pv-sub{margin-top:4px;font-size:12px;color:var(--td)}',
      'N .pv-bar{display:flex;justify-content:flex-end;gap:8px;align-items:center;margin-bottom:8px;font-size:12px;color:var(--td)}',
      'N .pv-bar .mini,.seg2{display:inline-flex;border-radius:8px;background:#0e0b09;padding:2px}',
      'N .pv-bar .mini span{padding:3px 10px;border-radius:6px;cursor:pointer;color:#d9cfc0}',
      'N .pv-bar .mini span.is-on,.seg2 span.is-on{background:#ffc933;color:#201a10;font-weight:700}',
      'N .sec-h{display:flex;flex-wrap:wrap;align-items:baseline;gap:2px 10px;margin:16px 0 8px;color:#f4efe6;font-size:14px;font-weight:700}',
      'N .sec-h small{color:var(--td);font-weight:400;font-size:12px}',
      'N .look{display:grid;grid-template-columns:92px minmax(0,1fr);gap:14px;padding:10px;border-radius:10px;background:#211b16}',
      'N .look-ic{width:92px;border-radius:10px;background:#0f0c0a;cursor:pointer;overflow:hidden;text-align:center}',
      'N .look-ic img{display:block;width:72px;height:72px;margin:6px auto 4px;object-fit:contain}',
      'N .look-ic span{display:block;padding:4px 2px;font-size:12px;background:#40372d;color:#f4efe6}',
      'N .look-ic:hover span{background:#5a4d3e}',
      'N .look-f{display:grid;grid-template-columns:90px minmax(0,1fr) minmax(0,1fr);gap:8px 10px;align-items:center;align-content:center}',
      'N .look-f .k,.tx .k{color:var(--td)}',
      'N .look-f input,.tx input{width:100%;height:30px;box-sizing:border-box;background:#0e0b09;border:1px solid #ffffff1c;border-radius:8px;color:#f4efe6;padding:0 9px;font:inherit;outline:none}',
      'N .look-f input:focus,.tx input:focus{border-color:#c9a46a}',
      'N .tx input::placeholder{color:#8b8276}',
      'N .seg2 span{padding:4px 14px;border-radius:6px;color:#d9cfc0;cursor:pointer}',
      'N .gv{border-radius:10px;background:#211b16;padding:4px}',
      'N .gv-row{display:grid;grid-template-columns:44px minmax(0,1fr) auto auto auto;gap:10px;align-items:center;padding:6px 8px}',
      'N .gv-row+.gv-row{border-top:1px solid #ffffff12}',
      'N .gv-row img{width:44px;height:44px;object-fit:contain}',
      'N .gv-n{font-weight:700;color:#f4efe6;display:flex;flex-wrap:wrap;gap:2px 8px;align-items:center}',
      'N .gv-w{color:var(--td);font-size:12px}',
      'N .gv-picks{display:flex;flex-wrap:wrap;gap:6px;justify-content:flex-end}',
      'N .gv-row a{padding:5px 10px;border-radius:8px;background:#40372d;color:#f4efe6;cursor:pointer;white-space:nowrap}',
      'N .gv-row a:hover{background:#5a4d3e}',
      'N .gv-row .x,.lt td.x{color:var(--td);cursor:pointer;text-align:center}',
      'N .gv-row .x{width:26px;line-height:26px;border-radius:6px}',
      'N .gv-row .x:hover,.lt td.x:hover{color:#ff8a78}',
      'N .gv-add{padding:9px 10px;border-radius:8px;color:#ffc933;cursor:pointer}',
      'N .gv-row+.gv-add{border-top:1px solid #ffffff12;border-radius:0 0 8px 8px}',
      'N .gv-add:hover{background:#2c251e}',
      'N .gv-empty{padding:16px;text-align:center;color:var(--td)}',
      'N .gv-empty .gbtn{margin-top:10px}',
      'N select.nsel{max-width:100%;height:30px;background:#0e0b09;border:1px solid #ffffff1c;border-radius:8px;color:#f4efe6;padding:0 6px;font:inherit;outline:none}',
      'N .lvs{display:flex;flex-wrap:wrap;gap:6px;margin:16px 0 8px;align-items:center}',
      'N .lvs span{min-width:30px;height:30px;box-sizing:border-box;padding:0 10px;display:inline-flex;align-items:center;justify-content:center;border-radius:15px;background:#40372d;color:#d9cfc0;cursor:pointer}',
      'N .lvs span:hover{background:#5a4d3e}',
      'N .lvs span.is-on{background:#ffc933;color:#201a10;font-weight:700}',
      'N .lvs span.is-add{color:#ffc933;background:#211b16}',
      'N .lvs span.total,.lvs span.total:hover{margin-left:auto;padding:0;color:var(--td);background:none;cursor:default}',
      'N .lvs .total b{color:#ffc933;margin:0 3px}',
      'N .lvs.is-ghost>b{color:#f4efe6;font-size:14px}',
      'N .lt{width:100%;border-collapse:separate;border-spacing:0;background:#211b16;border-radius:10px;padding:4px}',
      'N .lt th{text-align:left;font-weight:400;font-size:12px;color:var(--td);padding:6px 8px;vertical-align:bottom}',
      'N .lt th small{display:block;font-size:11px;color:#8b8276}',
      'N .lt td{padding:4px 8px;border-top:1px solid #ffffff12}',
      'N .lt tr.is-on td{background:#33291d}',
      'N .lt td.l{color:#f4efe6;font-weight:700;width:40px;cursor:pointer}',
      'N .lt tr.is-on td.l{color:#ffc933}',
      'N .lt td.x{width:26px}',
      'N .lt td.t{white-space:nowrap;color:#ffc933}',
      'N .glv tr[data-a]{cursor:pointer}',
      'N .glv tr[data-a]:hover td{background:#2c251e}',
      'N .glv td{line-height:1.45;padding:7px 8px}',
      'N .glv td.c{width:54px;color:#ffc933}',
      'N .stp{display:inline-flex;align-items:center;gap:4px;white-space:nowrap}',
      'N .stp b{width:28px;height:28px;line-height:28px;text-align:center;border-radius:8px;background:#40372d;color:#f4efe6;cursor:pointer;font-size:16px;font-weight:400;user-select:none}',
      'N .stp b:hover{background:#5a4d3e}',
      'N .stp input{width:52px;height:28px;box-sizing:border-box;background:#0e0b09;border:1px solid #ffffff1c;border-radius:8px;color:#f4efe6;text-align:center;font:inherit;font-weight:700;outline:none}',
      'N .stp input:focus{border-color:#c9a46a}',
      'N .stp i{font-style:normal;color:var(--td);font-size:12px}',
      'N .stp.is-ro b{display:none}',
      'N .nnote{color:var(--td);margin:8px 0 0;line-height:1.5}',
      'N .nnote b{color:var(--tm)}',
      'N .fold{margin-top:14px;padding:2px 10px 10px;border-radius:10px;background:#211b16}',
      'N .fold-t{padding:8px 0 0;cursor:pointer;color:#f4efe6;font-size:14px;font-weight:700}',
      'N .fold-t:hover{color:#ffc933}',
      'N .tx{display:grid;grid-template-columns:130px minmax(0,1fr) minmax(0,1fr);gap:8px 10px;align-items:center;margin-top:10px}',
      '@extra',
      'N .tx .auto{color:#d9cfc0;line-height:1.4}',
      'N .tx .hd2{color:var(--td);font-size:12px}',
      'N .chk{display:flex;align-items:center;gap:8px;margin-top:10px;color:var(--tm);cursor:pointer}',
      'N .chk input{accent-color:#ffc933}',
      'N .ed-acts{display:flex;flex-wrap:wrap;gap:8px;margin-top:16px;align-items:center}',
      'B .gbtn{display:inline-flex;align-items:center;min-height:32px;box-sizing:border-box;padding:4px 14px;border-radius:8px;color:#201a10;background:#ffc933;cursor:pointer;font-weight:700}',
      'B .gbtn:hover{background:#ffd75e}',
      'B .gbtn.dim{color:#f4efe6;background:#40372d}',
      'B .gbtn.dim:hover{background:#5a4d3e}',
      'B .gbtn.is-dis{opacity:.4;pointer-events:none}',
      'N .add-cta{padding:14px;margin-top:14px;border-radius:10px;background:#211b16;color:var(--td);line-height:1.5}',
      'N .add-cta .gbtn{margin:10px 8px 0 0}',
      'P &{' + VARS + 'position:absolute;inset:0;z-index:50;background:#0000008c;display:flex;align-items:center;justify-content:center;color:var(--tm);font-size:13px;line-height:1.35}',
      'P .fxp-card{width:calc(100% - 40px);max-width:1400px;height:calc(100% - 40px);max-height:820px;box-sizing:border-box;display:grid;grid-template-rows:auto minmax(0,1fr) auto;overflow:hidden;border:1px solid #ffffff1c;border-radius:14px;background:#17130f}',
      'P .fxp-hd{display:flex;flex-wrap:wrap;align-items:center;gap:8px 14px;padding:9px 12px 9px 14px;background:#211b16;border-bottom:1px solid #ffffff1c}',
      'P .fxp-hd .t{font-size:17px;font-weight:700;color:#f4efe6}',
      'P .fxp-hd .t small{display:block;font-size:12px;color:var(--td);font-weight:400}',
      'P .fxp-q{flex:1;min-width:220px;height:34px;box-sizing:border-box;display:flex;align-items:center;gap:8px;border:1px solid #ffffff1c;border-radius:8px;background:#0e0b09;padding:0 10px}',
      'P .fxp-q:focus-within{border-color:#c9a46a}',
      'P .fxp-q input{flex:1;min-width:0;background:none;border:0;outline:none;color:#f4efe6;font:inherit;font-size:14px;padding:0}',
      'P .fxp-q input::placeholder{color:#8b8276}',
      'P .fxp-q span{color:var(--td)}',
      'P .fxp-src{display:flex;flex-wrap:wrap;gap:6px}',
      'P .fxp-src span{height:30px;box-sizing:border-box;display:inline-flex;align-items:center;gap:6px;padding:0 12px;border-radius:15px;background:#40372d;color:#d9cfc0;cursor:pointer;white-space:nowrap}',
      'P .fxp-src span:hover{background:#5a4d3e}',
      'P .fxp-src span b{color:#f4efe6}',
      'P .fxp-src span.is-on,.fxp-src span.is-on b{background:#ffc933;color:#201a10}',
      'P .fxp-x{width:32px;line-height:32px;border-radius:8px;text-align:center;font-size:15px;background:#40372d;color:#f4efe6;cursor:pointer}',
      'P .fxp-x:hover{background:#5a4d3e}',
      'P .fxp-bd{display:grid;grid-template-columns:minmax(170px,220px) minmax(0,1fr) minmax(290px,400px);min-height:0}',
      'P .fxp-rail{min-height:0;overflow-y:auto;padding:4px 8px 10px;background:#1b2024;border-right:1px solid #ffffff1c;contain:content}',
      'P .fxp-rail .rh{padding:12px 8px 6px;font-size:12px;color:#aeb4b8}',
      'P .fxp-rail .ri{display:flex;justify-content:space-between;align-items:center;gap:8px;min-height:32px;box-sizing:border-box;padding:4px 10px;border-radius:8px;cursor:pointer;color:#d9cfc0}',
      'P .fxp-rail .ri:hover{background:#303940}',
      'P .fxp-rail .ri.is-on{background:#51442f;color:#ffc933}',
      'P .fxp-rail .ri.is-zero{opacity:.4}',
      'P .fxp-rail .ri b{font-weight:400;font-size:12px;color:#aeb4b8}',
      'P .fxp-list{min-height:0;overflow-y:auto;padding:0 8px 12px 12px;contain:content}',
      'P .fxp-list .ch{padding:12px 2px 6px;font-size:14px;font-weight:700;color:#f4efe6}',
      'P .fxc{display:grid;grid-template-columns:44px minmax(0,1fr);gap:10px;align-items:center;margin-bottom:5px;padding:6px 10px 6px 7px;border:1px solid transparent;border-radius:8px;background:#211b16;cursor:pointer;contain:content}',
      'P .fxc:hover{background:#2c251e}',
      'P .fxc.is-sel{border-color:#ffc933;background:#51442f}',
      'P .fxc.is-added img,.fxc.is-added .fxc-n{opacity:.5}',
      'P .fxc img{width:44px;height:44px;object-fit:contain}',
      'P .fxc-n{font-weight:700;color:#f4efe6}',
      'P .fxc-w{font-size:12px;color:var(--td)}',
      'P .fxc-m{display:flex;flex-wrap:wrap;gap:3px 8px;align-items:center;margin-top:3px;font-size:12px;color:var(--td)}',
      'P .fxp-none{padding:40px;text-align:center;color:var(--td)}',
      'P .fxd{min-height:0;overflow-y:auto;border-left:1px solid #ffffff1c;padding:14px;background:#2c251e;contain:content}',
      'P .fxd-top{display:grid;grid-template-columns:76px minmax(0,1fr);gap:12px;align-items:center}',
      'P .fxd-top img{width:76px;height:76px;box-sizing:border-box;padding:6px;object-fit:contain;border-radius:10px;background:#0f0c0a}',
      'P .fxd-n{font-size:16px;font-weight:700;color:#f4efe6}',
      'P .fxd-s{display:flex;gap:4px 8px;align-items:center;margin-top:4px;flex-wrap:wrap}',
      'P .fxd-s code{font:11px var(--mono);color:var(--td);overflow-wrap:anywhere}',
      'P .fxd-w{margin-top:12px;line-height:1.5}',
      'P .fxd h4{margin:16px 0 6px;font-size:14px;color:#f4efe6;font-weight:700}',
      'P .fxd table{width:100%;border-collapse:collapse;margin:0}',
      'P .fxd td{padding:5px 0;border-bottom:1px solid #ffffff12;vertical-align:top}',
      'P .fxd td:first-child{color:var(--td);width:46%;padding-right:10px}',
      'P .fxd-rd,.fxd-gc{padding:8px 10px;margin-bottom:6px;border-radius:8px;background:#1b1612}',
      'P .fxd-rd .l,.fxd-gc .n{color:#ffc933;font-weight:700}',
      'P .fxd-rd .d,.fxd-gc .d{margin-top:4px;line-height:1.5}',
      'P .fxd-gc .m{margin-top:4px;font-size:12px;color:var(--td)}',
      'P .fxd .ub{display:flex;flex-wrap:wrap;gap:6px}',
      'P .fxd .ub span{display:inline-flex;gap:6px;align-items:center;padding:2px 8px 2px 3px;border-radius:8px;background:#1b1612;font-size:12px;color:#d9cfc0}',
      'P .fxd .ub img{width:22px;height:22px;object-fit:contain}',
      'P .fxd .fn{margin-top:6px;font-size:12px;color:var(--td);line-height:1.5}',
      'P .fxd .gbtn{margin-top:16px}',
      'P .fxp-ft{display:flex;align-items:center;gap:14px;padding:8px 14px;border-top:1px solid #ffffff1c;background:#14100d;color:var(--td);font-size:12px}',
      'I &{' + VARS + 'position:absolute;z-index:60;width:720px;max-width:calc(100% - 20px);box-sizing:border-box;padding:12px 6px 6px 12px;background:#211b16;border:1px solid #c9a46a;border-radius:12px;font-size:13px}',
      'I .icg{display:flex;flex-wrap:wrap;gap:5px;margin:0 6px 10px 0}',
      'I .icg span{padding:5px 11px;border-radius:14px;color:#d9cfc0;background:#40372d;cursor:pointer;white-space:nowrap}',
      'I .icg span:hover{background:#5a4d3e}',
      'I .icg span.is-on{background:#ffc933;color:#201a10}',
      'I ::-webkit-scrollbar{width:6px}',
      'I ::-webkit-scrollbar-thumb{background:#5a4d3e;border-radius:3px}',
      'I .icl{display:grid;grid-template-columns:repeat(auto-fill,minmax(62px,1fr));gap:5px;max-height:400px;overflow-y:auto;padding:0 4px 6px 0;contain:content}',
      'I img{width:100%;height:60px;box-sizing:border-box;object-fit:contain;padding:6px;border:1px solid transparent;border-radius:8px;background:#0f0c0a;cursor:pointer}',
      'I img:hover{border-color:#ffc933}',
      'T &{position:absolute;left:50%;bottom:74px;transform:translateX(-50%);background:#211b16;border:1px solid #c9a46a;border-radius:10px;color:#ece6da;padding:10px 18px;font-size:13px;z-index:40}',
      'T b{color:#ffc933}'
    ];

    function editorCss(cls, extra) {
      const at = CSS_BASE.indexOf("@extra");

      return CSS_BASE.slice(0, at).concat(extra, CSS_BASE.slice(at + 1)).map(line => line.split('{c}').join(cls));
    }

    return { SEARCH_ICON, MAX_LEVELS, MAX_GIVES, GAME_PREFIX, REWARD_ICONS, ICON_GROUPS, TOAST_MS, INT_FIELD, STAT_MAX, NO_SCRIPT, VARS, scopedCss, injectStyle, isObj, isArr, isNum, clone, round2, fmt, range, L, Lf, Ln, listOn, zhOf, both, say, sayList, CHINESE, packWords, ESCAPES, esc, isEmptyVal, zeroOf, allKeys, sameVal, h, normText, textIn, shown, CATS, GROUP_TALENTS, SKILL_TALENTS, XP_SKILLS, WORK, STATS, ROBOTS, robotScript, robotName, named, nameOptions, num, pct, neg, hours, pick, hide, fromTemplate, fill, optionsOf, isOptionOn, availableOptions, groupUnknown, opt, itemCount, plural, numericBuffKeys, FX, fx, FX_BY_ID, picksOf, numsOf, hidesOf, fieldName, display, toRaw, defaultAt, match, rawCache, FIELD_RANK, prettyScript, rawLabel, RAW_NOTE, unitText, cardText, readsAsPercent, rawFx, gameCards, gameCardsHtml, cat, talentIcons, fxIcon, fxName, fromRoot, scriptOfGive, fixedFrom, roundTrips, isEditable, isAutoOn, showsAuto, valsOf, autoLine, autoLevelText, autoDesc, plainDesc, addsUp, totalVals, totalText, totalNoteHtml, baseText, nameOf, descOf, hasLevelDescs, entryOf, entryOrGhost, levelCount, markChanged, givesChanged, adopt, resetOrDelete, nextStep, setGive, setPick, writeText, saved, discard, send, numText, unitOf, tag, isGhost, listIds, searchWords, searchText, matchesSearch, searchHtml, noMatchHtml, refreshList, clearSearch, focusSearch, showSelectedRow, fitHeight, watchHeight, renderAfterChange, watchPresses, onSearchKey, refreshSaved, pvBarHtml, drawTab, drawParts, drawPaged, setHtml, fillIcons, editorParts, editorHtml, hasNoScript, ghostHtml, ghostLevelsHtml, pickHtml, stepper, descTarget, refreshPreview, talentName, winEl, haystack, matchesQuery, pickerLists, isOnOtherGive, closePicker, renderPicker, railHtml, cardMeta, listHtml, paramRow, readsHtml, readsLine, chooseButton, choose, onPickerDouble, onPickerKey, iconsHtml, iconGroupName, showIconGroup, closeIcons, onDocDown, closeOverlays, closeToast, clampLevel, select, setText, viewIds, keepSelectionInView, afterRemove, onInput, hideTab, escapeTab, editorCss };
  }
})();
