# João e Ana: bonequinhos de pixel art

Um casal em pixel art que passeia pela tela: se abraça, se beija, troca uma rosa, faz caretas, anda de mãos dadas e muito mais.
Há três versões: um programa para Windows com o casal, uma extensão de navegador com as mesmas animações e dois programas separados, um para cada personagem, que interagem quando estão abertos ao mesmo tempo.

<p align="center">
  <img src="imagens/demonstracao.gif" alt="Os dois se abraçando, trocando uma rosa, se beijando, fazendo caretas e girando"><br>
  <sub><b>Demonstração.</b> Abraço, rosa, beijo, caretas e o giro no colo.</sub>
</p>

**Neste README:** [Baixar](#baixar) · [O que o casal faz](#o-que-o-casal-faz) · [Versão separada](#versão-com-os-dois-separados) · [Como funciona](#como-funciona) · [Compilar](#compilar-o-programa) · [Privacidade](#privacidade)

## Baixar

| Versão | Funciona em | Arquivo |
|---|---|---|
| Casal | Windows 10 e 11, sem instalar nada | [JoaoEAna-Windows.zip](downloads/JoaoEAna-Windows.zip) |
| João e Ana separados | Windows 10 e 11, sem instalar nada | [JoaoEAna-Separados.zip](downloads/JoaoEAna-Separados.zip) |
| Extensão | Navegadores baseados no Chromium, no computador | [JoaoEAna-Extensao.zip](downloads/JoaoEAna-Extensao.zip) |

Cada ZIP tem um `LEIA-ME.txt` com o passo a passo.

O Windows pode mostrar um aviso ao abrir o programa, porque ele não tem assinatura digital. O código-fonte está todo neste repositório.

## O que o casal faz

- 33 cenas, no programa do casal e na extensão, sorteadas ou escolhidas no menu
- Os cachorros Gucci, da Ana, e Thor, do João, seguem os dois e reagem ao que eles fazem. Cinco das cenas são com eles: chamar cada um, bolinha, pega-pega e foto
- Nas cenas em que um faz algo, o outro reage
- João se declara uma vez a cada 5 minutos, sempre com um apelido diferente do anterior
- Lembretes de beber água e de comer, na extensão (começam desligados)
- Clique no casal para ganhar um beijo, ou em um cachorro para ele latir; arraste com o mouse e solte para ver a queda
- Nomes em cima da cabeça, no estilo Minecraft
- Três tamanhos, e opção de esconder
- No Windows, com mais de um monitor, o menu escolhe em qual eles ficam ou se andam entre todos, e dá para arrastar de um para o outro
- No Windows, saem da frente quando há um jogo ou vídeo em tela cheia
- No navegador, não atrapalham links, botões nem quem está digitando

<p align="center">
  <img src="imagens/novas-cenas.png" alt="Doze cenas do casal: declaração, nerd, Game Boy, soneca, maquiagem, selfie, perdão, ciúme, Monster, música e pizza"><br>
  <sub><b>Algumas das 33 cenas.</b> 1ª linha: declaração, João nerd, torcida no Game Boy e foto do João dormindo. 2ª: maquiagem pronta, selfie, pedido de perdão e ciúme do beijo na tela. 3ª: Ana oferece um Monster, João bebe, os dois dançam e comem pizza.</sub>
</p>

<p align="center">
  <img src="imagens/gucci-e-thor.png" alt="Thor latindo entre os dois, Thor e Gucci esperando a bolinha, na foto com o casal, cochilando, dançando e pedindo hambúrguer"><br>
  <sub><b>Gucci e Thor.</b> Em cima: o Thor atende ao chamado, os dois esperam a bolinha e saem na foto. Embaixo: cochilam, dançam e pedem um pedaço do hambúrguer.</sub>
</p>

## Versão com os dois separados

<p align="center">
  <img src="imagens/separados.png" alt="Oito cenas dos programas separados: música, coca, pizza, hambúrguer, roda, sono, perdão e declaração"><br>
  <sub><b>Joao.exe e Ana.exe abertos juntos.</b> Em cima: dançando, a coca, a pizza e o hambúrguer. Embaixo: rodando de mãos dadas, dormindo encostados, o pedido de perdão e o "eu te amo".</sub>
</p>

<p align="center">
  <img src="imagens/separados-caes.png" alt="Thor buscando a bolinha, Thor e Gucci correndo em volta do casal, os quatro na foto e os quatro dormindo"><br>
  <sub><b>Gucci e Thor nos programas separados.</b> Em cima: a bolinha e o pega-pega. Embaixo: a foto com eles e a soneca.</sub>
</p>

- **João:** música, beijo para a tela, Game Boy, dormir, Monster em 15 sabores, imitação do emoji nerd e lembretes de beber água e de comer
- **Ana:** maquiagem, música, coca, chocolate e selfies
- **Os dois juntos:** música, entrega de chocolate e de coca, rodar de mãos dadas, dormir sentados, pizza, hambúrguer, e briga com pedido de perdão
- **Reações:** rir do nerd, ciúme do beijo na tela, torcer no Game Boy, fotografar o João dormindo, elogiar a maquiagem, selfies e a Ana oferecendo um Monster
- **Cachorros:** o Thor vem com o João e o Gucci, com a Ana. Seguem o dono, latem quando você clica e buscam a bolinha; com os dois programas abertos, também brincam de pega-pega e saem na foto
- Andam por todos os monitores e evitam o que tiver jogo ou vídeo em tela cheia

O código fica em `windows-separados/`. O mesmo projeto gera os dois programas:

| Arquivo | Papel |
|---|---|
| `Corpo.cs` | O que pessoas e cachorros têm em comum: cair, falar, trocar de monitor e se desenhar |
| `Vida.cs` | O que o João e a Ana têm em comum: andar e sortear cenas |
| `Joao.cs`, `Ana.cs` | As cenas de cada um |
| `Cao.cs` | A vida do cachorro: seguir o dono, reagir e cochilar |
| `Brincadeiras.cs` | As cenas com os cachorros |
| `Juntos.cs` | A conversa entre os dois programas, por memória compartilhada (`MemoryMappedFile`), e a sincronia das cenas |
| `Mundo.cs` | Os monitores, tratados como um corredor só |
| `Lembretes.cs` | Os horários de água e comida |
| `Teste.cs` | Simulação de horas de uso, sem abrir janela |

## Como funciona

| Parte | Windows (`windows/`) | Navegador (`extensao/`) |
|---|---|---|
| Linguagem | C#, Windows Forms, .NET Framework 4.6 | JavaScript, Manifest V3 |
| Cenas e movimento | `Historia.cs`, `Cenas.cs` | `historia.js` |
| Gucci e Thor | `Cachorros.cs` | `cachorros.js` |
| Desenho | `Desenhos.cs` | `desenhos.js`, `pagina.js` |
| Tela | `Janela.cs`: janela transparente pixel a pixel | `pagina.js`: canvas em shadow DOM |
| Menu | `Programa.cs` | `popup.html`, `popup.js` |

Três ideias do projeto:

- **Cenas como iteradores.** Cada cena é uma função que pausa a cada quadro (`yield`). Assim, uma história longa se lê de cima para baixo, sem uma máquina de estados complicada.
- **Uma folha de quadros só.** Todas as animações ficam em uma imagem, com uma tabela que diz onde está cada quadro.
- **Lógica separada da tela.** `Historia` só conhece posições. Por isso a mesma lógica serve para o Windows e para o navegador, e dá para testá-la sem abrir janela.

## Compilar o programa

Com o [SDK do .NET](https://dotnet.microsoft.com/download) instalado:

```bash
cd windows
dotnet build -c Release
```

O programa fica em `windows/bin/Release/net46/JoaoEAna.exe`.

Para a versão separada:

```bash
cd windows-separados
dotnet build -c Release
dotnet build -c Release -p:Quem=Ana
```

O primeiro comando de compilação gera o `Joao.exe` e o segundo, o `Ana.exe`, em `windows-separados/bin/Release/net46/`.

## Usar a extensão a partir do código

1. Abra `chrome://extensions` e ligue o **Modo do desenvolvedor**.
2. Clique em **Carregar sem compactação** e escolha a pasta `extensao`.

## Privacidade

Nenhuma das versões coleta ou envia dados. Elas guardam só as escolhas do menu, no próprio computador ou na conta do navegador, e a extensão guarda também, no navegador, as últimas cenas e os horários dos lembretes.
