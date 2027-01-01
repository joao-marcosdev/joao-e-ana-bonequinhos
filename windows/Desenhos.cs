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
            bool solto = nome == "coracao" || nome == "ha";          // os que mudam de tamanho o tempo todo não valem a pena guardar
            var imagem = Pronto(nome, i, q, dir, solto ? 1 : escala);
            if (opacidade >= 1 && !solto) { g.DrawImageUnscaled(imagem, destino.Location); return; }
            if (opacidade >= 1) { g.DrawImage(imagem, destino, 0, 0, imagem.Width, imagem.Height, GraphicsUnit.Pixel); return; }
            using (var a = new ImageAttributes())
            {
                a.SetColorMatrix(new ColorMatrix { Matrix33 = (float)opacidade });
                g.DrawImage(imagem, destino, 0, 0, imagem.Width, imagem.Height, GraphicsUnit.Pixel, a);
            }
        }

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
            return prontos[chave] = b;
        }
        /// <summary>Ao trocar de tamanho, joga fora os desenhos do tamanho antigo.</summary>
        public static void Esquecer() { foreach (var b in prontos.Values) b.Dispose(); prontos.Clear(); }

        // ---------- nicks no estilo Minecraft: letras de 5 x 7 quadradinhos (o til fica nas linhas de cima) ----------
        static readonly Dictionary<char, string[]> letras = new Dictionary<char, string[]>
        {
            ['J'] = new[] { "", "", "....X", "....X", "....X", "....X", "....X", "X...X", ".XXX." },
            ['A'] = new[] { "", "", ".XXX.", "X...X", "XXXXX", "X...X", "X...X", "X...X", "X...X" },
            ['o'] = new[] { "", "", "", "", ".XXX.", "X...X", "X...X", "X...X", ".XXX." },
            ['n'] = new[] { "", "", "", "", "XXXX.", "X...X", "X...X", "X...X", "X...X" },
            ['a'] = new[] { "", "", "", "", ".XXX.", "....X", ".XXXX", "X...X", ".XXXX" },
            ['ã'] = new[] { "", ".XX.X", "X..X.", "", ".XXX.", "....X", ".XXXX", "X...X", ".XXXX" },
        };
        public static int PixelDoNick(double escala) { return Math.Max(1, (int)Math.Round(1.6 * escala)); }
        public static int LarguraDoNick(string nome, double escala) { return (nome.Length * 6 + 3) * PixelDoNick(escala); }

        /// <summary>Plaquinha com o nome. x = centro, y = base da placa.</summary>
        public static void Nick(Graphics g, string nome, double x, double y, double escala)
        {
            int z = PixelDoNick(escala), larg = LarguraDoNick(nome, escala); string chave = "nick|" + nome + "|" + z; Bitmap placa;
            if (!prontos.TryGetValue(chave, out placa))
            {
                placa = prontos[chave] = new Bitmap(larg, 12 * z, PixelFormat.Format32bppPArgb);
                using (var p = Graphics.FromImage(placa))
                {
                    p.Clear(Color.FromArgb(140, 0, 0, 0));
                    for (int i = 0; i < nome.Length; i++)
                    {
                        var letra = letras[nome[i]];
                        for (int l = 0; l < letra.Length; l++)
                            for (int c = 0; c < letra[l].Length; c++)
                                if (letra[l][c] == 'X') p.FillRectangle(Brushes.White, (2 + i * 6 + c) * z, (1 + l) * z, z, z);
                    }
                }
            }
            g.DrawImageUnscaled(placa, (int)Math.Round(x - larg / 2.0), (int)Math.Round(y) - 12 * z);
        }
    }
}
