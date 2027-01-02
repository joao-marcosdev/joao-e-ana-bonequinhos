/* Coloca os bonecos no rodapé da página. Tudo fica dentro de um elemento isolado (shadow DOM),
   então o site não muda a aparência deles e eles não mudam a do site. */
(async () => {
  if (window.top !== window || !document.body || document.contentType !== 'text/html') return;
  const PADRAO = { ligado: true, tamanho: 1, nicks: true, gucci: true, thor: true, pausados: {}, agua: 0, comer: false }, ALTURA = 300;
  const calmo = matchMedia('(prefers-reduced-motion: reduce)');
  const { QUADROS, FOLHA, LETRAS, LUGARES } = DESENHOS;
  const NICKS = { ele: 'João', ela: 'Ana' };
  let config = { ...PADRAO, ...await chrome.storage.sync.get(PADRAO) };

  const h = new Historia();
  // o que já aconteceu continua valendo na próxima página: cenas vistas e a última declaração
  const vivo = () => !!chrome.runtime?.id;     // falso quando a extensão foi atualizada e esta página ainda é da versão antiga
  const lembrado = await chrome.storage.local.get({ vistas: [], carinho: h.carinho });
  h.vistas = lembrado.vistas.filter(n => Historia.CENAS.includes(n)); h.carinho = lembrado.carinho;
  h.aoComecar = () => { if (vivo()) chrome.storage.local.set({ vistas: h.vistas }).catch(() => {}); };
  h.aoDeclarar = carinho => { if (vivo()) chrome.storage.local.set({ carinho }).catch(() => {}); };
  let casa, tela, c, folha, dpr = 1, animacao = 0, antes = 0, digitandoAte = 0, mao = null, retrato = '', estavaCalmo = false; const baloes = new Map();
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
    while (document.hidden) await new Promise(r => document.addEventListener('visibilitychange', r, { once: true }));   // aba aberta em segundo plano não gasta memória
    if (!folha) folha = await createImageBitmap(new Blob([Uint8Array.from(atob(FOLHA), l => l.charCodeAt(0))], { type: 'image/webp' }));
    if (!casa || animacao) return;             // desligaram (ou religaram) enquanto a imagem carregava
    for (const c of h.caes) c.ligado = config[c.nome];
    medir(); h.comecar(); antes = performance.now(); animacao = requestAnimationFrame(quadro);
  }
  function desligar() {
    h.limpar(); cancelAnimationFrame(animacao); animacao = 0; retrato = ''; casa?.remove(); casa = null; mao = null;
    for (const b of [h.ele, h.ela, h.par, ...h.caes]) Object.assign(b, { naMao: false, y: 0, vx: 0, vy: 0 });
    h.juntos = false; h.coracoes = []; h.rindo = 0;
  }
  const atualizar = () => deveAparecer() ? ligar() : desligar();

  function medir() {
    dpr = devicePixelRatio || 1;
    const larg = document.documentElement.clientWidth || innerWidth, esc = Math.max(1, Math.round(config.tamanho * dpr)) / dpr;   // pixels inteiros: o desenho não borra
    if (larg !== h.larg || esc !== h.esc) h.redimensionar(larg, esc);
    retrato = ''; baloes.clear();
    tela.width = Math.round(larg * dpr); tela.height = Math.round(ALTURA * Math.max(1, esc) * dpr);
    tela.style.width = larg + 'px'; tela.style.height = tela.height / dpr + 'px';
    if (!casa.popover && casa.showPopover && Math.abs(chao() - innerHeight) > 40) { casa.popover = 'manual'; casa.showPopover(); }      // site que gira ou amplia a página inteira: só a camada de cima da janela fica no lugar certo
  }

  /* ---------- desenho ---------- */
  function desenhar(nome, i, x, y, dir, zoom = 1) {
    const [sx, sy, w, a, ox, oy] = QUADROS[nome][i % QUADROS[nome].length], z = h.esc * zoom * dpr;
    c.setTransform(dir * z, 0, 0, z, Math.round(x * dpr), Math.round(tela.height - y * dpr)); c.drawImage(folha, sx, sy, w, a, ox, oy, w, a);
  }
  const altura = nome => Math.max(...QUADROS[nome].map(q => -q[5]));
  function pose(b) {                           // qual desenho, e qual quadro dele
    if (b.cao) return h.poseDoCao(b);
    if (b === h.par) return [b.anim, b.anim === 'maos' ? Math.floor(b.andou / 6.2) : b.anim === 'frente' ? +(b.t % 3 > 2.8) : b.anim === 'costas' ? 0 : b.quadro];
    const meu = b.nome + '-' + b.anim, n = QUADROS[meu] ? meu : b.anim;      // 'frente' sozinho é o desenho do casal
    if (b.naMao || b.y > 30 * h.esc) return [b.nome + '-corre', b.naMao ? Math.floor(b.t / .12) : 2];
    if (b.anim === 'parado') return [n, b.t % 3.4 > 3.25 ? 2 : Math.floor(b.t / .6) % 2];
    if (b.anim === 'frente') return [n, +(b.t % 3.4 > 3.25)];
    return [n, b.anim === 'corre' || b.anim === 'anda' ? Math.floor(b.andou / (b.anim === 'corre' ? 12 : 6.2)) : b.quadro];
  }
  function boneco(b) {
    const [n, i] = pose(b); desenhar(n, i, b.x, b.y, b.dir);
    if (QUADROS[n + '-sabor']) desenhar(n + '-sabor', i * Historia.SABORES + b.sabor, b.x, b.y, b.dir);      // a lata de Monster do sabor sorteado
    if (b.comBola) desenhar('bola', 0, b.x + b.bocaX * b.dir * h.esc, b.y + b.bocaY * h.esc, 1);
  }

  /* ---------- letras em quadradinhos ---------- */
  const pixel = () => Math.max(1, Math.round(1.6 * h.esc * dpr));
  const medeTexto = texto => [...texto].reduce((l, letra) => l + (letra === ' ' ? 4 : LETRAS[letra].split(':')[1].indexOf('/') + 1), -1);
  function escrever(p, texto, x, y, z, cor) {
    for (const letra of texto) {
      if (letra === ' ') { x += 4 * z; continue; }
      const [linha, desenho] = LETRAS[letra].split(':'), linhas = desenho.split('/'); p.fillStyle = letra === '♥' ? '#dc143c' : cor;
      linhas.forEach((l, i) => [...l].forEach((q, k) => { if (q === 'X') p.fillRect(x + k * z, y + (+linha + i) * z, z, z); })); x += (linhas[0].length + 1) * z;
    }
  }
  function guardado(chave, w, a, pintar) {     // desenha uma vez e depois só copia
    let b = baloes.get(chave); if (b) return b;
    if (baloes.size > 24) baloes.clear();
    b = new OffscreenCanvas(w, a); pintar(b.getContext('2d')); baloes.set(chave, b); return b;
  }
  function balao(b) {                          // a ponta fica sobre quem fala, e o balão não sai da janela
    const z = pixel(), linhas = b.fala.split('\n'), w = Math.max(...linhas.map(medeTexto)) + 14, a = linhas.length * 11 + 8, preto = '#141216';
    const img = guardado(b.fala, w * z, a * z, p => {
      const caixa = (cor, e) => { p.fillStyle = cor; for (const [x, y] of [[2, 0], [0, 2], [1, 1]]) p.fillRect((x + e) * z, (y + e) * z, (w - 2 * (x + e)) * z, (a - 2 * (y + e)) * z); };
      caixa(preto, 0); caixa('#fff', 1); linhas.forEach((l, i) => escrever(p, l, Math.floor((w - medeTexto(l)) / 2) * z, (3 + i * 11) * z, z, preto));
    });
    const x = b.x * dpr, meia = img.width / 2, centro = img.width >= tela.width ? tela.width / 2 : Math.max(meia, Math.min(tela.width - meia, x));
    const topo = Math.round(tela.height - (b.y + (altura(pose(b)[0]) + 2) * h.esc) * dpr) - 5 * z - img.height, bico = Math.round(Math.max(centro - meia + 7 * z, Math.min(centro + meia - 7 * z, x)));
    c.setTransform(1, 0, 0, 1, 0, 0); c.drawImage(img, Math.round(centro - meia), topo);
    for (let i = 0; i < 6; i++) { c.fillStyle = preto; c.fillRect(bico - (5 - i) * z, topo + img.height + (i - 1) * z, (2 * (5 - i) + 1) * z, z); if (i < 5) { c.fillStyle = '#fff'; c.fillRect(bico - (4 - i) * z, topo + img.height + (i - 1) * z, (2 * (4 - i) + 1) * z, z); } }
  }
  function nicks() {                           // plaquinhas no estilo Minecraft
    const z = pixel(), larg = n => (medeTexto(n) + 4) * z / dpr, { ele, ela, par, esc } = h, alto = b => { const a = altura(pose(b)[0]); return b.y + (a < 96 ? a + 2 : 111) * esc; };
    let a = { n: NICKS.ele, x: ele.x, y: alto(ele) }, b = { n: NICKS.ela, x: ela.x, y: alto(ela) };
    if (h.juntos) { const [p, q, desce] = LUGARES[par.anim]; a = { ...a, x: par.x + p * par.dir * esc, y: par.y + (111 - desce) * esc }; b = { ...b, x: par.x + q * par.dir * esc, y: a.y }; }
    const livre = (larg(a.n) + larg(b.n)) / 2 + 4, d = b.x - a.x;
    if (Math.abs(d) < livre && Math.abs(a.y - b.y) < 24 * esc) { const e = (livre - Math.abs(d)) / 2, s = d < 0 ? -1 : 1; a.x -= s * e; b.x += s * e; }
    placas([a, b]);
  }
  const nicksDosCaes = () => placas(h.ligados.filter(c => !h.semPlaca(c)).map(c => ({ n: c.placa, x: c.x, y: c.y + (altura(pose(c)[0]) + 2) * h.esc })));
  function placas(lista) {
    const z = pixel(); c.setTransform(1, 0, 0, 1, 0, 0);
    for (const { n, x, y } of lista) {
      const w = (medeTexto(n) + 4) * z, placa = guardado('nick ' + n, w, 12 * z, p => { p.fillStyle = 'rgba(0,0,0,.55)'; p.fillRect(0, 0, w, 12 * z); escrever(p, n, 2 * z, z, z, '#fff'); });
      c.drawImage(placa, Math.round(x * dpr - w / 2), Math.round(tela.height - y * dpr) - 12 * z);
    }
  }
  function quadro(agora) {
    animacao = requestAnimationFrame(quadro);
    if (agora - antes < 24) return;            // até uns 40 quadros por segundo: poupa bateria
    const dt = (agora - antes) / 1000; antes = agora;
    if (!casa.isConnected) { casa.popover = null; document.documentElement.append(casa); medir(); }   // alguns sites refazem a página inteira
    if (devicePixelRatio !== dpr) medir();     // a janela foi para um monitor com outra escala
    const cheia = !!document.fullscreenElement;                      // vídeo, jogo ou apresentação em tela cheia: eles saem da frente
    if (calmo.matches) {                       // quem pediu menos movimento vê os dois parados no canto
      if (!estavaCalmo) h.limpar(); estavaCalmo = true;
      h.juntos = true; Object.assign(h.par, { anim: 'frente', x: h.larg - 124 * h.esc, y: 0, dir: 1, t: 0 }); h.coracoes = [];
      for (const c of h.caes) { c.vida = null; Object.assign(c, { x: h.par.x + (c.daAna ? 88 : -90) * h.esc, y: 0, vx: 0, vy: 0, dir: c.daAna ? 1 : -1, anim: 'senta', quadro: 0, naMao: false, fala: null }); }
    } else {
      if (estavaCalmo) { estavaCalmo = false; h.soltar(); h.roteiro = h.historia(null, false); h.caes.forEach(c => h.voltarAoNormal(c)); }
      if (cheia) return tela.style.display = 'none';
      arrastar(dt); h.avancar(dt);
    }
    tela.style.display = cheia ? 'none' : ''; tela.style.opacity = agora < digitandoAte ? .12 : 1;
    const vistos = h.juntos ? [h.par] : h.ele.plano < h.ela.plano ? [h.ele, h.ela] : [h.ela, h.ele], caes = [...h.ligados].reverse(), fala = h.ele.fala || h.ela.fala;
    const novo = h.coracoes.length ? '' : JSON.stringify([config.nicks, fala, h.bola, ...[...vistos, ...caes].map(b => [b.x, b.y, b.dir, b.sabor, b.fala, b.comBola, ...pose(b)])]);
    if (novo && novo === retrato) return;      // nada mudou: não precisa desenhar de novo
    retrato = novo;
    c.setTransform(1, 0, 0, 1, 0, 0); c.clearRect(0, 0, tela.width, tela.height); c.imageSmoothingEnabled = false;
    vistos.forEach(boneco); caes.forEach(boneco); if (h.bola) desenhar('bola', 0, h.bola.x, h.bola.y, 1);      // os cachorros ficam na frente
    if (config.nicks && !fala && h.ele.anim !== 'roda') nicks();     // a plaquinha não tapa a fala
    if (config.nicks) nicksDosCaes();
    for (const p of h.coracoes) {
      const f = p.t / p.dura;
      if (p.naTela) { c.globalAlpha = Math.min(1, (1 - f) * 3.5); desenhar(p.nome, 0, p.x + 30 * h.esc * f, p.y - 22 * h.esc * f, 1, .6 + 4.2 * f * f); }   // o beijo que vem na direção da tela
      else { c.globalAlpha = Math.max(0, Math.min(1, (p.dura - p.t) * 1.6)); desenhar(p.nome, 0, p.x + Math.sin(p.fase + p.t * 3) * 7 * h.esc, p.y, 1, p.z * Math.min(1, .3 + p.t * 4)); }
    }
    c.globalAlpha = 1;
    for (const b of h.juntos ? caes : [...vistos, ...caes]) if (b.fala) balao(b);
  }

  /* ---------- lembretes ----------
     Só a página que está em uso avisa. Os horários ficam guardados, então trocar de página não zera a contagem. */
  const MIN = 60000, REFEICOES = [8, 12, 16, 19];
  function proximaVez(tipo, agora) {
    if (tipo === 'agua') return agora + config.agua * MIN;
    const d = new Date(agora), hora = REFEICOES.find(r => r > d.getHours()); d.setHours(hora ?? REFEICOES[0], 0, 0, 0); if (!hora) d.setDate(d.getDate() + 1); return +d;
  }
  const naHora = tipo => { const H = new Date().getHours(), apelido = Historia.APELIDOS[Math.floor(Math.random() * Historia.APELIDOS.length)]; return (tipo === 'agua' ? 'bebe água' : 'hora ' + (H < 11 ? 'do café' : H < 15 ? 'do almoço' : H < 18 ? 'do lanche' : 'da janta')) + `\n${apelido}!\nclica em mim`; };
  const marcar = (tipo, quando) => chrome.storage.local.set({ ['lembrete-' + tipo]: { cada: +config[tipo], quando } }).catch(() => {});
  async function conferirLembretes() {
    if (!casa || !animacao || !vivo() || document.hidden || !document.hasFocus() || calmo.matches || document.fullscreenElement) return;
    for (const tipo of ['agua', 'comer']) {
      if (!config[tipo]) continue;
      const chave = 'lembrete-' + tipo, { [chave]: m } = await chrome.storage.local.get(chave), agora = Date.now(), prox = proximaVez(tipo, agora);
      if (!m || m.cada !== +config[tipo] || m.quando > prox || (tipo === 'comer' && agora - m.quando > 60 * MIN)) await marcar(tipo, prox);   // começou agora, mudou o intervalo ou a refeição já passou
      else if (agora >= m.quando && h.lembrar(tipo, naHora(tipo))) { await marcar(tipo, agora + 10 * MIN); return; }
    }
  }
  h.aoResponder = (tipo, sim) => { if (vivo()) marcar(tipo, sim ? proximaVez(tipo, Date.now()) : Date.now() + 10 * MIN); };
  setInterval(conferirLembretes, 15000);

  /* ---------- mouse ----------
     Os bonecos não cobrem a página: o clique só é deles se não houver um link, botão ou campo embaixo. */
  const USAVEL = 'a[href],button,input,textarea,select,label,summary,video,audio,iframe,embed,object,canvas,[contenteditable=""],[contenteditable="true"],[onclick],[tabindex]:not([tabindex="-1"]),[role="button"],[role="link"],[role="textbox"],[role="tab"],[role="menuitem"],[role="slider"]';
  const chao = () => tela.getBoundingClientRect().bottom;      // com barra de rolagem na horizontal, o chão sobe um pouco
  function embaixo(x, y) {
    const alt = chao() - y, e = h.esc, perto = (b, larg, a = 100) => Math.abs(x - b.x) < larg * e && alt > b.y && alt < b.y + a * e, cao = h.ligados.find(c => perto(c, 24, 54));
    return cao || (h.juntos ? (perto(h.par, 42) ? h.par : null) : perto(h.ele, 22) ? h.ele : perto(h.ela, 22) ? h.ela : null);
  }
  addEventListener('pointerdown', e => {
    if (!casa || !animacao || document.fullscreenElement || !e.isTrusted || e.button !== 0 || e.pointerType === 'touch' || calmo.matches || performance.now() < digitandoAte) return;
    const quem = embaixo(e.clientX, e.clientY);
    if (!quem || e.composedPath().some(n => n instanceof Element && n.matches(USAVEL))) return;
    e.preventDefault(); e.stopPropagation();
    mao = { quem, x0: e.clientX, y0: e.clientY, x: e.clientX, y: e.clientY, ux: e.clientX, uy: e.clientY, vx: 0, vy: 0, pegou: false, dx: quem.x - e.clientX, dy: quem.y - (chao() - e.clientY) };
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
    if (!mao.pegou) { if (Math.abs(mao.x - mao.x0) + Math.abs(mao.y - mao.y0) < 6) return; mao.pegou = true; if (mao.quem.cao) { /* só ele sai do chão */ } else if (mao.quem === h.par && !h.juntos) mao.quem = h.ele; else if (mao.quem !== h.par && h.juntos) mao.quem = h.par; h.pegar(mao.quem); }
    mao.vx = mao.vx * .6 + (mao.x - mao.ux) / dt * .4; mao.vy = mao.vy * .6 + (mao.uy - mao.y) / dt * .4; mao.ux = mao.x; mao.uy = mao.y;
    mao.quem.x = Math.max(0, Math.min(h.larg, mao.x + mao.dx)); mao.quem.y = Math.max(0, Math.min(tela.height / dpr - 130 * h.esc, chao() - mao.y + mao.dy));
  }
  function soltar() {
    if (!mao) return;
    const m = mao; mao = null; soltouAgora = true; setTimeout(() => { soltouAgora = false; }, 0);
    if (m.pegou) h.largar(m.quem, m.vx, m.vy); else if (m.quem.cao) h.carinhoNoCao(m.quem); else if (h.lembrando) h.confirmar(); else { h.chuva(m.quem.x, 6); h.pedir('beijo'); }
  }
  addEventListener('pointerup', e => { if (mao) { e.preventDefault(); e.stopPropagation(); soltar(); } }, true);
  addEventListener('pointercancel', soltar, true); addEventListener('blur', soltar);

  /* ---------- página ---------- */
  addEventListener('resize', () => { if (animacao) medir(); });
  addEventListener('input', e => {             // quem digita perto do rodapé vê o que está escrevendo
    const r = e.target instanceof Element && e.target.getBoundingClientRect();
    if (r && r.bottom > innerHeight - 150 * h.esc) digitandoAte = performance.now() + 2500;
  }, true);
  let y0 = scrollY, t0 = performance.now();
  addEventListener('scroll', () => { const t = performance.now(); if (t - t0 > 30) { h.rolagem = Math.max(h.rolagem, Math.abs(scrollY - y0) / (t - t0) * 1000); y0 = scrollY; t0 = t; } }, { passive: true });

  /* ---------- conversa com o menu da extensão ---------- */
  chrome.storage.onChanged.addListener((mudou, onde) => {
    if (onde === 'local') {                    // outra aba fez uma cena ou se declarou: vale para esta também
      if (mudou.vistas?.newValue) h.vistas = mudou.vistas.newValue.filter(n => Historia.CENAS.includes(n));
      if (mudou.carinho?.newValue) h.carinho = mudou.carinho.newValue;
      return;
    }
    for (const k in mudou) if (k in PADRAO) config[k] = mudou[k].newValue ?? PADRAO[k];
    for (const c of h.caes) mostrar(c, config[c.nome]);
    atualizar(); if (animacao) { medir(); if (mudou.agua || mudou.comer) conferirLembretes(); }
  });
  function mostrar(c, sim) { if (!sim && mao?.quem === c) mao = null; h.mostrar(c, sim); }
  chrome.runtime.onMessage.addListener((msg, _, responder) => {
    if (msg.cena && casa) {
      for (const c of h.faltam(msg.cena)) { config[c.nome] = true; mostrar(c, true); chrome.storage.sync.set({ [c.nome]: true }).catch(() => {}); }      // pediram uma cena com um cachorro escondido: ele aparece
      h.pedir(msg.cena);
    }
    responder({ visivel: !!casa, cena: h.cena, calmo: calmo.matches });
  });
  atualizar();
})();
