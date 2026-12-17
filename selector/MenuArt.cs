using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace KillNetSelector
{
    // Same typeface, cut corners and palette as the launcher. Keep the font private to this window.
    internal sealed class MenuArt : IDisposable
    {
        private readonly PrivateFontCollection fonts = new PrivateFontCollection();
        private readonly IntPtr memory;
        private readonly FontFamily family;
        private readonly bool french;
        private static readonly Color Red = Color.FromArgb(255, 40, 40);

        internal MenuArt(bool french)
        {
            this.french = french;
            using var stream = typeof(MenuArt).Assembly.GetManifestResourceStream("vcr.ttf");
            using var reader = new System.IO.BinaryReader(stream);
            byte[] bytes = reader.ReadBytes(checked((int)stream.Length));
            memory = Marshal.AllocCoTaskMem(bytes.Length);
            try
            {
                Marshal.Copy(bytes, 0, memory, bytes.Length);
                fonts.AddMemoryFont(memory, bytes.Length);
                family = fonts.Families[0];
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            family?.Dispose();
            fonts.Dispose();
            Marshal.FreeCoTaskMem(memory);
        }

        private void Label(Graphics g, string text, Color color, float size, float width, float y)
        {
            using var brush = new SolidBrush(color);
            using var font = new Font(family, size, FontStyle.Regular, GraphicsUnit.Pixel);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float fit = Math.Min(1f, (width - 22f) / g.MeasureString(text, font).Width);
            var saved = g.Save();
            g.TranslateTransform(width / 2f, y);
            g.ScaleTransform(fit, fit);
            g.DrawString(text, font, brush, 0, 0, format);
            g.Restore(saved);
        }

        internal void Background(IntPtr dc, int w, int h, int width, int height)
        {
            using var g = Graphics.FromHdc(dc);
            g.ScaleTransform((float)w / width, (float)h / height);
            g.Clear(Color.Black);
            using var red = new Pen(Red, 1.5f);
            g.DrawRectangle(red, 1, 1, width - 2, height - 2);
            g.DrawLine(red, 20, 17, 77, 17);
            g.DrawLine(red, width - 77, 17, width - 20, 17);
            Label(g, french ? "/// MULTIJOUEUR ///" : "/// MULTIPLAYER ///", Red, 11, width, 17);
            Label(g, french ? "CHOISIS UN MOD" : "CHOOSE ONE MOD", Color.White, 23, width, 39);
            Label(g, french ? "Ces mods sont incompatibles." : "These mods are mutually exclusive.", Color.White, 10, width, 60);
            Label(g, french ? "Un seul sera actif pour cette partie." : "Only one can run this session.", Color.LightGray, 10, width, 71);
            Label(g, french ? "[ÉCHAP]  JOUER SANS CES MODS" : "[ESC]  PLAY WITHOUT THESE MODS", Color.Silver, 9, width, height - 14);
        }

        internal void Button(IntPtr dc, int w, int h, string name, bool focused, bool pressed)
        {
            using var g = Graphics.FromHdc(dc);
            const int width = 282, height = 29, c = 5;
            g.ScaleTransform((float)w / width, (float)h / height);
            g.Clear(Color.Black);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Point[] edge = { new Point(c, 1), new Point(width-c, 1), new Point(width-1, c),
                new Point(width-1, height-c), new Point(width-c, height-1), new Point(c, height-1),
                new Point(1, height-c), new Point(1, c) };
            using var fill = new SolidBrush(pressed ? Color.White : focused ? Color.FromArgb(172, 8, 8) : Color.Black);
            using var outline = new Pen(focused ? Red : Color.White, 1.5f);
            g.FillPolygon(fill, edge);
            g.DrawPolygon(outline, edge);
            Label(g, focused ? "> " + name + " <" : name, pressed ? Color.Black : Color.White, 16, width, height / 2f);
        }
    }
}
