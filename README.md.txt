# Lezzet Durağı – Restoran Otomasyonu

Nesne Tabanlı Programlama dersi dönem projesi (bireysel).
Hazırlayan: <Muhammed Taha Gökdere> – <250541092>

## Proje Hakkında
Küçük bir restoranın günlük işlerini yönetmek için geliştirilmiş Windows Forms
masaüstü uygulaması. Masaların durumunu, siparişleri, menüyü ve rezervasyonları
tek yerden takip etmeyi sağlar.

## Özellikler
- **Genel Bakış:** günlük ciro, açık adisyon, dolu masa ve rezervasyon sayısı, son 7 günlük ciro grafiği
- **Masalar ve Sipariş:** masa durumu (boş / dolu / rezerve), adisyon açma, ürün ekleme, hesap kapatma
- **Ürün Yönetimi:** ürün ekleme, düzenleme, silme, kategoriye bağlama, girdi doğrulama
- **Rezervasyonlar:** rezervasyon yönetimi; geçmiş tarih, masa kapasitesi ve zaman çakışması kontrolü
- **Excel'e aktarma:** rezervasyon listesini .xlsx olarak kaydetme
- **Tema seçimi:** açık ve koyu tema

## Kullanılan Teknolojiler
- C# / .NET 8, Windows Forms
- Visual Studio 2026
- DevExpress WinForms (GridControl, ChartControl, AccordionControl, LookUpEdit, DateEdit vb.)
- Entity Framework Core 8 (Code First, Migrations)
- SQLite
- Git / GitHub

## Kurulum ve Çalıştırma
1. Repoyu klonlayın: `git clone https://github.com/<kullanici-adi>/RestoranOtomasyonu.git`
2. DevExpress'in 30 günlük deneme sürümünü kurun (devexpress.com/products/try, "Unified Component Installer").
3. `RestoranOtomasyonu.sln` dosyasını Visual Studio'da açın.
4. NuGet paketleri otomatik geri yüklenir. Gerekirse **Çözümü Yeniden Derle** yapın.
5. **F5** ile çalıştırın.

Veritabanı ilk açılışta otomatik oluşturulur (EF Core migration) ve örnek kategori ile 12 masa eklenir.
Veritabanı dosyası: `%LocalAppData%\RestoranOtomasyonu\restoran.db` (repoya dahil değildir).

## Veritabanı Tasarımı
Tablolar: `Kategoriler`, `Urunler`, `Masalar`, `Siparisler`, `SiparisKalemleri`, `Rezervasyonlar`

- Bir kategoride birçok ürün var (Kategori 1 – N Urun)
- Bir masanın birçok siparişi var (Masa 1 – N Siparis)
- Bir siparişte birçok kalem var (Siparis 1 – N SiparisKalemi)
- Her kalem bir ürüne bağlı (Urun 1 – N SiparisKalemi)
- Rezervasyon isteğe bağlı olarak bir masaya bağlı (Masa 1 – N Rezervasyon)

## Proje Yapısı
```
RestoranOtomasyonu
├── Models      -> varlık sınıfları (BaseEntity, Urun, Masa, Siparis ...)
├── Data        -> AppDbContext, örnek veri
├── Services    -> iş mantığı (arayüzler ve servis sınıfları)
└── Forms       -> DevExpress arayüzleri (MainForm, OzetForm, SiparisForm ...)
```

## Kullanılan OOP Kavramları
- **Kalıtım:** tüm varlıklar `BaseEntity` sınıfından türer
- **Arayüz (interface):** `IUrunServisi`, `IRezervasyonServisi`
- **Kapsülleme:** property'ler ve veri doğrulama (`Required`, `MaxLength`, iş kuralları)
- **Koleksiyonlar ve generic yapılar:** `List<T>`, `BindingList<T>`
- **İstisna yönetimi:** servis ve form katmanında `try/catch`
- **Katmanlı mimari:** arayüz, iş mantığı ve veri erişimi ayrı klasörlerde

## Yapay Zeka
<Bu bölüm yapay zeka özelliği eklenince doldurulacak.>

## Not
Gizli bilgiler (API anahtarı vb.) repoya yüklenmez, ortam değişkeni olarak tutulur.