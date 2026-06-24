# Changelog

## v1.6

- Dashboard arayüzü kompakt ve responsive olacak şekilde yeniden düzenlendi.
- Varsayılan pencere boyutu ve minimum pencere boyutu iyileştirildi.
- Pencere boyutu, konumu ve büyütülmüş durumu kaydedilir hale getirildi.
- BAT araç kartları normal pencere boyutunda kesilmeden görünür hale getirildi.
- Disk kartları kompakt yatay mini kartlara dönüştürüldü.
- İşlem geçmişi GridSplitter ile büyütülebilir hale getirildi.
- Sağ hızlı araçlar paneli daraltılabilir ve dar pencerelerde otomatik kompakt hale getirildi.
- CPU sıcaklığı modları Kapalı / Güvenli / Gelişmiş / Otomatik olarak düzenlendi.
- Gelişmiş sensör modu kullanıcı onayına bağlandı ve ek Windows termal kaynakları eklendi.
- Sensör debug logu varsayılan kapalı ve ayrı `SensorDebug.log` dosyasına alındı.
- Normal log, hata logu ve teknik süreç logu ayrıldı.
- BAT engelleme hataları kullanıcı dostu mesaja çevrildi.
- Tema sistemi mevcut yeni brush oluşturma yöntemiyle korundu.
- GPU/CPU watt göstergeleri kaldırılmış halde korundu.
- Kernel driver, `.sys` ve kalıcı servis eklenmedi.

## v1.5

- Normal portable ZIP korunurken alternatif self-extract EXE paketi eklendi.
- SFX paketi runtime dosyasını `%LOCALAPPDATA%\BWOS_Toolbox\Runtime` klasöründe tutar.
- SFX paketinde Ayarlar, Loglar ve Batlar klasörleri kalıcı kullanıcı verisi olarak ayrıldı.
- SFX güncellemeleri kullanıcı ayarlarını ve BAT dosyalarını ezmez.
- Tema sistemi açılış hatası düzeltildi.
- Salt okunur WPF resource/brush hatası giderildi.
- Full/Lite ayrımı kaldırıldı.
- Tek EXE self-contained portable paket yapısına dönüldü.
- GPU watt gösterimi kaldırıldı.
- CPU/GPU kullanım ve sıcaklık gösterimi sadeleştirildi.
- Birden fazla disk gösterimi korundu.
- Kartlardaki `Admin gerekir / Normal` rozetleri kaldırılmış kaldı.
- Açık / Koyu / Sistem tema seçenekleri korundu.
- Açılış/kapanış temizliği iyileştirildi.
- Güvenlik kuralları korundu.

## v1.4

- Çalıştırma onay penceresi kaldırıldı.
- Tek butonlu araç çalıştırma deneyimi netleştirildi.
- GitHub açık kaynak dosya yapısı hazırlandı.
- README, SECURITY ve LICENSE eklendi.
- Portable ZIP ve kaynak kod ZIP çıktıları hazırlandı.

## v1.3

- Açılış sonrası async sistem izleme başlatıldı.
- Uygulama ikonu eklendi.
- ReadyToRun publish ayarı eklendi.

## v1.2

- Ayarlar ekranı bölümlere ayrıldı.
- Koyu tema ComboBox ve ScrollBar stilleri düzeltildi.
- Sıcaklık renk uyarıları eklendi.
