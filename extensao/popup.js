/* Menu da extensão: guarda as escolhas e manda os pedidos para a página aberta. */
const $ = id => document.getElementById(id);
const PADRAO = { ligado: true, tamanho: 1, nicks: true, pausados: {} };

(async () => {
  const config = { ...PADRAO, ...await chrome.storage.sync.get(PADRAO) };
  const [aba] = await chrome.tabs.query({ active: true, currentWindow: true });
  let site = ''; try { const u = new URL(aba.url); if (/^https?:$/.test(u.protocol)) site = u.hostname; } catch { /* página interna do navegador */ }
  const perguntar = msg => chrome.tabs.sendMessage(aba.id, msg, { frameId: 0 }).catch(() => null);   // null = a página não tem os bonecos

  async function desenhar() {
    $('ligado').checked = config.ligado; $('nicks').checked = config.nicks;
    $('linha-site').hidden = !site; $('site').textContent = site; $('neste').checked = !config.pausados[site]; $('neste').disabled = !config.ligado;
    for (const b of $('tam').children) b.setAttribute('aria-pressed', +b.dataset.t === config.tamanho);
    const quer = config.ligado && site && !config.pausados[site], r = quer ? await perguntar({ oi: true }) : null;
    for (const b of $('cenas').children) b.disabled = !r;
    $('aviso').hidden = !!r || (!!site && !quer);
    const nosso = aba.url?.startsWith('https://joao-marcosdev.github.io/presenteanonovo/');
    $('aviso').firstElementChild.textContent = nosso ? 'No nosso site os bonecos já aparecem sozinhos.' : site ? 'Esta página foi aberta antes da extensão. Recarregue para os bonecos aparecerem.' : 'O navegador não deixa os bonecos entrarem nesta página. Abra um site qualquer.';
    $('recarregar').hidden = !site || nosso;
  }
  async function guardar(novo) { Object.assign(config, novo); await chrome.storage.sync.set(novo); setTimeout(desenhar, 120); }

  $('ligado').onchange = e => guardar({ ligado: e.target.checked });
  $('nicks').onchange = e => guardar({ nicks: e.target.checked });
  $('neste').onchange = e => { const pausados = { ...config.pausados }; if (e.target.checked) delete pausados[site]; else pausados[site] = true; guardar({ pausados }); };
  $('tam').onclick = e => { const t = e.target.dataset.t; if (t) guardar({ tamanho: +t }); };
  $('cenas').onclick = e => { const cena = e.target.dataset.cena; if (cena) perguntar({ cena }); };
  $('recarregar').onclick = async () => { await chrome.tabs.reload(aba.id); window.close(); };
  desenhar();
})();
