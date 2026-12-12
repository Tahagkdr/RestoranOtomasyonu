using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using RestoranOtomasyonu.Models;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

public class RezervasyonForm : XtraForm
{
    private readonly IRezervasyonServisi _servis = new RezervasyonServisi();
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _btnKaydet = new() { Text = "Kaydet", Width = 100, Location = new Point(12, 12) };
    private readonly SimpleButton _btnSil = new() { Text = "Sil", Width = 100, Location = new Point(122, 12) };
    private readonly SimpleButton _btnExcel = new() { Text = "Excel'e Aktar", Width = 130, Location = new Point(232, 12) };

    private BindingList<Rezervasyon> _liste = new();
    private List<Masa> _masalar = new();

    public RezervasyonForm()
    {
        Text = "Rezervasyonlar";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1000, 600);

        var ust = new PanelControl { Dock = DockStyle.Top, Height = 52, BorderStyle = BorderStyles.NoBorder };
        ust.Controls.Add(_btnKaydet);
        ust.Controls.Add(_btnSil);
        ust.Controls.Add(_btnExcel);
        Controls.Add(_grid);
        Controls.Add(ust);

        Load += (s, e) => Baslat();
        FormClosed += (s, e) => _servis.Dispose();
        _btnKaydet.Click += BtnKaydet_Click;
        _btnSil.Click += BtnSil_Click;
        _btnExcel.Click += BtnExcel_Click;
    }

    private void Baslat()
    {
        _masalar = _servis.Masalar();
        _liste = _servis.Listele();
        _grid.DataSource = _liste;

        var view = (GridView)_grid.MainView;
        view.OptionsView.NewItemRowPosition = NewItemRowPosition.Top;
        view.OptionsView.ShowGroupPanel = false;

        view.Columns["Id"].Visible = false;
        view.Columns["Masa"].Visible = false;
        view.Columns["MusteriAdi"].Caption = "Müşteri";
        view.Columns["Telefon"].Caption = "Telefon";
        view.Columns["Tarih"].Caption = "Tarih / Saat";
        view.Columns["KisiSayisi"].Caption = "Kişi";
        view.Columns["MasaId"].Caption = "Masa";
        view.Columns["Tarih"].SortOrder = DevExpress.Data.ColumnSortOrder.Ascending;

        var tarihSecici = new RepositoryItemDateEdit { CalendarTimeEditing = DefaultBoolean.True };
        tarihSecici.DisplayFormat.FormatType = FormatType.DateTime;
        tarihSecici.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
        tarihSecici.EditFormat.FormatType = FormatType.DateTime;
        tarihSecici.EditFormat.FormatString = "dd.MM.yyyy HH:mm";
        tarihSecici.Mask.EditMask = "dd.MM.yyyy HH:mm";
        tarihSecici.Mask.UseMaskAsDisplayFormat = true;
        _grid.RepositoryItems.Add(tarihSecici);
        view.Columns["Tarih"].ColumnEdit = tarihSecici;

        var masaSecici = new RepositoryItemLookUpEdit
        {
            DataSource = _masalar,
            DisplayMember = "Ad",
            ValueMember = "Id",
            NullText = "",
            ShowHeader = false
        };
        masaSecici.Columns.Add(new LookUpColumnInfo("Ad", "Masa"));
        _grid.RepositoryItems.Add(masaSecici);
        view.Columns["MasaId"].ColumnEdit = masaSecici;

        view.InitNewRow += (s, e) =>
        {
            if (view.GetRow(e.RowHandle) is not Rezervasyon r) return;
            var t = DateTime.Today.AddHours(20);
            if (t < DateTime.Now) t = t.AddDays(1);
            r.Tarih = t;
            r.KisiSayisi = 2;
        };
        view.ValidateRow += View_ValidateRow;
        view.InvalidRowException += (s, e) => e.ExceptionMode = ExceptionMode.NoAction;
    }

    private static void Hata(ValidateRowEventArgs e, GridView view, string kolon, string mesaj)
    {
        e.Valid = false;
        view.SetColumnError(view.Columns[kolon], mesaj);
    }

    private void View_ValidateRow(object sender, ValidateRowEventArgs e)
    {
        var view = (GridView)sender;
        if (e.Row is not Rezervasyon r) return;

        if (string.IsNullOrWhiteSpace(r.MusteriAdi))
            Hata(e, view, "MusteriAdi", "Müşteri adı boş olamaz.");

        if (r.KisiSayisi < 1)
            Hata(e, view, "KisiSayisi", "Kişi sayısı en az 1 olmalı.");

        if (view.IsNewItemRow(e.RowHandle) && r.Tarih < DateTime.Now)
            Hata(e, view, "Tarih", "Geçmiş bir tarihe rezervasyon yapılamaz.");

        if (r.MasaId is int masaId)
        {
            var masa = _masalar.FirstOrDefault(m => m.Id == masaId);
            if (masa != null && r.KisiSayisi > masa.Kapasite)
                Hata(e, view, "KisiSayisi", $"{masa.Ad} en fazla {masa.Kapasite} kişilik.");

            bool cakisma = _liste.Any(x => !ReferenceEquals(x, r)
                                           && x.MasaId == masaId
                                           && Math.Abs((x.Tarih - r.Tarih).TotalHours) < 2);
            if (cakisma)
                Hata(e, view, "MasaId", "Bu masa o saatte başka bir rezervasyona ayrılmış.");
        }
    }

    private void BtnKaydet_Click(object? sender, EventArgs e)
    {
        var view = (GridView)_grid.MainView;
        if (!view.PostEditor() || !view.UpdateCurrentRow()) return;

        try
        {
            _servis.Kaydet();
            XtraMessageBox.Show("Kaydedildi.", "Bilgi");
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnSil_Click(object? sender, EventArgs e)
    {
        var view = (GridView)_grid.MainView;
        if (view.GetFocusedRow() is not Rezervasyon r) return;

        if (XtraMessageBox.Show($"'{r.MusteriAdi}' rezervasyonu silinsin mi?", "Onay",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        try
        {
            _servis.Sil(r);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnExcel_Click(object? sender, EventArgs e)
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "Excel Dosyası|*.xlsx",
            FileName = "rezervasyonlar.xlsx"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        try
        {
            _grid.ExportToXlsx(dlg.FileName);
            XtraMessageBox.Show("Dışa aktarıldı.", "Bilgi");
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show("Dışa aktarılamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}