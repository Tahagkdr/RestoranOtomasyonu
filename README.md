# Lezzet Durağı – Restoran Otomasyonu

Nesne Tabanlı Programlama dersi dönem projesi: masa, sipariş, menü ve rezervasyon yönetimi yapan,
yapay zeka destekli bir **Windows Forms** masaüstü uygulaması.

| | |
|---|---|
| **Öğrenci** | Muhammed Taha Gökdere |
| **Öğrenci No** | 250541092 |
| **GitHub** | https://github.com/Tahagkdr/RestoranOtomasyonu |

## Özellikler
- **Genel Bakış:** günlük ciro, açık adisyon, dolu masa ve rezervasyon kartları, son 7 gün ciro grafiği, çok satanlar ve açık adisyon listesi (30 saniyede bir yenilenir).
- **Masalar ve Sipariş:** masa durumu (boş/dolu/rezerve), resimli menü kartlarına tıklayarak adisyona ürün ekleme, adet değiştirme, hesap kapatma.
- **Ürün Yönetimi:** kategori sekmeleri, arama, ürün ekleme/düzenleme/silme, her ürüne görsel ekleme, klasörden toplu görsel eşleştirme.
- **Rezervasyonlar:** gün gün gruplanmış kartlar, yaklaşan/bugün/geçmiş filtreleri, çakışma ve kapasite kontrolü, Excel ile açılan CSV dışa aktarma.
- **Yapay Zeka Asistanı:** günün verisinden yönetici özeti ve öneriler yazar, serbest sorulara cevap verir.

## Kullanılan Teknolojiler
- C# / .NET 8, Windows Forms, Visual Studio
- **DevExpress WinForms** (XtraForm, GridControl, ChartControl, MemoEdit, TextEdit, LookUpEdit, DateEdit, SimpleButton, XtraMessageBox)
- Entity Framework Core 8 (Code First, Migration) ve **SQLite**
- Google Gemini API (HttpClient ile REST çağrısı)
- Git / GitHub

## Kurulum ve Çalıştırma
1. Repoyu klonlayın: `git clone https://github.com/Tahagkdr/RestoranOtomasyonu.git`
2. `RestoranOtomasyonu.slnx` dosyasını Visual Studio'da açın.
3. DevExpress WinForms bileşenleri NuGet üzerinden gelir (`DevExpress.Win`). Visual Studio paketleri otomatik geri yükler. DevExpress deneme ya da lisans kaydı gereklidir.
4. **F5** ile çalıştırın.

Veritabanı ilk açılışta otomatik oluşturulur (EF Core migration). Örnek veri olarak 8 kategori, 12 masa ve yaklaşık 45 yemek eklenir.
Veritabanı dosyası: `%LocalAppData%\RestoranOtomasyonu\restoran.db`, yemek görselleri: `%LocalAppData%\RestoranOtomasyonu\gorseller` (ikisi de repoya dahil değildir).

## Veritabanı Tasarımı
Tablolar: `Kategoriler`, `Urunler`, `Masalar`, `Siparisler`, `SiparisKalemleri`, `Rezervasyonlar`

- Bir kategoride birçok ürün var (Kategori 1 – N Urun)
- Bir masanın birçok siparişi var (Masa 1 – N Siparis)
- Bir siparişte birçok kalem var (Siparis 1 – N SiparisKalemi)
- Her kalem bir ürüne bağlıdır (Urun 1 – N SiparisKalemi)
- Rezervasyon isteğe bağlı olarak bir masaya bağlanır (Masa 1 – N Rezervasyon)

## Proje Yapısı
```
RestoranOtomasyonu
├── Models      -> varlık sınıfları (BaseEntity, Urun, Masa, Siparis, SiparisKalemi, Rezervasyon, Kategori)
├── Data        -> AppDbContext, örnek veri (VeriTohumlama), migration'lar
├── Services    -> iş mantığı (arayüzler ve servis sınıfları, yapay zeka servisi)
├── Forms       -> DevExpress arayüzleri ve özel çizim kontrolleri
└── Assets      -> arayüzde kullanılan başlık görseli
```

## Kullanılan OOP Kavramları
- **Kalıtım:** tüm varlıklar `BaseEntity` sınıfından türer. Özel kontroller (`KpiKarti`, `HeroPanel`, `MenuKartListesi` vb.) `Control` ve `Panel` sınıflarından türeyip `OnPaint` metodunu ezer (çok biçimlilik).
- **Arayüz (interface):** `IUrunServisi`, `IRezervasyonServisi`
- **Kapsülleme:** property'ler, doğrulama öznitelikleri (`Required`, `MaxLength`) ve servis katmanındaki iş kuralları
- **Koleksiyonlar ve generic yapılar:** `List<T>`, `BindingList<T>`, `Dictionary<TKey, TValue>`, `record` türleri
- **İstisna yönetimi:** servis ve form katmanında `try/catch`, kullanıcıya anlamlı hata mesajı
- **Katmanlı mimari:** model, veri erişimi, iş mantığı ve arayüz ayrı klasörlerde

## Doğrulama ve Hata Yönetimi
- Zorunlu alanlar (ürün adı, müşteri adı), fiyat ve kişi sayısı kontrolü
- Rezervasyonda geçmiş tarih, masa kapasitesi aşımı ve aynı masaya 2 saat içinde çakışan rezervasyon engellenir
- Siparişte kullanılmış bir ürün silinmek istenirse silinmez, menüden kaldırılır (pasife alınır)

## Yapay Zeka
**Yapay Zeka** sayfasındaki asistan, `PanoServisi`'nden gelen günlük veriyi (ciro, açık adisyonlar, dolu masalar, rezervasyonlar, çok satanlar, son 7 gün) Google **Gemini API**'ye gönderir ve Türkçe bir yönetici özeti ile 3 öneri üretir. Kullanıcı ayrıca "Bugün hangi ürünü öne çıkarmalıyım?" gibi serbest sorular sorabilir.

- Çağrı `YapayZekaServisi` sınıfında `HttpClient` ile yapılır.
- **API anahtarı kodda ya da repoda yoktur.** `GEMINI_API_KEY` Windows ortam değişkeninden okunur. Model adı isteğe bağlı olarak `GEMINI_MODEL` ile değiştirilebilir (varsayılan `gemini-flash-latest`).
- Anahtar yoksa, internet kesilirse ya da servis yanıt vermezse (429, 5xx) uygulama çökmez, kural tabanlı **yerel özet** üretir ve kaynağı ekranda belirtir.

Anahtarı ayarlamak için: Windows'ta *Ortam Değişkenleri* → Kullanıcı değişkeni → `GEMINI_API_KEY` ekleyin, Visual Studio'yu yeniden başlatın.

## Yapay Zeka Araçlarının Kullanımı
Proje geliştirilirken kod yazımı, hata ayıklama ve arayüz tasarımı aşamalarında yapay zeka asistanından (Claude) yardım alınmıştır. Üretilen kodlar çalıştırılıp test edilmiş, anlaşılarak projeye uyarlanmıştır.

## Not
Gizli bilgiler (API anahtarı vb.) repoya yüklenmez, ortam değişkeni olarak tutulur.