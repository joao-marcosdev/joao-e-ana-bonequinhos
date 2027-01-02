/* O "diretor": decide o que João e Ana fazem. Não sabe nada da página, só de posições.
   As cenas são funções geradoras: cada "yield" espera o próximo quadro da tela. */
class Historia extends Cachorros {
  constructor() {
    super();
    const novo = (nome, t = 0) => ({ nome, x: 0, y: 0, vx: 0, vy: 0, dir: 1, anim: 'parado', andou: 0, quadro: 0, t, naMao: false, plano: 0, fala: null, falaT: 0, sabor: 0 });   // y = altura acima do chão
    this.ele = novo('ele'); this.ela = novo('ela', 1.7); this.par = novo('par');
    this.juntos = false;                       // true = os dois são desenhados como um desenho só
    this.larg = 1000; this.esc = 1; this.coracoes = []; this.cena = 'chegando'; this.rolagem = 0;
    this.dt = 0; this.ritmo = .9; this.espera = 0; this.rindo = 0; this.roteiro = null; this.meio = 0;
    this.vistas = [];                          // últimas cenas: a página seguinte continua com outras
    this.lembrando = null;                     // 'agua' ou 'comer', enquanto espera o clique
    this.carinho = { quando: 0, apelido: '' };  // quando foi a última declaração, e com qual apelido
    this.aoComecar = () => {}; this.aoResponder = () => {}; this.aoDeclarar = () => {};
  }
  comecar() {
    this.ele.x = -50 * this.esc; this.ela.x = this.larg + 50 * this.esc;
    this.roteiro = this.historia(null, true); this.comecarCaes();
  }
  pedir(nome) {                                // o menu pede uma cena: eles param, se encontram e fazem
    if (!Historia.CENAS.includes(nome) || this.naMao || !this.pode(nome)) return;
    this.limpar(); this.soltar(); this.roteiro = this.historia(nome, false);
  }
  pegar(quem) {
    if (quem.cao) return this.pegarCao(quem);  // só ele sai do chão: o casal continua
    this.limpar(); this.roteiro = null; quem.naMao = true; quem.vx = quem.vy = 0;
    if (quem !== this.par) quem.anim = 'corre';
  }
  largar(quem, vx, vy) {
    const lim = v => Math.max(-900, Math.min(900, v || 0));
    quem.naMao = false; quem.vx = lim(vx); quem.vy = lim(vy) || -1;
    if (quem.cao) this.largarCao(quem); else this.roteiro = this.depoisDeCair(quem);
  }
  get naMao() { return this.ele.naMao || this.ela.naMao || this.par.naMao; }
  get noAr() { return this.naMao || [this.ele, this.ela, this.par].some(b => b.y > 0 || b.vy); }
  limpar() {                                   // a cena foi interrompida: nada dela pode sobrar
    if (this.lembrando) { const tipo = this.lembrando; this.lembrando = null; this.aoResponder(tipo, false); }
    this.rindo = 0; this.limparCaes(); for (const b of [this.ele, this.ela]) Object.assign(b, { anim: 'parado', fala: null, plano: 0 });
  }
  redimensionar(larg, esc) {                   // a janela ou o tamanho mudou: quem está junto continua junto
    const { ele, ela, par } = this, k = larg / this.larg, z = esc / this.esc, perto = Math.abs(ele.x - ela.x) < 175 * this.esc, m = (ele.x + ela.x) / 2;
    this.larg = larg; this.esc = esc;
    const centro = this.dentro(m * k, 30 + Math.abs(ele.x - ela.x) * z / 2 / esc);         // crescer perto da borda não joga ninguém para fora
    for (const b of [ele, ela]) b.x = perto ? centro + (b.x - m) * z : b.x >= 0 && b.x * k <= larg ? this.dentro(b.x * k, 30) : b.x * k;      // quem ainda está chegando continua lá fora
    for (const c of this.coracoes) c.x *= k;
    this.redimensionarCaes(k, z, perto, m, centro);
    par.x = this.dentro(par.x * k, 60); this.meio = perto ? centro : this.meio * k;
  }
  *depoisDeCair(quem) {
    let queda = quem.y; while (this.noAr) { queda = Math.max(queda, quem.y); yield; }
    if (quem === this.par) { this.chuva(this.par.x, 6); yield* this.pausa(.5); this.soltar(); }
    else {
      const o = quem === this.ele ? this.ela : this.ele; quem.anim = 'parado'; o.dir = o.x < quem.x ? 1 : -1; yield* this.pausa(.6);
      if (queda > 90 * this.esc) {             // caiu de longe: o outro vai correndo ver se está tudo bem
        this.cena = 'queda'; quem.anim = 'frente'; 
        for (let i = 0; i < 4 && Math.abs(Math.abs(o.x - quem.x) - 84 * this.esc) > 6 * this.esc; i++) {      // repete se a janela ou o tamanho mudar no caminho
          const passo = (o.x < quem.x ? -84 : 84) * this.esc, alvo = quem.x + passo;
          yield* this.ir(o, this.dentro(alvo, 30) === alvo ? alvo : quem.x - passo, true);                    // sem espaço na borda: para do outro lado
        }
        this.deFrente();
        this.dizer(o, 'você tá bem?', 1.8); yield* this.pausa(1.8); this.dizer(quem, 'estou sim!', 1.6); yield* quem === this.ele ? this.falando(2) : this.pulinhos(4); this.calar(); yield* this.pertinho(); yield* this.abraco();
      }
    }
    yield* this.historia(null, false);
  }
  avancar(dt) {
    this.dt = Math.min(.06, dt);
    this.roteiro?.next();
    for (const b of this.juntos ? [this.par] : [this.ele, this.ela]) if (!b.naMao) this.cair(b);
    this.avancarCaes();
    for (const b of [this.ele, this.ela, this.par]) { b.t += this.dt; if (b.fala && (b.falaT -= this.dt) <= 0) b.fala = null; }
    this.rolagem *= Math.pow(.05, this.dt);
    this.soltarCoracoes();
    this.coracoes = this.coracoes.filter(c => (c.t += this.dt, c.y += c.v * this.dt, c.t < c.dura));
  }
  cair(b) {
    if (!b.vy && b.y <= 0) { b.y = 0; b.vx = 0; return; }
    b.vy -= 1500 * this.esc * this.dt; b.y += b.vy * this.dt; b.x = this.dentro(b.x + b.vx * this.dt, b === this.par ? 60 : 30);      // o casal ocupa mais espaço na borda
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
    const { ele, ela, par } = this, lado = this.lado, d = 25 * this.esc; par.x = this.dentro(par.x, 60);
    Object.assign(ele, { x: par.x - lado * d, y: par.y, vx: 0, vy: 0, anim: 'parado' }); Object.assign(ela, { x: par.x + lado * d, y: par.y, vx: 0, vy: 0, anim: 'parado' });
    Object.assign(par, { y: 0, vx: 0, vy: 0 });              // quem cai agora são os dois, não mais o casal
    this.juntos = false; this.olhar();
  }
  *quadros(freq, ...pares) { for (const [q, s] of pares) { this.par.quadro = q; this.ritmo = freq; yield* this.pausa(s); } }

  /* ---------- cenas ---------- */
  *historia(pedida, chegando) {
    while (this.noAr) yield;                   // pediram uma cena com alguém ainda caindo
    yield* this.encontrar(chegando || !!pedida || Math.random() < .5, !!pedida);   // se você pediu, eles vão correndo
    if (pedida) yield* this.apresentar(pedida);
    while (true) {
      if (Math.abs(Date.now() - this.carinho.quando) >= Historia.CADA_CARINHO) yield* this.apresentar('fala');      // a declaração tem hora certa, fora do sorteio
      let faltam = Historia.CENAS.filter(n => n !== 'passeio' && n !== 'fala' && this.pode(n) && !this.vistas.includes(n));
      if (!faltam.length) { this.vistas = this.vistas.slice(-3); continue; }       // viu todas: recomeça, sem repetir as últimas
      yield* this.apresentar(faltam[Math.floor(Math.random() * faltam.length)]);
      if (Math.random() < .25) yield* this.apresentar('passeio');
    }
  }
  *apresentar(nome) {
    this.cena = nome; this.vistas = this.vistas.filter(n => n !== nome).concat(nome); this.aoComecar(nome);
    if (!Historia.NOVAS[nome] && nome !== 'passeio') yield* this.pertinho();
    if (Historia.NOVAS[nome]) yield* this.posicionar(Historia.NOVAS[nome]);
    const cao = this.caes.find(c => c.nome === nome); yield* cao ? this.chamar(cao) : this[nome]();
    this.limpar(); this.olhar(); yield* this.pausa(.3);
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

  /* ---------- peças das cenas em que cada um tem o seu desenho ---------- */
  dizer(b, texto, s) { this.calar(); b.fala = texto; b.falaT = s; }
  calar() { this.ele.fala = this.ela.fala = null; }
  deFrente() { for (const b of [this.ele, this.ela]) { b.anim = 'frente'; b.dir = 1; } }
  *pertinho() { for (let i = 0; i < 4 && Math.abs(Math.abs(this.ele.x - this.ela.x) - 50 * this.esc) > 4 * this.esc; i++) yield* this.encontrar(false, true); }
  *posicionar(dist, correndo) {                // ele à esquerda, ela à direita, de frente para quem está vendo
    const { ele, ela } = this;
    for (let i = 0; i < 4 && (!i || Math.abs(ela.x - ele.x - dist * this.esc) > 4 * this.esc); i++) {          // repete se a janela ou o tamanho mudar no caminho
      const esc = this.esc, m = this.dentro((ele.x + ela.x) / 2, dist / 2 + 65), vai = (b, x) => this.ir(b, x, correndo || Math.abs(x - b.x) > 150 * esc);
      yield* this.aoMesmoTempo(vai(ele, m - dist / 2 * esc), vai(ela, m + dist / 2 * esc));
    }
    this.deFrente();
  }
  *anima(b, anim, ...pares) {                  // número do quadro, segundos, número do quadro, segundos...
    b.anim = anim; if (!Historia.DE_LADO.has(anim)) b.dir = 1;
    for (let i = 0; i < pares.length; i += 2) { b.quadro = pares[i]; yield* this.pausa(pares[i + 1]); }
  }
  *vezes(n, b, anim, ...pares) { for (let i = 0; i < n; i++) yield* this.anima(b, anim, ...pares); }
  falando(n) { return this.vezes(n, this.ele, 'fala', 1, .18, 0, .18, 2, .16, 0, .16); }
  pulinhos(n) { return this.vezes(n, this.ela, 'feliz', 0, .17, 1, .17); }
  *cada(dele, dela) {                          // os dois ao mesmo tempo; quem acaba antes espera de frente
    const ate = function* (b, cena) { yield* cena; b.anim = 'frente'; b.dir = 1; };
    yield* this.aoMesmoTempo(ate(this.ele, dele), ate(this.ela, dela));
  }

  /* ---------- cenas: um faz, o outro reage ---------- */
  *fala() {
    const apelidos = Historia.APELIDOS.filter(a => a !== this.carinho.apelido), apelido = apelidos[Math.floor(Math.random() * apelidos.length)];
    this.carinho = { quando: Date.now(), apelido }; this.aoDeclarar(this.carinho);
    this.dizer(this.ele, `eu te amo\n${apelido} ♥`, 4); yield* this.falando(5); this.festa(this.ele, 4); this.ele.quadro = 3; yield* this.pausa(.6);
    this.dizer(this.ela, 'eu te amo mais!', 3); this.festa(this.ela, 5); yield* this.cada(this.falando(3), this.pulinhos(8));
  }
  *nerd() {
    const { ele, ela } = this; yield* this.anima(ele, 'nerd', 0, .5); this.dizer(ele, 'tecnicamente...', 3);
    yield* this.vezes(4, ele, 'nerd', 1, .2, 2, .18, 0, .16, 2, .18); this.dizer(ela, 'haha bobo!', 3);
    yield* this.cada(this.vezes(5, ele, 'nerd', 1, .2, 2, .18, 0, .16, 2, .18), this.vezes(8, ela, 'ri', 0, .11, 1, .11, 2, .11, 3, .11)); this.festa(ela, 4); yield* this.pausa(.5);
  }
  *beijinho() {                                // ele manda beijo para a tela, ela fica com ciúme e ganha o dela
    const { ele, ela } = this; yield* this.anima(ele, 'beijo', 0, .45, 1, .55);
    for (let i = 0; i < 2; i++) { this.coracoes.push({ nome: 'coracao', x: ele.x - 30 * this.esc, y: 72 * this.esc, v: 0, t: 0, fase: 0, z: 1, dura: 1.3, naTela: true }); yield* this.anima(ele, 'beijo', 2, .55, 3, .75); if (!i) yield* this.anima(ele, 'beijo', 1, .4); }
    ele.anim = 'frente'; this.dizer(ela, 'e o meu?', 2); this.raivinha(); yield* this.anima(ela, 'raiva', 2, .8, 0, 1.2);
    this.dizer(ele, 'vem cá!', 1.5); ela.anim = 'frente'; yield* this.falando(2); this.calar(); yield* this.pertinho(); this.festa(ela, 4); yield* this.beijo();
  }
  *gameboy() {
    const { ele, ela } = this; ele.dir = 1; this.dizer(ela, 'você consegue!', 2);
    yield* this.cada(this.vezes(8, ele, 'gameboy', 0, .2, 2, .12, 1, .2, 2, .1, 3, .2), this.pulinhos(3));
    this.dizer(ele, 'passei de fase!', 2.2); yield* this.anima(ele, 'gameboy', 0, .4, 2, .4, 0, .4, 2, .4);
    this.dizer(ela, 'boa amor!', 2); this.festa(ela, 5); yield* this.cada(this.falando(3), this.pulinhos(7));
  }
  *soneca() {                                  // ele dorme deitado e ela tira uma foto escondida
    const { ele, ela } = this; ele.dir = -1; this.dizer(ele, 'que soninho...', 2); yield* this.anima(ele, 'bocejo', 0, 1.4, 1, .8);
    const dormindo = n => { const eu = this; return (function* () { for (let i = 0; i < n; i++) { eu.soltarUm(ele, 'z', 20, 62, i % 2 ? 1.1 : .8); yield* eu.anima(ele, 'dorme', 0, 1.1, 1, 1.1); } })(); };
    yield* dormindo(4); this.dizer(ela, 'vou tirar foto', 2); 
    yield* this.aoMesmoTempo(dormindo(2), this.anima(ela, 'selfie', 0, 2.2, 1, .12, 0, .1, 1, .14, 0, 1.4));
    this.dizer(ele, 'ei!', 1.5); yield* this.anima(ele, 'susto', 0, 1.3);
    this.dizer(ela, 'que fofo!', 2.5); this.festa(ela, 4); yield* this.cada(this.anima(ele, 'susto', 1, 1.6, 0, .6), this.vezes(6, ela, 'ri', 0, .11, 1, .11, 2, .11, 3, .11));
  }
  *maquiagem() {                               // base, pincel, delineador... e o elogio
    const { ele, ela } = this; yield* this.anima(ela, 'base', 0, 1); yield* this.vezes(3, ela, 'base', 1, .38, 2, .28, 1, .2);
    yield* this.vezes(4, ela, 'pincel', 1, .22, 2, .22, 0, .22, 2, .22); yield* this.vezes(2, ela, 'delineador', 0, .7, 1, .55);
    this.dizer(ela, 'pronta!', 2); for (let i = 0; i < 3; i++) { this.brilhar(ela, 3); yield* this.anima(ela, 'pronta', i % 2, .6); }
    this.dizer(ele, 'que linda!', 2.5); this.festa(ele, 5); const eu = this;
    yield* this.cada(this.falando(4), (function* () { for (let i = 0; i < 4; i++) { eu.brilhar(ela, 3); yield* eu.anima(ela, 'pronta', i % 2, .6); } })());
  }
  *selfie() {                                  // três fotos, cada uma com uma pose dele
    const { ele, ela } = this; this.dizer(ela, 'vem tirar foto!', 1.8); yield* this.pulinhos(5);
    for (const [i, [pose, q]] of [['fala', 3], ['nerd', 1], ['beijo', 1]].entries()) {
      ele.anim = pose; ele.quadro = q; if (i === 0) this.dizer(ela, 'xis!', 1.6);
      yield* this.anima(ela, 'selfie', i * 2, 1.3, i * 2 + 1, .12, i * 2, .1, i * 2 + 1, .14, i * 2, .8);
    }
    this.dizer(ela, 'ficou linda!', 2); this.festa(ela, 4); yield* this.cada(this.falando(3), this.pulinhos(6));
  }

  /* ---------- cenas: os dois juntos ---------- */
  *musica() {
    const { ele, ela } = this, dancar = (b, d) => { const eu = this; return (function* () { for (let i = 0; i < 20; i++) { eu.soltarUm(b, Math.random() < .5 ? 'nota' : 'notas', (i % 2 ? 1 : -1) * eu.sorteia(d, d + 13), eu.sorteia(78, 102)); yield* eu.anima(b, 'musica', 0, .15, 1, .13, 2, .15, 3, .13); } })(); };
    this.dizer(ele, 'bora dançar?', 2); yield* this.falando(3); yield* this.cada(dancar(ele, 30), dancar(ela, 34));
    this.festa(ele, 3); this.festa(ela, 3); yield* this.cada(this.falando(2), this.pulinhos(4));
  }
  *entregar(mostra, agradece) {
    const { ele, ela } = this; this.dizer(ele, 'pra você!', 2.6); yield* this.vezes(4, ele, mostra, 0, .35, 1, .35);
    this.dizer(ela, 'obrigada\namor!', 2); this.festa(ela, 3); yield* this.cada(this.anima(ele, 'fala', 0, .4), agradece);
  }
  *chocolate() {
    const { ele, ela } = this; yield* this.entregar('dachoco', this.anima(ela, 'chocolate', 0, 2.2));
    this.calar(); this.festa(ele, 3); yield* this.aoMesmoTempo(this.falando(3), this.anima(ela, 'chocolate', 1, 2.1)); ele.anim = 'frente';
    yield* this.anima(ela, 'chocolate', 2, .6); yield* this.vezes(4, ela, 'chocolate', 3, .22, 4, .22); this.dizer(ela, 'hmmm!', 2); yield* this.vezes(8, ela, 'chocolate', 3, .22, 4, .22);
    this.festa(ele, 2); this.festa(ela, 3); yield* this.cada(this.falando(2), this.anima(ela, 'chocolate', 3, 1));
  }
  *coca() {
    const { ele, ela } = this; yield* this.entregar('dacoca', this.anima(ela, 'coca', 6, 2.2));
    this.calar(); this.festa(ele, 3); yield* this.aoMesmoTempo(this.falando(3), this.anima(ela, 'coca', 6, 2.1)); ele.anim = 'frente';
    ela.quadro = 2; yield* this.pausa(.5); this.dizer(ela, 'tsss!', 1.2); for (let i = 0; i < 9; i++) { this.soltarUm(ela, 'bolha', this.sorteia(-14, 4), this.sorteia(56, 64), this.sorteia(.7, 1.2)); yield* this.pausa(.08); }
    yield* this.pausa(.5); yield* this.vezes(3, ela, 'coca', 3, .5, 4, 1.1, 3, .3, 5, .9);
    this.dizer(ela, 'ahhh!', 2); this.festa(ele, 3); yield* this.cada(this.falando(2), this.anima(ela, 'coca', 5, 1.8));
  }
  *beber() {                                   // abre a lata, bebe e faz "ahhh"
    const { ele } = this; yield* this.anima(ele, 'monster', 1, .6); this.dizer(ele, 'tsss!', 1.2); for (let i = 0; i < 9; i++) { this.soltarUm(ele, 'bolha', this.sorteia(-6, 10), this.sorteia(60, 68), this.sorteia(.7, 1.2)); yield* this.pausa(.08); }
    yield* this.pausa(.5); yield* this.vezes(3, ele, 'monster', 2, 1.2, 1, .7); this.dizer(ele, 'ahhh!', 1.8); yield* this.anima(ele, 'monster', 3, 1.8);
  }
  *monster() {                                 // um dos 15 sabores, sorteado
    const { ele, ela } = this; ele.sabor = Math.floor(Math.random() * Historia.SABORES); this.dizer(ele, 'hora do monster!', 2.2); yield* this.anima(ele, 'monster', 0, 2.2);
    this.dizer(ela, 'outro monster?', 2); yield* this.pausa(1.2); yield* this.beber(); this.dizer(ele, 'energia!', 2); const eu = this;
    yield* this.cada((function* () { for (let i = 0; i < 3; i++) { ele.vy = 260 * eu.esc; yield* eu.anima(ele, 'fala', 1, .5); } yield* eu.anima(ele, 'fala', 0, .6); })(), this.vezes(5, ela, 'ri', 0, .11, 1, .11, 2, .11, 3, .11));
  }
  *oferta() {                                  // ela oferece um Monster, ele aceita
    const { ele, ela } = this; ele.sabor = ela.sabor = Math.floor(Math.random() * Historia.SABORES); this.dizer(ela, 'quer um monster?', 2.6); yield* this.vezes(4, ela, 'damonster', 0, .35, 1, .35);
    this.dizer(ele, 'opa, quero!', 2); this.festa(ele, 3); yield* this.cada(this.anima(ele, 'monster', 0, 2.2), this.pulinhos(4)); yield* this.beber();
    this.dizer(ele, 'obrigado amor!', 2.5); this.festa(ele, 3); this.festa(ela, 3); yield* this.cada(this.falando(4), this.pulinhos(7));
  }
  *roda() {                                    // giram em volta do meio, sempre em lados opostos
    const { ele, ela } = this, RAIO = 23, VOLTA = 1.5; this.dizer(ele, 'segura minha mão!', 2); yield* this.falando(3); this.calar();
    this.meio = (ele.x + ela.x) / 2;
    for (let t = 0, volta = -1; t < 8 * VOLTA; t += this.dt) {
      const r = t / VOLTA; if (Math.floor(r) !== volta) { volta = Math.floor(r); this.festa(ele, 1); this.festa(ela, 1); }
      for (const [b, lado] of [[ele, -1], [ela, 1]]) {
        const c = lado * Math.cos(r * 2 * Math.PI), s = lado * Math.sin(r * 2 * Math.PI); b.anim = 'roda'; b.x = this.meio + c * RAIO * this.esc;
        if (Math.abs(c) > .6) { b.quadro = Math.floor(r * 8) % 2; b.dir = c < 0 ? 1 : -1; b.plano = 0; }
        else { b.quadro = s < 0 ? 2 : 3; b.dir = 1; b.plano = s < 0 ? -1 : 1; }      // de frente lá atrás, de costas aqui na frente
      }
      yield;
    }
    ele.plano = ela.plano = 0; ele.x = this.meio - RAIO * this.esc; ela.x = this.meio + RAIO * this.esc; this.deFrente();
    yield* this.posicionar(70); this.dizer(ela, 'fiquei tonta!', 2); yield* this.cada(this.falando(3), this.pulinhos(6));
  }
  *dormir() {                                  // dormem sentados, encostados
    const { ele, ela } = this; ele.dir = -1; this.dizer(ele, 'que soninho...', 2); yield* this.anima(ele, 'bocejo', 0, 1.4, 1, .8);
    this.calar(); ele.anim = ela.anim = 'sono'; ela.dir = 1;
    for (let i = 0; i < 10; i++) { this.soltarUm(ele, 'z', -12, 84, i % 2 ? 1.1 : .8); ele.quadro = 0; ela.quadro = 1; yield* this.pausa(1.1); this.soltarUm(ela, 'z', 12, 84, i % 2 ? .8 : 1.1); ele.quadro = 1; ela.quadro = 0; yield* this.pausa(1.1); }
    yield* this.cada(this.anima(ele, 'bocejo', 1, .6, 0, 1), this.anima(ela, 'sono', 0, 1.2)); this.festa(ela, 3); yield* this.pausa(.5);
  }
  *lanche(convite, dele, dela) {
    const { ele, ela } = this, come = () => [0, .7, 1, .45, 2, .22, 3, .22, 2, .22, 3, .22, 2, .22, 3, .22]; this.dizer(ele, convite, 2.4); yield* this.falando(3);
    for (let i = 0; i < 5; i++) { if (i === 2) this.dizer(ela, 'que delícia!', 2); yield* this.aoMesmoTempo(this.anima(ele, dele, ...come()), this.anima(ela, dela, ...come())); }
    this.dizer(ele, 'bom demais!', 2); this.festa(ela, 3); yield* this.cada(this.falando(3), this.pulinhos(6));
  }
  pizza() { return this.lanche('bora comer\numa pizza?', 'ele-pizza', 'ela-pizza'); }
  hamburguer() { return this.lanche('bora comer um\nhambúrguer?', 'ele-comer', 'ela-hamburguer'); }
  *raiva() {                                   // ela fica brava, ele pede perdão de joelhos e ela acaba rindo
    const { ele, ela } = this; ele.anim = 'susto'; ele.quadro = 1; this.dizer(ela, 'hunf!', 1.8); for (let i = 0; i < 2; i++) { this.raivinha(); yield* this.anima(ela, 'raiva', 0, .5, 1, .5); }
    this.dizer(ele, 'o que eu fiz?', 2); yield* this.anima(ele, 'susto', 0, 2.1); ele.quadro = 1;
    this.dizer(ela, 'você sabe!', 1.8); this.raivinha(); this.raivinha(); yield* this.vezes(3, ela, 'raiva', 2, .45, 0, .2);
    ele.dir = 1; this.dizer(ele, 'me perdoa!', 3); for (let i = 0; i < 4; i++) { this.gota(); yield* this.anima(ele, 'perdao', 0, .4, 1, .4); }
    this.dizer(ela, 'não!', 1.5); this.raivinha(); yield* this.anima(ela, 'raiva', 2, .9, 0, .8);
    this.dizer(ele, 'por favorzinho!', 3); ela.quadro = 1; for (let i = 0; i < 3; i++) { this.gota(); yield* this.anima(ele, 'perdao', 2, .7, 0, .3, 1, .3); }
    this.dizer(ela, 'haha bobo!\neu te perdoo', 3); this.festa(ela, 5); yield* this.vezes(7, ela, 'ri', 0, .11, 1, .11, 2, .11, 3, .11);
    this.calar(); this.festa(ele, 4); yield* this.cada(this.falando(4), this.pulinhos(8)); yield* this.pertinho(); yield* this.abraco();
  }

  /* ---------- lembretes ---------- */
  lembrar(tipo, texto) {                       // devolve false se agora não dá
    if (this.noAr || this.lembrando || this.cena === 'chegando') return false;
    this.limpar(); this.soltar(); this.roteiro = this.lembrete(tipo, texto); return true;
  }
  *lembrete(tipo, texto) {
    const { ele, ela } = this; this.cena = 'lembrete'; this.lembrando = tipo; yield* this.posicionar(96, true);
    this.dizer(ele, texto, 9999); ele.vy = 260 * this.esc;                   // um pulinho para chamar atenção
    const eu = this, mostra = tipo === 'agua' ? [0, 1.1, 1, .5, 2, .9, 1, .3, 3, .7] : [0, .9, 1, .4, 2, .22, 3, .22, 2, .22, 3, .22, 2, .22, 3, .22, 2, .22, 0, .4];
    yield* this.cada(this.vezes(14, ele, tipo, ...mostra), (function* () { for (let i = 0; i < 9; i++) { yield* eu.pulinhos(3); ela.anim = 'frente'; yield* eu.pausa(4); } })());
    this.limpar(); this.deFrente(); this.dizer(ele, 'depois eu\nlembro de novo', 2.6); yield* this.pausa(2.6); this.limpar(); yield* this.historia(null, false);
  }
  confirmar() {                                // clicaram neles durante o lembrete
    const tipo = this.lembrando; this.lembrando = null; this.limpar(); this.aoResponder(tipo, true); this.roteiro = this.obrigado();
  }
  *obrigado() {
    this.cena = 'obrigado'; yield* this.posicionar(96, true); this.dizer(this.ele, 'boa!', 3); this.festa(this.ele, 5); this.festa(this.ela, 4); yield* this.cada(this.falando(4), this.pulinhos(8)); this.limpar(); yield* this.historia(null, false);
  }

  /* ---------- corações, notas e outras coisinhas que sobem ---------- */
  soltarUm(b, nome, dx, y, z = 1, mais) { this.coracoes.push({ nome, x: b.x + dx * this.esc, y: b.y + y * this.esc, v: this.sorteia(28, 46) * this.esc, t: 0, fase: this.sorteia(0, 6), z, dura: 1.8, ...mais }); }
  festa(b, n) { for (let i = 0; i < n; i++) this.soltarUm(b, 'coracao', this.sorteia(-26, 26), this.sorteia(100, 130), Math.random() < .4 ? 1.2 : .75); }
  brilhar(b, n) { for (let i = 0; i < n; i++) this.soltarUm(b, 'brilho', this.sorteia(-38, 38), this.sorteia(55, 105), this.sorteia(.7, 1.2)); }
  raivinha() { this.soltarUm(this.ela, 'raivinha', this.sorteia(34, 46), this.sorteia(76, 96)); }
  gota() { this.soltarUm(this.ele, 'gota', 20, 62, .7, { v: -38 * this.esc, dura: 1 }); }
  coracao(x, y) { this.coracoes.push({ nome: 'coracao', x, y, v: this.sorteia(32, 58) * this.esc, t: 0, fase: this.sorteia(0, 6), z: Math.random() < .4 ? 1.2 : .75, dura: 1.8 }); }
  chuva(x, n) { for (let i = 0; i < n; i++) this.coracao(x + this.sorteia(-26, 26) * this.esc, this.sorteia(108, 140) * this.esc); }
  soltarCoracoes() {
    const { ele, ela, par, esc, juntos } = this;
    if (!juntos) this.ritmo = .9;
    if (!juntos && !['parado', 'anda', 'corre'].includes(ele.anim)) return;      // as cenas novas soltam os seus na hora certa
    if (!(juntos || (Math.abs(ele.x - ela.x) < 70 * esc && Math.abs(ele.y - ela.y) < 60 * esc)) || (this.espera -= this.dt) > 0) return;
    this.espera = this.ritmo * this.sorteia(.7, 1.3);
    const x = juntos ? par.x : (ele.x + ela.x) / 2, y = juntos ? par.y : Math.max(ele.y, ela.y);
    if (this.rindo && Math.random() < .6) this.coracoes.push({ nome: 'ha', x: x + (this.rindo * par.dir * 28 + this.sorteia(-9, 9)) * esc, y: y + 128 * esc, v: this.sorteia(30, 48) * esc, t: 0, fase: this.sorteia(0, 6), z: 1, dura: 1.8 });
    else this.coracao(x + this.sorteia(-22, 22) * esc, y + 124 * esc);
  }
}
Historia.NOVAS = { fala: 84, nerd: 88, beijinho: 88, gameboy: 92, soneca: 124, maquiagem: 88, selfie: 92, musica: 84, chocolate: 92, coca: 92, monster: 92, oferta: 92, roda: 46, dormir: 66, pizza: 84, hamburguer: 84, raiva: 90, gucci: 124, thor: 124, bolinha: 84, pegapega: 84, fotocaes: 160 };   // e a distância entre os dois
Historia.APELIDOS = ['princesa', 'neném', 'meu amor', 'churrinhos', 'minha artesã'];
Historia.CADA_CARINHO = 5 * 60 * 1000;      // de quanto em quanto tempo ele se declara
Historia.SABORES = 15;                      // latas de Monster
Historia.DE_LADO = new Set(['gameboy', 'dorme', 'bocejo', 'sono', 'perdao']);      // as outras são de frente e nunca espelhadas
Historia.CENAS = ['beijo', 'abraco', 'flor', 'colo', 'maos', 'sentar', 'palhacada', 'corrida', 'costas', 'frente', 'passeio', ...Object.keys(Historia.NOVAS)];
