# BWOS Toolbox

BWOS Toolbox, .NET 8 WPF ile geliştirilmiş portable bir Windows araç kutusudur.

Sürüm: v1.6

## İndirme

Önerilen paket:

- `BWOS_Toolbox_Portable_v1.6.zip`
- ZIP dosyasını bir klasöre çıkarın.
- `BWOSToolbox.exe` dosyasını çalıştırın.

Alternatif tek dosya paketi:

- `BWOS_Toolbox_SFX_v1.6.exe`
- İlk çalıştırmada dosyaları `%LOCALAPPDATA%\BWOS_Toolbox` klasörüne yerleştirir.
- Ayarlar, Loglar ve Batlar klasörleri kalıcıdır.
- Kullanıcı dosyaları güncelleme sırasında ezilmez.
- Runtime yalnızca paket hash değeri değişirse güncellenir.

Uygulama kod imzasına sahip olmadığı için Windows SmartScreen uyarısı gösterebilir.

## Dashboard 2.0

- Varsayılan pencere boyutu `1280x820`, minimum boyut `1100x720` olarak düzenlendi.
- Pencere boyutu, konumu ve büyütülmüş durumu `appsettings.json` içinde saklanır.
- Ekran dışında kalan kayıtlı pencere konumu güvenli varsayılan düzene döner.
- CPU, GPU, RAM ve disk özeti kompakt kartlarda gösterilir.
- BAT araçları varsayılan pencere boyutunda ana alanda görünür.
- Diskler kompakt yatay mini kartlar halinde gösterilir.
- İşlem geçmişi GridSplitter ile büyütülüp küçültülebilir.
- Sağdaki hızlı Windows araçları paneli daraltılabilir; dar pencerelerde otomatik kompakt moda geçer.
- Arama kutusu, klavye kısayolları ve kısa toast bildirimleri eklendi.

Klavye kısayolları:

- `F5` veya `Ctrl+R`: Dashboard'u yenile
- `Ctrl+L`: Loglar klasörünü aç
- `Ctrl+B`: Batlar klasörünü aç
- `Esc`: Arama kutusunu temizle

## CPU Sıcaklığı Modları

- `Kapalı`: CPU sıcaklığı okunmaz.
- `Güvenli`: Yalnızca güvenli Windows WMI/ACPI kaynaklarını dener.
- `Gelişmiş`: Kullanıcı onayıyla ek Windows termal sınıflarını dener.
- `Otomatik`: Önce Güvenli modu dener; yalnızca önceden onay verilmişse Gelişmiş kaynaklara geçer.

Güvenli mod her cihazda CPU sıcaklığını garanti etmez. Gelişmiş mod daha fazla Windows termal kaynağını dener ancak donanım ve BIOS desteğine bağlıdır.

v1.6 herhangi bir kernel driver veya `.sys` dosyası paketlemez. Program açılışta otomatik düşük seviye sensör erişimi veya sürücü yükleme işlemi başlatmaz.

Sensör debug logu varsayılan olarak kapalıdır. Açılırsa ayrı `Loglar/SensorDebug.log` dosyasına yazılır.

## Sistem Bilgileri

- CPU kullanım yüzdesi ve CPU sıcaklığı
- NVIDIA `nvidia-smi` üzerinden GPU kullanım yüzdesi ve GPU sıcaklığı
- RAM kullanım yüzdesi ve kullanılan/toplam bellek
- Hazır ve erişilebilir tüm diskler

CPU veya GPU watt bilgisi gösterilmez.

## BAT Araçları

- Program açılışta BAT dosyası çalıştırmaz.
- BAT dosyaları yalnızca kullanıcı `Çalıştır` butonuna bastığında çalışır.
- `Batlar` klasörüne sadece güvenilen BAT dosyaları eklenmelidir.
- Araç bilgileri `Ayarlar/tools.json` dosyasından düzenlenebilir.
- Windows güvenlik ilkesi BAT dosyasını engellerse kullanıcı dostu açıklama gösterilir.

## Loglar

- İşlem geçmişinde yalnızca kısa ve kullanıcıya anlamlı olaylar gösterilir.
- Exception stack trace bilgileri yalnızca `hata-YYYY-MM-DD.log` dosyasında tutulur.
- Teknik süreç çıktıları ayrı `teknik-YYYY-MM-DD.log` dosyasına yazılır.
- Sensör debug bilgileri yalnızca debug açıkken `SensorDebug.log` dosyasına yazılır.

## Güvenlik

- WinRing0, OpenLibSys ve LibreHardwareMonitor kullanılmaz.
- `.sys` veya kernel driver paketlenmez.
- Kalıcı Windows servisi oluşturulmaz veya silinmez.
- Program ağ, DNS, IP, Proxy, Winsock, Firewall veya Hosts ayarlarını otomatik değiştirmez.
- Program açılışta BAT çalıştırmaz.

## Build

```powershell
dotnet clean
dotnet build .\BWOSToolbox.csproj -c Release
```

## Normal Portable Publish

```powershell
dotnet publish .\BWOSToolbox.csproj -c Release -r win-x64 --self-contained true -o .\BWOS_Toolbox_Portable
```

## SFX Publish

```powershell
dotnet publish .\BWOSToolbox.csproj -c Release -r win-x64 --self-contained true -p:SfxPackage=true -o .\BWOS_Toolbox_SFX_Publish
```
