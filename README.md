# João e Ana: bonequinhos de pixel art

Um casal em pixel art que passeia pela tela: se abraça, se beija, troca uma rosa, faz caretas, anda de mãos dadas e muito mais.
Há três versões: um programa para Windows com o casal, uma extensão de navegador com as mesmas animações e dois programas separados, um para cada personagem, que interagem quando estão abertos ao mesmo tempo.

![Os dois se abraçando, trocando uma rosa, se beijando, fazendo caretas e girando](imagens/demonstracao.gif)

## Baixar

| Versão | Funciona em | Arquivo |
|---|---|---|
| Casal | Windows 10 e 11, sem instalar nada | [JoaoEAna-Windows.zip](downloads/JoaoEAna-Windows.zip) |
| João e Ana separados | Windows 10 e 11, sem instalar nada | [JoaoEAna-Separados.zip](downloads/JoaoEAna-Separados.zip) |
| Extensão | Navegadores baseados no Chromium, no computador | [JoaoEAna-Extensao.zip](downloads/JoaoEAna-Extensao.zip) |

Cada ZIP tem um `LEIA-ME.txt` com o passo a passo.

O Windows pode mostrar um aviso ao abrir o programa, porque ele não tem assinatura digital. O código-fonte está todo neste repositório.

## Versão com os dois separados

![Ouvindo música, coca, pizza, hambúrguer, rodando de mãos dadas, dormindo e pedindo perdão](imagens/separados.png)

- **João:** música, beijo para a tela, Game Boy, dormir, Monster em 15 sabores, imitação do emoji nerd e lembretes de beber água e de comer
- **Ana:** maquiagem, música, coca, chocolate e selfies
- **Os dois juntos:** música, entrega de chocolate e de coca, rodar de mãos dadas, dormir sentados, pizza, hambúrguer, e briga com pedido de perdão
- **Reações:** rir do nerd, ciúme do beijo na tela, torcer no Game Boy, fotografar o João dormindo, elogiar a maquiagem, selfies e a Ana oferecendo um Monster
- Andam por todos os monitores e evitam o que tiver jogo ou vídeo em tela cheia

O código fica em `windows-separados/`. O mesmo projeto gera os dois programas:

| Arquivo | Papel |
|---|---|
| `Vida.cs` | O que os dois têm em comum: andar, cair, falar e sortear cenas |
| `Joao.cs`, `Ana.cs` | As cenas de cada um |
| `Juntos.cs` | A conversa entre os dois programas, por memória compartilhada (`MemoryMappedFile`), e a sincronia das cenas |
| `Mundo.cs` | Os monitores, tratados como um corredor só |
| `Lembretes.cs` | Os horários de água e comida |
| `Teste.cs` | Simulação de horas de uso, sem abrir janela |

## O que o casal faz

- 11 cenas no programa do casal e 28 na extensão, sorteadas ou escolhidas no menu
- Na extensão, as cenas novas têm reações: um faz, o outro responde
- João se declara uma vez a cada 5 minutos, sempre com um apelido diferente do anterior
- Lembretes de beber água e de comer, também na extensão (começam desligados)
- Clique para ganhar um beijo; arraste com o mouse e solte para ver a queda
- Nomes em cima da cabeça, no estilo Minecraft
- Três tamanhos, e opção de esconder
- No Windows, somem quando há um jogo ou vídeo em tela cheia
- No navegador, não atrapalham links, botões nem quem está digitando

![Cenas novas da extensão](imagens/novas-cenas.png)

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
