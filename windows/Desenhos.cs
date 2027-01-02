using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace JoaoEAna
{
    /// <summary>Um quadro de animação: onde ele está na folha e como se posiciona em relação aos pés do boneco.</summary>
    struct Quadro { public int X, Y, L, A, Dx, Dy; }

    /// <summary>Carrega a folha de desenhos (bonecos.png) e sabe desenhar qualquer quadro, normal ou espelhado.</summary>
    static class Desenhos
    {
        static readonly Dictionary<string, Quadro[]> quadros = new Dictionary<string, Quadro[]>();
        static Bitmap folha, espelho;

        public static Stream Recurso(string nome) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(nome); }

        public static void Carregar()
        {
            using (var s = Recurso("bonecos.png")) using (var b = new Bitmap(s))
            {
                folha = b.Clone(new Rectangle(0, 0, b.Width, b.Height), PixelFormat.Format32bppPArgb);
                espelho = (Bitmap)folha.Clone();
                espelho.RotateFlip(RotateFlipType.RotateNoneFlipX);
            }
            // cada linha: nome|x,y,largura,altura,dx,dy;x,y,...
            using (var r = new StreamReader(Recurso("quadros.txt")))
                for (string linha; (linha = r.ReadLine()) != null;)
                {
                    var partes = linha.Split('|');
                    quadros[partes[0]] = Array.ConvertAll(partes[1].Split(';'), q =>
                    {
                        var n = Array.ConvertAll(q.Split(','), int.Parse);
                        return new Quadro { X = n[0], Y = n[1], L = n[2], A = n[3], Dx = n[4], Dy = n[5] };
                    });
                }
        }

        /// <summary>Prepara o desenho para manter os pixels quadradinhos, sem borrar.</summary>
        public static void Nitido(Graphics g)
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.SmoothingMode = SmoothingMode.None;
            g.CompositingQuality = CompositingQuality.HighSpeed;
        }

        /// <param name="x">posição do centro do boneco</param>
        /// <param name="y">posição do chão (os pés)</param>
        /// <param name="dir">1 olha para a direita, -1 para a esquerda</param>
        public static void Desenhar(Graphics g, string nome, int i, double x, double y, int dir, double escala, double opacidade = 1)
        {
            var lista = quadros[nome];
            i %= lista.Length;
            var q = lista[i];
            double esq = dir > 0 ? x + q.Dx * escala : x - (q.Dx + q.L) * escala;
            var destino = new Rectangle((int)Math.Round(esq), (int)Math.Round(y + q.Dy * escala), (int)Math.Round(q.L * escala), (int)Math.Round(q.A * escala));
            if (destino.Width < 1 || destino.Height < 1 || opacidade <= 0) return;
            bool solto = nome == "coracao" || nome == "ha" || nome == "nota" || nome == "notas" || nome == "z" || nome == "brilho" || nome == "gota" || nome == "raivinha" || nome == "bolha";          // os que mudam de tamanho o tempo todo não valem a pena guardar
            if (!solto) { g.DrawImageUnscaled(Pronto(nome, i, q, dir, escala), destino.Location); return; }
            // notas, corações...: guarda cada tamanho e cada transparência (em 6 níveis) já prontos
            int nivel = Math.Max(1, (int)Math.Ceiling(Math.Min(1, opacidade) * 6)); string chave = nome + "|" + destino.Width + "|" + nivel; Bitmap pronto;
            if (!soltos.TryGetValue(chave, out pronto))
            {
                if (soltos.Count > 300) { foreach (var b in soltos.Values) b.Dispose(); soltos.Clear(); }
                var imagem = Pronto(nome, i, q, dir, 1); soltos[chave] = pronto = new Bitmap(destino.Width, destino.Height, PixelFormat.Format32bppPArgb);
                using (var p = Graphics.FromImage(pronto)) using (var a = new ImageAttributes())
                {
                    Nitido(p); a.SetColorMatrix(new ColorMatrix { Matrix33 = nivel / 6f });
                    p.DrawImage(imagem, new Rectangle(0, 0, destino.Width, destino.Height), 0, 0, imagem.Width, imagem.Height, GraphicsUnit.Pixel, a);
                }
            }
            g.DrawImageUnscaled(pronto, destino.Location);
        }
        static readonly Dictionary<string, Bitmap> soltos = new Dictionary<string, Bitmap>();

        // Cada quadro é recortado, espelhado e ampliado uma vez só; depois é só copiar. Poupa bastante processador.
        static readonly Dictionary<string, Bitmap> prontos = new Dictionary<string, Bitmap>();
        static Bitmap Pronto(string nome, int i, Quadro q, int dir, double escala)
        {
            string chave = nome + "|" + i + "|" + dir + "|" + escala.ToString(System.Globalization.CultureInfo.InvariantCulture); Bitmap b;
            if (prontos.TryGetValue(chave, out b)) return b;
            b = new Bitmap(Math.Max(1, (int)Math.Round(q.L * escala)), Math.Max(1, (int)Math.Round(q.A * escala)), PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b))
            {
                Nitido(g);
                g.DrawImage(dir > 0 ? folha : espelho, new Rectangle(0, 0, b.Width, b.Height), dir > 0 ? q.X : folha.Width - q.X - q.L, q.Y, q.L, q.A, GraphicsUnit.Pixel);
            }
            if (prontos.Count > 140) Esquecer();              // não deixa a memória crescer sem fim
            return prontos[chave] = b;
        }
        /// <summary>Ao trocar de tamanho, joga fora os desenhos do tamanho antigo.</summary>
        public static void Esquecer() { foreach (var b in prontos.Values) b.Dispose(); prontos.Clear(); }

        /// <summary>Altura do desenho mais alto dessa animação: o nome e o balão ficam logo acima.</summary>
        public static int Altura(string nome) { int m = 0; foreach (var q in quadros[nome]) m = Math.Max(m, -q.Dy); return m; }
        public static bool Existe(string nome) { return quadros.ContainsKey(nome); }
        public static int Quantos(string nome) { return quadros[nome].Length; }

        // ---------- letras em quadradinhos ----------
        // "linha inicial:linhas do desenho". São 11 linhas: 0 a 2 para acentos, 4 a 8 para as minúsculas, 9 e 10 para a perna do "p" e do "g".
        static readonly Dictionary<char, string> letras = new Dictionary<char, string>
        {
            ['A'] = "2:.XXX./X...X/XXXXX/X...X/X...X/X...X/X...X", ['a'] = "4:.XXX./....X/.XXXX/X...X/.XXXX", ['b'] = "2:X..../X..../XXXX./X...X/X...X/X...X/XXXX.", ['c'] = "4:.XXX./X...X/X..../X...X/.XXX.",
            ['d'] = "2:....X/....X/.XXXX/X...X/X...X/X...X/.XXXX", ['e'] = "4:.XXX./X...X/XXXXX/X..../.XXXX", ['f'] = "2:..XX/.X../XXXX/.X../.X../.X../.X..",
            ['T'] = "2:XXXXX/..X../..X../..X../..X../..X../..X..", ['G'] = "2:.XXX./X...X/X..../X.XXX/X...X/X...X/.XXX.", ['g'] = "4:.XXXX/X...X/X...X/.XXXX/....X/....X/.XXX.", ['h'] = "2:X..../X..../XXXX./X...X/X...X/X...X/X...X", ['i'] = "2:X/./X/X/X/X/X",
            ['j'] = "2:...X/..../...X/...X/...X/...X/...X/X..X/.XX.", ['l'] = "2:X./X./X./X./X./X./.X", ['m'] = "4:XX.X./X.X.X/X.X.X/X...X/X...X",
            ['n'] = "4:XXXX./X...X/X...X/X...X/X...X", ['o'] = "4:.XXX./X...X/X...X/X...X/.XXX.", ['p'] = "4:XXXX./X...X/X...X/X...X/XXXX./X..../X....",
            ['q'] = "4:.XXXX/X...X/X...X/X...X/.XXXX/....X/....X", ['r'] = "4:X.XX/XX../X.../X.../X...", ['s'] = "4:.XXXX/X..../.XXX./....X/XXXX.",
            ['t'] = "2:.X./.X./XXX/.X./.X./.X./..X", ['u'] = "4:X...X/X...X/X...X/X...X/.XXXX", ['v'] = "4:X...X/X...X/X...X/.X.X./..X..", ['x'] = "4:X...X/.X.X./..X../.X.X./X...X",
            ['z'] = "4:XXXXX/...X./..X../.X.../XXXXX", ['á'] = "1:...X./..X../...../.XXX./....X/.XXXX/X...X/.XXXX", ['ã'] = "1:.XX.X/X..X./...../.XXX./....X/.XXXX/X...X/.XXXX",
            ['é'] = "1:...X./..X../...../.XXX./X...X/XXXXX/X..../.XXXX", ['ê'] = "1:..X../.X.X./...../.XXX./X...X/XXXXX/X..../.XXXX", ['í'] = "1:.X/X./../X./X./X./X./X.", ['ó'] = "1:...X./..X../...../.XXX./X...X/X...X/X...X/.XXX.", ['ú'] = "1:...X./..X../...../X...X/X...X/X...X/X...X/.XXXX", ['ç'] = "4:.XXX./X...X/X..../X...X/.XXX./..X../.X...", ['J'] = "2:....X/....X/....X/....X/....X/X...X/.XXX.",
            ['!'] = "2:X/X/X/X/X/./X", ['?'] = "2:.XXX./X...X/....X/..XX./..X../...../..X..", [','] = "7:.X/.X/X.", ['.'] = "8:X", ['\u2665'] = "3:.XX.XX./XXXXXXX/XXXXXXX/.XXXXX./..XXX../...X...",
        };
        const int Linhas = 11;
        static int Largura(string texto) { int l = -1; foreach (char c in texto) l += c == ' ' ? 4 : letras[c].Split(':')[1].Split('/')[0].Length + 1; return Math.Max(0, l); }
        public static bool TemLetras(string texto) { foreach (char c in texto) if (c != ' ' && c != '\n' && !letras.ContainsKey(c)) return false; return true; }
        static void Escrever(Graphics g, string texto, int x, int y, int z, Brush cor)
        {
            foreach (char c in texto)
            {
                if (c == ' ') { x += 4 * z; continue; }
                var p = letras[c].Split(':'); int linha = int.Parse(p[0]); var pinta = c == '\u2665' ? Brushes.Crimson : cor; var desenho = p[1].Split('/');
                for (int l = 0; l < desenho.Length; l++)
                    for (int k = 0; k < desenho[l].Length; k++)
                        if (desenho[l][k] == 'X') g.FillRectangle(pinta, x + k * z, y + (linha + l) * z, z, z);
                x += (desenho[0].Length + 1) * z;
            }
        }
        static int Pixel(double escala) { return Math.Max(1, (int)Math.Round(1.6 * escala)); }

        public static int LarguraDoNick(string nome, double escala) { return (Largura(nome) + 4) * Pixel(escala); }
        /// <summary>Plaquinha com o nome, no estilo Minecraft. x = centro, y = base da placa.</summary>
        public static void Nick(Graphics g, string nome, double x, double y, double escala)
        {
            int z = Pixel(escala), larg = (Largura(nome) + 4) * z; string chave = "nick|" + nome + "|" + z; Bitmap placa;
            if (!prontos.TryGetValue(chave, out placa))
            {
                placa = prontos[chave] = new Bitmap(larg, 12 * z, PixelFormat.Format32bppPArgb);
                using (var p = Graphics.FromImage(placa)) { p.Clear(Color.FromArgb(140, 0, 0, 0)); Escrever(p, nome, 2 * z, z, z, Brushes.White); }
            }
            g.DrawImageUnscaled(placa, (int)Math.Round(x - larg / 2.0), (int)Math.Round(y) - 12 * z);
        }

        /// <summary>Balão de fala. x = boca do balão, y = ponta de baixo; min e max são os limites da tela, para o balão não sair dela.</summary>
        public static void Balao(Graphics g, string texto, double x, double y, double escala, double min, double max)
        {
            int z = Pixel(escala); string chave = "balao|" + texto + "|" + z; Bitmap b; var linhas = texto.Split('\n');
            if (!prontos.TryGetValue(chave, out b))
            {
                int l = 0; foreach (var s in linhas) l = Math.Max(l, Largura(s));
                int w = l + 14, h = linhas.Length * Linhas + 8;
                b = prontos[chave] = new Bitmap(w * z, h * z, PixelFormat.Format32bppPArgb);
                using (var p = Graphics.FromImage(b)) using (var preto = new SolidBrush(Color.FromArgb(20, 18, 22)))
                {
                    Action<Brush, int> caixa = (cor, e) =>          // cantos cortados, para parecer pixel art
                    {
                        p.FillRectangle(cor, (2 + e) * z, e * z, (w - 4 - 2 * e) * z, (h - 2 * e) * z); p.FillRectangle(cor, e * z, (2 + e) * z, (w - 2 * e) * z, (h - 4 - 2 * e) * z);
                        p.FillRectangle(cor, (1 + e) * z, (1 + e) * z, (w - 2 - 2 * e) * z, (h - 2 - 2 * e) * z);
                    };
                    caixa(preto, 0); caixa(Brushes.White, 1);
                    for (int i = 0; i < linhas.Length; i++) Escrever(p, linhas[i], (w - Largura(linhas[i])) / 2 * z, (3 + i * Linhas) * z, z, preto);
                }
            }
            double centro = b.Width >= max - min ? (min + max) / 2 : Math.Max(min + b.Width / 2.0, Math.Min(max - b.Width / 2.0, x));
            int topo = (int)Math.Round(y) - 5 * z - b.Height, bx = (int)Math.Round(Math.Max(centro - b.Width / 2.0 + 7 * z, Math.Min(centro + b.Width / 2.0 - 7 * z, x)));
            g.DrawImageUnscaled(b, (int)Math.Round(centro - b.Width / 2.0), topo);
            using (var preto = new SolidBrush(Color.FromArgb(20, 18, 22)))
                for (int i = 0; i < 5; i++) { g.FillRectangle(preto, bx - (5 - i) * z, topo + b.Height + (i - 1) * z, (2 * (5 - i) + 1) * z, z); if (i < 4) g.FillRectangle(Brushes.White, bx - (4 - i) * z, topo + b.Height + (i - 1) * z, (2 * (4 - i) + 1) * z, z); }
            // ponta do balão
            using (var preto = new SolidBrush(Color.FromArgb(20, 18, 22))) g.FillRectangle(preto, bx, topo + b.Height + 4 * z, z, z);
        }
    }
}
