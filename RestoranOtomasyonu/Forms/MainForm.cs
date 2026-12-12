using DevExpress.LookAndFeel;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace RestoranOtomasyonu.Forms;

public class MainForm : XtraForm
{
    private readonly AccordionControl _menu = new() { Dock = DockStyle.Left, Width = 240 };
    private readonly PanelControl _icerik = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };
    private Form? _aktif;

    public MainForm()
    {
        Text = "Lezzet Durağı – Restoran Otomasyonu";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1000, 600);

        var sayfalar = new AccordionControlElement(ElementStyle.Group) { Text = "Sayfalar", Expanded = true };
        sayfalar.Elements.Add(Oge("Genel Bakış", "ozet"));
        sayfalar.Elements.Add(Oge("Masalar ve Sipariş", "siparis"));
        sayfalar.Elements.Add(Oge("Ürün Yönetimi", "urun"));
        sayfalar.Elements.Add(Oge("Rezervasyonlar", "rezervasyon"));

        var temalar = new AccordionControlElement(ElementStyle.Group) { Text = "Tema", Expanded = true };
        temalar.Elements.Add(Oge("Açık Tema", "acik"));
        temalar.Elements.Add(Oge("Koyu Tema", "koyu"));

        _menu.Elements.Add(sayfalar);
        _menu.Elements.Add(temalar);
        _menu.ElementClick += Menu_ElementClick;

        // Önce Fill, sonra Left eklenmeli (yerleşim sırası)
        Controls.Add(_icerik);
        Controls.Add(_menu);

        Load += (s, e) =>
        {
            Ac(() => new OzetForm());
        };
    }

    private static AccordionControlElement Oge(string metin, string anahtar)
        => new(ElementStyle.Item) { Text = metin, Tag = anahtar };

    private void Menu_ElementClick(object sender, ElementClickEventArgs e)
    {
        if (e.Element.Tag is not string anahtar) return;

        switch (anahtar)
        {
            case "ozet": Ac(() => new OzetForm()); break;
            case "siparis": Ac(() => new SiparisForm()); break;
            case "urun": Ac(() => new UrunForm()); break;
            case "rezervasyon": Ac(() => new RezervasyonForm()); break;
            case "acik": UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI); break;
            case "koyu": UserLookAndFeel.Default.SetSkinStyle(SkinStyle.Office2019Black); break;
        }
    }

    // Seçilen sayfayı sağ taraftaki alana yerleştirir
    private void Ac(Func<Form> olustur)
    {
        if (_aktif != null)
        {
            _aktif.Close();
            _aktif.Dispose();
        }

        var f = olustur();
        f.TopLevel = false;
        f.FormBorderStyle = FormBorderStyle.None;
        f.Dock = DockStyle.Fill;
        _icerik.Controls.Add(f);
        f.Show();
        _aktif = f;
    }
}