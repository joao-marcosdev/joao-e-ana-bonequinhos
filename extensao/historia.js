/* O "diretor": decide o que João e Ana fazem. Não sabe nada da página, só de posições.
   As cenas são funções geradoras: cada "yield" espera o próximo quadro da tela. */
class Historia {
  constructor() {
    const novo = (nome, t = 0) => ({ nome, x: 0, y: 0, vx: 0, vy: 0, dir: 1, anim: 'parado', andou: 0, quadro: 0, t, naMao: false });   // y = altura acima do chão
    this.ele = novo('ele'); this.ela = novo('ela', 1.7); this.par = novo('par');
    this.juntos = false;                       // true = os dois são desenhados como um desenho só
    this.larg = 1000; this.esc = 1; this.coracoes = []; this.cena = 'chegando'; this.rolagem = 0;
    this.dt = 0; this.ritmo = .9; this.espera = 0; this.rindo = 0; this.roteiro = null;
  }
  comecar() {
    this.ele.x = -50 * this.esc; this.ela.x = this.larg + 50 * this.esc;
    this.roteiro = this.historia(null, true);
  }
  pedir(nome) {                                // o menu pede uma cena: eles param, se encontram e fazem
    if (!Historia.CENAS.includes(nome) || this.ele.naMao || this.ela.naMao || this.par.naMao) return;
    this.soltar(); this.rindo = 0; this.roteiro = this.historia(nome, false);
  }
  pegar(quem) {
    this.roteiro = null; this.rindo = 0; quem.naMao = true; quem.vx = quem.vy = 0;
    if (quem !== this.par) { (quem === this.ele ? this.ela : this.ele).anim = 'parado'; quem.anim = 'corre'; }
  }
  largar(quem, vx, vy) {
    const lim = v => Math.max(-900, Math.min(900, v || 0));
    quem.naMao = false; quem.vx = lim(vx); quem.vy = lim(vy) || -1; this.roteiro = this.depoisDeCair(quem);
  }
  *depoisDeCair(quem) {
    while (quem.vy) yield;
    if (quem === this.par) { this.chuva(this.par.x, 6); yield* this.pausa(.5); this.soltar(); }
    else { const o = quem === this.ele ? this.ela : this.ele; quem.anim = 'parado'; o.dir = o.x < quem.x ? 1 : -1; yield* this.pausa(.6); }
    yield* this.historia(null, false);
  }
  avancar(dt) {
    this.dt = Math.min(.06, dt);
    this.roteiro?.next();
    for (const b of this.juntos ? [this.par] : [this.ele, this.ela]) if (!b.naMao) this.cair(b);
    for (const b of [this.ele, this.ela, this.par]) b.t += this.dt;
    this.rolagem *= Math.pow(.05, this.dt);
    this.soltarCoracoes();
    this.coracoes = this.coracoes.filter(c => (c.t += this.dt, c.y += c.v * this.dt, c.t < 1.8));
  }
  cair(b) {
    if (!b.vy && b.y <= 0) { b.y = 0; b.vx = 0; return; }
    b.vy -= 1500 * this.esc * this.dt; b.y += b.vy * this.dt; b.x = this.dentro(b.x + b.vx * this.dt, 30);
    if (b.y <= 0) b.y = b.vx = b.vy = 0;
  }
  dentro(x, margem) { const m = margem * this.esc; return Math.max(m, Math.min(Math.max(m, this.larg - m), x)); }
  sorteia(a, b) { return a + Math.random() * (b - a); }
  get lado() { return this.ele.x <= this.ela.x ? 1 : -1; }
  olhar() { this.ele.dir = this.lado; this.ela.dir = -this.ele.dir; }

  *pausa(s) { for (let t = 0; t < s; t += this.dt) yield; }
  *ir(b, destino, correndo) {
    while (true) {
      const falta = this.dentro(destino, 30) - b.x;     // se a janela mudar de tamanho, o destino vem junto
      if (Math.abs(falta) <= 1.5) break;
      const corre = correndo || (this.rolagem > 1200 && b !== this.par), v = (b === this.par ? 48 : corre ? 165 : 50) * this.esc, passo = Math.min(v * this.dt, Math.abs(falta));
      b.dir = Math.sign(falta); b.anim = b === this.par ? 'maos' : corre ? 'corre' : 'anda';
      b.x += b.dir * passo; b.andou += passo / this.esc; yield;
    }
    if (b !== this.par) b.anim = 'parado';
  }
  *aoMesmoTempo(...vivas) { while ((vivas = vivas.filter(c => !c.next().done)).length) yield; }
  *encontrar(correndo, noMeio) {
    const { ele, ela, esc } = this, lado = this.lado, d = 25 * esc;
    const m = this.dentro(noMeio || Math.abs(ele.x - ela.x) < 260 * esc ? (ele.x + ela.x) / 2 : this.sorteia(Math.min(ele.x, ela.x), Math.max(ele.x, ela.x)), 90);
    yield* this.aoMesmoTempo(this.ir(ele, m - lado * d, correndo), this.ir(ela, m + lado * d, correndo));
    this.olhar(); yield* this.pausa(.4);
  }
  juntar(anim, dir = this.lado) { Object.assign(this.par, { x: (this.ele.x + this.ela.x) / 2, y: 0, vx: 0, vy: 0, dir, anim, quadro: 0 }); this.juntos = true; }
  soltar() {
    if (!this.juntos) return;
    const { ele, ela, par } = this, lado = this.lado, d = 25 * this.esc;
    Object.assign(ele, { x: par.x - lado * d, y: par.y, vx: 0, vy: 0, anim: 'parado' }); Object.assign(ela, { x: par.x + lado * d, y: par.y, vx: 0, vy: 0, anim: 'parado' });
    this.juntos = false; this.olhar();
  }
  *quadros(freq, ...pares) { for (const [q, s] of pares) { this.par.quadro = q; this.ritmo = freq; yield* this.pausa(s); } }

  /* ---------- cenas ---------- */
  *historia(pedida, chegando) {
    yield* this.encontrar(chegando || !!pedida || Math.random() < .5, !!pedida);   // se você pediu, eles vão correndo
    if (pedida) { this.cena = pedida; yield* this[pedida](); }
    let ordem = ['abraco', 'flor', 'palhacada', 'maos', 'colo', 'sentar', 'corrida', 'costas', 'beijo', 'frente', 'passeio'];
    while (true) {
      if (!chegando) ordem = ordem.map(n => [Math.random(), n]).sort((a, b) => a[0] - b[0]).map(p => p[1]);
      chegando = false;
      for (const nome of ordem) { this.cena = nome; yield* this[nome](); }
    }
  }
  *abraco() {
    this.juntar('abraca'); yield* this.quadros(.9, [0, .35]);
    yield* this.quadros(.28, [1, .5], [2, .6], [1, .5], [3, .6], [1, .5], [2, .6], [1, .5], [3, .6], [1, .4]); yield* this.quadros(.9, [0, .3]); this.soltar(); yield* this.pausa(.4);
  }
  *beijo() {
    this.juntar('beija'); yield* this.quadros(.9, [0, .35]);
    yield* this.quadros(.14, [1, .45], [2, .5], [3, .7], [2, .5], [3, .8], [2, .4], [1, .4]); yield* this.quadros(.9, [0, .3]); this.soltar(); yield* this.pausa(.4);
  }
  *flor() {                                    // ele oferece a rosa, ela pega, cheira e ganha um beijo
    this.juntar('flor'); yield* this.quadros(.9, [0, .7], [1, .8]); yield* this.quadros(.6, [2, .7]); yield* this.quadros(.22, [3, .7], [4, .6], [3, .7], [4, .6], [3, .6]);
    this.soltar(); yield* this.beijo();
  }
  *palhacada() {                               // um faz careta, o outro ri batendo palmas; depois trocam
    const lado = this.lado;
    for (const anim of ['ele-graca', 'ela-graca']) {
      this.juntar(anim, lado); yield* this.quadros(.8, [0, .45]); this.rindo = anim === 'ele-graca' ? 1 : -1;
      for (const [a, b, vezes, s] of [[1, 2, 5, .17], [3, 4, 5, .21], [1, 2, 4, .15]]) for (let i = 0; i < vezes; i++) yield* this.quadros(.3, [a, s], [b, s]);
      this.rindo = 0; yield* this.quadros(.8, [0, .4]); this.soltar();
    }
    yield* this.abraco();
  }
  *maos() {                                    // passeio de mãos dadas: ele na frente, puxando ela
    const { ele, ela, par, larg, esc } = this, dir = -this.lado; let alvo = dir < 0 ? 80 * esc : larg - 80 * esc;
    this.juntar('maos', dir); this.ritmo = .45;
    if (Math.abs(alvo - par.x) < larg * .3) { par.dir = -dir; [ele.x, ela.x] = [ela.x, ele.x]; alvo = larg - alvo; }   // pouco espaço: vão para o outro lado
    yield* this.ir(par, par.x + Math.sign(alvo - par.x) * Math.min(420 * esc, Math.abs(alvo - par.x))); this.soltar(); yield* this.pausa(.4);
  }
  *frente() { this.juntar('frente'); this.ritmo = .7; yield* this.pausa(5); this.soltar(); yield* this.pausa(.3); }
  *costas() { this.juntar('costas'); this.ritmo = .8; yield* this.pausa(5.5); this.soltar(); yield* this.pausa(.3); }
  *sentar() {
    this.juntar('sentados'); for (let i = 0; i < 28; i++) yield* this.quadros(.75, i % 5 === 4 ? [3, .22] : [[0, 1, 0, 2][i % 4], .5]); this.soltar(); yield* this.pausa(.3);
  }
  *colo() {                                    // ele pega ela no colo e gira: começa devagar, acelera e freia
    this.juntar('abraca'); yield* this.quadros(.4, [1, .5]); this.par.anim = 'gira'; yield* this.quadros(.4, [0, .7]);
    for (let i = 0; i < 20; i++) { const meio = Math.abs(i / 19 - .5) * 2; yield* this.quadros(.13, [1 + i % 4, .085 + .1 * meio * meio]); }
    yield* this.quadros(.25, [0, .4], [5, .4], [0, .4], [5, .4]); this.par.anim = 'abraca'; yield* this.quadros(.3, [1, .6]); this.soltar(); yield* this.pausa(.3);
  }
  *corrida() {                                 // ela foge correndo, ele vai atrás e abraça
    const lado = this.ela.x > this.larg / 2 ? -1 : 1, alvo = this.dentro(this.ela.x + lado * Math.min(this.larg * .6, 700 * this.esc), 95), eu = this;
    const atras = function* () { yield* eu.pausa(.45); yield* eu.ir(eu.ele, alvo - lado * 50 * eu.esc, true); };
    yield* this.aoMesmoTempo(this.ir(this.ela, alvo, true), atras()); this.olhar(); yield* this.pausa(.25); yield* this.abraco();
  }
  *passeio() {
    const m = (this.ele.x + this.ela.x) / 2, d = 260 * this.esc, lado = this.lado;
    yield* this.aoMesmoTempo(this.ir(this.ele, m - lado * this.sorteia(.5, 1) * d), this.ir(this.ela, m + lado * this.sorteia(.5, 1) * d)); yield* this.pausa(1.2); yield* this.encontrar(Math.random() < .5);
  }

  /* ---------- corações ---------- */
  coracao(x, y) { this.coracoes.push({ nome: 'coracao', x, y, v: this.sorteia(32, 58) * this.esc, t: 0, fase: this.sorteia(0, 6), z: Math.random() < .4 ? 1.2 : .75 }); }
  chuva(x, n) { for (let i = 0; i < n; i++) this.coracao(x + this.sorteia(-26, 26) * this.esc, this.sorteia(108, 140) * this.esc); }
  soltarCoracoes() {
    const { ele, ela, par, esc, juntos } = this;
    if (!juntos) this.ritmo = .9;
    if (!(juntos || (Math.abs(ele.x - ela.x) < 70 * esc && Math.abs(ele.y - ela.y) < 60 * esc)) || (this.espera -= this.dt) > 0) return;
    this.espera = this.ritmo * this.sorteia(.7, 1.3);
    const x = juntos ? par.x : (ele.x + ela.x) / 2, y = juntos ? par.y : Math.max(ele.y, ela.y);
    if (this.rindo && Math.random() < .6) this.coracoes.push({ nome: 'ha', x: x + (this.rindo * par.dir * 28 + this.sorteia(-9, 9)) * esc, y: y + 128 * esc, v: this.sorteia(30, 48) * esc, t: 0, fase: this.sorteia(0, 6), z: 1 });
    else this.coracao(x + this.sorteia(-22, 22) * esc, y + 124 * esc);
  }
}
Historia.CENAS = ['beijo', 'abraco', 'flor', 'colo', 'maos', 'sentar', 'palhacada', 'corrida', 'costas', 'frente', 'passeio'];
