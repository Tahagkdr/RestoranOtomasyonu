using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace RestoranOtomasyonu.Services;

public record AiSonuc(string Metin, string Kaynak);

public class YapayZekaServisi
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };
    private static readonly CultureInfo Tr = new("tr-TR");

    private static string? Anahtar => Environment.GetEnvironmentVariable("GEMINI_API_KEY");
    public bool AnahtarVar => !string.IsNullOrWhiteSpace(Anahtar);

    private static string Para(decimal d) => d.ToString("C0", Tr);

    // Günün özeti: anahtar yoksa ya da Gemini'ye ulaşılamazsa yerel özete düşer
    public async Task<AiSonuc> OzetUretAsync(PanoVerisi v)
    {
        if (!AnahtarVar)
            return new AiSonuc(YerelOzet(v), "yerel özet (GEMINI_API_KEY bulunamadı)");

        var istem =
            "Sen deneyimli bir restoran yönetim danışmanısın. Aşağıdaki veriler 'Lezzet Durağı' restoranının " +
            "bugünkü durumudur. Türkçe ve düz metin yaz (markdown, yıldız, başlık simgesi kullanma). " +
            "Önce en fazla 4 cümlelik bir özet yaz, sonra 'Öneriler:' satırından sonra 3 kısa ve uygulanabilir öneri ver. " +
            "Verilerde olmayan hiçbir şeyi uydurma.\n\n" + VeriMetni(v);
        try
        {
            return new AiSonuc(await GeminiAsync(istem), "Google Gemini");
        }
        catch (Exception ex)
        {
            return new AiSonuc(YerelOzet(v), "yerel özet (Gemini'ye ulaşılamadı: " + ex.Message + ")");
        }
    }

    public async Task<AiSonuc> SoruSorAsync(PanoVerisi v, string soru)
    {
        if (!AnahtarVar)
            throw new InvalidOperationException("Soru sormak için GEMINI_API_KEY ortam değişkeni gerekir.");

        var istem =
            "Sen 'Lezzet Durağı' restoranının yönetim asistanısın. Sadece aşağıdaki verilere dayanarak, Türkçe, düz metin " +
            "(markdown kullanma) ve kısa cevap ver. Verilerde cevap yoksa bunu söyle, uydurma.\n\n" +
            VeriMetni(v) + "\nSoru: " + soru;
        return new AiSonuc(await GeminiAsync(istem), "Google Gemini");
    }

    private static async Task<string> GeminiAsync(string istem)
    {
        var model = Environment.GetEnvironmentVariable("GEMINI_MODEL");
        if (string.IsNullOrWhiteSpace(model)) model = "gemini-flash-latest";

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";
        var govde = JsonSerializer.Serialize(new { contents = new[] { new { parts = new[] { new { text = istem } } } } });

        try
        {
            using var istek = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(govde, Encoding.UTF8, "application/json")
            };
            istek.Headers.Add("x-goog-api-key", Anahtar!.Trim());

            using var yanit = await Http.SendAsync(istek);
            var icerik = await yanit.Content.ReadAsStringAsync();
            if (!yanit.IsSuccessStatusCode)
                throw new InvalidOperationException(HataMetni((int)yanit.StatusCode));

            using var doc = JsonDocument.Parse(icerik);
            var sb = new StringBuilder();
            if (doc.RootElement.TryGetProperty("candidates", out var adaylar) && adaylar.GetArrayLength() > 0 &&
                adaylar[0].TryGetProperty("content", out var ic) && ic.TryGetProperty("parts", out var parcalar))
            {
                foreach (var p in parcalar.EnumerateArray())
                    if (p.TryGetProperty("text", out var t)) sb.Append(t.GetString());
            }

            var metin = sb.ToString().Trim();
            if (metin.Length == 0) throw new InvalidOperationException("Yapay zekadan boş cevap geldi, tekrar deneyin.");
            return metin.Replace("\r\n", "\n").Replace("\n", "\r\n");
        }
        catch (HttpRequestException)
        {
            throw new InvalidOperationException("İnternet bağlantısı kurulamadı.");
        }
        catch (TaskCanceledException)
        {
            throw new InvalidOperationException("İstek zaman aşımına uğradı.");
        }
    }

    private static string HataMetni(int kod) => kod switch
    {
        400 => "İstek reddedildi (400). Anahtar ya da model adı hatalı olabilir.",
        401 or 403 => "API anahtarı geçersiz ya da yetkisiz (" + kod + ").",
        404 => "Model bulunamadı (404). GEMINI_MODEL ortam değişkenini kontrol edin.",
        429 => "Ücretsiz kullanım sınırı doldu (429), bir dakika sonra tekrar deneyin.",
        >= 500 => "Sunucu şu an yanıt vermiyor (" + kod + ").",
        _ => "Beklenmeyen hata (" + kod + ")."
    };

    private static string VeriMetni(PanoVerisi v)
    {
        var tarih = DateTime.Now.ToString("d MMMM yyyy dddd HH:mm", Tr);
        var sb = new StringBuilder();
        sb.AppendLine("Tarih: " + tarih);
        sb.AppendLine("Bugünkü ciro: " + Para(v.BugunCiro) + " (" + v.BugunAdisyon + " kapanan adisyon)");
        sb.AppendLine("Açık adisyon: " + v.AcikAdisyon);
        sb.AppendLine("Dolu masa: " + v.DoluMasa + " / " + v.ToplamMasa);
        sb.AppendLine("Bugünkü rezervasyon: " + v.BugunRezervasyon);
        sb.AppendLine("Son 7 gün ciro: " + string.Join(", ", v.SonYediGun.Select(g => g.Gun + ": " + Para(g.Tutar))));
        sb.AppendLine("Çok satanlar: " + (v.CokSatanlar.Count == 0 ? "veri yok" :
            string.Join(", ", v.CokSatanlar.Select(u => u.Ad + " (" + u.Adet + " adet, " + Para(u.Ciro) + ")"))));
        sb.AppendLine("Açık adisyonlar: " + (v.Acik.Count == 0 ? "yok" :
            string.Join(", ", v.Acik.Select(a => a.Masa + " (" + a.Dakika + " dk, " + Para(a.Tutar) + ")"))));
        return sb.ToString();
    }

    // İnternet ya da anahtar olmadığında kural tabanlı özet
    public string YerelOzet(PanoVerisi v)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Bugün " + v.BugunAdisyon + " adisyondan " + Para(v.BugunCiro) + " ciro yapıldı.");

        int doluluk = v.ToplamMasa == 0 ? 0 : v.DoluMasa * 100 / v.ToplamMasa;
        sb.AppendLine("Şu an " + v.DoluMasa + "/" + v.ToplamMasa + " masa dolu (%" + doluluk + "), " +
                      v.AcikAdisyon + " adisyon açık, bugün için " + v.BugunRezervasyon + " rezervasyon var.");

        var onceki = v.SonYediGun.Take(Math.Max(0, v.SonYediGun.Count - 1)).Where(g => g.Tutar > 0).ToList();
        if (onceki.Count > 0)
        {
            decimal ort = onceki.Average(g => g.Tutar);
            sb.AppendLine(v.BugunCiro >= ort
                ? "Bugünün cirosu önceki günlerin ortalamasının (" + Para(ort) + ") üstünde."
                : "Bugünün cirosu önceki günlerin ortalamasının (" + Para(ort) + ") altında.");
        }

        if (v.CokSatanlar.Count > 0)
            sb.AppendLine("En çok satan ürün: " + v.CokSatanlar[0].Ad + " (" + v.CokSatanlar[0].Adet + " adet).");

        sb.AppendLine();
        sb.AppendLine("Öneriler:");
        var uzun = v.Acik.OrderByDescending(a => a.Dakika).FirstOrDefault();
        if (uzun != null && uzun.Dakika >= 60)
            sb.AppendLine("- " + uzun.Masa + " " + uzun.Dakika + " dakikadır açık, servisi kontrol edin.");
        if (v.CokSatanlar.Count > 0)
            sb.AppendLine("- " + v.CokSatanlar[0].Ad + " öne çıkarılabilir, stoğunu kontrol edin.");
        if (v.BugunRezervasyon > 0)
            sb.AppendLine("- Bugünkü " + v.BugunRezervasyon + " rezervasyon için masaları önceden hazırlayın.");
        if (doluluk < 40)
            sb.AppendLine("- Doluluk düşük, günün menüsü ya da kampanya ile talebi artırabilirsiniz.");

        return sb.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n");
    }
}