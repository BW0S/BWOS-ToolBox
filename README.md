# BWOS Toolbox

BWOS Toolbox, kurulum gerektirmeyen portable bir Windows araç kutusudur.

Sürüm: v1.4

## Ekran Görüntüsü

> Ekran görüntüsü buraya eklenecek.

## Kullanım

1. ZIP dosyasını bir klasöre çıkarın.
2. `BWOSToolbox.exe` dosyasına çift tıklayın.
3. İlk açılışta Windows UAC penceresi çıkar.
4. UAC onaylandıktan sonra program yönetici yetkisiyle açılır.
5. Araç kartlarındaki `Çalıştır` butonu ilgili BAT dosyasını yönetici yetkisiyle çalıştırır.

Program açılışta hiçbir BAT dosyasını otomatik çalıştırmaz. BAT dosyaları sadece kullanıcı `Çalıştır` butonuna basarsa çalışır.

## Araç Ekleme

- `Batlar` klasörüne sadece güvenilen `.bat` dosyaları eklenmelidir.
- Araç adı, açıklama, kategori ve çalışma biçimi `Ayarlar/tools.json` dosyasından düzenlenebilir.
- Uzun süren veya etkileşimli BAT dosyaları için `runInVisibleConsole` değeri `true` yapılabilir.

## Ayarlar

- `Genel` bölümünde log temizleme ve masaüstü kısayolu seçenekleri bulunur.
- `Sistem İzleme` bölümünde CPU sıcaklığı modu yönetilir.
- `Dosyalar` bölümünden `Batlar`, `Loglar` ve `Ayarlar/tools.json` dosyalarına ulaşılabilir.
- `Hakkında` bölümünde sürüm ve uygulama bilgileri yer alır.

## Sistem Bilgileri

- GPU bilgileri NVIDIA `nvidia-smi` üzerinden okunur.
- CPU sıcaklığı güvenli kaynaklardan okunamazsa `CPU sensörü okunamadı` yazabilir.
- Sistem bilgileri pencere açıldıktan sonra arka planda yüklenir.

## Güvenlik

- Program ağ ayarlarını otomatik değiştirmez.
- Program DNS, IP, Proxy, Winsock, Firewall veya Hosts ayarlarına kendisi dokunmaz.
- Program kernel driver kullanmaz ve `.sys` dosyası üretmez.
- `Batlar` klasörüne eklenen üçüncü taraf BAT dosyaları kullanıcı sorumluluğundadır.

## Build

```powershell
dotnet build .\BWOSToolbox.csproj -c Release
```

## Publish

```powershell
dotnet publish .\BWOSToolbox.csproj -c Release -r win-x64 --self-contained true -o .\BWOS_Toolbox_Portable
```

Final portable klasör beklenen yapı:

```text
BWOS_Toolbox_Portable/
  BWOSToolbox.exe
  Batlar/
  Ayarlar/
  Loglar/
  README.md
```
