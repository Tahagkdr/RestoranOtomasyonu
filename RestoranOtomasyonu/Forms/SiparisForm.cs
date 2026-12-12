using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using RestoranOtomasyonu.Models;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

public class SiparisForm : XtraForm
{
    private readonly SiparisServisi _servis = new();
    private readonly BindingList<Masa> _masalar = new();
    private readonly BindingList<KalemSatiri> _kalemler = new();

    private readonly GridControl _gridMasalar = new() { Dock = DockStyle.Left, Width = 320 };
    private readonly GridControl _gridKalemler = new() { Dock = DockStyle.Fill };
    private readonly LookUpEdit _cmbUrun = new() { Width = 240 };
    private readonly SpinEdit _spnAdet = new() { Width = 70 };
    private readonly SimpleButton _btnEkle = new() { Text = "Ekle", Width = 90 };
    private readonly SimpleButton _btnUrunler = new() { Text = "Ürün Yönetimi", Width = 130 };
    private readonly SimpleButton _btnRezervasyon = new() { Text = "Rezervasyonlar", Width = 130 };
    private readonly SimpleButton _btnKapat = new() { Text = "Hesabı Kapat", Width = 150, Dock = DockStyle.Right };
    private readonly LabelControl _lblToplam = new() { Text = "Toplam: 0,00 ₺" };

    public SiparisForm()
    {
        Text = "Masalar ve Sipariş";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1100, 650);

        var ust = new PanelControl { Dock = DockStyle.Top, Height = 56, BorderStyle = BorderStyles.NoBorder };
        _cmbUrun.Location = new Point(12, 15);
        _spnAdet.Location = new Point(264, 15);
        _btnEkle.Location = new Point(344, 13);
        _btnUrunler.Location = new Point(450, 13);
        _btnRezervasyon.Location = new Point(590, 13);

        ust.Controls.AddRange(new Control[] { _cmbUrun, _spnAdet, _btnEkle, _btnUrunler, _btnRezervasyon });

        var alt = new PanelControl { Dock = DockStyle.Bottom, Height = 56, BorderStyle = BorderStyles.NoBorder };
        _lblToplam.Location = new Point(12, 16);
        _lblToplam.Appearance.Font = new Font("Segoe UI", 14, FontStyle.Bold);
        _lblToplam.Appearance.Options.UseFont = true;
        alt.Controls.Add(_lblToplam);
        alt.Controls.Add(_btnKapat);

        // Önce Fill, en son Top eklenmeli (yerleşim sırası)
        Controls.Add(_gridKalemler);
        Controls.Add(_gridMasalar);
        Controls.Add(alt);
        Controls.Add(ust);

        Load += (s, e) => Baslat();
        _btnEkle.Click += BtnEkle_Click;
        _btnKapat.Click += BtnKapat_Click;
        _btnUrunler.Click += (s, e) =>
        {
            using var f = new UrunForm();
            f.ShowDialog(this);
            _cmbUrun.Properties.DataSource = _servis.Urunler();
        };
        _btnRezervasyon.Click += (s, e) =>
        {
            using var f = new RezervasyonForm();
            f.ShowDialog(this);
        };

    }

    private void Baslat()
    {
        foreach (var m in _servis.Masalar()) _masalar.Add(m);

        _gridMasalar.DataSource = _masalar;
        var mv = (GridView)_gridMasalar.MainView;
        mv.OptionsBehavior.Editable = false;
        mv.OptionsView.ShowGroupPanel = false;
        mv.Columns["Id"].Visible = false;
        mv.Columns["Ad"].Caption = "Masa";
        mv.Columns["Kapasite"].Caption = "Kişi";
        mv.Columns["Durum"].Caption = "Durum";
        mv.FocusedRowChanged += (s, e) => KalemleriYukle();
        mv.RowStyle += (s, e) =>
        {
            if (e.RowHandle < 0 || mv.GetRow(e.RowHandle) is not Masa m) return;
            if (m.Durum == MasaDurumu.Dolu) e.Appearance.BackColor = Color.FromArgb(251, 226, 222);
            else if (m.Durum == MasaDurumu.Rezerve) e.Appearance.BackColor = Color.FromArgb(251, 240, 217);
        };

        _gridKalemler.DataSource = _kalemler;
        var kv = (GridView)_gridKalemler.MainView;
        kv.OptionsBehavior.Editable = false;
        kv.OptionsView.ShowGroupPanel = false;
        kv.Columns["Urun"].Caption = "Ürün";
        kv.Columns["Adet"].Caption = "Adet";
        foreach (var ad in new[] { "BirimFiyat", "Tutar" })
        {
            kv.Columns[ad].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            kv.Columns[ad].DisplayFormat.FormatString = "C2";
        }
        kv.Columns["BirimFiyat"].Caption = "Birim Fiyat";

        _cmbUrun.Properties.DataSource = _servis.Urunler();
        _cmbUrun.Properties.DisplayMember = "Ad";
        _cmbUrun.Properties.ValueMember = "Id";
        _cmbUrun.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Ürün"));
        _cmbUrun.Properties.ShowHeader = false;
        _cmbUrun.Properties.NullText = "Ürün seçin...";

        _spnAdet.Properties.MinValue = 1;
        _spnAdet.Properties.MaxValue = 50;
        _spnAdet.Properties.IsFloatValue = false;
        _spnAdet.Value = 1;

        KalemleriYukle();
    }

    private Masa? SeciliMasa()
        => ((GridView)_gridMasalar.MainView).GetFocusedRow() as Masa;

    private void KalemleriYukle()
    {
        _kalemler.Clear();
        var masa = SeciliMasa();
        if (masa == null) { _lblToplam.Text = "Toplam: 0,00 ₺"; return; }

        foreach (var k in _servis.Kalemler(masa.Id)) _kalemler.Add(k);
        _lblToplam.Text = $"Toplam: {_kalemler.Sum(k => k.Tutar):C2}";
    }

    private void MasalariTazele()
    {
        foreach (var m in _servis.Masalar())
            _masalar.First(x => x.Id == m.Id).Durum = m.Durum;
        _gridMasalar.RefreshDataSource();
    }

    private void BtnEkle_Click(object? sender, EventArgs e)
    {
        var masa = SeciliMasa();
        if (masa == null)
        {
            XtraMessageBox.Show("Önce bir masa seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (_cmbUrun.EditValue is not int urunId)
        {
            XtraMessageBox.Show("Bir ürün seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _servis.KalemEkle(masa.Id, urunId, (int)_spnAdet.Value);
            MasalariTazele();
            KalemleriYukle();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnKapat_Click(object? sender, EventArgs e)
    {
        var masa = SeciliMasa();
        if (masa == null) return;

        if (XtraMessageBox.Show($"{masa.Ad} hesabı kapatılsın mı?", "Onay",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        try
        {
            var toplam = _servis.HesapKapat(masa.Id);
            XtraMessageBox.Show($"Hesap kapatıldı. Tahsil edilen: {toplam:C2}", "Bilgi");
            MasalariTazele();
            KalemleriYukle();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}