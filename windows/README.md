# João e Ana na área de trabalho

Bonequinhos de pixel art que andam em cima da barra de tarefas do Windows 10 e 11.
C# com Windows Forms, no .NET Framework 4.6, que já vem no Windows.

## Arquivos

| Arquivo | O que faz |
|---|---|
| `Programa.cs` | Começo do programa, relógio, mouse, menu e configurações |
| `Historia.cs` | O "diretor": movimento, quedas, corações, balões e desenho |
| `Cachorros.cs` | O Gucci e o Thor: como eles seguem e reagem aos dois, e as cenas com eles |
| `Mundo.cs` | Os monitores: escolha do menu, passagem de um para o outro e diferença de altura |
| `Cenas.cs` | As 33 cenas, a ordem em que aparecem e a lista do menu |
| `Desenhos.cs` | Carrega a folha de desenhos e desenha cada quadro |
| `Janela.cs` | Janela transparente e as funções do Windows que ela usa |
| `Teste.cs` | Simulação automática, só na versão de teste |
| `bonecos.png`, `quadros.txt` | Todos os quadros de animação e onde cada um está |

## Como compilar

Instale o [SDK do .NET](https://dotnet.microsoft.com/download) e, nesta pasta, rode:

```
dotnet build -c Release
```

O programa fica em `bin\Release\net46\JoaoEAna.exe`.

## Como criar uma cena

1. Em `Cenas.cs`, escreva um método `IEnumerator MinhaCena()`.
2. Se os dois são um desenho só, use `Juntar("nome-do-desenho", Lado)`, `Quadros(...)`, `Pausa(...)` e termine com `Soltar()`.
3. Se cada um tem o seu desenho, use `Anima(Ele, ...)`, `Anima(Ela, ...)`, `Cada(...)` e `Dizer(...)`, e coloque a distância entre os dois em `distancia`.
4. Coloque o nome dela no dicionário `cenas` e em `Menu`. O teste avisa se uma cena ficar fora do menu.

## Como testar

Compile com `-p:DefineConstants=TESTE` e rode `JoaoEAna.exe --teste pasta`, com uma pasta que já exista. Ele simula horas de uso sem abrir janela e grava `resultado.txt` e uma imagem de cada cena nessa pasta.

Um terceiro argumento roda só uma parte: `1`, `1.5` ou `2` (tamanho), `2x800` (tamanho e largura da tela), `casos` (situações difíceis), `monitores` (vários monitores), `bagunca1` (uso caótico; o número é a semente) ou `fotos`.
