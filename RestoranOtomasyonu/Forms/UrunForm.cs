using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid.Views.Grid;
using RestoranOtomasyonu.Models;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

public partial class UrunForm : XtraForm
{
    private readonly IUrunServisi _servis = new UrunServisi();

    public UrunForm()
    {
        InitializeComponent();
        Load += UrunForm_Load;
        FormClosed += (s, e) => _servis.Dispose();
        btnKaydet.Click += BtnKaydet_Click;
        btnSil.Click += BtnSil_Click;
    }

    private void UrunForm_Load(object? sender, EventArgs e)
    {
        gridControl1.DataSource = _servis.Listele();

        var view = (GridView)gridControl1.MainView;
        view.OptionsView.NewItemRowPosition = NewItemRowPosition.Top;
        view.OptionsView.ShowGroupPanel = false;

        view.Columns["Id"].Visible = false;
        view.Columns["Kategori"].Visible = false;
        view.Columns["Ad"].Caption = "Ürün Adı";
        view.Columns["Fiyat"].Caption = "Fiyat";
        view.Columns["Aktif"].Caption = "Aktif";
        view.Columns["KategoriId"].Caption = "Kategori";

        var kategoriSecici = new RepositoryItemLookUpEdit
        {
            DataSource = _servis.Kategoriler(),
            DisplayMember = "Ad",
            ValueMember = "Id",
            NullText = ""
        };
        kategoriSecici.Columns.Add(new LookUpColumnInfo("Ad", "Kategori"));
        gridControl1.RepositoryItems.Add(kategoriSecici);
        view.Columns["KategoriId"].ColumnEdit = kategoriSecici;

        view.ValidateRow += View_ValidateRow;
        view.InvalidRowException += (s, ev) => ev.ExceptionMode = ExceptionMode.NoAction;
    }

    private void View_ValidateRow(object sender, DevExpress.XtraGrid.Views.Base.ValidateRowEventArgs e)
    {
        var view = (GridView)sender;
        var urun = (Urun)e.Row;

        if (string.IsNullOrWhiteSpace(urun.Ad))
        {
            e.Valid = false;
            view.SetColumnError(view.Columns["Ad"], "Ürün adı boş olamaz.");
        }
        if (urun.Fiyat <= 0)
        {
            e.Valid = false;
            view.SetColumnError(view.Columns["Fiyat"], "Fiyat 0'dan büyük olmalı.");
        }
        if (urun.KategoriId <= 0)
        {
            e.Valid = false;
            view.SetColumnError(view.Columns["KategoriId"], "Kategori seçin.");
        }
    }

    private void BtnKaydet_Click(object? sender, EventArgs e)
    {
        var view = (GridView)gridControl1.MainView;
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
        var view = (GridView)gridControl1.MainView;
        if (view.GetFocusedRow() is not Urun urun) return;

        if (XtraMessageBox.Show($"'{urun.Ad}' silinsin mi?", "Onay",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        try
        {
            _servis.Sil(urun);
            view.DeleteRow(view.FocusedRowHandle);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnSil_Click_1(object sender, EventArgs e)
    {

    }

    private void UrunForm_Load_1(object sender, EventArgs e)
    {

    }

    private void btnKaydet_Click_1(object sender, EventArgs e)
    {

    }
}