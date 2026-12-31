# Wallseum 1.9 · Windows

Windows 10 (1903 ve sonrası) ve Windows 11 içindir. Ek kurulum istemez; Windows’la gelen .NET Framework 4.8’i kullanır.

1. ZIP’i sağ tıkla, **Tümünü ayıkla** de. Klasörü kalıcı bir yere koy (örneğin Belgeler).
2. **Wallseum.exe** dosyasını aç. `Veri` klasörü programın yanında kalmalı.
3. Program imzalı olmadığı için Windows “bilgisayarınızı korudu” uyarısı gösterebilir. Dosyayı güvendiğin yerden aldıysan **Ek bilgi → Yine de çalıştır** ile açabilirsin.

Uygulama saatin yanındaki bildirim alanında durur. Simge görünmüyorsa **^** okuna bak. Programı ikinci kez açmak da pencereyi getirir.

- **Duvar kâğıdı yap**, seçili eseri her ekrana kendi çözünürlüğünde uygular.
- **Her gün değiştir**, sıradaki esere günde bir kez geçer ve oturumla başlatmayı açar.
- **Kilit ekranı:** Adı ve sanatçısı yazılı görsel ayrı bir klasöre kaydedilir. Kilit ekranı ayarlarında **Slayt gösterisi**ni seçip bu klasörü göster.
- Sol ve sağ ok tuşları eser değiştirir, Esc pencereyi kapatır.

Ayarlar `%LOCALAPPDATA%\Wallseum` klasöründedir. Kaldırmak için ayarlardan oturumla başlatmayı kapat, uygulamadan çık, sonra program klasörünü ve ayar klasörünü sil.

## Kaynaktan derleme

.NET SDK 10 gerekir: bu klasörde `dotnet build -c Release`. Eserler üst klasörden programın yanına kendiliğinden kopyalanır. Denetim derlemesi: `dotnet build -c Release -p:Checks=true`.
