using System.IO;
using System.Drawing.Drawing2D;

namespace RestoranOtomasyonu.Forms;

public class BannerPanel : Panel
{
    private Image? _resim;

    public string Baslik { get; set; } = "";
    public string AltBaslik { get; set; } = "";

    public BannerPanel(string resimAdi)
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        Dock = DockStyle.Top;
        Height = 150;

        try
        {
            var yol = Path.Combine(AppContext.BaseDirectory, "Assets", resimAdi);
            if (File.Exists(yol))
            {
                using var kaynak = Image.FromFile(yol);
                _resim = new Bitmap(kaynak);
            }
        }
        catch
        {
            _resim = null;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width == 0 || Height == 0) return;
        var g = e.Graphics;

        if (_resim != null)
        {
            float oran = Math.Max((float)Width / _resim.Width, (float)Height / _resim.Height);
            float w = _resim.Width * oran;
            float h = _resim.Height * oran;
            g.DrawImage(_resim, (Width - w) / 2, (Height - h) / 2, w, h);
        }
        else
        {
            using var gecis = new LinearGradientBrush(ClientRectangle,
                Color.FromArgb(184, 67, 26), Color.FromArgb(35, 28, 24), 0f);
            g.FillRectangle(gecis, ClientRectangle);
        }

        using var karart = new SolidBrush(Color.FromArgb(120, 20, 12, 8));
        g.FillRectangle(karart, ClientRectangle);

        using var f1 = new Font("Segoe UI", 26, FontStyle.Bold);
        using var f2 = new Font("Segoe UI", 12);
        g.DrawString(Baslik, f1, Brushes.White, 28, Height / 2f - 38);
        g.DrawString(AltBaslik, f2, Brushes.WhiteSmoke, 31, Height / 2f + 12);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _resim?.Dispose();
        base.Dispose(disposing);
    }
}