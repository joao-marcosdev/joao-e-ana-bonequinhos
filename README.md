# João e Ana: bonequinhos de pixel art

Um casal em pixel art que passeia pela tela: se abraça, se beija, troca uma rosa, faz caretas, anda de mãos dadas e muito mais.
Fiz em duas versões, com as mesmas animações: um programa para Windows e uma extensão de navegador.

![Os dois se abraçando, trocando uma rosa, se beijando, fazendo caretas e girando](imagens/demonstracao.gif)

## Baixar

| Versão | Funciona em | Arquivo |
|---|---|---|
| Programa | Windows 10 e 11, sem instalar nada | [JoaoEAna-Windows.zip](downloads/JoaoEAna-Windows.zip) |
| Extensão | Navegadores baseados no Chromium, no computador | [JoaoEAna-Extensao.zip](downloads/JoaoEAna-Extensao.zip) |

Cada ZIP tem um `LEIA-ME.txt` com o passo a passo.

O Windows pode mostrar um aviso ao abrir o programa, porque ele não tem assinatura digital. O código-fonte está todo neste repositório.

## O que eles fazem

- 11 cenas, sorteadas ou escolhidas no menu
- Clique para ganhar um beijo; arraste com o mouse e solte para ver a queda
- Nomes em cima da cabeça, no estilo Minecraft
- Três tamanhos, e opção de esconder
- No Windows, somem quando há um jogo ou vídeo em tela cheia
- No navegador, não atrapalham links, botões nem quem está digitando

## Como funciona

| Parte | Windows (`windows/`) | Navegador (`extensao/`) |
|---|---|---|
| Linguagem | C#, Windows Forms, .NET Framework 4.6 | JavaScript, Manifest V3 |
| Cenas e movimento | `Historia.cs` | `historia.js` |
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

## Usar a extensão a partir do código

1. Abra `chrome://extensions` e ligue o **Modo do desenvolvedor**.
2. Clique em **Carregar sem compactação** e escolha a pasta `extensao`.

## Privacidade

Nenhuma das versões coleta ou envia dados. Elas guardam só as escolhas do menu, no próprio computador ou na conta do navegador.
