using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JoaoEAna
{
    /// <summary>
    /// Janela sem borda, transparente pixel a pixel: só o desenho aparece e só ele recebe cliques.
    /// O Windows chama isso de "layered window"; o conteúdo é enviado inteiro a cada quadro.
    /// </summary>
    class Janela : Form
    {
        IntPtr tela, memoria, bitmap, antigo;
        Bitmap imagem; Graphics g; Size tam;

        public Janela(string titulo)
        {
            Text = titulo; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            Location = new Point(-4000, -4000); Size = new Size(10, 10); Cursor = Cursors.Hand;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var p = base.CreateParams;
                p.ExStyle |= Win.WS_EX_LAYERED | Win.WS_EX_TOOLWINDOW | Win.WS_EX_NOACTIVATE;
                return p;
            }
        }

        void Preparar(Size novo)
        {
            if (novo == tam && g != null) return;
            Liberar();
            tam = novo;
            tela = Win.GetDC(IntPtr.Zero); memoria = Win.CreateCompatibleDC(tela);
            var info = new Win.BITMAPINFO { biSize = 40, biWidth = tam.Width, biHeight = -tam.Height, biPlanes = 1, biBitCount = 32 };
            IntPtr bits;
            bitmap = Win.CreateDIBSection(memoria, ref info, 0, out bits, IntPtr.Zero, 0);
            antigo = Win.SelectObject(memoria, bitmap);
            imagem = new Bitmap(tam.Width, tam.Height, tam.Width * 4, PixelFormat.Format32bppPArgb, bits);   // desenha direto na memória da janela
            g = Graphics.FromImage(imagem); Desenhos.Nitido(g);
        }

        /// <summary>Redesenha a janela inteira e a coloca em "onde".</summary>
        public void Mostrar(Point onde, Size tamanho, string retrato, Action<Graphics> desenhar)
        {
            bool igual = g != null && !sumiu && retrato != null && retrato == ultimo && tamanho == tam;
            if (igual && onde == lugar) return;                        // nada mudou: não gasta nada
            lugar = onde; ultimo = retrato;
            if (igual) { Win.SetWindowPos(Handle, IntPtr.Zero, onde.X, onde.Y, 0, 0, 0x0001 | 0x0004 | 0x0010); return; }      // só andou: move sem redesenhar
            Preparar(tamanho);
            g.Clear(Color.Transparent);
            desenhar(g); g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            sumiu = apagada = false; Enviar(onde, 255);
        }
        bool sumiu = true, apagada; string ultimo; Point lugar;
        public void Sumir() { if (g == null || sumiu) return; sumiu = true; Enviar(new Point(-4000, -4000), 0); }
        /// <summary>Some sem sair do lugar: fica toda transparente. Mandar a janela para longe pode demorar, e a bolinha some no meio da brincadeira.</summary>
        public void Apagar() { if (g == null || sumiu || apagada) return; apagada = true; ultimo = null; g.Clear(Color.Transparent); g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync); Enviar(lugar, 255); }
        void Enviar(Point onde, byte opacidade)
        {
            var origem = Point.Empty; var t = tam;
            var mistura = new Win.BLENDFUNCTION { SourceConstantAlpha = opacidade, AlphaFormat = 1 };
            Win.UpdateLayeredWindow(Handle, tela, ref onde, ref t, memoria, ref origem, 0, ref mistura, 2);
        }
        void Liberar()
        {
            if (g == null) return;
            g.Dispose(); imagem.Dispose(); g = null;
            Win.SelectObject(memoria, antigo); Win.DeleteObject(bitmap); Win.DeleteDC(memoria); Win.ReleaseDC(IntPtr.Zero, tela);
        }
        protected override void Dispose(bool tudo) { Liberar(); base.Dispose(tudo); }
    }

    /// <summary>Funções do próprio Windows que o .NET não oferece prontas.</summary>
    static class Win
    {
        public const int WS_EX_LAYERED = 0x80000, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x8000000;
        static readonly IntPtr NaFrente = new IntPtr(-1), Embaixo = new IntPtr(1);

        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] public struct BITMAPINFO
        {
            public int biSize, biWidth, biHeight; public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant, cores;
        }
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Esq, Topo, Dir, Base; }

        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO i, uint uso, out IntPtr bits, IntPtr secao, uint pos);
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcTela, ref Point onde, ref Size tam, IntPtr dc, ref Point origem, int cor, ref BLENDFUNCTION mistura, int modo);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr depoisDe, int x, int y, int l, int a, uint modo);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int tecla);
        /// <summary>O botão principal do mouse está apertado agora, seja qual for a janela que recebeu o clique?</summary>
        public static bool MouseApertado() { return GetAsyncKeyState(SystemInformation.MouseButtonsSwapped ? 2 : 1) < 0; }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int max);

        /// <summary>Sempre na frente, ou atrás de todas as janelas (só na área de trabalho).</summary>
        public static void Camada(IntPtr h, bool naFrente) { SetWindowPos(h, naFrente ? NaFrente : Embaixo, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }

        /// <summary>Coloca a janela logo atrás de outra (quando um passa por trás do outro).</summary>
        public static void FicarAtras(IntPtr h, IntPtr deQuem) { SetWindowPos(h, deQuem, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        public static IntPtr JanelaAtiva() { return GetForegroundWindow(); }
        /// <summary>Essa janela é um jogo ou vídeo em tela cheia nesse monitor?</summary>
        public static bool TelaCheia(IntPtr h, Rectangle monitor)
        {
            RECT r;
            if (h == IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h) || IsZoomed(h) || !GetWindowRect(h, out r)) return false;
            if (r.Esq > monitor.Left || r.Topo > monitor.Top || r.Dir < monitor.Right || r.Base < monitor.Bottom) return false;
            var s = new System.Text.StringBuilder(64); GetClassName(h, s, 64); var c = s.ToString();
            // a própria área de trabalho, o menu Iniciar e a visão de tarefas (Windows 10 e 11) também ocupam a tela toda
            return c != "Progman" && c != "WorkerW" && c != "Shell_TrayWnd" && !c.StartsWith("XamlExplorerHost") && c != "ForegroundStaging" && c != "Windows.UI.Core.CoreWindow" && c != "MultitaskingViewFrame";
        }
    }
}
