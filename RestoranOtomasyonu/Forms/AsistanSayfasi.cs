using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

public class AsistanSayfasi : XtraForm
{
    private readonly YapayZekaServisi _ai = new();
    private readonly PanoServisi _pano = new();
    private readonly MemoEdit _cikti = new();
    private readonly SimpleButton _btnOzet = new() { Text = "✨ Günün Özetini Yaz" };
    private readonly SimpleButton _btnSor = new() { Text = "Sor" };
    private readonly TextEdit _txtSoru = new();
    private readonly Label _durum = new() { AutoSize = true, ForeColor = Tema.Gri };

    public AsistanSayfasi()
    {
        Text = "Yapay Zeka";

        var kok = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, Padding = Tema.P(24, 20, 24, 20) };
        var bosluk = new Panel { Dock = DockStyle.Top, Height = Tema.S(16), BackColor = Tema.Zemin };
        var ust = new SayfaBasligi
        {
            Dock = DockStyle.Top,
            Height = Tema.S(110),
            Baslik = "Yapay Zeka Asistanı",
            Aciklama = "Günün verisini okur, yönetici özeti yazar ve sorularınızı cevaplar."
        };
        var kart = new KartPanel { Dock = DockStyle.Fill, Baslik = "Günlük Yönetici Özeti" };

        // Üst şerit: özet düğmesi ve durum yazısı
        var serit = new Panel { Dock = DockStyle.Top, Height = Tema.S(50), BackColor = Color.White };
        _btnOzet.Size = new Size(Tema.S(210), Tema.S(36));
        _btnOzet.Location = new Point(0, Tema.S(6));
        _durum.Location = new Point(Tema.S(226), Tema.S(15));
        serit.Controls.Add(_btnOzet);
        serit.Controls.Add(_durum);

        // Alt şerit: soru kutusu
        var alt = new Panel { Dock = DockStyle.Bottom, Height = Tema.S(48), BackColor = Color.White, Padding = new Padding(0, Tema.S(12), 0, 0) };
        _txtSoru.Dock = DockStyle.Fill;
        _txtSoru.Properties.NullValuePrompt = "Bir soru sorun: örn. Bugün hangi ürünü öne çıkarmalıyım?";
        _txtSoru.Properties.NullValuePromptShowForEmptyValue = true;
        var aralik = new Panel { Dock = DockStyle.Right, Width = Tema.S(10), BackColor = Color.White };
        _btnSor.Dock = DockStyle.Right;
        _btnSor.Width = Tema.S(100);
        alt.Controls.Add(_txtSoru);
        alt.Controls.Add(aralik);
        alt.Controls.Add(_btnSor);

        // Sonuç alanı
        _cikti.Dock = DockStyle.Fill;
        _cikti.Properties.ReadOnly = true;
        _cikti.Properties.BorderStyle = BorderStyles.NoBorder;
        _cikti.Properties.ScrollBars = ScrollBars.Vertical;
        _cikti.Properties.Appearance.Font = new Font("Segoe UI", 12f);
        _cikti.Properties.Appearance.Options.UseFont = true;
        _cikti.Text = "Yukarıdaki düğmeye basın, yapay zeka bugünün verisine bakıp özet yazsın.";

        _durum.Text = _ai.AnahtarVar
            ? "Yapay zeka: Google Gemini bağlı"
            : "Anahtar bulunamadı, yerel özet kullanılacak";

        // Önce Fill, sonra Bottom ve Top (yerleşim sırası)
        kart.Controls.Add(_cikti);
        kart.Controls.Add(alt);
        kart.Controls.Add(serit);

        kok.Controls.Add(kart);
        kok.Controls.Add(bosluk);
        kok.Controls.Add(ust);
        Controls.Add(kok);

        _btnOzet.Click += Ozet_Click;
        _btnSor.Click += Sor_Click;
        _txtSoru.KeyDown += (s, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            Sor_Click(null, EventArgs.Empty);
        };
    }

    private async void Ozet_Click(object? sender, EventArgs e)
    {
        await Calistir(async () =>
        {
            var v = await Task.Run(() => _pano.Yukle());
            return await _ai.OzetUretAsync(v);
        });
    }

    private async void Sor_Click(object? sender, EventArgs e)
    {
        var soru = _txtSoru.Text.Trim();
        if (soru.Length == 0)
        {
            XtraMessageBox.Show("Önce bir soru yazın.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        await Calistir(async () =>
        {
            var v = await Task.Run(() => _pano.Yukle());
            return await _ai.SoruSorAsync(v, soru);
        });
    }

    private async Task Calistir(Func<Task<AiSonuc>> islem)
    {
        Mesgul(true);
        try
        {
            var sonuc = await islem();
            _cikti.Text = sonuc.Metin;
            _durum.Text = "Kaynak: " + sonuc.Kaynak;
        }
        catch (Exception ex)
        {
            _durum.Text = "";
            XtraMessageBox.Show(ex.Message, "Yapay zeka hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Mesgul(false);
        }
    }

    private void Mesgul(bool evet)
    {
        _btnOzet.Enabled = !evet;
        _btnSor.Enabled = !evet;
        if (evet) _durum.Text = "Yapay zeka yazıyor...";
    }
}