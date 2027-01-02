/* Menu da extensão: guarda as escolhas e manda os pedidos para a página aberta. */
const $ = id => document.getElementById(id);
const PADRAO = { ligado: true, tamanho: 1, nicks: true, gucci: true, thor: true, pausados: {}, agua: 0, comer: false };

(async () => {
  const config = { ...PADRAO, ...await chrome.storage.sync.get(PADRAO) };
  const [aba] = await chrome.tabs.query({ active: true, currentWindow: true });
  let site = ''; try { const u = new URL(aba.url); if (/^https?:$/.test(u.protocol)) site = u.hostname; } catch { /* página interna do navegador */ }
  const perguntar = msg => chrome.tabs.sendMessage(aba.id, msg, { frameId: 0 }).catch(() => null);   // null = a página não tem os bonecos

  async function desenhar() {
    $('agua').value = config.agua; $('comer').checked = config.comer; for (const id of ['agua', 'comer', 'nicks', 'gucci', 'thor']) $(id).disabled = !config.ligado;
    $('ligado').checked = config.ligado; $('nicks').checked = config.nicks; $('gucci').checked = config.gucci; $('thor').checked = config.thor;
    $('linha-site').hidden = !site; $('site').textContent = site; $('neste').checked = !config.pausados[site]; $('neste').disabled = !config.ligado;
    for (const b of $('tam').children) b.setAttribute('aria-pressed', +b.dataset.t === config.tamanho);
    const quer = config.ligado && site && !config.pausados[site], r = quer ? await perguntar({ oi: true }) : null;
    for (const b of document.querySelectorAll('[data-cena]')) b.disabled = !r || r.calmo;
    $('aviso').hidden = r ? !r.calmo : (!!site && !quer);
    const nosso = aba.url?.startsWith('https://joao-marcosdev.github.io/presenteanonovo/');
    $('aviso').firstElementChild.textContent = r?.calmo ? 'As animações do seu computador estão desligadas, então eles ficam parados. Ligue os efeitos de animação nas configurações de acessibilidade.' : nosso ? 'No nosso site os bonecos já aparecem sozinhos.' : site ? 'Esta página foi aberta antes da extensão. Recarregue para os bonecos aparecerem.' : 'O navegador não deixa os bonecos entrarem nesta página. Abra um site qualquer.';
    $('recarregar').hidden = !site || nosso || !!r;
  }
  async function guardar(novo) { Object.assign(config, novo); await chrome.storage.sync.set(novo); setTimeout(desenhar, 120); }

  $('ligado').onchange = e => guardar({ ligado: e.target.checked });
  for (const id of ['nicks', 'gucci', 'thor']) $(id).onchange = e => guardar({ [id]: e.target.checked });
  chrome.storage.onChanged.addListener((mudou, onde) => { if (onde === 'sync') for (const id of ['gucci', 'thor']) if (mudou[id]) $(id).checked = config[id] = mudou[id].newValue ?? true; });      // pedir uma cena traz o cachorro escondido de volta
  $('agua').onchange = e => guardar({ agua: +e.target.value });
  $('comer').onchange = e => guardar({ comer: e.target.checked });
  $('neste').onchange = e => { const pausados = { ...config.pausados }; if (e.target.checked) delete pausados[site]; else pausados[site] = true; guardar({ pausados }); };
  $('tam').onclick = e => { const t = e.target.dataset.t; if (t) guardar({ tamanho: +t }); };
  $('cenas').onclick = e => { const cena = e.target.dataset.cena; if (cena) perguntar({ cena }); };
  const abas = [...$('abas').children];
  function abrir(n, foco) { abas.forEach((a, i) => { a.setAttribute('aria-selected', i === n); a.tabIndex = i === n ? 0 : -1; $('cenas' + i).hidden = i !== n; }); if (foco) abas[n].focus(); }
  $('abas').onclick = e => { const n = abas.indexOf(e.target); if (n >= 0) abrir(n); };
  $('abas').onkeydown = e => { const passo = { ArrowRight: 1, ArrowLeft: -1 }[e.key]; if (passo) abrir((abas.indexOf(e.target) + passo + abas.length) % abas.length, true); };
  $('recarregar').onclick = async () => { await chrome.tabs.reload(aba.id); window.close(); };
  desenhar();
})();
