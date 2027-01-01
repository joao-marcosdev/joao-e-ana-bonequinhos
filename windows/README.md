# João e Ana na área de trabalho

Bonequinhos de pixel art que andam em cima da barra de tarefas do Windows 10 e 11.
C# com Windows Forms, no .NET Framework 4.6, que já vem no Windows.

## Arquivos

| Arquivo | O que faz |
|---|---|
| `Programa.cs` | Começo do programa, relógio, mouse, menu e configurações |
| `Historia.cs` | O "diretor": decide as cenas e calcula as posições |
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

1. Em `Historia.cs`, escreva um método `IEnumerator MinhaCena()`.
2. Use `Juntar("nome-do-desenho", Lado)`, `Quadros(...)`, `Pausa(...)` e termine com `Soltar()`.
3. Coloque o nome dela no dicionário `cenas` e na lista `ordem`.
