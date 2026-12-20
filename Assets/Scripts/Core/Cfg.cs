using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public enum GameState { Title, Playing, Sleeping, Summary, Paused }
    public enum Lang { TR = 0, EN = 1 }
    public enum ObjType : byte { None, Tree, Stump, Rock, RockSmall, Bush, BushPicked, Fence, Campfire, Tent, Workbench, Lantern, Crate, Sprinkler, Cabin, Farmhouse, Planter, Bench, Well, Pier, CaveEntrance }
    public enum Terrain : byte { Grass, Tilled, Water, Path }
    public enum Tool : byte { Hoe, Seed, Water, Gather, Axe }
    public enum BuildKind : byte { None, Fence, Campfire, Tent, Workbench, Sprinkler, Lantern, Planter, Bench, Well, Crate, Pier }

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

        public const int BuildMenuCount = 8;

        public static BuildKind BuildAt(int i)
        {
            switch (i)
            {
                case 0: return BuildKind.Fence;
                case 1: return BuildKind.Campfire;
                case 2: return BuildKind.Lantern;
                case 3: return BuildKind.Planter;
                case 4: return BuildKind.Bench;
                case 5: return BuildKind.Sprinkler;
                case 6: return BuildKind.Well;
                case 7: return BuildKind.Pier;
                default: return BuildKind.Workbench;
            }
        }

        public static int BuildIndex(BuildKind k)
        {
            switch (k)
            {
                case BuildKind.Fence: return 0;
                case BuildKind.Campfire: return 1;
                case BuildKind.Lantern: return 2;
                case BuildKind.Planter: return 3;
                case BuildKind.Bench: return 4;
                case BuildKind.Sprinkler: return 5;
                case BuildKind.Well: return 6;
                case BuildKind.Pier: return 7;
                case BuildKind.Tent: return 8;
                case BuildKind.Workbench: return 9;
                case BuildKind.Crate: return 10;
                default: return -1;
            }
        }

        public static int WoodCost(BuildKind k)
        {
            switch (k)
            {
                case BuildKind.Fence: return 2;
                case BuildKind.Campfire: return 4;
                case BuildKind.Tent: return 6;
                case BuildKind.Workbench: return 6;
                case BuildKind.Sprinkler: return 4;
                case BuildKind.Lantern: return 3;
                case BuildKind.Planter: return 3;
                case BuildKind.Bench: return 4;
                case BuildKind.Well: return 4;
                case BuildKind.Crate: return 6;
                case BuildKind.Pier: return 4;
                default: return 0;
            }
        }

        public static int StoneCost(BuildKind k)
        {
            switch (k)
            {
                case BuildKind.Campfire: return 2;
                case BuildKind.Workbench: return 4;
                case BuildKind.Sprinkler: return 4;
                case BuildKind.Lantern: return 2;
                case BuildKind.Well: return 6;
                case BuildKind.Crate: return 2;
                default: return 0;
            }
        }

        public static int FiberCost(BuildKind k)
        {
            switch (k)
            {
                case BuildKind.Tent: return 4;
                case BuildKind.Planter: return 2;
                default: return 0;
            }
        }

        public static bool IsStructure(ObjType o)
        {
            return o == ObjType.Fence || o == ObjType.Campfire || o == ObjType.Tent || o == ObjType.Workbench
                || o == ObjType.Lantern || o == ObjType.Crate || o == ObjType.Sprinkler || o == ObjType.Cabin
                || o == ObjType.Farmhouse || o == ObjType.Planter || o == ObjType.Bench || o == ObjType.Well || o == ObjType.Pier;
        }

        public static bool IsInteractable(ObjType o)
        {
            return o == ObjType.Campfire || o == ObjType.Tent || o == ObjType.Workbench || o == ObjType.Crate
                || o == ObjType.Cabin || o == ObjType.Farmhouse || o == ObjType.Well || o == ObjType.CaveEntrance;
        }
    }

    public static class Loc
    {
        public static Lang Cur = Lang.TR;

        static readonly Dictionary<string, string[]> S = new Dictionary<string, string[]>
        {
            {"title", new[]{"FİLİZ", "FILIZ"}},
            {"subtitle", new[]{"sakin bir keşif ve yaşam simülasyonu", "a cozy valley life & exploration sim"}},
            {"title_card_1", new[]{"Ev & Çiftlik", "Home & Farm"}},
            {"title_card_1_d", new[]{"Çadırdan ahşap eve yüksel, fıskiye ve bahçe dekorlarıyla kendi yerini kur.", "Upgrade from tent to farmhouse, build sprinklers, lanterns, piers and gardens."}},
            {"title_card_2", new[]{"Balık & Maden", "Fish & Mine"}},
            {"title_card_2_d", new[]{"Gölette balık tut, kristal mağarada maden kaz, gizli hazineler bul.", "Fish shimmering ponds, mine glowing crystal caves, uncover valley secrets."}},
            {"title_card_3", new[]{"Vadi & Dostlar", "Valley & Friends"}},
            {"title_card_3_d", new[]{"Gezgin tüccar, balıkçı ve kaşifle tanış; koleksiyon defterini doldur.", "Meet cozy locals, earn gold, unlock the tractor and fill your collection book."}},
            {"mode_chill", new[]{"Huzurlu", "Peaceful"}},
            {"mode_chill_desc", new[]{"Sadece sen, vadi ve keşif. Dövüş yok, stres yok.", "Just you, the valley and discovery. No combat, no stress."}},
            {"mode_rot", new[]{"Huzurlu", "Peaceful"}},
            {"mode_rot_desc", new[]{"Sakin vadi yaşamı.", "Peaceful valley life."}},
            {"start", new[]{"Vadiye Başla", "Start Valley"}},
            {"controls_title", new[]{"Kontroller", "Controls"}},
            {"ctrl_line1", new[]{"WASD: Yürü (Shift: koş) · Sol tık: aleti uygula, uzaktaysa yürü · Tekerlek: Zoom", "WASD: Move (Shift: sprint) · LMB: use tool, walk if far · Wheel: Zoom"}},
            {"ctrl_line2", new[]{"Boşluk: Hızlı adım · F: Önündeki hücre · E: Etkileşim · 1-5: Alet · B: İnşa · Esc: Menü", "Space: Dash · F: Facing tile · E: Interact · 1-5: Tool · B: Build · Esc: Menu"}},
            {"title_hint", new[]{"Başlamak için Enter'a bas", "Press Enter to begin"}},

            {"day", new[]{"Gün {0}", "Day {0}"}},
            {"phase_day", new[]{"Gündüz", "Day"}},
            {"phase_night", new[]{"Gece", "Night"}},
            {"res_wood", new[]{"Odun", "Wood"}},
            {"res_stone", new[]{"Taş", "Stone"}},
            {"res_fiber", new[]{"Lif", "Fiber"}},
            {"res_seed", new[]{"Tohum", "Seed"}},
            {"res_crop", new[]{"Kabak", "Pumpkin"}},
            {"res_gold", new[]{"Altın", "Gold"}},

            {"tool_0", new[]{"Çapa", "Hoe"}},
            {"tool_1", new[]{"Tohum", "Seed"}},
            {"tool_2", new[]{"Sula", "Water"}},
            {"tool_3", new[]{"Topla", "Gather"}},
            {"tool_4", new[]{"Alet", "Tool"}},
            {"tool_0_desc", new[]{"Çayırı sürer, toprağı ekime hazırlar", "Tills grass into farm soil"}},
            {"tool_1_desc", new[]{"Sürülmüş toprağa tohum eker", "Plants seeds on tilled soil"}},
            {"tool_2_desc", new[]{"Ekinleri sular; sulanan ekin sabaha büyür", "Waters crops; watered crops grow overnight"}},
            {"tool_3_desc", new[]{"Olgun ekinleri ve çalıları toplar", "Harvests ripe crops and bushes"}},
            {"tool_4_desc", new[]{"Ağaç keser, kaya ve maden kırar", "Chops trees, breaks rocks and ore"}},
            {"build_title", new[]{"İNŞA & DEKOR", "BUILD & DECOR"}},
            {"build_sub", new[]{"Kapat: B veya sağ tık", "Close: B or right click"}},
            {"build_place", new[]{"Sol tık: yerleştir", "Left click: place"}},
            {"b_0", new[]{"Çit", "Fence"}},
            {"b_1", new[]{"Şenlik Ateşi", "Campfire"}},
            {"b_2", new[]{"Bahçe Feneri", "Lantern"}},
            {"b_3", new[]{"Çiçek Saksısı", "Flower Box"}},
            {"b_4", new[]{"Ahşap Bank", "Bench"}},
            {"b_5", new[]{"Fıskiye (3×3)", "Sprinkler (3×3)"}},
            {"b_6", new[]{"Taş Kuyu", "Stone Well"}},
            {"b_7", new[]{"Ahşap İskele", "Wooden Pier"}},
            {"b_8", new[]{"Çadır", "Tent"}},
            {"b_9", new[]{"Tezgâh", "Workbench"}},
            {"b_10", new[]{"Satış Sandığı", "Shipping Crate"}},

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
            {"title_hint_save", new[]{"Enter: devam et · Sıfırdan başlamak için Yeni Oyun'a bas", "Enter: continue · Press New Game to start fresh"}},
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
            {"h_cabin", new[]{"Ahşap Kulübe · Uyu (E)", "Wooden Cabin · Sleep (E)"}},
            {"h_farmhouse", new[]{"Çiftlik Evi · Uyu (E)", "Farmhouse · Sleep (E)"}},
            {"h_campfire", new[]{"Şenlik Ateşi · Isın (E)", "Campfire · Warm up (E)"}},
            {"h_workbench", new[]{"Tezgâh · Üretim Menüsü (E)", "Workbench · Crafting (E)"}},
            {"h_crate", new[]{"Satış Sandığı · Ürün Sat (E)", "Shipping Crate · Sell Goods (E)"}},
            {"h_sprinkler", new[]{"Fıskiye · Her sabah 3×3 alanı sular", "Sprinkler · Waters 3×3 every morning"}},
            {"h_lantern", new[]{"Bahçe Feneri · Geceyi aydınlatır", "Garden Lantern · Lights up the night"}},
            {"h_planter", new[]{"Çiçek Saksısı · Dekorasyon", "Flower Box · Decoration"}},
            {"h_bench", new[]{"Ahşap Bank · Dekorasyon", "Wooden Bench · Decoration"}},
            {"h_well", new[]{"Taş Kuyu · Serin su (E)", "Stone Well · Cool water (E)"}},
            {"h_pier", new[]{"Ahşap İskele · Göl kenarı", "Wooden Pier · Lakeside deck"}},
            {"h_cave", new[]{"Kristal Mağara · İçeri Gir (E)", "Crystal Cave · Enter (E)"}},

            {"m_campfire", new[]{"Ateşin başı sıcacık.", "Nice and warm by the fire."}},
            {"m_well", new[]{"Kuyudan buz gibi taze su çektin.", "Drew cool fresh water from the well."}},
            {"m_workbench", new[]{"Tezgâh açıldı.", "Workbench opened."}},
            {"m_ko", new[]{"Kampına döndün.", "Returned to camp."}},

            {"crate_title", new[]{"SATIŞ SANDIĞI", "SHIPPING CRATE"}},
            {"crate_sub", new[]{"Gece uyuduğunda satılır · veya hemen nakde çevir", "Ships overnight on sleep · or sell right away"}},
            {"crate_pending", new[]{"Sabah gelecek ödeme: +{0} Altın", "Pending morning payout: +{0} Gold"}},
            {"crate_empty", new[]{"Satılacak ürün yok — hasat, odun, taş veya balık topla.", "Nothing to sell yet — gather crops, wood, stone or fish."}},
            {"btn_ship1", new[]{"+1 Koy", "Ship 1"}},
            {"btn_shipall", new[]{"Hepsi", "All"}},
            {"btn_sellnow", new[]{"Hemen Sat", "Sell Now"}},
            {"btn_close", new[]{"Kapat (Esc)", "Close (Esc)"}},
            {"t_shipped", new[]{"Sandığa kondu · +{0} Altın (sabah)", "Placed in crate · +{0} Gold (morning)"}},
            {"t_sold_now", new[]{"Satıldı · +{0} Altın", "Sold · +{0} Gold"}},

            {"wb_title", new[]{"TEZGÂH · ÜRETİM & YÜKSELTME", "WORKBENCH · CRAFT & UPGRADE"}},
            {"wb_sub", new[]{"Eşya üret, evini büyüt veya bahçeni donat", "Craft tools, upgrade your home, automate your farm"}},
            {"btn_craft", new[]{"Üret", "Craft"}},
            {"btn_upgrade", new[]{"Yükselt", "Upgrade"}},
            {"btn_owned", new[]{"Kurulu", "Done"}},
            {"r_sprinkler", new[]{"Fıskiye (3×3)", "Sprinkler (3×3)"}},
            {"r_sprinkler_d", new[]{"Kurulduğu yerin etrafındaki 3×3 tarlayı her sabah otomatik sular.", "Automatically waters a 3×3 farm area around it every morning."}},
            {"r_cabin", new[]{"Ahşap Kulübe", "Wooden Cabin"}},
            {"r_cabin_d", new[]{"Kamp çadırını sıcak, bacalı ahşap bir kulübeye yükseltir.", "Upgrades your camp tent into a warm timber cabin."}},
            {"r_farmhouse", new[]{"Geniş Çiftlik Evi", "Cozy Farmhouse"}},
            {"r_farmhouse_d", new[]{"Kulübeni kiremit çatılı, çiçekli büyük çiftlik evine yükseltir.", "Upgrades your cabin into a tiled-roof cozy farmhouse."}},
            {"r_seedpack", new[]{"Tohum Paketi (×4)", "Seed Pack (×4)"}},
            {"r_seedpack_d", new[]{"20 Altın karşılığında 4 adet tohum hazırlar.", "Prepares 4 farm seeds for 20 Gold."}},
            {"r_lantern", new[]{"Bahçe Feneri", "Garden Lantern"}},
            {"r_lantern_d", new[]{"Gece bahçeni sıcak ışıkla aydınlatan fener yerleştirir.", "Place a glowing lantern post to light your paths at night."}},
            {"r_planter", new[]{"Çiçek Saksısı", "Flower Planter"}},
            {"r_planter_d", new[]{"Renkli kır çiçekleriyle dolu ahşap bahçe saksısı.", "Wooden planter box overflowing with bright wildflowers."}},
            {"r_bench", new[]{"Ahşap Bank", "Wooden Bench"}},
            {"r_bench_d", new[]{"Göl veya ateş kenarına koyabileceğin rahat ahşap bank.", "Cozy timber bench for lakeside or camp corners."}},
            {"r_well", new[]{"Taş Kuyu", "Stone Well"}},
            {"r_well_d", new[]{"Avluna estetik ve huzurlu bir taş kuyu kurar.", "Builds a mossy cobblestone wishing well for your yard."}},
            {"r_pier", new[]{"Ahşap İskele", "Wooden Pier"}},
            {"r_pier_d", new[]{"Gölün kıyısındaki suya kurulan yürünebilir ahşap iskele.", "Walkable timber dock placed on shallow pond shore water."}},
            {"t_crafted", new[]{"Üretildi: {0}", "Crafted: {0}"}},
            {"t_cabin_up", new[]{"Evin yükseltildi: {0}!", "Home upgraded: {0}!"}},
            {"t_no_gold", new[]{"Altın yetmiyor", "Not enough gold"}},
            {"summary_shipped", new[]{"Satış Sandığı geliri: +{0} Altın", "Shipping Crate earnings: +{0} Gold"}},
            {"summary_sprinkled", new[]{"Fıskiyeler {0} kareyi otomatik suladı.", "Sprinklers auto-watered {0} tiles."}},

            {"npc_kerem", new[]{"Usta Kerem", "Master Kerem"}},
            {"npc_kerem_role", new[]{"Marangoz & Gezgin Tüccar", "Carpenter & Traveling Merchant"}},
            {"npc_kerem_g", new[]{"Vadiye hoş geldin! Tohum, alet veya traktör parçası lazımsa tezgâhım her zaman açık.", "Welcome to the valley! Need seeds, tools or tractor parts? My stall is always open."}},
            {"npc_kerem_d", new[]{"Evin ve tarlan harika oldu, ellerine sağlık komşu!", "Your homestead and farm look wonderful, neighbor!"}},
            {"npc_deniz", new[]{"Balıkçı Deniz", "Angler Deniz"}},
            {"npc_deniz_role", new[]{"Göl Balıkçısı", "Lakeside Fisherman"}},
            {"npc_deniz_g", new[]{"Gölde su halkası gördüğünde olta at! İlk oltan benden hediye — keyifle avlan.", "Cast your line whenever you spot pond ripples! Your first fishing rod is on me — enjoy!"}},
            {"npc_deniz_d", new[]{"Bugün sular sakin, yağmurda ve gece farklı balıklar çıkar aklında olsun!", "Waters are calm today — remember rainy days and night bring rare fish!"}},
            {"npc_deniz_tip", new[]{"İpucu: Göl kıyısında suya tıklayarak veya E basarak balık tutabilirsin. Yağmurlu ve gece saatlerinde nadir balıklar çıkar!", "Tip: Click the pond shore or press E near water to fish. Rainy weather and night bring rarer catches!"}},
            {"npc_mira", new[]{"Kaşif Mira", "Explorer Mira"}},
            {"npc_mira_role", new[]{"Kaşif & Arkeolog", "Explorer & Archaeologist"}},
            {"npc_mira_g", new[]{"Kuzeydoğudaki kayalık tepede ışıldayan bir Kristal Mağara ve vadide gizli hazine sandıkları keşfettim!", "I found a glowing Crystal Cave in the NE highlands and hidden treasure chests across the valley!"}},
            {"npc_mira_d", new[]{"Koleksiyon defterin harika doluyor! Vadide hâlâ keşfedilecek çok güzellik var.", "Your collection book is filling up nicely! There's still plenty to discover in the valley."}},
            {"npc_mira_tip", new[]{"İpucu: Kuzeydoğudaki Taş Halka'nın yanında Kristal Mağara girişi var. Çam ormanı ve göl kıyısında da gizli sandıklar saklı!", "Tip: The Crystal Cave entrance lies near the NE Stone Circle. Hidden treasure chests also await in the woods and shores!"}},
            {"npc_talk_hint", new[]{"{0} · Konuş (E veya tıkla)", "{0} · Talk (E or click)"}},
            {"npc_req", new[]{"İstek", "Request"}},
            {"npc_reward", new[]{"Ödül: +{0} Altın", "Reward: +{0} Gold"}},
            {"btn_turnin", new[]{"Tamamla", "Turn In"}},
            {"shop_title", new[]{"TÜCCAR TEZGÂHI", "MERCHANT STALL"}},
            {"q_k1_t", new[]{"İlk Hasat", "First Harvest"}},
            {"q_k1_d", new[]{"Kerem'e 3 adet olgun Kabak getir.", "Bring 3 ripe Pumpkins to Kerem."}},
            {"q_k2_t", new[]{"Sıcak Yuva", "Cozy Home"}},
            {"q_k2_d", new[]{"Tezgâhta çadırını Ahşap Kulübe'ye yükselt.", "Upgrade your tent into a Wooden Cabin at the Workbench."}},
            {"q_d1_t", new[]{"Gölün Sakinleri", "Pond Locals"}},
            {"q_d1_d", new[]{"Göletten 2 balık yakala ve Deniz'e göster.", "Catch 2 fish from the ponds and show Deniz."}},
            {"q_m1_t", new[]{"Vadi Taşları", "Valley Minerals"}},
            {"q_m1_d", new[]{"Mira için 6 adet Taş veya Mağara Cevheri topla.", "Gather 6 Stone or Cave Ores for Mira."}},
            {"sh_seed_p", new[]{"Kabak Tohumu (×3)", "Pumpkin Seeds (×3)"}},
            {"sh_seed_p_d", new[]{"Klasik bereketli kabak tohumu (16 Altın/adet).", "Classic hearty pumpkin seeds (16g each)."}},
            {"sh_seed_c", new[]{"Havuç Tohumu (×3)", "Carrot Seeds (×3)"}},
            {"sh_seed_c_d", new[]{"Hızlı büyüyen taze havuç (12 Altın/adet).", "Fast-growing crisp carrots (12g each)."}},
            {"sh_seed_s", new[]{"Çilek Tohumu (×3)", "Strawberry Seeds (×3)"}},
            {"sh_seed_s_d", new[]{"Değerli tatlı çilek fidesi (24 Altın/adet).", "Valuable sweet strawberry seeds (24g each)."}},
            {"sh_seed_m", new[]{"Mısır Tohumu (×3)", "Corn Seeds (×3)"}},
            {"sh_seed_m_d", new[]{"Altın sarısı tatlı mısır tohumu (20 Altın/adet).", "Golden sweet corn seeds (20g each)."}},
            {"sh_seed_l", new[]{"Ay Çiçeği Tohumu (×2)", "Moonflower Seeds (×2)"}},
            {"sh_seed_l_d", new[]{"Nadir parlayan gece çiçeği (42 Altın/adet).", "Rare luminous night blossom (42g each)."}},
            {"sh_rod", new[]{"Bambu Olta", "Bamboo Fishing Rod"}},
            {"sh_rod_d", new[]{"Göllerde balık tutmanı sağlar (Balıkçı Deniz de hediye eder).", "Lets you fish in any pond (Angler Deniz also gifts one)."}},
            {"sh_trac", new[]{"Çiftlik Traktörü Anahtarı", "Farm Tractor Key"}},
            {"sh_trac_d", new[]{"Kampına sürülebilir traktör getirir (3×1 pulluk/ekici/hasat).", "Delivers a drivable tractor to camp (3×1 plow/seeder/harvester)."}},
            {"t_got_rod", new[]{"Bambu Olta kazandın! Gölet kıyısında balık tutabilirsin.", "Received Bamboo Fishing Rod! Fish along any pond shore."}},
            {"t_bought", new[]{"Satın alındı: {0}", "Purchased: {0}"}},
            {"t_quest_done", new[]{"İstek tamamlandı · +{0} Altın!", "Request completed · +{0} Gold!"}},
            {"t_tractor_unlocked", new[]{"Çiftlik Traktörü kampına geldi! (Bin: E)", "Farm Tractor arrived at camp! (Drive: E)"}},

            {"col_btn", new[]{"Defter (C)", "Book (C)"}},
            {"col_title", new[]{"DOĞA & KEŞİF DEFTERİ", "COLLECTION BOOK"}},
            {"col_count", new[]{"Keşfedilen: {0} / {1}", "Discovered: {0} / {1}"}},
            {"col_spd", new[]{"Hız", "Speed"}},
            {"col_fish_b", new[]{"Geniş Olta Alanı", "Wider Reel Zone"}},
            {"col_bag", new[]{"Çantada: {0}", "In bag: {0}"}},
            {"col_cat_crop", new[]{"Tarla Ekini", "Farm Crop"}},
            {"col_cat_mat", new[]{"Doğa Kaynağı", "Forage"}},
            {"col_cat_fish", new[]{"Göl Balığı", "Pond Fish"}},
            {"col_cat_ore", new[]{"Mağara Madeni", "Cave Mineral"}},
            {"col_cat_relic", new[]{"Vadi Kalıntısı", "Valley Relic"}},
            {"t_discover", new[]{"Yeni Keşif: {0} ({1}/{2})!", "New Discovery: {0} ({1}/{2})!"}},

            {"f_need_rod", new[]{"Balık tutmak için Göl Balıkçısı Deniz'den ücretsiz Olta al!", "Talk to Angler Deniz by the pond for a free Fishing Rod!"}},
            {"fish_wait", new[]{"Olta suda... balık bekleniyor (Sağ tık: İptal)", "Bobber out... waiting for a bite (RMB: Cancel)"}},
            {"fish_wait_hot", new[]{"Balık yuvası! Nadir balık yaklaşabilir...", "Active fish spot! A rare fish may bite..."}},
            {"fish_reel", new[]{"BALIK VURDU! Yeşil alandayken Space veya Sol Tık!", "BITE! Press Space or Click inside the green zone!"}},
            {"t_fish_caught", new[]{"Yakalandı: {0}!", "Caught: {0}!"}},
            {"h_water_fish", new[]{"Göl · Olta At (Sol tık / E)", "Pond · Cast Fishing Rod (Click / E)"}},
            {"seed_pill", new[]{"Tohum: {0} ({1}) · Değiştir: R", "Seed: {0} ({1}) · Switch: R"}},
            {"t_harvest_any", new[]{"+{0} {1}, +{2} Tohum", "+{0} {1}, +{2} Seed"}},
            {"h_crop_any_ready", new[]{"{0} · Olgun! Topla (E veya sol tık)", "{0} · Ripe! Harvest (E or click)"}},
            {"h_crop_any_w", new[]{"{0} · Filiz {1}/3 (sulanmış)", "{0} {1}/3 · watered"}},
            {"h_crop_any_d", new[]{"{0} · Filiz {1}/3 (susuz)", "{0} {1}/3 · dry"}},

            {"cave_tag", new[]{"Kristal Mağara", "Crystal Cave"}},
            {"t_cave_enter", new[]{"Kristal Mağara'ya girdin! Cevherleri kazabilirsin.", "Entered the Crystal Cave! Mine ores and crystals peacefully."}},
            {"t_cave_exit", new[]{"Vadiye geri döndün.", "Returned to the sunlit valley."}},
            {"t_mined", new[]{"+1 {0} çıkarıldı!", "Mined +1 {0}!"}},
            {"t_chest_open", new[]{"Gizli Hazine! {0} + {1} Altın!", "Hidden Treasure! {0} + {1} Gold!"}},
            {"h_cave_exit", new[]{"Mağara Çıkışı · Vadiye Dön (E / Sol tık)", "Cave Exit · Return to Valley (E / Click)"}},
            {"h_ore_node", new[]{"{0} · Kaz (Sol tık / E) [{1}/{2}]", "{0} · Mine (Click / E) [{1}/{2}]"}},
            {"h_cave_floor", new[]{"Kristal Mağara · Huzurlu Maden", "Crystal Cave · Peaceful Mine"}},
            {"h_chest", new[]{"Gizli Hazine Sandığı · Aç (E / Sol tık)", "Hidden Treasure Chest · Open (E / Click)"}},

            {"t_tractor_mount", new[]{"Traktör hazır! 1-3: Ekipman · E: İn", "Tractor ready! 1-3: Mode · E: Exit"}},
            {"h_tractor", new[]{"Çiftlik Traktörü · Bin (E / Sol tık)", "Farm Tractor · Drive (E / Click)"}},
            {"tr_bar_title", new[]{"ÇİFTLİK TRAKTÖRÜ (3×1)", "FARM TRACTOR (3×1)"}},
            {"tr_bar_hint", new[]{"WASD: Sür · R: Tohum Değiştir", "WASD: Drive · R: Switch Seed"}},
            {"tr_m_plow", new[]{"1: Pulluk", "1: Plow"}},
            {"tr_m_seed", new[]{"2: Ek & Sula", "2: Seed/Water"}},
            {"tr_m_harv", new[]{"3: Hasat", "3: Harvest"}},
            {"tr_dismount", new[]{"İn (E)", "Exit (E)"}},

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
