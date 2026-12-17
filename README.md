# Filiz — sakin bir hayat simülasyonu (prototip)

Müzik dinlerken chill oynanacak, cezası olmayan bir hayat simülasyonu prototipi.
Unity **6000.7.0f1**, 3B dünya + **640×360** düşük çözünürlüklü izometrik kamera (Project Zomboid tarzı açı, pixel render; 720p'de 2x, 1080p'de 3x tam sayı ölçek).

> "Filiz" çalışma adıdır; istediğin zaman değiştirebiliriz.

## Hızlı başlangıç

- **Oynamak için:** `Build/Filiz.exe` dosyasını çift tıkla.
- **Unity'de açmak için:** Unity Hub → *Add project from disk* → bu klasörü seç → `Assets/Scenes/Main.unity` sahnesini aç → Play.
- **Yeniden derlemek için:**
  ```powershell
  powershell -NoProfile -ExecutionPolicy Bypass -File tools\run_pipeline.ps1
  ```
  Bu komut Unity'yi batchmode ile derler, `Build/Filiz.exe` üretir, oyunu otomatik ekran görüntüsü turuna sokar (`shots/` klasörü).
- **Otomatik oynanış testi:** `powershell -NoProfile -ExecutionPolicy Bypass -File tools\run_pipeline.ps1 -SelfTest` (27 kontrol: çiftçilik, toplama, inşa, Rot, kayıt/yükleme, ayarlar)
- **Kalıcılık testi (kaydet → sahneyi yeniden yükle → devam et):** `... -PersistTest`
- **Müzik ve ses efektlerini yeniden üretmek için:** `python tools\make_audio.py` (numpy gerekir).

## Kontroller

| Tuş | İşlev |
| --- | --- |
| WASD / Yön tuşları | Yürü (ekrana göre izometrik; otomatik yürümeyi iptal eder) |
| Shift | Koş |
| Sol tık — menzilde | Seçili aleti / etkileşimi hedefe hemen uygula (basılı tutunca çapa/sulama gibi işler tekrarlanır) |
| Sol tık — uzakta | Karakter hedefe **kendi yürür** (A* ile engellerin etrafından dolaşır), varınca aleti uygular; zombide yürüyüp vurur |
| Shift + sol tık | Sadece oraya yürü, aleti kullanma |
| Sağ tık / hareket | İnşa modunu iptal / otomatik yürümeyi iptal |
| Boşluk | Aleti karakterin baktığı hücreye uygula (tam klavye oynanış) |
| 1–5 veya fare tekerleği | Çapa · Tohum · Sula · Topla · Alet |
| E | Yakındaki çadır / şenlik ateşi / tezgâh ile etkileşim |
| B | İnşa menüsü (1–4: Çit, Şenlik Ateşi, Çadır, Tezgâh; sağ tık / B: kapat) |
| Sağ tık | İnşa modunu iptal |
| Esc | İnşa iptali / Duraklat menüsü |
| Enter | Başlıkta başla, özet ekranında uyan |

## Oynanış döngüsü (dikey dilim)

1. **Çapa (1)** ile çayırı sür → **Tohum (2)** ek → **Sula (3)**.
2. **Çadır**a git, **E** ile uyu. Sulanan ekinler sabaha bir aşama büyür (3 sulamada olgunlaşır), sulanmayan büyümez.
3. **Topla (4)** ile olgun kabağı biç: +2 Kabak, +1 Tohum (döngü kendini besler).
4. **Alet (5)** ile ağaç kes (+4 Odun), kaya kır (+4 Taş); **Topla** ile çalıdan +2 Lif. Kesilen ağaç/kaya/çalı birkaç gün içinde kendini yeniler.
5. **İnşa (B)**: Çit (2 Odun), Şenlik Ateşi (4 Odun + 2 Taş, gece ışık verir), Çadır (6 Odun + 4 Lif), Tezgâh (6 Odun + 4 Taş).
6. Gece 20:00'de başlar; şenlik ateşi çevresini ısıtır, ateş böcekleri çıkar, müzik gece parçasına yumuşakça geçer.
7. Sabah "Gün X · Gün doğdu" özeti gelir (büyüyen/olgunlaşan/susuz kalan ekin, hasat, püskürtülen Rot).

### Modlar

- **Huzurlu:** Sadece çiftçilik, kamp ve mevsim döngüsü. Gece tamamen sakin.
- **Rotlu:** Gece karanlıkta yavaş "Rot"lar belirir (dalga başına en fazla 4, gün geçtikçe hafifçe hızlanır).
  Çitleri kemirir, oyuncuya vurur. Oyuncu **Alet** ile 2 vuruşta püskürtür; gündüz kalanlar küle döner.
  **Ölmek yok:** can bitince "bayılırsın", kamp ocağında uyanırsın; hiçbir eşya kaybolmaz.

### Kayıt ve ayarlar

- **Otomatik kayıt:** yeni oyun başlarken, her sabah (uyuyarak ya da geceyi ayakta geçirerek), duraklatınca ve oyundan çıkarken.
  Duraklat menüsündeki **Kaydet** ile elle de kaydedilir.
- **Devam Et:** kayıt varsa başlık ekranında "Devam Et · Gün X" butonu (Enter) çıkar; "Yeni Oyun" eski kaydın üzerine yazar.
  Kaydedilenler: tüm harita (toprak, ekin, sulama, nesneler, dayanıklılık, yeniden büyüme günleri), envanter, istatistikler, saat/gün, mod, oyuncu konumu/canı.
- **Ayarlar** (duraklat menüsü): Müzik sesi, Efekt sesi, Dil (TR/EN), Tam Ekran. Oyun açılırken uygulanır.
- Dosyalar: `%USERPROFILE%\AppData\LocalLow\Filiz\Filiz\save.json` ve `settings.json` (testler `-savedir <klasör>` ile geçici klasöre yazar).

## Teknik yapı

```
Assets/
  Editor/ProjectSetup.cs        Sahneyi kurar, PlayerSettings'i ayarlar, Windows build alır
  Resources/
    Shaders/                    FilizVertexColor (lambert + vertex color + emission), FilizUnlit,
                                FilizGhost (inşa hayaleti), FilizPixelBlit (12 seviye posterize + hafif Bayer dither + vignette)
    Audio/                      day / night / night_rot döngüleri + 11 SFX (tools/make_audio.py üretir)
  Scripts/
    Core/GameBootstrap.cs       Kurulum, durum makinesi (Title/Playing/Sleeping/Summary/Paused), gün dönümü, kayıt/ayar, autoshot + selftest
    Core/SaveSystem.cs          save.json / settings.json okuma-yazma, Settings ve SaveData modelleri
    Core/Cfg.cs                 Sabitler, renkler, enumlar, TR/EN sözlüğü (Loc)
    Core/MeshKit.cs             Kutu/quad mesh birleştirici + paylaşılan materyaller (MaterialPropertyBlock ile renk/emission)
    Core/PixelCamFx.cs          OnRenderImage ile pixel/palet geçişi
    World/WorldGrid.cs          44×44 ızgara: toprak, sulama, ekin aşaması, nesneler, yeniden büyüme
    World/Props.cs              Prosedürel modeller: ağaç, kaya, çalı, çit, şenlik ateşi, çadır, tezgâh, 4 aşamalı kabak
    World/WorldView.cs          Zemin, sınır ormanı, dekor, hücre görünümleri, ateş animasyonu, ateş böcekleri
    World/Particles.cs          Havuzlanmış minik küp parçacıklar
    World/ZombieSystem.cs       Rot yapay zekâsı, çit kırma, oyuncuya vurma, oyuncunun vurması
    Player/PlayerController.cs  Hareket/çarpışma, hedefleme, aletler, inşa, etkileşim, prosedürel animasyon
    Time/DayNight.cs            Saat, güneş/ay, ortam ışığı, alacakaranlık geçişleri
    UI/GameUI.cs                IMGUI: başlık, HUD, araç çubuğu, inşa paneli, duraklat, gün özeti, bildirimler
    Audio/AudioDirector.cs      Gündüz/gece/Rot müzik çapraz geçişi + SFX
tools/
  make_audio.py                 Prosedürel müzik ve SFX üretici (numpy)
  run_pipeline.ps1              Build + otomatik ekran görüntüsü / test koşturucu
```

- **Hedefleme:** Boş çayırın üzerinde fareyle gezen bir seçim karesi yoktur. Çerçeve yalnızca (a) menzildeki karelerde (beyaz/yeşil/altın = tıkla, anında uygular) ya da (b) menzil dışındaki gerçek hedeflerde (ağaç, kaya, çalı, ekin, sürülmüş toprak, yapı; gök mavisi nabız = tıkla, yürüyüp uygular) görünür. Boş çayıra tıklayınca karakter oraya yürür; hedef karesi sadece yürürken nabız atar. Hedefleme ışını önce nesnelerin kaplama kutularına bakar (ağacın tepesine tıklayınca ağacın kendisi seçilir). Karakter boştayken fareyi tuttuğun yöne dönüp bakar.
- **Kamera:** ortografik, 35.264° eğim / 45° yaw; dünya 640×360 RenderTexture'a çizilir, `OnRenderImage`'da hafif posterize + çok az dither + vignette uygulanır, ekrana piksel-hassas (mümkünse tam sayı kat) ölçekle çizilir. Arayüz tam çözünürlükte üstte çizilir (yazılar net kalır) ve HUD ikonları kodla çizilmiş 12×12 pixel haritalardan gelir (`UI/PixelIcons.cs`).
- **Sanat:** Tüm modeller kodla, eksen hizalı (voxel hissi veren) kutulardan üretilir; harici görsel dosya yoktur. İki tür ağaç (meşe + çam), 3 kaya varyasyonu, çiçek/mantar/çim tutamı dekorları, fener (gece ışık verir) ve sandık kamp detayları; oyuncu: hasır şapka, atkı, sırt çantası.
- **Ses:** `tools/make_audio.py` numpy ile döngüsel (wrap-around) sentez yapar: gündüz 84 BPM sıcak kalimba+pad, gece 60 BPM Am9-Fmaj7-Dm9-Em7 pad + çan, Rot gecesi karmaşık akortlu drone + kalp atışı.
- **Komut satırı anahtarları:** `-autostart` (doğrudan başla), `-mode rot`, `-en`, `-shots <klasör>`, `-selftest`, `-persisttest`, `-savedir <klasör>`, `-logFile <dosya>`.

## Bu prototipte henüz olmayanlar (sonraki adımlar)

- **pixelfx entegrasyonu** (MIT lisanslı 244 efekt — patlama, toz, yıldız, kelebek, mevsim geçişleri; henüz bağlanmadı)
- Kendi müzik dosyanı oyuna verip çalma (şu an müzik sentezlenmiş döngülerden geliyor)
- Mevsimler ve hava olayları; daha fazla ekin türü; yemek pişirme / tezgâh tarifleri
- NPC / hayvanlar, balık tutma, mağara; kamp seviyesi ve kalıcı koleksiyon
- Birden fazla kayıt slotu / ekran görüntüsüyle kayıt önizlemesi
- Telefon (dokunmatik) desteği, oyun kolu
