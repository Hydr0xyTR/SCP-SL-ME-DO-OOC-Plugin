[English](README.md) | [Türkçe](README.tr.md)

# SCP:SL Roleplay Chat (`ME` / `DO` / `OOC`)

[![Build and Test](https://github.com/Hydr0xyTR/SCP-SL-ME-DO-OOC-Plugin/actions/workflows/ci.yml/badge.svg)](https://github.com/Hydr0xyTR/SCP-SL-ME-DO-OOC-Plugin/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![EXILED](https://img.shields.io/badge/EXILED-9.15.2-orange.svg)](https://github.com/ExMod-Team/EXILED)
[![LabAPI](https://img.shields.io/badge/LabAPI-1.1.7.0-lightgrey.svg)](https://github.com/northwood-studios/LabAPI)

**SCP: Secret Laboratory** sunucuları için geliştirilmiş; `.me`, `.do` ve `.ooc` rol yapma mesajlarını ekranın **sol alt köşesinde özel ve çakışmayan bir HUD** üzerinden gösteren, **izleyici (Spectator) yasaklarını** sıkı biçimde uygulayan profesyonel açık kaynak **EXILED** eklentisidir.

---

## Hedef Ortam

| Bileşen | Hedef Sürüm |
| --- | --- |
| **SCP: Secret Laboratory** | `14.2.8` |
| **EXILED** | `9.15.2` |
| **LabAPI** | `1.1.7.0` |
| **Çalışma Ortamı** | `.NET Framework 4.8` |

---

## Öne Çıkan Özellikler

- **Üç Rol Yapma Komutu (Büyük/Küçük Harf Duyarsız ve Ortak 3 sn Cooldown)**:
  - `.me <eylem>` — Karakter içi fiziksel eylem bildirimi (Açık mavi `ME` etiketi)
  - `.do <durum>` — Karakter içi ortam / durum betimlemesi (Lavanta moru `DO` etiketi)
  - `.ooc <mesaj>` — Karakter dışı (Out-of-Character) bilgilendirme (Yumuşak kırmızı `OOC` etiketi)
  - Komutlar `CommandSystem.ClientCommandHandler` (`~` istemci konsolu) üzerinden işlenir ve normal oyun sohbetine **kesinlikle yazdırılmaz**, yalnızca özel HUD alanında görüntülenir.
  - Tüm `.me`, `.do`, `.ooc` komutları için ortak oyuncu başına bekleme süresi (varsayılan `3` saniye) ve özel kalan süre uyarısı (`Bir mesaj daha göndermek için 2 saniye beklemelisin.`).
- **Sol Alt Köşe HUD Tasarımı**:
  ```text
  OyuncuAdı  ME   Kapıya yumruk atar.
  OyuncuAdı  DO   Kapı sağlam görünüyor.
  OyuncuAdı  OOC  Sunucuya hoş geldiniz!
  ```
  - Oyuncu adı **altın sarısı** (`#E9C46A`)
  - Etiketler kalın ve ayrı renklendirilmiş (`ME` `#56B4E9` açık mavi, `DO` `#B39DDB` lavanta moru, `OOC` `#C96B72` koyu kırmızı)
  - Mesaj metni **kırık beyaz** (`#F1F3F5`), normal kalınlıkta
- **Üst Üste Binmeyi Engelleyen Satır Yönetimi**:
  - Yeni mesajlar **en altta**, eski mesajlar **üstte** sıralanır.
  - Uzun mesajlar kelime sınırlarından otomatik olarak alt satıra sarılır; mesajlar birbirinin içine girmez.
  - Her mesajın yaşam süresi bağımsız yönetilir ve süresi dolduğunda diğer mesajların konumu düzgün biçimde güncellenir.
  - Gereksiz `while(true)` Update döngüsü yoktur; yalnızca bir sonraki sona erme anı için tekil MEC zamanlayıcısı kullanılır.
- **İzleyiciler (Spectator) İçin Kesin Yasak**:
  - `Spectator`, `Overwatch`, `Filmmaker`, doğmamış (`None`/`Destroyed`) ve ölü oyuncular `.me`, `.do`, `.ooc` komutlarının **hiçbirini kullanamaz** ve gönderilen **hiçbir mesajı göremez**.
  - İzleyici kontrolü hem komut çalıştırılırken hem alıcılara dağıtılırken hem de HUD çizilirken ortak `SpectatorPolicy` üzerinden doğrulanır.
  - Oyuncu oyun sırasında izleyiciye geçerse kendi HUD alanı anında temizlenir (isteğe bağlı olarak önceki mesajları da kaldırılır).
  - Oyuncu yeniden aktif bir role geçtiğinde komutları tekrar kullanabilir ve yeni mesajları görebilir.
- **Çakışma Koruması ve Güvenlik**:
  - **Çift HUD Altyapısı (`hud_backend: Auto`)**: Sunucuda `HintServiceMeow` (`v5.5.x`) yüklüyse otomatik olarak onunla entegre çalışır ve diğer HUD eklentileriyle çakışmayı önler; yüklü değilse dahili `NativeHint` sistemine otomatik geçiş yapar.
  - **Zengin Metin Enjeksiyonu Koruması**: `<`, `>`, `{`, `}` ve kontrol karakterlerini güvenli biçimde temizlerken tüm **Türkçe karakterleri (`ĞÜŞİÖÇğüşıöç`)** sorunsuz korur.
  - **Boş Mesaj Kontrolü**: Sadece `.me`, `.do`, `.ooc` veya boşluk yazıldığında diğer oyunculara mesaj gitmez; yalnızca komutu yazan oyuncuya özel kullanım uyarısı gösterilir.

---

## Komutlar ve Kullanım

Aktif bir rolde iken oyun içi konsolu (`~` / `` ` ``) açarak yazabilirsiniz:

| Komut | Örnek Kullanım | Boş Mesaj Uyarısı (Sadece Gönderene) |
| --- | --- | --- |
| `.me <mesaj>` | `.me Kapıya Yumruk Atar.` | `Kullanım: .me Kapıya Yumruk Atar.` |
| `.do <mesaj>` | `.do Kapı Sağlam Görünüyor.` | `Kullanım: .do Kapı Sağlam Görünüyor.` |
| `.ooc <mesaj>` | `.ooc Sunucuya Hoş Geldiniz!` | `Kullanım: .ooc Sunucuya Hoş Geldiniz!` |

Komutlar büyük/küçük harf duyarsızdır (`.me`, `.ME`, `.Me`, `.do`, `.DO`, `.ooc`, `.OOC`).

---

## Sunucuya Kurulum

1. [GitHub Releases](https://github.com/Hydr0xyTR/SCP-SL-ME-DO-OOC-Plugin/releases) sayfasından `RoleplayChat.dll` (veya `SCP-SL-Roleplay-Chat-v1.0.0.zip`) dosyasını indirin.
2. `RoleplayChat.dll` dosyasını EXILED eklentiler klasörüne kopyalayın:
   - **Windows**: `%AppData%\EXILED\Plugins\RoleplayChat.dll`
   - **Linux**: `~/.config/EXILED/Plugins/RoleplayChat.dll`
3. *(Diğer HUD eklentileriyle tam uyum için önerilir)* Sunucunuzda [HintServiceMeow](https://github.com/MeowServer/HintServiceMeow/releases) (`HintServiceMeow.dll`) eklentisini `EXILED/Plugins/` (veya `EXILED/Plugins/dependencies/`) içine kurun. Yüklü değilse `RoleplayChat` otomatik olarak dahili `NativeHint` modunda çalışır.
4. Yapılandırma dosyasının oluşması için sunucuyu bir kez yeniden başlatın.
5. Oluşan config dosyasını ihtiyacınıza göre düzenleyin:
   - **Windows**: `%AppData%\EXILED\Configs\Plugins\roleplay_chat\<port>.yml`
   - **Linux**: `~/.config/EXILED/Configs/Plugins/roleplay_chat/<port>.yml`

Örnek varsayılan ayarlar için [config/default-config.yml](config/default-config.yml) dosyasına göz atabilirsiniz.

---

## Yapılandırma (Config)

| Anahtar | Varsayılan | Açıklama |
| --- | --- | --- |
| `is_enabled` | `true` | Eklentiyi etkinleştirir veya devre dışı bırakır. |
| `debug` | `false` | Ayrıntılı hata ayıklama günlüklerini açar. |
| `message_duration` | `5` | Her mesajın HUD'da kalma süresi (saniye). |
| `max_messages` | `6` | Ekranda aynı anda görünecek maksimum mesaj sayısı. |
| `hud_x` | `0` | Sol alt HUD yatay konum kaydırması. |
| `hud_y` | `860` | En alttaki (en yeni) mesaj satırının dikey konumu. |
| `font_size` | `22` | HUD yazı boyutu. |
| `line_spacing` | `8` | Satırlar arasındaki ekstra dikey boşluk. |
| `max_message_length` | `160` | Tek mesaj için maksimum karakter sınırı. |
| `max_chars_per_line` | `52` | Satır sarma öncesi satır başına maksimum karakter sayısı. |
| `player_name_color` | `#E9C46A` | Oyuncu adı rengi (varsayılan altın sarısı). |
| `me_tag_color` | `#56B4E9` | `ME` etiketi rengi (varsayılan açık mavi). |
| `do_tag_color` | `#B39DDB` | `DO` etiketi rengi (varsayılan lavanta moru). |
| `ooc_tag_color` | `#C96B72` | `OOC` etiketi rengi (varsayılan koyu kırmızı). |
| `message_color` | `#F1F3F5` | Mesaj metni rengi (varsayılan kırık beyaz). |
| `bold_tags` | `true` | `ME`, `DO`, `OOC` etiketlerini kalın yazdırır. |
| `enable_me` / `enable_do` / `enable_ooc` | `true` | Komutları ayrı ayrı etkinleştirir/devre dışı bırakır. |
| `show_me_messages` / `show_do_messages` / `show_ooc_messages` | `true` | Mesaj türlerinin HUD görünürlüğünü ayrı ayrı kontrol eder. |
| `clear_player_messages_on_spectator` | `true` | İzleyiciye geçen oyuncunun önceki mesajlarını da HUD'dan temizler. |
| `me_range` / `do_range` / `ooc_range` | `0` | İsteğe bağlı metre cinsinden mesafe sınırı (`0` = tüm aktif oyuncular). |
| `command_cooldown_seconds` | `3` | `.me`, `.do` ve `.ooc` komutları için ortak bekleme süresi (`0` = kapalı). |
| `hud_backend` | `Auto` | `Auto`, `HintServiceMeow` veya `NativeHint`. |

---

## Kaynak Koddan Derleme ve Test

**.NET SDK** (`.NET 8` veya üzeri) ve SCP:SL Managed referans DLL'leri (`Assembly-CSharp-firstpass.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.PhysicsModule.dll`, `Mirror.dll`) gerekir:

```powershell
$env:EXILED_REFERENCES = "C:\SunucuYolu\SCPSL_Data\Managed"

dotnet restore RoleplayChat.sln
dotnet build RoleplayChat.sln -c Release --no-restore
dotnet test RoleplayChat.sln -c Release --no-build --verbosity normal
```

Derlenen DLL dosyası `src/RoleplayChat/bin/Release/RoleplayChat.dll` yolunda oluşturulur.

---

## Lisans

[MIT Lisansı](LICENSE) altında yayımlanmıştır — Telif Hakkı (c) 2026 **Hydr0xy**.
