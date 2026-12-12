using System.Globalization;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

public class OzetForm : XtraForm
{
    private readonly OzetServisi _servis = new();

    private readonly LabelControl _lblCiro = new();
    private readonly LabelControl _lblAcik = new();
    private readonly LabelControl _lblDolu = new();
    private readonly LabelControl _lblRezervasyon = new();

    private readonly ChartControl _grafik = new() { Dock = DockStyle.Fill };
    private readonly GridControl _gridAcik = new() { Dock = DockStyle.Fill };

    public OzetForm()
    {
        Text = "Genel Bakış";

        var kartlar = new TableLayoutPanel { Dock = DockStyle.Top, Height = 110, ColumnCount = 4, RowCount = 1 };
        for (int i = 0; i < 4; i++)
            kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kartlar.Controls.Add(Kart("Bugünkü ciro", _lblCiro), 0, 0);
        kartlar.Controls.Add(Kart("Açık adisyon", _lblAcik), 1, 0);
        kartlar.Controls.Add(Kart("Dolu masa", _lblDolu), 2, 0);
        kartlar.Controls.Add(Kart("Bugünkü rezervasyon", _lblRezervasyon), 3, 0);

        var acikKutu = new GroupControl { Text = "Açık Adisyonlar", Dock = DockStyle.Right, Width = 400 };
        acikKutu.Controls.Add(_gridAcik);

        // Önce Fill, sonra Right, en son Top eklenmeli (yerleşim sırası)
        Controls.Add(_grafik);
        Controls.Add(acikKutu);
        Controls.Add(kartlar);
        Controls.Add(new BannerPanel("banner.jpg")
        {
            Baslik = "Lezzet Durağı",
            AltBaslik = DateTime.Now.ToString("d MMMM yyyy, dddd", new CultureInfo("tr-TR"))
        });

        Load += (s, e) => Yukle();
    }

    private static PanelControl Kart(string baslik, LabelControl deger)
    {
        var panel = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(6) };
        var lblBaslik = new LabelControl { Text = baslik, Location = new Point(14, 12) };
        deger.Text = "-";
        deger.Location = new Point(14, 40);
        deger.Appearance.Font = new Font("Segoe UI", 22, FontStyle.Bold);
        deger.Appearance.Options.UseFont = true;
        panel.Controls.Add(lblBaslik);
        panel.Controls.Add(deger);
        return panel;
    }

    private void Yukle()
    {
        try
        {
            var k = _servis.Kartlar();
            _lblCiro.Text = k.BugunCiro.ToString("C0");
            _lblAcik.Text = k.AcikAdisyon.ToString();
            _lblDolu.Text = $"{k.DoluMasa} / {k.ToplamMasa}";
            _lblRezervasyon.Text = k.BugunRezervasyon.ToString();

            GrafigiCiz(_servis.SonYediGun());

            _gridAcik.DataSource = _servis.AcikAdisyonlar();
            var view = (GridView)_gridAcik.MainView;
            view.OptionsBehavior.Editable = false;
            view.OptionsView.ShowGroupPanel = false;
            view.Columns["Masa"].Caption = "Masa";
            view.Columns["Sure"].Caption = "Süre";
            view.Columns["Tutar"].Caption = "Tutar";
            view.Columns["Tutar"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            view.Columns["Tutar"].DisplayFormat.FormatString = "C2";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show("Özet yüklenemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GrafigiCiz(List<GunlukCiro> veri)
    {
        _grafik.Series.Clear();
        _grafik.Titles.Clear();

        var seri = new Series("Ciro", ViewType.Bar);
        seri.ArgumentScaleType = ScaleType.Qualitative;
        foreach (var g in veri)
            seri.Points.Add(new SeriesPoint(g.Gun, (double)g.Tutar));

        _grafik.Series.Add(seri);
        _grafik.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        _grafik.Titles.Add(new ChartTitle { Text = "Son 7 Gün Ciro (₺)" });
    }
}