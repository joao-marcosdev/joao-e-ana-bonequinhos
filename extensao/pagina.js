/* Coloca os bonecos no rodapé da página. Tudo fica dentro de um elemento isolado (shadow DOM),
   então o site não muda a aparência deles e eles não mudam a do site. */
(async () => {
  if (window.top !== window || !document.body || document.contentType !== 'text/html') return;
  const PADRAO = { ligado: true, tamanho: 1, nicks: true, pausados: {} }, ALTURA = 300;
  const calmo = matchMedia('(prefers-reduced-motion: reduce)');
  const { QUADROS, FOLHA, LETRAS, LUGARES } = DESENHOS;
  const NICKS = { ele: 'João', ela: 'Ana' };
  let config = { ...PADRAO, ...await chrome.storage.sync.get(PADRAO) };

  const h = new Historia();
  let casa, tela, c, folha, dpr = 1, animacao = 0, antes = 0, digitandoAte = 0, mao = null;
  const deveAparecer = () => config.ligado && !config.pausados[location.hostname];

  /* ---------- ligar e desligar ---------- */
  async function ligar() {
    if (casa) return;
    casa = document.createElement('joao-e-ana');
    casa.style.cssText = 'all:initial!important;position:fixed!important;left:0!important;bottom:0!important;width:100%!important;height:0!important;z-index:2147483647!important;pointer-events:none!important';
    const raiz = casa.attachShadow({ mode: 'closed' });
    raiz.innerHTML = `<style>canvas{position:fixed;left:0;bottom:0;pointer-events:none;transition:opacity .25s}@media print{canvas{display:none}}</style><canvas aria-hidden="true"></canvas>`;
    tela = raiz.querySelector('canvas'); c = tela.getContext('2d');
    document.documentElement.append(casa);
    if (!folha) folha = await createImageBitmap(new Blob([Uint8Array.from(atob(FOLHA), l => l.charCodeAt(0))], { type: 'image/webp' }));
    if (!casa) return;                         // desligaram enquanto a imagem carregava
    medir(); h.comecar(); antes = performance.now(); animacao = requestAnimationFrame(quadro);
  }
  function desligar() {
    cancelAnimationFrame(animacao); casa?.remove(); casa = null; mao = null;
    for (const b of [h.ele, h.ela, h.par]) Object.assign(b, { naMao: false, y: 0, vx: 0, vy: 0 });
    h.juntos = false; h.coracoes = []; h.rindo = 0;
  }
  const atualizar = () => deveAparecer() ? ligar() : desligar();

  function medir() {
    dpr = devicePixelRatio || 1;
    const larg = document.documentElement.clientWidth || innerWidth, esc = Math.max(1, Math.round(config.tamanho * dpr)) / dpr;   // pixels inteiros: o desenho não borra
    for (const b of [h.ele, h.ela, h.par]) b.x *= larg / h.larg;
    h.larg = larg; h.esc = esc;
    tela.width = Math.round(larg * dpr); tela.height = Math.round(ALTURA * Math.max(1, esc) * dpr);
    tela.style.width = larg + 'px'; tela.style.height = tela.height / dpr + 'px';
  }

  /* ---------- desenho ---------- */
  function desenhar(nome, i, x, y, dir, zoom = 1) {
    const [sx, sy, w, a, ox, oy] = QUADROS[nome][i % QUADROS[nome].length], z = h.esc * zoom * dpr;
    c.setTransform(dir * z, 0, 0, z, Math.round(x * dpr), Math.round(tela.height - y * dpr)); c.drawImage(folha, sx, sy, w, a, ox, oy, w, a);
  }
  function boneco(b) {
    if (b === h.par) return desenhar(b.anim, b.anim === 'maos' ? Math.floor(b.andou / 6.2) : b.anim === 'frente' ? +(b.t % 3 > 2.8) : b.anim === 'costas' ? 0 : b.quadro, b.x, b.y, b.dir);
    if (b.naMao || b.vy) return desenhar(b.nome + '-corre', b.naMao ? Math.floor(b.t / .12) : 2, b.x, b.y, b.dir);
    if (b.anim === 'parado') return desenhar(b.nome + '-parado', b.t % 3.4 > 3.25 ? 2 : Math.floor(b.t / .6) % 2, b.x, b.y, b.dir);
    desenhar(b.nome + '-' + b.anim, Math.floor(b.andou / (b.anim === 'corre' ? 12 : 6.2)), b.x, b.y, b.dir);
  }
  function nicks() {                           // plaquinhas no estilo Minecraft
    const z = Math.max(1, Math.round(1.6 * h.esc * dpr)), larg = n => (n.length * 6 + 3) * z / dpr, { ele, ela, par, esc } = h;
    let a = { n: NICKS.ele, x: ele.x, y: ele.y }, b = { n: NICKS.ela, x: ela.x, y: ela.y };
    if (h.juntos) { const [p, q, desce] = LUGARES[par.anim]; a = { ...a, x: par.x + p * par.dir * esc, y: par.y - desce * esc }; b = { ...b, x: par.x + q * par.dir * esc, y: a.y }; }
    const livre = (larg(a.n) + larg(b.n)) / 2 + 4, d = b.x - a.x;
    if (Math.abs(d) < livre && Math.abs(a.y - b.y) < 24 * esc) { const e = (livre - Math.abs(d)) / 2, s = d < 0 ? -1 : 1; a.x -= s * e; b.x += s * e; }
    c.setTransform(1, 0, 0, 1, 0, 0);
    for (const { n, x, y } of [a, b]) {
      const w = (n.length * 6 + 3) * z, x0 = Math.round(x * dpr - w / 2), y0 = Math.round(tela.height - (y + 111 * esc) * dpr) - 12 * z;
      c.fillStyle = 'rgba(0,0,0,.55)'; c.fillRect(x0, y0, w, 12 * z); c.fillStyle = '#fff';
      [...n].forEach((letra, i) => LETRAS[letra].forEach((linha, l) => [...linha].forEach((p, k) => { if (p === 'X') c.fillRect(x0 + (2 + i * 6 + k) * z, y0 + (1 + l) * z, z, z); })));
    }
  }
  function quadro(agora) {
    animacao = requestAnimationFrame(quadro);
    if (agora - antes < 24) return;            // até uns 40 quadros por segundo: poupa bateria
    const dt = (agora - antes) / 1000; antes = agora;
    if (!casa.isConnected) document.documentElement.append(casa);   // alguns sites refazem a página inteira
    if (calmo.matches) {                       // quem pediu menos movimento vê os dois parados no canto
      h.juntos = true; Object.assign(h.par, { anim: 'frente', x: h.larg - 90 * h.esc, y: 0, dir: 1, t: 0 }); h.coracoes = [];
    } else { arrastar(dt); h.avancar(dt); }
    tela.style.opacity = agora < digitandoAte ? .12 : 1;
    c.setTransform(1, 0, 0, 1, 0, 0); c.clearRect(0, 0, tela.width, tela.height); c.imageSmoothingEnabled = false;
    if (h.juntos) boneco(h.par); else { boneco(h.ela); boneco(h.ele); }
    if (config.nicks) nicks();
    for (const p of h.coracoes) { c.globalAlpha = Math.min(1, (1.8 - p.t) * 1.6); desenhar(p.nome, 0, p.x + Math.sin(p.fase + p.t * 3) * 7 * h.esc, p.y, 1, p.z * Math.min(1, .3 + p.t * 4)); }
    c.globalAlpha = 1;
  }

  /* ---------- mouse ----------
     Os bonecos não cobrem a página: o clique só é deles se não houver um link, botão ou campo embaixo. */
  const USAVEL = 'a[href],button,input,textarea,select,label,summary,video,audio,iframe,embed,object,canvas,[contenteditable=""],[contenteditable="true"],[onclick],[tabindex]:not([tabindex="-1"]),[role="button"],[role="link"],[role="textbox"],[role="tab"],[role="menuitem"],[role="slider"]';
  function embaixo(x, y) {
    const alt = innerHeight - y, e = h.esc, perto = (b, larg) => Math.abs(x - b.x) < larg * e && alt > b.y && alt < b.y + 100 * e;
    return h.juntos ? (perto(h.par, 42) ? h.par : null) : perto(h.ele, 22) ? h.ele : perto(h.ela, 22) ? h.ela : null;
  }
  addEventListener('pointerdown', e => {
    if (!casa || !e.isTrusted || e.button !== 0 || e.pointerType === 'touch' || calmo.matches || performance.now() < digitandoAte) return;
    const quem = embaixo(e.clientX, e.clientY);
    if (!quem || e.composedPath().some(n => n instanceof Element && n.matches(USAVEL))) return;
    e.preventDefault(); e.stopPropagation();
    mao = { quem, x0: e.clientX, y0: e.clientY, x: e.clientX, y: e.clientY, ux: e.clientX, uy: e.clientY, vx: 0, vy: 0, pegou: false, dx: quem.x - e.clientX, dy: quem.y - (innerHeight - e.clientY) };
  }, true);
  for (const tipo of ['mousedown', 'mouseup', 'click', 'dragstart', 'selectstart']) addEventListener(tipo, e => { if (mao || (tipo === 'click' && soltouAgora)) { e.preventDefault(); e.stopPropagation(); } }, true);
  let soltouAgora = false;
  addEventListener('pointermove', e => {
    if (!mao) return;
    if (!(e.buttons & 1)) { soltar(); return; }    // o botão foi solto fora da janela
    mao.x = e.clientX; mao.y = e.clientY;
  }, true);
  function arrastar(dt) {
    if (!mao) return;
    if (!mao.pegou) { if (Math.abs(mao.x - mao.x0) + Math.abs(mao.y - mao.y0) < 6) return; mao.pegou = true; if (mao.quem === h.par && !h.juntos) mao.quem = h.ele; else if (mao.quem !== h.par && h.juntos) mao.quem = h.par; h.pegar(mao.quem); }
    mao.vx = mao.vx * .6 + (mao.x - mao.ux) / dt * .4; mao.vy = mao.vy * .6 + (mao.uy - mao.y) / dt * .4; mao.ux = mao.x; mao.uy = mao.y;
    mao.quem.x = Math.max(0, Math.min(h.larg, mao.x + mao.dx)); mao.quem.y = Math.max(0, Math.min(tela.height / dpr - 130 * h.esc, innerHeight - mao.y + mao.dy));
  }
  function soltar() {
    if (!mao) return;
    const m = mao; mao = null; soltouAgora = true; setTimeout(() => { soltouAgora = false; }, 0);
    if (m.pegou) h.largar(m.quem, m.vx, m.vy); else { h.chuva(m.quem.x, 6); h.pedir('beijo'); }
  }
  addEventListener('pointerup', e => { if (mao) { e.preventDefault(); e.stopPropagation(); soltar(); } }, true);
  addEventListener('pointercancel', soltar, true); addEventListener('blur', soltar);

  /* ---------- página ---------- */
  addEventListener('resize', () => { if (casa && folha) medir(); });
  addEventListener('input', e => {             // quem digita perto do rodapé vê o que está escrevendo
    const r = e.target instanceof Element && e.target.getBoundingClientRect();
    if (r && r.bottom > innerHeight - 150 * h.esc) digitandoAte = performance.now() + 2500;
  }, true);
  let y0 = scrollY, t0 = performance.now();
  addEventListener('scroll', () => { const t = performance.now(); if (t - t0 > 30) { h.rolagem = Math.max(h.rolagem, Math.abs(scrollY - y0) / (t - t0) * 1000); y0 = scrollY; t0 = t; } }, { passive: true });

  /* ---------- conversa com o menu da extensão ---------- */
  chrome.storage.onChanged.addListener(mudou => {
    for (const k in mudou) if (k in PADRAO) config[k] = mudou[k].newValue ?? PADRAO[k];
    atualizar(); if (casa && folha) medir();
  });
  chrome.runtime.onMessage.addListener((msg, _, responder) => {
    if (msg.cena && casa) h.pedir(msg.cena);
    responder({ visivel: !!casa, cena: h.cena });
  });
  atualizar();
})();
