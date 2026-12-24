using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public enum GameState { Title, Playing, Sleeping, Summary, Paused }
    public enum Lang { TR = 0, EN = 1 }
    public enum ObjType : byte { None, Tree, Stump, Rock, RockSmall, Bush, BushPicked, Fence, Campfire, Tent, Workbench, Lantern, Crate }
    public enum Terrain : byte { Grass, Tilled, Water, Path }
    public enum Tool : byte { Hoe, Seed, Water, Gather, Axe }
    public enum BuildKind : byte { None, Fence, Campfire, Tent, Workbench }

    public static class Cfg
    {
        public const int N = 256;
        public const int Border = 6;
        public const float ElevStep = 0.65f;
        public const float LakeBedY = -0.55f;
        public const float WaterY = -0.22f;
        public const float MaxStep = 0.48f;
        public const float TopDownPitch = 45f;
        public const float CamYawDefault = 0f;
        public const float CamFov = 34f;
        public const int RTW = 640, RTH = 360;

        public static float LevelY(int h) { return h <= 0 ? LakeBedY : (h - 1) * ElevStep; }

        public const float Dawn = 6f, Dusk = 20f;
        public const float DayStart = 8f;
        public const float DayLength = 170f;   // 06:00 - 20:00 arasi gercek saniye
        public const float NightLength = 100f; // 20:00 - 06:00 arasi gercek saniye

        public const int MaxHp = 5;
        public const int StartSeeds = 8;
        public const float Reach = 2.45f;
        public const float BuildReach = 3.4f;
        public const float WalkSpeed = 4.1f;
        public const float SprintSpeed = 5.5f;

        // ---- HD-2D Perspektif kamera (sabit yaw=0, genis scroll zoom)
        public const float ZoomMin = 8.5f;
        public const float ZoomMax = 30.0f;
        public const float CamDistDefault = 15.5f;
        public const float CamDistance = 15.5f;
        public const float CamPitchClose = 41f;
        public const float CamPitchFar = 52f;
        public const float DashCooldown = 0.75f;
        public const float DashInvuln = 0.22f;
        public const float DashDuration = 0.16f;
        public const float DashSpeed = 21.25f;   // ~3.4 tile / 0.16s
        public const float CleaveRange = 2.25f;
        public const float CleaveArc = 130f;
        public const float SlashDuration = 0.14f;
        public const float HitStopTime = 0.035f;
        public const float ComboWindow = 0.55f;
        public const float SwingCd = 0.34f;

        public static readonly Vector3 CampCenter = new Vector3(0.5f, 0f, 0.5f);
        public static readonly Vector2Int CampCell = new Vector2Int(N / 2, N / 2);

        // Temel renkler
        public static readonly Color GrassDark = Hex("32703a");
        public static readonly Color GrassLight = Hex("569a4a");
        public static readonly Color DirtDark = Hex("6b5138");
        public static readonly Color DirtLight = Hex("80633f");
        public static readonly Color SoilDry = Hex("8a6238");
        public static readonly Color SoilWet = Hex("523624");
        public static readonly Color UnderPlane = Hex("16301f");

        public static Color Hex(string h)
        {
            Color c;
            ColorUtility.TryParseHtmlString("#" + h, out c);
            return c;
        }

        public static Color Mul(Color c, float f)
        {
            return new Color(c.r * f, c.g * f, c.b * f, c.a);
        }

        public static float Hash01(int x, int y, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + salt * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        public static Vector3 CellCenter(int ix, int iz)
        {
            return new Vector3(ix - N * 0.5f + 0.5f, 0f, iz - N * 0.5f + 0.5f);
        }

        public static Vector2Int CellOf(Vector3 p)
        {
            return new Vector2Int(Mathf.FloorToInt(p.x + N * 0.5f), Mathf.FloorToInt(p.z + N * 0.5f));
        }

        public static BuildKind BuildAt(int i)
        {
            switch (i) { case 0: return BuildKind.Fence; case 1: return BuildKind.Campfire; case 2: return BuildKind.Tent; default: return BuildKind.Workbench; }
        }

        public static int BuildIndex(BuildKind k)
        {
            switch (k) { case BuildKind.Fence: return 0; case BuildKind.Campfire: return 1; case BuildKind.Tent: return 2; case BuildKind.Workbench: return 3; default: return -1; }
        }

        public static int WoodCost(BuildKind k)
        {
            switch (k) { case BuildKind.Fence: return 2; case BuildKind.Campfire: return 4; case BuildKind.Tent: return 6; case BuildKind.Workbench: return 6; default: return 0; }
        }

        public static int StoneCost(BuildKind k)
        {
            switch (k) { case BuildKind.Campfire: return 2; case BuildKind.Workbench: return 4; default: return 0; }
        }

        public static int FiberCost(BuildKind k)
        {
            switch (k) { case BuildKind.Tent: return 4; default: return 0; }
        }

        public static bool IsStructure(ObjType o)
        {
            return o == ObjType.Fence || o == ObjType.Campfire || o == ObjType.Tent || o == ObjType.Workbench;
        }

        public static bool IsInteractable(ObjType o)
        {
            return o == ObjType.Campfire || o == ObjType.Tent || o == ObjType.Workbench;
        }
    }

    public static class Loc
    {
        public static Lang Cur = Lang.TR;

        static readonly Dictionary<string, string[]> S = new Dictionary<string, string[]>
        {
            {"title", new[]{"FİLİZ", "FILIZ"}},
            {"subtitle", new[]{"sakin bir hayat simülasyonu", "a cozy little life sim"}},
            {"mode_chill", new[]{"Huzurlu", "Peaceful"}},
            {"mode_chill_desc", new[]{"Sadece sen, toprak ve mevsimler. Gece huzurla iner; kimse kapını çalmaz.", "Just you, the soil and the seasons. Night falls gently; nobody knocks on your door."}},
            {"mode_rot", new[]{"Rotlu", "The Rot"}},
            {"mode_rot_desc", new[]{"Gece karanlıkta bir şeyler kıpırdar. Çit çek, ateşi yak, kampını koru — ama merak etme, ölmek yok.", "Something stirs in the dark. Build fences, light fires, protect your camp — but don't worry, you can't really die."}},
            {"start", new[]{"Başla", "Start"}},
            {"controls_title", new[]{"Kontroller", "Controls"}},
            {"ctrl_line1", new[]{"WASD: Yürü (Shift: koş) · Sol tık: aleti uygula, uzaktaysa yürü · Tekerlek: Zoom", "WASD: Move (Shift: sprint) · LMB: use tool, walk if far · Wheel: Zoom"}},
            {"ctrl_line2", new[]{"Boşluk: Atıl · F: Önündeki hücreye uygula · E: Etkileşim · 1-5 / Shift+tekerlek: Alet · B: İnşa · Esc: Menü", "Space: Dash · F: Use on facing tile · E: Interact · 1-5 / Shift+wheel: Tool · B: Build · Esc: Menu"}},
            {"title_hint", new[]{"Bir mod seç ve Enter'a bas", "Pick a mode and press Enter"}},

            {"day", new[]{"Gün {0}", "Day {0}"}},
            {"phase_day", new[]{"Gündüz", "Day"}},
            {"phase_night", new[]{"Gece", "Night"}},
            {"res_wood", new[]{"Odun", "Wood"}},
            {"res_stone", new[]{"Taş", "Stone"}},
            {"res_fiber", new[]{"Lif", "Fiber"}},
            {"res_seed", new[]{"Tohum", "Seed"}},
            {"res_crop", new[]{"Kabak", "Pumpkin"}},

            {"tool_0", new[]{"Çapa", "Hoe"}},
            {"tool_1", new[]{"Tohum", "Seed"}},
            {"tool_2", new[]{"Sula", "Water"}},
            {"tool_3", new[]{"Topla", "Gather"}},
            {"tool_4", new[]{"Alet", "Tool"}},
            {"tool_0_desc", new[]{"Çayırı sürer, toprağı ekime hazırlar", "Tills grass into farm soil"}},
            {"tool_1_desc", new[]{"Sürülmüş toprağa tohum eker", "Plants seeds on tilled soil"}},
            {"tool_2_desc", new[]{"Ekinleri sular; sulanan ekin sabaha büyür", "Waters crops; watered crops grow overnight"}},
            {"tool_3_desc", new[]{"Olgun kabağı ve çalıları toplar", "Harvests ripe pumpkins and bushes"}},
            {"tool_4_desc", new[]{"Ağaç keser, taş kırar, Rot'a vurur", "Chops trees, breaks rocks, hits the Rot"}},
            {"build_title", new[]{"İNŞA", "BUILD"}},
            {"build_sub", new[]{"Kapat: B veya sağ tık", "Close: B or right click"}},
            {"build_place", new[]{"Sol tık: yerleştir", "Left click: place"}},
            {"b_0", new[]{"Çit", "Fence"}},
            {"b_1", new[]{"Şenlik Ateşi", "Campfire"}},
            {"b_2", new[]{"Çadır", "Tent"}},
            {"b_3", new[]{"Tezgâh", "Workbench"}},

            {"t_wood", new[]{"+{0} Odun", "+{0} Wood"}},
            {"t_stone", new[]{"+{0} Taş", "+{0} Stone"}},
            {"t_fiber", new[]{"+{0} Lif", "+{0} Fiber"}},
            {"t_harvest", new[]{"+{0} Kabak, +{1} Tohum", "+{0} Pumpkin, +{1} Seed"}},
            {"t_tree_down", new[]{"Ağaç devrildi · +1 Odun", "Tree felled · +1 Wood"}},
            {"t_rock_down", new[]{"Taş parçalandı · +1 Taş", "Rock shattered · +1 Stone"}},
            {"t_placed", new[]{"{0} kuruldu", "{0} built"}},
            {"t_day", new[]{"Gün {0} · Gün doğdu", "Day {0} · Sunrise"}},
            {"t_rot_kill", new[]{"Rot püskürtüldü", "Rot repelled"}},
            {"t_rain_water", new[]{"Yağmur ekili toprağı suladı!", "Rain watered your crops!"}},
            {"w_sunny", new[]{"Güneşli", "Sunny"}},
            {"w_breezy", new[]{"Esintili", "Breezy"}},
            {"w_rainy", new[]{"Yağmurlu", "Rainy"}},
            {"w_stormy", new[]{"Fırtınalı", "Stormy"}},

            {"f_far", new[]{"Çok uzak — biraz yaklaş", "Too far — get closer"}},
            {"f_no_path", new[]{"Oraya yürüyemem", "Can't walk there"}},
            {"click_walk", new[]{"Sol tık: yürü ve uygula · Shift+tık: sadece yürü", "LMB: walk & use · Shift+LMB: walk only"}},
            {"hint_br_1", new[]{"Space: Atıl · Tekerlek: Zoom · Sağ tık: İptal", "Space: Dash · Wheel: Zoom · RMB: Cancel"}},
            {"hint_br_2", new[]{"Sol tık: Uygula · F: Kullan · E: Etkileşim · B: İnşa · Esc: Menü", "LMB: Use · F: Tool · E: Interact · B: Build · Esc: Menu"}},
            {"cam_btn", new[]{"Kamera ±", "Zoom ±"}},
            {"hud_dash", new[]{"Atıl", "Dash"}},
            {"hud_dash_ready", new[]{"Hazır", "Ready"}},
            {"f_seed_empty", new[]{"Tohumun kalmadı", "You're out of seeds"}},
            {"f_need_soil", new[]{"Önce çapayla toprağı sür", "Till the soil with the hoe first"}},
            {"f_need_grass", new[]{"Burada çayır yok", "No grass here"}},
            {"f_already_water", new[]{"Zaten sulanmış", "Already watered"}},
            {"f_mature_water", new[]{"Olgun kabak toplanmayı bekliyor", "The ripe pumpkin is waiting to be picked"}},
            {"f_not_ready", new[]{"Henüz olgunlaşmadı — sula ve uyu", "Not ripe yet — water it and sleep"}},
            {"f_bush_wait", new[]{"Çalı dinleniyor, birkaç güne yeniden ürün verir", "The bush is resting; it will regrow in a few days"}},
            {"f_tool_none", new[]{"Burada kullanacak bir şey yok", "Nothing to use the tool on here"}},
            {"f_no_resource", new[]{"Kaynak yetmiyor", "Not enough resources"}},
            {"f_blocked", new[]{"Buraya kuramazsın", "Can't build here"}},
            {"ok_yes", new[]{"uygun", "ok"}},
            {"ok_no", new[]{"olmaz", "no"}},

            {"continue_day", new[]{"Devam Et · Gün {0}", "Continue · Day {0}"}},
            {"new_game", new[]{"Yeni Oyun", "New Game"}},
            {"title_hint_save", new[]{"Enter: devam et · Yeni oyun için bir mod kartı seçip Yeni Oyun'a bas", "Enter: continue · To start over pick a mode card and press New Game"}},
            {"save_btn", new[]{"Kaydet", "Save"}},
            {"saved_toast", new[]{"Kaydedildi · Gün {0}", "Saved · Day {0}"}},
            {"loaded_toast", new[]{"Kayıt yüklendi · Gün {0}", "Save loaded · Day {0}"}},
            {"music_vol", new[]{"Müzik", "Music"}},
            {"sfx_vol", new[]{"Efektler", "Effects"}},
            {"fullscreen", new[]{"Tam Ekran", "Fullscreen"}},
            {"retro_pixel", new[]{"Retro Piksel", "Retro Pixel"}},
            {"on", new[]{"Açık", "On"}},
            {"off", new[]{"Kapalı", "Off"}},

            {"h_grass", new[]{"Çayır", "Grass"}},
            {"h_path", new[]{"Toprak yol", "Dirt path"}},
            {"h_water", new[]{"Su — yürünemez", "Water — not walkable"}},
            {"h_tilled", new[]{"Sürülmüş toprak", "Tilled soil"}},
            {"h_tilled_water", new[]{"Sürülmüş toprak (sulanmış)", "Tilled soil (watered)"}},
            {"h_crop", new[]{"Kabak · Filiz {0}/3", "Pumpkin · Sprout {0}/3"}},
            {"h_crop_water", new[]{"Kabak · Filiz {0}/3 (sulanmış)", "Pumpkin {0}/3 · watered"}},
            {"h_crop_dry", new[]{"Kabak · Filiz {0}/3 (susuz — büyümez)", "Pumpkin {0}/3 · dry (won't grow)"}},
            {"h_crop_ready", new[]{"Kabak · Olgun! Topla (E veya sol tık)", "Pumpkin · Ripe! Harvest (E or click)"}},
            {"h_tree", new[]{"Ağaç · Aletle kes (3 vuruş)", "Tree · Chop with tool (3 hits)"}},
            {"h_rock", new[]{"Kaya · Aletle kır (3 vuruş)", "Rock · Break with tool (3 hits)"}},
            {"h_bush", new[]{"Çalı · Topla ile lif topla", "Bush · Gather fiber with Gather"}},
            {"h_bush_picked", new[]{"Çalı (dinleniyor)", "Bush (resting)"}},
            {"h_stump", new[]{"Kütük · birkaç güne yeniden yeşerir", "Stump · will regrow in a few days"}},
            {"h_pebble", new[]{"Çakıl · birkaç güne kaya olur", "Pebble · will become a rock in a few days"}},
            {"h_tent", new[]{"Çadır · Uyu (E)", "Tent · Sleep (E)"}},
            {"h_campfire", new[]{"Şenlik Ateşi · Isın (E)", "Campfire · Warm up (E)"}},
            {"h_workbench", new[]{"Tezgâh · İncele (E)", "Workbench · Inspect (E)"}},

            {"m_campfire", new[]{"Ateşin başı sıcacık.", "Nice and warm by the fire."}},
            {"m_workbench", new[]{"Tezgâh: yeni tarifler yakında eklenecek.", "Workbench: new recipes coming soon."}},
            {"m_ko", new[]{"Bayıldın... ama kamp seni geri getirdi. Hiçbir şey kaybolmadı.", "You collapsed... but camp brought you back. Nothing was lost."}},

            {"paused", new[]{"Duraklatıldı", "Paused"}},
            {"resume", new[]{"Devam", "Resume"}},
            {"restart", new[]{"Baştan Başla", "Restart"}},
            {"to_title", new[]{"Ana Menü", "Main Menu"}},
            {"quit", new[]{"Çıkış", "Quit"}},
            {"lang_btn", new[]{"Dil: Türkçe", "Language: English"}},

            {"summary_title", new[]{"Gün {0} · Gün doğdu", "Day {0} · Sunrise"}},
            {"summary_grown", new[]{"Büyüyen ekin: {0}", "Crops that grew: {0}"}},
            {"summary_matured", new[]{"Olgunlaşan kabak: {0}", "Pumpkins that ripened: {0}"}},
            {"summary_dry", new[]{"{0} ekin susuz kaldı, büyümedi.", "{0} crops stayed dry and didn't grow."}},
            {"summary_rot", new[]{"Püskürtülen Rot: {0}", "Rot repelled: {0}"}},
            {"summary_rest", new[]{"Suya doyan ekinler sabaha büyüdü.", "Watered crops grew overnight."}},
            {"wake", new[]{"Uyan", "Wake up"}},
            {"sleeping", new[]{"Uykuya dalıyorsun...", "Drifting off to sleep..."}},

            // ---- Roguelite (Megabonk x Hades)
            {"rl_title", new[]{"FİLİZ: ROT SURVIVORS", "FILIZ: ROT SURVIVORS"}},
            {"rl_subtitle", new[]{"hızlı aksiyon · sürüleri biç · seviye atla · efsane build kur", "fast action · shred hordes · level up · build crazy synergies"}},
            {"rl_card_1", new[]{"Hibrit Kılıç & Dash", "Hybrid Blade & Dash"}},
            {"rl_card_1_d", new[]{"Otomatik veya sol tıkla kılıç savur; Space ile saldırılardan sıyrıl.", "Auto-slash or click to cleave; Space to dash through danger."}},
            {"rl_card_2", new[]{"6 Evrimleşen Silah", "6 Evolving Weapons"}},
            {"rl_card_2_d", new[]{"Dönen Tırpanlar, Zincir Şimşek, Ateş Topu, Bumerang ve Şok Dalgası!", "Orbiting Scythes, Chain Lightning, Fireballs, Boomerangs & Novas!"}},
            {"rl_card_3", new[]{"Tapınak, Boss & Kasılma", "Shrines, Bosses & Meta"}},
            {"rl_card_3_d", new[]{"Güç tapınaklarını doldur, Boss'ları devir, altınla kalıcı güçlen!", "Charge valley shrines, defeat Bosses, spend gold on permanent power!"}},
            {"rl_bank", new[]{"Kasa: {0}", "Bank: {0}"}},
            {"rl_best_k", new[]{"Rekor: {0} Leş", "Best: {0} Kills"}},
            {"rl_best_t", new[]{"En Uzun: {0}", "Best: {0}"}},
            {"rl_play", new[]{"SAVAŞA BAŞLA", "START RUN"}},
            {"rl_meta_btn", new[]{"KALICI GÜÇLENDİRMELER", "PERMANENT UPGRADES"}},
            {"rl_meta_title", new[]{"KALICI GÜÇLENDİRMELER", "PERMANENT UPGRADES"}},
            {"close_btn", new[]{"Kapat", "Close"}},
            {"rl_buy_cost", new[]{"Al · {0}g", "Buy · {0}g"}},
            {"rl_ctrl_1", new[]{"WASD: Hareket · Fare: 360° Bak · Space: Zıpla/Çift Zıpla · Shift/Ctrl: Kay & Bonk Slam", "WASD: Move · Mouse: 360° Look · Space: Jump/Double-Jump · Shift/Ctrl: Slide & Bonk Slam"}},
            {"rl_ctrl_2", new[]{"Kayarken Space = Slide-Hop Hız Zinciri · Havada Ctrl/Sağ Tık = MEGABONK Slam · Tab: İmleç", "Slide + Space = Slide-Hop Momentum · Mid-Air Ctrl/RMB = MEGABONK Slam · Tab: Cursor"}},
            {"rl_hud_hint", new[]{"WASD · Fare: 360° · Space: Zıpla/Slide-Hop · Shift/Ctrl: Kay / Bonk Slam · Tab: İmleç · Esc: Menü", "WASD · Mouse: 360° · Space: Jump/Slide-Hop · Shift/Ctrl: Slide / Bonk Slam · Tab: Cursor · Esc: Menu"}},
            {"hud_jump", new[]{"Zıpla {0}/{1}", "Jump {0}/{1}"}},
            {"rl_wave", new[]{"DALGA {0}", "WAVE {0}"}},
            {"rl_boss_name", new[]{"ORMAN HÜKÜMDARI · BOSS", "FOREST OVERLORD · BOSS"}},
            {"rl_combo", new[]{"KOMBO!", "COMBO!"}},
            {"rl_auto_on", new[]{"Oto-Saldırı: AÇIK (T)", "Auto-Atk: ON (T)"}},
            {"rl_auto_off", new[]{"Oto-Saldırı: KAPALI (T)", "Auto-Atk: OFF (T)"}},
            {"cam_zoom", new[]{"Kamera ±", "Camera ±"}},
            {"rl_shrine_charging", new[]{"GÜÇ TAPINAĞI DOLUYOR...", "CHARGING POWER SHRINE..."}},
            {"rl_ptr_shrine", new[]{"TAPINAK", "SHRINE"}},
            {"rl_ptr_chest", new[]{"SANDIK", "CHEST"}},
            {"rl_ptr_mag", new[]{"MIKNATIS", "MAGNET"}},
            {"draft_title", new[]{"SEVİYE ATLADIN!", "LEVEL UP!"}},
            {"draft_shrine", new[]{"GÜÇ TAPINAĞI ÖDÜLÜ!", "POWER SHRINE BOON!"}},
            {"draft_chest", new[]{"HAZİNE SANDIĞI!", "TREASURE CHEST!"}},
            {"draft_sub", new[]{"Build'ini güçlendirmek için bir kart seç (1 / 2 / 3)", "Choose one upgrade card for your build (1 / 2 / 3)"}},
            {"draft_pick_key", new[]{"SEÇ [{0}]", "PICK [{0}]"}},
            {"draft_reroll", new[]{"Kartları Yenile (R) · {0} Altın", "Reroll Cards (R) · {0} Gold"}},
            {"rar_0", new[]{"YAYGIN", "COMMON"}},
            {"rar_1", new[]{"NADİR", "RARE"}},
            {"rar_2", new[]{"DESTANSI", "EPIC"}},
            {"rar_3", new[]{"EFSANEVİ", "LEGENDARY"}},
            {"c_new_wep", new[]{"YENİ SİLAH!", "NEW WEAPON!"}},
            {"c_lv_up", new[]{"SEVİYE {0} → {1}", "LEVEL {0} → {1}"}},
            {"c_bonus_val", new[]{"+{0} GÜÇLENDİRME", "+{0} BOOST"}},

            {"c_w_sunblade", new[]{"Güneş Kılıcı", "Sunblade"}},
            {"c_w_sunblade_d", new[]{"Ana kılıç hasarını ve alanını büyütür. Lv 3+'ta her vuruşta delici enerji dalgası fırlatır!", "Boosts primary sword damage & arc. Lv 3+ fires piercing energy waves!"}},
            {"c_w_scythes", new[]{"Dönen Tırpanlar", "Orbiting Scythes"}},
            {"c_w_scythes_d", new[]{"Etrafında hızla dönen parlayan tırpanlar yaklaşan tüm sürüleri biçer.", "Spinning glowing blades orbit you and shred approaching swarms."}},
            {"c_w_lightning", new[]{"Zincir Şimşek", "Chain Lightning"}},
            {"c_w_lightning_d", new[]{"En yakın yaratığa yıldırım indirip çevredeki hedeflere zincirleme sıçrar.", "Zaps nearby monsters and arcs across multiple enemies."}},
            {"c_w_fireball", new[]{"Ateş Topu", "Fireball Barrage"}},
            {"c_w_fireball_d", new[]{"Sürülerin ortasına patlayan ateş topları fırlatır, geniş alan hasarı verir.", "Launches explosive fireballs that blast clusters with knockback."}},
            {"c_w_boomerang", new[]{"Bumerang Balta", "Bouncing Boomerang"}},
            {"c_w_boomerang_d", new[]{"Düşman hattını delip geçen ve sana geri dönen dönen altın baltalar atar.", "Hurls piercing golden axes that curve back through the horde."}},
            {"c_w_shockwave", new[]{"Şok Dalgası", "Shockwave Nova"}},
            {"c_w_shockwave_d", new[]{"Düzenli olarak etrafında mor şok dalgası patlatıp herkesi savurur.", "Periodically blasts a purple nova ring slamming nearby foes back."}},

            {"c_s_dmg", new[]{"Kudret Mührü", "Power Sigil"}},
            {"c_s_dmg_d", new[]{"Tüm silahların ve saldırıların hasarını +%{0} artırır.", "Increases all weapon and slash damage by +{0}%."}},
            {"c_s_spd", new[]{"Fırtına Hızı", "Frenzy Tempo"}},
            {"c_s_spd_d", new[]{"Saldırı ve silah ateşleme hızını +%{0} hızlandırır.", "Boosts attack and weapon fire rate by +{0}%."}},
            {"c_s_move", new[]{"Rüzgar Çizmesi", "Wind Boots"}},
            {"c_s_move_d", new[]{"Yürüme hızını +%{0} artırır ve Dash bekleme süresini kısaltır.", "Increases movement speed by +{0}% and trims Dash cooldown."}},
            {"c_s_crit", new[]{"Keskin Göz", "Keen Edge"}},
            {"c_s_crit_d", new[]{"Kritik şansını +%{0} ve kritik hasar çarpanını artırır.", "Adds +{0}% critical chance and higher critical damage."}},
            {"c_s_mag", new[]{"Öz Mıknatısı", "Soul Magnet"}},
            {"c_s_mag_d", new[]{"XP ve Altın çekim alanını +%{0}, XP kazancını +%10 artırır.", "Expands pickup magnet radius by +{0}% and +10% XP gain."}},
            {"c_s_hp", new[]{"Yaşam Özü", "Vitality Heart"}},
            {"c_s_hp_d", new[]{"Maksimum canı +{0} artırır ve hemen iyileştirir.", "Grants +{0} Max HP and restores health immediately."}},
            {"c_s_proj", new[]{"Çoklu Atış", "Multishot"}},
            {"c_s_proj_d", new[]{"Tüm menzilli ve dönen silahlara +{0} ekstra mermi/hedef ekler!", "Adds +{0} extra projectile or chain target to weapons!"}},
            {"c_s_leech", new[]{"Vampir Özü", "Vampiric Leech"}},
            {"c_s_leech_d", new[]{"Yaratık kestiğinde +%{0} şansla 1 Can yenilersin.", "Adds +{0}% chance on kill to restore 1 HP."}},
            {"c_s_dash", new[]{"Patlayıcı Atılma", "Dash Bomb"}},
            {"c_s_dash_d", new[]{"Space ile atıldığında arkanda patlayan ateş dalgası bırakır!", "Dashing triggers a fiery shockwave blast behind you!"}},
            {"c_s_over", new[]{"Aşırı Yüklenme", "Overdrive"}},
            {"c_s_over_d", new[]{"+%22 Hasar, +%18 Saldırı Hızı ve +%10 Hareket Hızı!", "+22% Damage, +18% Attack Speed, and +10% Move Speed!"}},

            {"m_stat_0", new[]{"Keskin Kılıç", "Forged Blade"}},
            {"m_stat_0_d", new[]{"Her seviyede +%12 kalıcı temel hasar.", "+12% permanent base damage per rank."}},
            {"m_stat_1", new[]{"Çelik Zırh", "Iron Vitality"}},
            {"m_stat_1_d", new[]{"Her seviyede +1 kalıcı Maksimum Can.", "+1 permanent Max HP per rank."}},
            {"m_stat_2", new[]{"Rüzgar Adımı", "Swift Stride"}},
            {"m_stat_2_d", new[]{"Her seviyede +%6 hız ve -%8 Dash bekleme süresi.", "+6% move speed & -8% Dash cooldown per rank."}},
            {"m_stat_3", new[]{"Bilgelik Mıknatısı", "Soul Harvester"}},
            {"m_stat_3_d", new[]{"Her seviyede +%12 XP ve +%18 mıknatıs alanı.", "+12% XP gain & +18% magnet range per rank."}},
            {"m_stat_4", new[]{"Şans Yıldızı", "Lucky Star"}},
            {"m_stat_4_d", new[]{"Her seviyede +%5 Kritik ve daha nadir kart şansı.", "+5% Crit chance & rarer upgrade drafts per rank."}},
            {"m_stat_5", new[]{"Altın Bereketi", "Golden Greed"}},
            {"m_stat_5_d", new[]{"Her seviyede +%20 daha fazla Altın kazan.", "+20% bonus Gold earned per rank."}},

            {"t_magnet_all", new[]{"MIKNATIS! Vadideki tüm XP ve Altınlar çekiliyor!", "MAGNET! Vacuuming every XP gem & Gold across the valley!"}},
            {"t_shrine_done", new[]{"Güç Tapınağı tamamlandı! +2 Can & +25 Altın!", "Power Shrine charged! +2 HP & +25 Gold!"}},
            {"t_chest_loot", new[]{"Hazine Sandığı açıldı! +1 Can & +35 Altın!", "Treasure Chest opened! +1 HP & +35 Gold!"}},
            {"t_elite_spawn", new[]{"ELİT CANAVAR BELİRDİ! Sandık düşürür!", "ELITE MONSTER APPEARED! Drops a Treasure Chest!"}},
            {"t_boss_spawn", new[]{"ORMAN HÜKÜMDARI UYANDI! (BOSS)", "FOREST OVERLORD AWAKENED! (BOSS)"}},
            {"t_boss_down", new[]{"BOSS YENİLDİ! Dev ganimet sandığı düştü!", "BOSS DEFEATED! Massive treasure dropped!"}},
            {"rl_win_title", new[]{"VADİ KURTULDU!", "VALLEY CONQUERED!"}},
            {"rl_win_sub", new[]{"Sürüleri ezip geçtin! Kazandığın altınlar kasana eklendi.", "You crushed the horde! Gold banked for permanent upgrades."}},
            {"rl_lose_title", new[]{"KOŞU SONA ERDİ", "RUN ENDED"}},
            {"rl_lose_sub", new[]{"Altınların güvende — kalıcı güçlendirme alıp daha sert dön!", "Your gold is banked — upgrade permanently and strike back!"}},
            {"rl_st_time", new[]{"Hayatta Kalma", "Time Survived"}},
            {"rl_st_wave", new[]{"Ulaşılan Dalga", "Wave Reached"}},
            {"rl_st_level", new[]{"Seviye", "Level"}},
            {"rl_st_kills", new[]{"Kesilen Yaratık", "Monsters Slain"}},
            {"rl_st_combo", new[]{"En Yüksek Kombo", "Max Combo"}},
            {"rl_st_gold", new[]{"Kazanılan Altın", "Gold Banked"}},
            {"rl_gold_word", new[]{"Altın", "Gold"}},
            {"rl_retry", new[]{"TEKRAR OYNA", "PLAY AGAIN"}},
            {"rl_to_meta", new[]{"GÜÇLENDİRME DÜKKÂNI", "UPGRADE SHOP"}},
            {"rl_dps_title", new[]{"SİLAH HASAR & DPS DAĞILIMI", "WEAPON DAMAGE & DPS BREAKDOWN"}},

            // 3 Playable Heroes
            {"rl_pick_hero", new[]{"KAHRAMANINI SEÇ", "CHOOSE YOUR HERO"}},
            {"h_ranger_n", new[]{"Filiz", "Filiz"}},
            {"h_ranger_r", new[]{"Güneş Korucusu", "Sun Ranger"}},
            {"h_ranger_p", new[]{"2x Atılma (Dash) şarjı, +%14 Kritik şansı ve dengeli çeviklik!", "2x Dash charges, +14% Crit chance & agile balanced speed!"}},
            {"h_mage_n", new[]{"Kıvılcım", "Spark"}},
            {"h_mage_r", new[]{"Fırtına Büyücüsü", "Storm Mage"}},
            {"h_mage_p", new[]{"Zincir Şimşek ile başlar. +%25 Saldırı Hızı, +%30 Mıknatıs, -1 Can.", "Starts with Chain Lightning. +25% Atk Speed, +30% Magnet, -1 HP."}},
            {"h_knight_n", new[]{"Demir", "Ironclad"}},
            {"h_knight_r", new[]{"Kızıl Şövalye", "Crimson Knight"}},
            {"h_knight_p", new[]{"Dönen Tırpan ile başlar. +3 Can, +%22 Hasar ve Dikenli Zırh patlaması!", "Starts with Orbiting Scythes. +3 HP, +22% Damage & Thorns Nova!"}},

            // Mythic Weapon Evolutions (Lv 5 -> Lv 6)
            {"rar_4", new[]{"MİTİK EVRİM ★", "MYTHIC EVOLUTION ★"}},
            {"c_evo_badge", new[]{"★ UYANIŞ EVRİMİ (LV 6) ★", "★ AWAKENED EVOLUTION (LV 6) ★"}},
            {"e_w_sunblade", new[]{"Güneş Tutulması", "Solar Eclipse"}},
            {"e_w_sunblade_d", new[]{"360° kızıl-altın kılıç savuruşu ve her vuruşta 3 dev delici enerji dalgası!", "360° crimson-gold slash arc firing triple piercing solar waves!"}},
            {"e_w_scythes", new[]{"Hayalet Orak Fırtınası", "Phantom Reaper Storm"}},
            {"e_w_scythes_d", new[]{"6 kızıl orak çift hızda açılıp kapanarak ekranı biçer!", "6 blazing crimson scythes pulse in & out at double speed!"}},
            {"e_w_lightning", new[]{"Fırtına Yargısı", "Stormgod Judgment"}},
            {"e_w_lightning_d", new[]{"Gökten 8 hedefe dev yıldırımlar indirir ve her vuruşta şok halkası patlatır!", "Calls sky thunderbolts across 8 foes with shock rings on every hit!"}},
            {"e_w_fireball", new[]{"Meteor Tufanı", "Meteor Cataclysm"}},
            {"e_w_fireball_d", new[]{"3 dev meteor yağdırıp yanan kraterler ve devasa patlamalar açar!", "Launches triple blazing meteors leaving scorching blast craters!"}},
            {"e_w_boomerang", new[]{"Çakram Kasırgası", "Chakram Tempest"}},
            {"e_w_boomerang_d", new[]{"4 süper hızlı delici çakram sürülerin içinden fırtına gibi geçer!", "4 hyper-speed piercing chakrams tear back and forth through hordes!"}},
            {"e_w_shockwave", new[]{"Hiçlik Süpernovası", "Void Supernova"}},
            {"e_w_shockwave_d", new[]{"Devasa mor-altın süpernova patlamasıyla ekranı sallar ve düşmanları ezer!", "Massive violet-gold supernova ring obliterates surrounding swarms!"}},

            // 3 Distinct Bosses & Banners
            {"rl_boss_1", new[]{"KIZIL DOMUZ KRALI · BOSS", "CRIMSON BOAR KING · BOSS"}},
            {"rl_boss_2", new[]{"ZEHİRLİ MANTAR LORDU · BOSS", "TOXIC SPORE SOVEREIGN · BOSS"}},
            {"bn_boss_title", new[]{"⚠ BOSS YAKLAŞIYOR! ⚠", "⚠ BOSS INCOMING! ⚠"}},
            {"bn_boss_down", new[]{"★ BOSS ALT EDİLDİ! ★", "★ BOSS VANQUISHED! ★"}},
            {"bn_evo_title", new[]{"★ SİLAH EVRİMLEŞTİ! ★", "★ WEAPON AWAKENED! ★"}},
            {"bn_swarm_title", new[]{"⚠ SÜRÜ AKINI! ⚠", "⚠ SWARM AMBUSH! ⚠"}},
            {"bn_swarm_sub", new[]{"Çember daralıyor — Dash ile yar ve hayatta kal!", "The horde encircles you — Dash through to survive!"}},

            // Jackpot Chest Modal
            {"chest_jackpot_t", new[]{"HAZİNE SANDIĞI PATLADI!", "TREASURE JACKPOT!"}},
            {"chest_jackpot_s", new[]{"Efsane ganimetler build'ine anında eklendi!", "Epic loot instantly added to your build!"}},
            {"chest_claim", new[]{"TOPLA! [SPACE]", "CLAIM! [SPACE]"}},

            // Settings & Achievements
            {"ach_btn", new[]{"BAŞARIMLAR", "ACHIEVEMENTS"}},
            {"ach_title", new[]{"BAŞARIMLAR", "ACHIEVEMENTS"}},
            {"ach_unlocked", new[]{"★ BAŞARIM AÇILDI!", "★ ACHIEVEMENT UNLOCKED!"}},
            {"set_btn", new[]{"AYARLAR", "SETTINGS"}},
            {"set_title", new[]{"AYARLAR", "SETTINGS"}},
            {"set_shake", new[]{"Ekran Sarsıntısı", "Screen Shake"}},
            {"set_dmg", new[]{"Hasar Sayıları", "Damage Numbers"}},

            {"ach_0_t", new[]{"İlk Kan", "First Blood"}},
            {"ach_0_d", new[]{"Arenada ilk canavarını alt et.", "Slay your very first monster in the arena."}},
            {"ach_1_t", new[]{"Sürü Biçici", "Swarm Slayer"}},
            {"ach_1_d", new[]{"Tek koşuda 50 canavar kes.", "Slay 50 monsters in a single run."}},
            {"ach_2_t", new[]{"Kombo Ustası", "Combo Master"}},
            {"ach_2_d", new[]{"25x Kombo serisine ulaş.", "Reach a 25x kill combo streak."}},
            {"ach_3_t", new[]{"Uyanmış Güç", "Awakened Power"}},
            {"ach_3_d", new[]{"Herhangi bir silahı Lv 6 Mitik Evrime çıkar.", "Evolve any weapon to Level 6 Mythic form."}},
            {"ach_4_t", new[]{"Boss Avcısı", "Boss Hunter"}},
            {"ach_4_d", new[]{"Bir Dalga Boss'unu devir.", "Defeat any Wave Boss in combat."}},
            {"ach_5_t", new[]{"Tapınak Kaşifi", "Shrine Seeker"}},
            {"ach_5_d", new[]{"Tek koşuda 2 Güç Tapınağını doldur.", "Charge 2 Power Shrines in one run."}},
            {"ach_6_t", new[]{"Hazine Avcısı", "Treasure Fever"}},
            {"ach_6_d", new[]{"Tek koşuda 3 Hazine Sandığı aç.", "Open 3 Treasure Chests in one run."}},
            {"ach_7_t", new[]{"Durdurulamaz", "Unstoppable"}},
            {"ach_7_d", new[]{"Tek koşuda Seviye 10'a ulaş.", "Reach Level 10 in a single run."}},
            {"ach_8_t", new[]{"Vadi Kurtarıcısı", "Valley Savior"}},
            {"ach_8_d", new[]{"Bir Roguelite koşusunu zaferle tamamla.", "Complete a Roguelite run in victory."}},
            {"ach_9_t", new[]{"Yeni Kahraman", "Hero Collector"}},
            {"ach_9_d", new[]{"Kıvılcım veya Demir ile bir koşu başlat.", "Start a run as Storm Mage or Crimson Knight."}},
        };

        public static string T(string key)
        {
            string[] v;
            if (S.TryGetValue(key, out v)) return v[(int)Cur];
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }
    }
}
