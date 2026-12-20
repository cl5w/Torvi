<img src="logo/torvi-1024.png" width="88" align="right" alt="">

# Torvi

Torvi, SNI tabanlı DPI engellerini aşmak için yazılmış küçük bir yerel proxy'dir. Tamamen bilgisayarınızda çalışır. Uzak bir sunucu, hesap ya da sürücü gerektirmez.

[English](README.md)

## Nasıl çalışır

Servis sağlayıcıların çoğu, TLS bağlantısının ilk paketi olan ClientHello'daki SNI alanına bakarak engelleme yapar. Torvi, `127.0.0.1:8881` adresinde HTTP CONNECT ve SOCKS5 bağlantılarını kabul eder. TLS trafiğinde ClientHello'yu, alan adı ayrı TCP parçalarına düşecek şekilde böler. Sunucu paketi normal biçimde birleştirir. Paketleri tek tek inceleyen bir ara cihaz ise alan adını göremez.

Dört bölme yöntemi vardır. Sunucu bağlantıyı keserse ya da altı saniye içinde yanıt vermezse Torvi sıradaki yöntemi ve sıradaki adresi dener, o site için işe yarayanı hatırlar. Ağ değiştiğinde bu bilgiler sıfırlanır.

Ad çözümleme DNS over HTTPS ile yapılır. Öncelik sırası Cloudflare, Google ve Quad9'dur. Böylece DNS düzeyindeki engeller ve sahte yanıtlar devre dışı kalır.

Torvi trafiğinizi şifrelemez ya da tünellemez. Yalnızca TLS bağlantısının ilk paketlerinin gönderiliş biçimini değiştirir. Servis sağlayıcınız bağlandığınız IP adreslerini görmeye devam eder.

## Windows

[Releases](../../releases) sayfasından `Torvi.exe` dosyasını indirip çalıştırın. Her sürümde dosyanın SHA-256 özeti yer alır; v1.0.0 [VirusTotal](https://www.virustotal.com/gui/file/243b13fe14875d29b6e088260f716e1010e6df965e6cb79b531ddaaec340ca2e) üzerinde taranmıştır. Kurulum gerekmez. İlk açılışta Torvi etkinleşir ve geçerli kullanıcı için sistem proxy'sini ayarlar. Halkaya tıkladığınızda kapanır ve proxy ayarını geri alır. Pencereyi kapattığınızda simge durumunda çalışmaya devam eder. **Ayarlar → Çıkış** uygulamayı tamamen kapatır.

GoodbyeDPI, zapret veya benzeri bir araç çalışıyorsa Torvi bunları listeler ve durdurmadan önce onayınızı ister. Bu araçların dosyalarına dokunulmaz.

Torvi günde iki kez GitHub'da yeni sürüm olup olmadığına bakar. Yeni sürüm varsa halkanın altında bir bağlantı çıkar. Tıklandığında yeni dosya indirilir, sağlama toplamı ve imzası doğrulanır ve Torvi yeniden başlar. Bu denetim Ayarlar'dan kapatılabilir.

Kaldırmak için Torvi'yi kapatın, `Torvi.exe --uninstall` komutunu bir kez çalıştırın ve ardından dosyayı silin.

## Linux

```
chmod +x torvi-linux-amd64
./torvi-linux-amd64              ön planda çalıştırır (Ctrl+C ile durur)
./torvi-linux-amd64 install      oturum açılınca otomatik başlatır
./torvi-linux-amd64 uninstall    otomatik başlatmayı kaldırır
./torvi-linux-amd64 off          proxy ayarını geri alır
```

GNOME ve KDE'de sistem proxy'si otomatik ayarlanır. Diğer masaüstü ortamlarında uygulamalara `127.0.0.1:8881` adresini elle girin. Yönetici izni gerekmez.

## Android

Torvi, cihaz üzerinde yerel bir VPN açar ve trafiği aynı motordan geçirir. Hiçbir trafik uzak bir sunucuya yönlendirilmez. Hangi uygulamaların Torvi'den geçeceğini seçebilirsiniz.

## Gizlilik

Torvi hakkınızda hiçbir veri toplamaz, saklamaz ya da göndermez. DNS sorguları ve güncelleme denetimi dışında kendiliğinden bağlantı kurmaz. Ayrıntılar [PRIVACY.md](PRIVACY.md) dosyasındadır.

## Lisans

[MIT](LICENSE)
