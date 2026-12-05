// PixelHaven V3.1 — Bilingual (EN/ID) Customizable Retro-Anime Start Page (MV3 CSP-Safe)
(function () {
  const CFG_OWNER = (window.PIXELHAVEN_OWNER || 'PLAYER 1').trim() || 'PLAYER 1';
  const CFG_PRESET = window.PIXELHAVEN_DEFAULT_PRESET || 'twilight';
  const CFG_LANG = window.PIXELHAVEN_LANG === 'id' ? 'id' : 'en';
  const STORE_KEY = 'pixelhaven_startpage_v3';

  const I18N = {
    en: {
      days: ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'],
      months: ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'],
      morning: (n) => `GOOD MORNING, ${n}!`,
      afternoon: (n) => `GOOD AFTERNOON, ${n}!`,
      evening: (n) => `GOOD EVENING, ${n}!`,
      night: (n) => `COZY NIGHT, ${n}!`,
      searchPlaceholder: "Search games, anime, lo-fi beats, or press '/' to type...",
      searchBtn: 'SEARCH',
      playerPrefix: 'PLAYER:',
      welcome: (n) => `Welcome back, ${n}! Click me for a cozy boost or play Rain & 16-Bit Lo-Fi below~`,
      xpLabel: 'DAILY EXP',
      rainBtn: 'Cozy Rain',
      lofiBtn: '16-Bit Lo-Fi',
      questTitle: (n) => `[*] ${n}'S DAILY QUESTS`,
      questPlaceholder: 'Add a daily quest...',
      pomoTitle: '[*] FOCUS TIMER',
      pomoFocus: 'BOSS FOCUS SESSION (25M)',
      pomoInn: 'COZY INN REST (5M)',
      diaryTitle: '[*] ADVENTURE DIARY',
      diaryPlaceholder: 'Write daily notes, anime watchlist, or retro game backlog... (auto-saved)',
      portalsSub: 'Everyday quick links',
      questDone: (n) => `Quest complete, ${n}! +25 XP earned~`,
      levelUp: (n, lv) => `LEVEL UP!! Awesome job ${n}, you reached LV.${lv}!`,
      pomoDoneFocus: (n) => `BOSS FOCUS CLEARED! +30 XP for ${n}! Time for a 5m Cozy Inn rest~`,
      pomoDoneInn: (n) => `HP & MP restored, ${n}! Ready for the next quest~`,
      quotes: (n) => [
        `Stay chill, ${n}! Slow and steady is the most OP RPG build~`,
        `Cozy gamer tip: look away from the screen for 20s to keep your eyes fresh!`,
        `Try turning on Cozy Rain + 16-Bit Lo-Fi for instant anime night vibes~`,
        `Every quest cleared gives +25 XP! Keep leveling up today, ${n}!`,
        `Don't forget to save your progress before entering the next dungeon!`,
        `Need a breather, ${n}? Switch the timer to INN 5M to recharge~`
      ],
      defaultQuests: [
        { text: 'Drink water & stretch for 1 minute', done: false },
        { text: 'Finish 1 Boss Focus session (25m)', done: false },
        { text: 'Watch anime / play a retro game!', done: false }
      ]
    },
    id: {
      days: ['Minggu', 'Senin', 'Selasa', 'Rabu', 'Kamis', 'Jumat', 'Sabtu'],
      months: ['Januari', 'Februari', 'Maret', 'April', 'Mei', 'Juni', 'Juli', 'Agustus', 'September', 'Oktober', 'November', 'Desember'],
      morning: (n) => `SELAMAT PAGI, ${n}!`,
      afternoon: (n) => `SELAMAT SIANG, ${n}!`,
      evening: (n) => `SELAMAT SORE, ${n}!`,
      night: (n) => `SELAMAT MALAM, ${n}!`,
      searchPlaceholder: "Cari game, anime, lagu lo-fi, atau tekan '/' untuk mengetik...",
      searchBtn: 'CARI',
      playerPrefix: 'PEMAIN:',
      welcome: (n) => `Halo ${n}! Klik aku buat mood booster atau nyalakan Hujan & 16-Bit Lo-Fi di bawah~`,
      xpLabel: 'EXP HARIAN',
      rainBtn: 'Hujan Santai',
      lofiBtn: '16-Bit Lo-Fi',
      questTitle: (n) => `[*] DAILY QUEST ${n}`,
      questPlaceholder: 'Tambah quest harian...',
      pomoTitle: '[*] TIMER FOKUS',
      pomoFocus: 'SESI BOSS FOCUS (25M)',
      pomoInn: 'ISTIRAHAT COZY INN (5M)',
      diaryTitle: '[*] CATATAN HARIAN',
      diaryPlaceholder: 'Tulis catatan harian, daftar anime favorit, atau ide project... (tersimpan otomatis)',
      portalsSub: 'Akses cepat keseharian',
      questDone: (n) => `Quest selesai, ${n}! +25 XP didapat~`,
      levelUp: (n, lv) => `LEVEL UP!! Keren banget ${n}, sekarang LV.${lv}!`,
      pomoDoneFocus: (n) => `BOSS FOCUS SELESAI! +30 XP untuk ${n}! Istirahat 5m di Cozy Inn yuk~`,
      pomoDoneInn: (n) => `HP & MP ${n} penuh kembali! Siap lanjut petualangan~`,
      quotes: (n) => [
        `Semangat ${n}! Pelan tapi konsisten adalah jurus RPG paling OP~`,
        `Tips sehat gamer: lihat ke jauh 20 detik biar mata tetap adem!`,
        `Nyalakan Hujan Santai + 16-Bit Lo-Fi untuk suasana kamar anime malam~`,
        `Satu quest selesai = +25 XP! Ayo kejar Level Up hari ini, ${n}!`,
        `Save progress dulu sebelum lanjut ke dungeon berikutnya, ${n}!`,
        `Kalau capek, klik INN 5M di Focus Timer buat isi ulang HP & MP~`
      ],
      defaultQuests: [
        { text: 'Minum air & istirahatkan mata sejenak', done: false },
        { text: 'Selesaikan 1 sesi Boss Focus 25 menit', done: false },
        { text: 'Nonton anime / main retro game favorit!', done: false }
      ]
    }
  };

  let state = (() => {
    try {
      const s = JSON.parse(localStorage.getItem(STORE_KEY) || '{}');
      return {
        owner: CFG_OWNER,
        lang: s.langManual ? (s.lang || CFG_LANG) : CFG_LANG,
        langManual: !!s.langManual,
        preset: s.presetManual ? (s.preset || CFG_PRESET) : CFG_PRESET,
        presetManual: !!s.presetManual,
        xp: typeof s.xp === 'number' ? s.xp : 35,
        level: typeof s.level === 'number' ? s.level : 1,
        diary: s.diary || '',
        quests: Array.isArray(s.quests) ? s.quests : I18N[CFG_LANG].defaultQuests
      };
    } catch {
      return { owner: CFG_OWNER, lang: CFG_LANG, langManual: false, preset: CFG_PRESET, presetManual: false, xp: 35, level: 1, diary: '', quests: I18N[CFG_LANG].defaultQuests };
    }
  })();

  const saveState = () => localStorage.setItem(STORE_KEY, JSON.stringify(state));
  const T = () => I18N[state.lang] || I18N.en;

  function applyLanguageUI() {
    const t = T();
    const nameUp = state.owner.toUpperCase();
    document.documentElement.lang = state.lang;
    document.title = `${state.owner} — PixelHaven Retro Anime`;
    document.getElementById('brandOwner').textContent = nameUp;
    document.getElementById('playerLabel').textContent = `${t.playerPrefix} ${nameUp}`;
    document.getElementById('searchInput').placeholder = t.searchPlaceholder;
    document.getElementById('btnSearch').textContent = t.searchBtn;
    document.getElementById('xpLabel').textContent = t.xpLabel;
    document.getElementById('btnRain').textContent = t.rainBtn;
    document.getElementById('btnLofi').textContent = t.lofiBtn;
    document.getElementById('questTitle').textContent = t.questTitle(nameUp);
    document.getElementById('questInput').placeholder = t.questPlaceholder;
    document.getElementById('pomoTitle').textContent = t.pomoTitle;
    document.getElementById('diaryTitle').textContent = t.diaryTitle;
    document.getElementById('diaryBox').placeholder = t.diaryPlaceholder;
    document.getElementById('portalsSub').textContent = t.portalsSub;
    document.getElementById('btnLangToggle').textContent = state.lang === 'en' ? 'EN -> ID' : 'ID -> EN';
    document.getElementById('companionSpeech').textContent = t.welcome(state.owner);
    tickClock();
    updatePomoUI();
  }

  document.getElementById('btnLangToggle').addEventListener('click', () => {
    state.lang = state.lang === 'en' ? 'id' : 'en';
    state.langManual = true;
    saveState();
    playChime(700, 0.08);
    applyLanguageUI();
  });

  function setPreset(p, manual = false) {
    state.preset = p;
    if (manual) state.presetManual = true;
    document.body.setAttribute('data-preset', p);
    document.querySelectorAll('[data-set-preset]').forEach((btn) => {
      btn.classList.toggle('active', btn.dataset.setPreset === p);
    });
    saveState();
  }
  document.querySelectorAll('[data-set-preset]').forEach((btn) => {
    btn.addEventListener('click', () => { playChime(660, 0.08); setPreset(btn.dataset.setPreset, true); });
  });
  setPreset(state.preset, false);

  function tickClock() {
    const d = new Date(), t = T(), pad = (n) => String(n).padStart(2, '0');
    document.getElementById('clockHM').textContent = `${pad(d.getHours())}:${pad(d.getMinutes())}`;
    document.getElementById('clockSec').textContent = `:${pad(d.getSeconds())}`;
    document.getElementById('dateLine').textContent = `${t.days[d.getDay()]}, ${pad(d.getDate())} ${t.months[d.getMonth()]} ${d.getFullYear()}`;
    const h = d.getHours(), n = state.owner.toUpperCase();
    document.getElementById('greeting').textContent =
      h >= 5 && h < 11 ? t.morning(n) : h >= 11 && h < 15 ? t.afternoon(n) : h >= 15 && h < 18 ? t.evening(n) : t.night(n);
  }
  setInterval(tickClock, 1000);

  // Search
  const ENGINES = {
    google: (q) => `https://www.google.com/search?q=${encodeURIComponent(q)}`,
    youtube: (q) => `https://www.youtube.com/results?search_query=${encodeURIComponent(q)}`,
    steam: (q) => `https://store.steampowered.com/search/?term=${encodeURIComponent(q)}`,
    mal: (q) => `https://myanimelist.net/search/all?q=${encodeURIComponent(q)}`,
    github: (q) => `https://github.com/search?q=${encodeURIComponent(q)}`
  };
  let activeEngine = 'google';
  document.querySelectorAll('.eng-btn').forEach((btn) => {
    btn.addEventListener('click', () => {
      activeEngine = btn.dataset.eng;
      document.querySelectorAll('.eng-btn').forEach((b) => b.classList.toggle('active', b === btn));
      document.getElementById('searchInput').focus();
    });
  });
  document.getElementById('searchForm').addEventListener('submit', (e) => {
    e.preventDefault();
    const q = document.getElementById('searchInput').value.trim();
    if (q) window.location.href = ENGINES[activeEngine](q);
  });
  window.addEventListener('keydown', (e) => {
    if (e.key === '/' && document.activeElement.tagName !== 'INPUT' && document.activeElement.tagName !== 'TEXTAREA') {
      e.preventDefault(); document.getElementById('searchInput').focus();
    }
  });

  // Companion & XP
  let qIdx = 0;
  document.getElementById('avatarBox').addEventListener('click', () => {
    const qs = T().quotes(state.owner);
    qIdx = (qIdx + 1) % qs.length;
    document.getElementById('companionSpeech').textContent = qs[qIdx];
    playChime(784, 0.09);
  });

  function renderXp() {
    document.getElementById('levelBadge').textContent = `LV.${state.level}`;
    document.getElementById('xpText').textContent = `${state.xp} / 100 XP`;
    document.getElementById('xpFill').style.width = `${Math.min(100, state.xp)}%`;
  }
  function grantXp(amount, msg) {
    state.xp += amount;
    if (state.xp >= 100) {
      state.xp -= 100; state.level += 1;
      document.getElementById('companionSpeech').textContent = T().levelUp(state.owner, state.level);
      playVictoryFanfare();
    } else {
      document.getElementById('companionSpeech').textContent = msg;
      playSparkle();
    }
    renderXp(); saveState();
  }
  renderXp();

  // Quests
  function renderQuests() {
    const wrap = document.getElementById('questList');
    wrap.innerHTML = '';
    state.quests.forEach((q, idx) => {
      const div = document.createElement('div');
      div.className = 'quest-item' + (q.done ? ' done' : '');
      const cb = document.createElement('input');
      cb.type = 'checkbox'; cb.checked = q.done;
      cb.addEventListener('change', () => {
        const was = q.done; q.done = cb.checked;
        if (!was && q.done) grantXp(25, T().questDone(state.owner));
        else saveState();
        renderQuests();
      });
      const span = document.createElement('span'); span.textContent = q.text;
      const del = document.createElement('button'); del.type = 'button'; del.className = 'quest-del mono'; del.textContent = 'x';
      del.addEventListener('click', () => { state.quests.splice(idx, 1); saveState(); renderQuests(); });
      div.append(cb, span, del); wrap.appendChild(div);
    });
  }
  document.getElementById('questForm').addEventListener('submit', (e) => {
    e.preventDefault();
    const inp = document.getElementById('questInput'), txt = inp.value.trim();
    if (!txt) return;
    state.quests.push({ text: txt, done: false }); inp.value = '';
    playChime(660, 0.08); saveState(); renderQuests();
  });
  renderQuests();

  // Pomodoro
  let pomoMode = 'focus', pomoSec = 25 * 60, pomoTimer = null;
  function updatePomoUI() {
    const m = String(Math.floor(pomoSec / 60)).padStart(2, '0');
    const s = String(pomoSec % 60).padStart(2, '0');
    document.getElementById('pomoClock').textContent = `${m}:${s}`;
    document.getElementById('pomoModeLabel').textContent = pomoMode === 'focus' ? T().pomoFocus : T().pomoInn;
    document.getElementById('pomoStatus').textContent = pomoTimer ? 'RUNNING' : 'READY';
    document.getElementById('pomoStartBtn').textContent = pomoTimer ? 'PAUSE' : 'START';
    document.getElementById('pomoSwitchBtn').textContent = pomoMode === 'focus' ? 'INN 5M' : 'FOC 25M';
  }
  document.getElementById('pomoStartBtn').addEventListener('click', () => {
    playChime(587, 0.08);
    if (pomoTimer) { clearInterval(pomoTimer); pomoTimer = null; }
    else {
      pomoTimer = setInterval(() => {
        if (pomoSec > 0) { pomoSec--; updatePomoUI(); }
        else {
          clearInterval(pomoTimer); pomoTimer = null; playVictoryFanfare();
          if (pomoMode === 'focus') { grantXp(30, T().pomoDoneFocus(state.owner)); pomoMode = 'inn'; pomoSec = 5 * 60; }
          else { document.getElementById('companionSpeech').textContent = T().pomoDoneInn(state.owner); pomoMode = 'focus'; pomoSec = 25 * 60; }
          updatePomoUI();
        }
      }, 1000);
    }
    updatePomoUI();
  });
  document.getElementById('pomoSwitchBtn').addEventListener('click', () => { clearInterval(pomoTimer); pomoTimer = null; pomoMode = pomoMode === 'focus' ? 'inn' : 'focus'; pomoSec = pomoMode === 'focus' ? 25 * 60 : 5 * 60; playChime(523, 0.08); updatePomoUI(); });
  document.getElementById('pomoResetBtn').addEventListener('click', () => { clearInterval(pomoTimer); pomoTimer = null; pomoSec = pomoMode === 'focus' ? 25 * 60 : 5 * 60; playChime(440, 0.08); updatePomoUI(); });

  // Diary
  const diaryBox = document.getElementById('diaryBox');
  diaryBox.value = state.diary || '';
  diaryBox.addEventListener('input', () => {
    state.diary = diaryBox.value; saveState();
    const lbl = document.getElementById('diarySaved'); lbl.textContent = 'SAVED!';
    setTimeout(() => (lbl.textContent = 'AUTO-SAVED'), 900);
  });

  // Fast Travel Bookmarks
  const BOOKMARKS = [
    { name: 'YouTube', url: 'https://www.youtube.com', tag: 'YT', col: '#FF7A90' },
    { name: 'Steam', url: 'https://store.steampowered.com', tag: 'ST', col: '#82B1FF' },
    { name: 'MyAnimeList', url: 'https://myanimelist.net', tag: 'AN', col: '#F79AC0' },
    { name: 'Spotify', url: 'https://open.spotify.com', tag: 'SP', col: '#64E2C6' },
    { name: 'GitHub', url: 'https://github.com', tag: 'GH', col: '#C39BFF' },
    { name: 'Discord', url: 'https://discord.com/app', tag: 'DC', col: '#9CCBFF' },
    { name: 'Itch.io', url: 'https://itch.io', tag: 'IT', col: '#FFD166' },
    { name: 'Twitch', url: 'https://www.twitch.tv', tag: 'TW', col: '#B388FF' }
  ];
  const bmGrid = document.getElementById('bookmarksGrid');
  BOOKMARKS.forEach((b) => {
    const a = document.createElement('a'); a.className = 'bm-tile'; a.href = b.url;
    const dot = document.createElement('span'); dot.className = 'bm-dot mono'; dot.style.background = b.col; dot.textContent = b.tag;
    const name = document.createElement('span'); name.textContent = b.name;
    a.append(dot, name); bmGrid.appendChild(a);
  });

  // Offline Web Audio
  let actx = null, masterGain = null;
  function getAudio() {
    if (!actx) {
      actx = new (window.AudioContext || window.webkitAudioContext)();
      masterGain = actx.createGain();
      masterGain.gain.value = Number(document.getElementById('volSlider').value) / 100;
      masterGain.connect(actx.destination);
    }
    if (actx.state === 'suspended') actx.resume();
    return actx;
  }
  document.getElementById('volSlider').addEventListener('input', (e) => { if (masterGain) masterGain.gain.value = Number(e.target.value) / 100; });
  function playChime(freq, dur = 0.14) {
    const ctx = getAudio(), osc = ctx.createOscillator(), g = ctx.createGain();
    osc.type = 'triangle'; osc.frequency.value = freq;
    g.gain.setValueAtTime(0.001, ctx.currentTime);
    g.gain.linearRampToValueAtTime(0.18, ctx.currentTime + 0.01);
    g.gain.exponentialRampToValueAtTime(0.0001, ctx.currentTime + dur);
    osc.connect(g); g.connect(masterGain); osc.start(); osc.stop(ctx.currentTime + dur + 0.02);
  }
  const playSparkle = () => [784, 1046.5].forEach((f, i) => setTimeout(() => playChime(f, 0.25), i * 80));
  const playVictoryFanfare = () => [523.25, 659.25, 783.99, 1046.5].forEach((f, i) => setTimeout(() => playChime(f, 0.35), i * 110));

  let rainNode = null;
  document.getElementById('btnRain').addEventListener('click', function () {
    const ctx = getAudio();
    if (rainNode) { rainNode.stop(); rainNode.disconnect(); rainNode = null; this.classList.remove('on'); return; }
    const len = ctx.sampleRate * 3, buf = ctx.createBuffer(1, len, ctx.sampleRate), data = buf.getChannelData(0);
    let b0 = 0, b1 = 0, b2 = 0;
    for (let i = 0; i < len; i++) { const w = Math.random() * 2 - 1; b0 = 0.997 * b0 + w * 0.029; b1 = 0.985 * b1 + w * 0.032; b2 = 0.950 * b2 + w * 0.048; data[i] = (b0 + b1 + b2) * 0.22; }
    const src = ctx.createBufferSource(); src.buffer = buf; src.loop = true;
    const lp = ctx.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 1100;
    const g = ctx.createGain(); g.gain.value = 0.38;
    src.connect(lp); lp.connect(g); g.connect(masterGain); src.start();
    rainNode = src; this.classList.add('on');
  });

  let lofiTimer = null, chordStep = 0;
  const CHORDS = [[261.63,329.63,392,493.88,587.33],[220,261.63,329.63,392,493.88],[174.61,220,261.63,329.63,493.88],[196,246.94,293.66,329.63,440]];
  function playLofiChord() {
    const ctx = getAudio(), notes = CHORDS[chordStep++ % CHORDS.length];
    notes.forEach((freq, idx) => {
      const osc = ctx.createOscillator(), lp = ctx.createBiquadFilter(), g = ctx.createGain();
      osc.type = idx === 0 ? 'sine' : 'triangle'; osc.frequency.value = freq;
      lp.type = 'lowpass'; lp.frequency.value = 900;
      const start = ctx.currentTime + idx * 0.045;
      g.gain.setValueAtTime(0.0001, start); g.gain.linearRampToValueAtTime(0.055, start + 0.14); g.gain.exponentialRampToValueAtTime(0.0008, start + 2.4);
      osc.connect(lp); lp.connect(g); g.connect(masterGain); osc.start(start); osc.stop(start + 2.5);
    });
  }
  document.getElementById('btnLofi').addEventListener('click', function () {
    if (lofiTimer) { clearInterval(lofiTimer); lofiTimer = null; this.classList.remove('on'); }
    else { playLofiChord(); lofiTimer = setInterval(playLofiChord, 2600); this.classList.add('on'); }
  });

  // Subtle floating particles
  const canvas = document.getElementById('ambientCanvas'), c2d = canvas.getContext('2d');
  const particles = Array.from({ length: 34 }, () => ({ x: Math.random() * window.innerWidth, y: Math.random() * window.innerHeight, s: Math.random() > 0.5 ? 4 : 3, vx: (Math.random() - 0.35) * 0.45, vy: 0.25 + Math.random() * 0.55, a: 0.25 + Math.random() * 0.55 }));
  const resize = () => { canvas.width = window.innerWidth; canvas.height = window.innerHeight; };
  window.addEventListener('resize', resize); resize();
  function loop() {
    c2d.clearRect(0, 0, canvas.width, canvas.height);
    const cols = state.preset === 'sakura' ? ['#F79AC0','#FFE8F2','#FFE099'] : state.preset === 'neon' ? ['#5CE1E6','#FF6EC7','#B388FF'] : ['#FFD166','#FF7A90','#64E2C6'];
    particles.forEach((pt, i) => {
      pt.x += pt.vx; pt.y += pt.vy;
      if (pt.y > canvas.height + 10) { pt.y = -10; pt.x = Math.random() * canvas.width; }
      if (pt.x > canvas.width + 10) pt.x = -10; if (pt.x < -10) pt.x = canvas.width + 10;
      c2d.globalAlpha = pt.a; c2d.fillStyle = cols[i % cols.length]; c2d.fillRect(Math.round(pt.x), Math.round(pt.y), pt.s, pt.s);
    });
    requestAnimationFrame(loop);
  }
  applyLanguageUI();
  loop();
})();
