/* Os cachorros: o Gucci, da Ana, e o Thor, do João. Cada um tem vida própria: segue os dois, reage ao que estão fazendo
   e cochila. Nas cenas com eles quem manda é a cena, e "naCena" fica ligado. Historia (o casal) é construída em cima desta classe. */
class Cachorros {
  constructor() {
    const novo = (nome, placa, daAna, t, bocaX, bocaY) => ({ nome, placa, daAna, cao: true, ligado: true, naCena: false, responde: 0, comBola: false, bocaX, bocaY, vida: null, x: 0, antes: 0, y: 0, vx: 0, vy: 0, dir: 1, anim: 'senta', andou: 0, quadro: 0, t, naMao: false, fala: null, falaT: 0 });
    this.gucci = novo('gucci', 'Gucci', true, .8, 9, 17); this.thor = novo('thor', 'Thor', false, 2.1, 12, 22);
    this.caes = [this.gucci, this.thor]; this.ladoDaAna = 1;
    this.bola = null;                          // no ar ou no chão (na boca é comBola)
  }
  outro(c) { return c === this.gucci ? this.thor : this.gucci; }
  get ligados() { return this.caes.filter(c => c.ligado); }

  /* ---------- de quais cachorros cada cena precisa ---------- */
  pode(cena) {
    const { gucci, thor } = this;
    return cena === 'gucci' ? gucci.ligado : cena === 'thor' ? thor.ligado : cena === 'pegapega' ? gucci.ligado && thor.ligado : !Cachorros.CENAS.includes(cena) || gucci.ligado || thor.ligado;
  }
  faltam(cena) { return this.pode(cena) ? [] : this.caes.filter(c => !c.ligado && cena !== this.outro(c).nome); }      // quem precisa aparecer para a cena pedida acontecer

  /* ---------- chegar, aparecer e sumir ---------- */
  comecarCaes() { this.caes.forEach(c => this.chegar(c)); }
  chegar(c) {                                  // cada um vem do lado do dono
    Object.assign(c, { x: c.daAna ? this.larg + 110 * this.esc : -110 * this.esc, vx: 0, vy: 0, anim: 'senta', naMao: false }); c.y = this.chaoEm(c.x); this.voltarAoNormal(c);
  }
  mostrar(c, sim) {                            // se estavam em uma cena com cachorro, passam para a próxima
    if (sim === c.ligado) return;
    c.ligado = sim; c.naMao = false;
    if (sim) this.chegar(c); else if (!this.noAr && Cachorros.CENAS.includes(this.cena)) { this.limpar(); this.soltar(); this.roteiro = this.historia(null, false); }
  }
  voltarAoNormal(c) { c.naCena = c.comBola = false; c.fala = null; c.responde = 0; c.vida = this.viver(c); }
  limparCaes() { this.bola = null; for (const c of this.caes) if (c.naCena) this.voltarAoNormal(c); }
  redimensionarCaes(k, z, perto, antes, centro) {      // quem está junto do casal continua junto; quem está chegando continua lá fora
    for (const c of this.caes) c.x = c.x < 0 ? c.x : c.x * k > this.larg ? c.x * k : this.dentro(perto && Math.abs(c.x - antes) < 400 * this.esc / z ? centro + (c.x - antes) * z : c.x * k, 30);
    if (this.bola) this.bola.x *= k;
  }

  /* ---------- o chão: na extensão é reto; no site o menu é uma plataforma ---------- */
  chaoEm(x) { return this.piso ? this.piso(x) : 0; }
  noChao(c) { return !c.naMao && !c.vy && c.y <= this.chaoEm(c.x) + 1; }
  trecho(x) { return this.trechos?.filter(([a]) => x >= a).pop() || [0, this.larg]; }
  firme(x) { for (const [b] of this.trechos || []) if (b > 0 && Math.abs(x - b) < 24 * this.esc) return b + (x < b ? -24 : 24) * this.esc; return x; }      // ninguém para bem na quina
  cabe(x, perto) { const [a, b] = this.trecho(perto), m = 30 * this.esc; return x >= a + m && x <= b - m; }

  avancarCaes() {
    for (const c of this.caes) c.antes = c.x;  // os dois decidem com as mesmas posições, senão ambos acham que estão atrás
    for (const c of this.ligados) {
      if (c.responde > 0 && (c.responde -= this.dt) <= 0 && !c.naCena && this.noChao(c)) c.vida = this.alegria(c);      // o outro latiu agora há pouco
      if (!c.naCena && !c.naMao && (this.piso || this.noChao(c))) c.vida.next();
      if (!c.naMao) this.cair(c);
      c.t += this.dt; if (c.fala && (c.falaT -= this.dt) <= 0) c.fala = null;
    }
  }

  /* ---------- mouse e toque ---------- */
  carinhoNoCao(c) {                            // late, pula e solta corações, e o outro responde. O casal nem para o que está fazendo
    this.coracoesDe(c, 5); if (c.naCena) return;
    c.vida = this.alegria(c); this.outro(c).responde = 1.3;
  }
  *alegria(c) { yield* this.latir(c, 1); yield* this.abanar(c, 1.6, true); yield* this.viver(c); }
  coracoesDe(c, n) { for (let i = 0; i < n; i++) this.soltarUm(c, 'coracao', this.sorteia(-18, 18), this.sorteia(56, 72), .75); }
  pegarCao(c) {
    if (c.naCena) { this.limpar(); this.soltar(); this.roteiro = this.historia(null, false); }      // a cena era com ele: o casal faz outra coisa
    Object.assign(c, { naMao: true, vx: 0, vy: 0, fala: null });
  }
  largarCao(c) { const eu = this; c.vida = (function* () { yield* eu.sentado(c, .8, 3); yield* eu.viver(c); })(); }

  /* ---------- a vida deles ---------- */
  get rodando() { return !this.juntos && this.ele.anim === 'roda' && this.ela.anim === 'roda'; }
  folga(c) { return (this.juntos ? 92 : this.rodando ? 84 : c.daAna ? 74 : this.cena === 'soneca' ? 108 : 82) * this.esc; }      // na soneca o João deita para o lado do Thor
  lugar(c) {                                   // do lado de fora do casal, perto do dono. Se não couber, do outro lado, atrás do outro cachorro
    const { ele, ela, par, juntos, esc } = this; let a = juntos ? par.x : Math.min(ele.x, ela.x), b = juntos ? par.x : Math.max(ele.x, ela.x), folga = this.folga(c);
    if (this.rodando) a = b = (a + b) / 2; else this.ladoDaAna = juntos && par.anim === 'maos' ? -par.dir : this.lado;      // rodando eles trocam de lado o tempo todo: os cachorros só olham
    const lado = c.daAna ? this.ladoDaAna : -this.ladoDaAna;
    if (b - a > 300 * esc) a = b = c.daAna ? ela.x : ele.x;      // os dois estão longe um do outro: fica com o dono
    const meio = (a + b) / 2, alvo = lado > 0 ? b + folga : a - folga; if (this.cabe(alvo, meio)) return alvo;
    if (this.outro(c).ligado) folga = this.folga(this.outro(c)) + 62 * esc;
    const atras = lado > 0 ? a - folga : b + folga; if (this.cabe(atras, meio)) return atras;
    for (const x of [alvo, atras]) if (x === this.dentro(x, 30)) return this.firme(x);      // no site: fica em outro piso, mas perto
    return b - a < 150 * esc ? this.dentro(alvo, 30) : meio + (b - a < 210 * esc ? 0 : c.daAna === this.ladoDaAna > 0 ? 31 : -31) * esc;      // tela estreita e os dois afastados: fica entre eles
  }
  longe(c, quanto) { return Math.abs(this.lugar(c) - c.x) > quanto * this.esc; }
  naFrente(c) { return (this.juntos ? [this.par] : [this.ele, this.ela]).some(b => Math.abs(b.x - c.x) < 48 * this.esc); }
  get encostados() { const { gucci, thor } = this; return gucci.ligado && thor.ligado && Math.abs(gucci.x - thor.x) < 52 * this.esc; }
  atrapalha(c) { return this.longe(c, 45) || this.longe(c, 10) && (this.naFrente(c) || this.encostados); }      // hora de ir para o lugar: ficou para trás, ou está na frente de alguém
  *viver(c) {
    while (true) {
      const cena = this.cena, sorte = Math.random();
      if (this.longe(c, 10)) { yield* this.seguir(c); yield* this.sentado(c, .5); }
      else if (['dormir', 'soneca', 'sentar'].includes(cena)) yield* this.cochilar(c, 6);
      else if (['pizza', 'hamburguer'].includes(cena)) { yield* this.abanar(c, 2.5); if (sorte < .33) yield* this.latir(c, 1); else yield* this.sentado(c, 1, 3); }      // pedindo um pedaço
      else if (['musica', 'roda', 'colo', 'monster'].includes(cena)) yield* this.abanar(c, 2, true);
      else if (['raiva', 'nerd'].includes(cena)) { yield* this.sentado(c, 1.4, 3); yield* this.sentado(c, 1.4); }      // não está entendendo nada
      else if (['abraco', 'beijo', 'fala'].includes(cena)) { yield* this.abanar(c, 2); if (sorte < .5) this.coracoesDe(c, 1); }
      else if (sorte < .17) yield* this.abanar(c, 2);
      else if (sorte < .33) yield* this.sentado(c, 1.5, 3);
      else if (sorte < .5) yield* this.cochilar(c, 4);
      else yield* this.sentado(c, this.sorteia(2, 4));
      yield;
    }
  }
  *seguir(c) {
    let correndo = this.longe(c, 170);
    for (let falta; Math.abs(falta = this.lugar(c) - c.x) > 2 || c.vy;) {
      if (Math.abs(falta) > 170 * this.esc || this.naFrente(c) || this.encostados) correndo = true;      // não fica andando na frente de ninguém
      if (Math.abs(falta) > 2) this.andar(c, falta, correndo);
      yield;
    }
    c.anim = 'senta';
  }
  andar(c, falta, correndo) {
    c.dir = Math.sign(falta); const { esc } = this, o = this.outro(c), frente = (o.antes - c.antes) * c.dir;
    const atras = !c.naCena && o.ligado && this.noChao(o) && o.dir === c.dir && ['corre', 'anda'].includes(o.anim) && frente < 52 * esc && frente > (c.daAna ? 14 : -14) * esc;      // os dois indo juntos: quem está atrás segura o passo (lado a lado, é o Thor)
    const v = (correndo ? 200 : 62) * (atras ? .55 : 1) * esc, passo = Math.min(v * this.dt, Math.abs(falta));
    c.anim = correndo ? 'corre' : 'anda'; c.x += c.dir * passo; c.andou += passo / esc;
    if (this.piso && this.noChao(c) && this.piso(c.x + c.dir * (10 + v * .28)) > c.y + 4) c.vy = 390;      // tem um degrau à frente: pula
  }
  *caoAte(c, onde) {                           // usado nas cenas: corre até um lugar, mesmo que ele mude
    for (let falta; Math.abs(falta = this.dentro(onde(), 30) - c.x) > 2 || c.vy;) { if (Math.abs(falta) > 2 && (this.piso || this.noChao(c))) this.andar(c, falta, true); yield; }
    c.anim = 'senta'; c.quadro = 0;
  }
  /* fazem uma coisa por alguns segundos, mas largam tudo se o casal saiu de perto */
  *sentado(c, s, quadro = 0) {
    c.anim = 'senta'; for (let t = 0; t < s && (c.naCena || !this.atrapalha(c)); t += this.dt) { c.quadro = quadro || (c.t % 3.1 > 2.95 ? 1 : c.t % 5 < 1 && Math.floor(c.t / .16) % 2 ? 2 : 0); yield; }
  }
  *abanar(c, s, pulando = false) {
    c.anim = 'feliz'; for (let t = 0, p = 0; t < s && (c.naCena || !this.atrapalha(c)); t += this.dt, p -= this.dt) { c.quadro = Math.floor(c.t / .13) % 2; if (pulando && p <= 0 && this.noChao(c)) { c.vy = 190 * this.esc; p = .5; } yield; }
  }
  *cochilar(c, s) {
    c.anim = 'dorme'; c.dir = (c.daAna ? this.ela : this.ele).x < c.x ? -1 : 1;
    for (let t = 0, z = .6; t < s && !this.atrapalha(c); t += this.dt) { c.quadro = Math.floor(t / .9) % 2; if ((z -= this.dt) <= 0) { z = 1.8; this.soltarUm(c, 'z', 16, 42, .7); } yield; }
  }
  *latir(c, n) {
    c.anim = 'late'; const o = this.outro(c);
    if (!c.naCena && (this.ele.fala || this.ela.fala || o.fala)) n = 1; else { o.fala = null; c.fala = 'au au!'; c.falaT = .5 * n + .5; }      // não fala por cima de ninguém
    for (let i = 0; i < n * 2; i++) { c.quadro = 1; yield* this.pausa(.14); c.quadro = 0; yield* this.pausa(.12); }
  }

  /* ---------- cenas com eles ---------- */
  *vez(c) { for (let t = 0; !this.noChao(c) && t < 20; t += this.dt) yield; Object.assign(c, { naCena: true, fala: null, anim: 'senta', quadro: 0 }); }
  *depois(s, cena) { yield* this.pausa(s); yield* cena; }
  todos(caes, cena) { return this.aoMesmoTempo(...caes.map(cena)); }
  risadas(n) { return this.vezes(n, this.ela, 'ri', 0, .11, 1, .11, 2, .11, 3, .11); }
  *chamar(c) {                                 // o dono chama e ele vem correndo para o meio dos dois
    const { ele, ela } = this, dono = c.daAna ? ela : ele; yield* this.vez(c); this.dizer(dono, `vem, ${c.nome}!`, 2);
    yield* this.aoMesmoTempo(c.daAna ? this.pulinhos(4) : this.falando(2), this.caoAte(c, () => (ele.x + ela.x) / 2)); this.calar(); this.deFrente();
    yield* this.latir(c, 2); this.coracoesDe(c, 4); this.dizer(ela, 'que fofo!', 2.4); this.festa(dono, 3);
    yield* this.aoMesmoTempo(this.abanar(c, 3, true), this.cada(this.falando(4), this.pulinhos(8))); this.dizer(ele, 'bom garoto!', 2.2); this.coracoesDe(c, 4);
    yield* this.aoMesmoTempo(this.abanar(c, 2.4), this.cada(this.falando(3), this.risadas(5))); this.voltarAoNormal(c);
  }
  *bolinha() {                                 // o João joga duas vezes; com os dois cachorros, uma para cada um
    const { ele, ela } = this, caes = this.ligados; if (!caes.length) return; if (Math.random() < .5) caes.reverse();
    yield* this.todos(caes, c => this.vez(c)); const ini = () => Math.min(ele.x, ela.x), fim = () => Math.max(ele.x, ela.x), direita = this.larg - fim() > ini(), lado = direita ? 1 : -1;
    const posto = k => {                       // quem pega espera do lado com mais espaço; o outro, do outro lado do casal (ou atrás, se não couber)
      const a = direita ? fim() : ini(), b = direita ? ini() : fim(), x = b - lado * 72 * this.esc; return k === 0 ? a + lado * 62 * this.esc : this.cabe(x, a) ? x : this.firme(a + lado * 126 * this.esc);
    };
    yield* this.todos(caes, (c, k) => this.caoAte(c, () => posto(k))); for (const c of caes) c.dir = lado;
    for (let vez = 0; vez < 2; vez++) {
      const meu = vez % caes.length, c = caes[meu], outros = caes.filter(o => o !== c), longe = this.sorteia(170, 330);
      const de = () => ele.x - 24 * this.esc, ate = () => this.firme(this.dentro(posto(0) + lado * longe * this.esc, 40));
      this.dizer(ele, vez === 0 || caes.length === 2 ? `pega, ${c.nome}!` : 'de novo!', 2); yield* this.aoMesmoTempo(this.falando(2), this.todos(caes, o => this.abanar(o, 1.3)));
      const b = this.bola = { x: de(), y: ele.y + 48 * this.esc }; ele.anim = 'fala'; ele.quadro = 3;
      yield* this.aoMesmoTempo(this.voar(b, de, ate), this.depois(.35, this.caoAte(c, () => b.x - lado * 8 * this.esc)), this.todos(outros, o => this.sentado(o, 1.4)));
      this.bola = null; c.comBola = true; yield* this.pausa(.2); yield* this.caoAte(c, () => posto(meu)); c.comBola = false; c.dir = lado; this.dizer(ela, `boa, ${c.nome}!`, 2); this.coracoesDe(c, 3);
      yield* this.aoMesmoTempo(this.abanar(c, 1.6, true), this.todos(outros, o => this.abanar(o, 1.6)), this.cada(this.falando(1), this.pulinhos(5)));
    }
    for (const c of caes) yield* this.latir(c, 1);
    this.dizer(ele, caes.length === 2 ? 'bons garotos!' : 'bom garoto!', 2.2); caes.forEach(c => this.coracoesDe(c, 3));
    yield* this.aoMesmoTempo(this.todos(caes, c => this.abanar(c, 2.4)), this.cada(this.falando(3), this.pulinhos(6))); caes.forEach(c => this.voltarAoNormal(c));
  }
  *voar(b, de, ate) {                          // um arco e dois quiques
    const alto = b.y; for (let t = 0; t < .95; t += this.dt) { const f = t / .95; b.x = de() + (ate() - de()) * f * .8; b.y = Math.max(this.chaoEm(b.x), alto + (this.chaoEm(ate()) - alto) * f + 440 * this.esc * f * (1 - f)); yield; }
    for (let t = 0; t < .5; t += this.dt) { const f = t / .5; b.x = de() + (ate() - de()) * (.8 + .2 * f); b.y = this.chaoEm(b.x) + Math.abs(Math.sin(f * 2 * Math.PI)) * 22 * (1 - f) * this.esc; yield; }
    b.x = ate(); b.y = this.chaoEm(b.x);
  }
  *pegapega() {                                // um corre atrás do outro em volta do casal, e depois trocam
    const { ele, ela } = this, caes = this.ligados; if (caes.length < 2) return; if (Math.random() < .5) caes.reverse();
    yield* this.todos(caes, c => this.vez(c)); yield* this.todos(caes, c => this.caoAte(c, () => this.lugar(c))); for (const c of caes) yield* this.latir(c, 1);
    this.dizer(ela, 'olha eles!', 2); ele.anim = ela.anim = 'frente';
    yield* this.aoMesmoTempo(this.cada(this.falando(9), this.risadas(14)), this.perseguir(caes, caes[0].x < (ele.x + ela.x) / 2 ? 1 : -1));      // quem foge começa indo para o lado mais longe
    this.dizer(ele, 'que bagunça!', 2); caes.forEach(c => this.coracoesDe(c, 3));
    yield* this.aoMesmoTempo(this.todos(caes, c => this.abanar(c, 2.2, true)), this.cada(this.falando(3), this.pulinhos(6))); caes.forEach(c => this.voltarAoNormal(c));
  }
  *perseguir([foge, corre], lado) {
    for (let volta = 0; volta < 4; volta++, lado = -lado) {
      if (volta === 2) { [foge, corre] = [corre, foge]; foge.dir *= -1; corre.dir *= -1; yield* this.latir(corre, 1); }      // agora é a vez do outro correr atrás
      const l = lado, ponta = () => this.firme(this.dentro((l > 0 ? this.ela.x : this.ele.x) + l * 190 * this.esc, 30));
      yield* this.aoMesmoTempo(this.caoAte(foge, ponta), this.atras(corre, foge, l, ponta));
    }
    yield* this.todos([foge, corre], c => this.caoAte(c, () => this.lugar(c)));
  }
  *atras(c, dele, lado, ponta) {               // só sai quando o outro abriu distância, para não correr grudado
    while ((dele.x - c.x) * lado < 60 * this.esc && Math.abs(ponta() - dele.x) > 3) yield;
    yield* this.caoAte(c, () => this.firme(ponta() - lado * 62 * this.esc));
  }
  *fotocaes() {                                // selfie com quem estiver na tela
    const { ele, ela } = this, caes = this.ligados, dois = caes.length === 2; if (!caes.length) return; yield* this.todos(caes, c => this.vez(c)); this.dizer(ela, dois ? 'foto com eles!' : `foto com o ${caes[0].nome}!`, 2.4);
    yield* this.aoMesmoTempo(this.pulinhos(5), this.todos(caes, c => this.caoAte(c, () => (ele.x + ela.x) / 2 + (!dois ? 0 : c.daAna ? 24 : -24) * this.esc))); for (const c of caes) c.dir = c.daAna ? 1 : -1;      // o rabo fica para fora
    for (const [i, [pose, q]] of [['fala', 3], ['nerd', 1], ['beijo', 1]].entries()) {
      ele.anim = pose; ele.quadro = q; for (const c of caes) { const serio = dois ? (i === 1) === c.daAna : i === 1; c.anim = serio ? 'senta' : 'feliz'; c.quadro = serio ? 3 : 0; }
      if (i === 0) this.dizer(ela, 'xis!', 1.6);
      yield* this.anima(ela, 'selfie', i * 2, 1.3, i * 2 + 1, .12, i * 2, .1, i * 2 + 1, .14, i * 2, .8);
    }
    this.dizer(ela, 'ficou linda!', 2); this.festa(ela, 3); caes.forEach(c => this.coracoesDe(c, 3)); yield* this.aoMesmoTempo(this.todos(caes, c => this.abanar(c, 2.4, true)), this.cada(this.falando(3), this.pulinhos(6))); caes.forEach(c => this.voltarAoNormal(c));
  }

  /* ---------- desenho ---------- */
  poseDoCao(c) {
    const noAlto = c.y - this.chaoEm(c.x) > 30 * this.esc && c.anim !== 'feliz', anim = c.naMao || noAlto ? 'corre' : c.anim;
    return [c.nome + '-' + anim, anim === 'corre' ? (c.naMao ? Math.floor(c.t / .1) : Math.floor(c.andou / 13)) : anim === 'anda' ? Math.floor(c.andou / 7) : c.quadro];
  }
  semPlaca(c) { return !!c.fala || c.naCena && ['fotocaes', 'pegapega'].includes(this.cena); }      // não tapa o celular nem uma plaquinha a outra
}
Cachorros.CENAS = ['gucci', 'thor', 'bolinha', 'pegapega', 'fotocaes'];
