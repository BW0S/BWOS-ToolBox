# BWOS Toolbox

BWOS Toolbox, kurulum gerektirmeyen portable bir Windows araç kutusudur.

Sürüm: v1.5

## İndirme Seçenekleri

### Önerilen: Normal Portable ZIP

- Dosya: `BWOS_Toolbox_Portable_v1.5.zip`
- ZIP dosyasını bir klasöre çıkarın.
- `BWOSToolbox.exe` dosyasına çift tıklayın.
- Bu paket en şeffaf ve önerilen dağıtım biçimidir.

### Alternatif: Self-Extract EXE

- Dosya: `BWOS_Toolbox_SFX_v1.5.exe`
- Tek dosya olarak indirilir.
- İlk açılışta Windows UAC penceresi çıkar.
- Runtime dosyası `%LOCALAPPDATA%\BWOS_Toolbox\Runtime` klasörüne yerleştirilir.
- Kullanıcı ayarları `%LOCALAPPDATA%\BWOS_Toolbox\Ayarlar` klasöründe saklanır.
- Loglar `%LOCALAPPDATA%\BWOS_Toolbox\Loglar` klasöründe saklanır.
- BAT dosyaları `%LOCALAPPDATA%\BWOS_Toolbox\Batlar` klasöründe saklanır.
- Varsayılan Ayarlar ve Batlar dosyaları yalnızca eksikse oluşturulur; mevcut kullanıcı dosyaları ezilmez.
- Runtime sürümü değişmedikçe dosya her açılışta tekrar kopyalanmaz.
- Kaldırmak için `%LOCALAPPDATA%\BWOS_Toolbox` klasörünü silebilirsiniz.

Uygulama kod imzasına sahip olmadığı için Windows SmartScreen uyarısı gösterebilir. Ana önerilen indirme normal portable ZIP paketidir.

## Kullanım ve Yetki

- Program yönetici izniyle açılır.
- Araç kartlarındaki `Çalıştır` butonu ilgili BAT dosyasını yönetici yetkisiyle çalıştırır.
- Program açılışta hiçbir BAT dosyasını otomatik çalıştırmaz.
- BAT dosyaları yalnızca kullanıcı `Çalıştır` butonuna basarsa çalışır.
- `Batlar` klasörüne sadece güvenilen `.bat` dosyaları eklenmelidir.

## v1.5 Notları

- Tema sistemindeki salt okunur WPF resource/brush açılış hatası düzeltildi.
- Açık, Koyu ve Sistem tema seçenekleri korunur.
- GPU watt gösterimi kaldırıldı.
- CPU ve GPU kullanım yüzdesi ile sıcaklık bilgileri gösterilir.
- Hazır ve erişilebilir birden fazla disk/sürücü gösterilir.
- Araç kartlarında tek `Çalıştır` butonu bulunur.
- Kapanış temizliği korunur.

## Ayarlar

- Araç adı, açıklama, kategori ve çalışma biçimi `Ayarlar/tools.json` dosyasından düzenlenebilir.
- Uzun süren veya etkileşimli BAT dosyaları için `runInVisibleConsole` değeri `true` yapılabilir.
- `Genel` bölümünde tema, log temizleme ve masaüstü kısayolu seçenekleri bulunur.
- `Sistem İzleme` bölümünde CPU sıcaklığı modu yönetilir.
- `Dosyalar` bölümünden Batlar, Loglar ve `Ayarlar/tools.json` dosyasına ulaşılabilir.

## Sistem Bilgileri

- CPU kullanım yüzdesi ve CPU sıcaklığı gösterilir.
- GPU bilgileri NVIDIA `nvidia-smi` üzerinden okunur.
- GPU kullanım yüzdesi ve GPU sıcaklığı gösterilir.
- CPU sıcaklığı güvenli kaynaklardan okunamazsa `CPU sensörü okunamadı` yazabilir.
- Hazır ve erişilebilir tüm disk/sürücüler dashboard üzerinde gösterilir.

## Güvenlik

- Program ağ ayarlarını otomatik değiştirmez.
- Program DNS, IP, Proxy, Winsock, Firewall veya Hosts ayarlarına kendisi dokunmaz.
- Program kernel driver kullanmaz ve `.sys` dosyası üretmez.
- WinRing0, OpenLibSys ve LibreHardwareMonitor kullanılmaz.
- Program Windows servisi oluşturmaz veya silmez.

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
