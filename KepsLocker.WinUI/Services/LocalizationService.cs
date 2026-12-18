using KepsLocker.WinUI.Models;

namespace KepsLocker.WinUI.Services;

public sealed class LocalizationService : ObservableObject
{
    private string _currentLang = "tr";

    public event Action? LanguageChanged;

    public string CurrentLanguage
    {
        get => _currentLang;
        set
        {
            var normalized = value == "en" ? "en" : "tr";
            if (SetProperty(ref _currentLang, normalized))
            {
                OnPropertyChanged(nameof(IsTurkish));
                OnPropertyChanged(nameof(IsEnglish));
                LanguageChanged?.Invoke();
            }
        }
    }

    public bool IsTurkish => _currentLang == "tr";
    public bool IsEnglish => _currentLang == "en";

    private static readonly Dictionary<string, string> Tr = new()
    {
        ["agent_selection"] = "AJAN SEÇİMİ",
        ["btn_lock"] = "KİLİTLE",
        ["btn_locked"] = "KİLİTLENDİ",
        ["btn_cancel_lock"] = "KİLİDİ İPTAL ET",
        ["select_agent_prompt"] = "Lütfen bir ajan seçin",
        ["ally_team"] = "DOST EKİP",
        ["enemy_squad"] = "RAKİP EKİP",
        ["system_active"] = "SİSTEM AKTİF",
        ["waiting_val"] = "VALORANT BEKLENİYOR",
        ["scanning"] = "SİSTEM TARANIYOR",
        ["waiting_data"] = "MEVCUT VERİ BEKLENİYOR...",
        ["ready_to_lock"] = "hazır!",
        ["locking"] = "KİLİTLENİYOR...",
        ["at_lock_active"] = "için otomatik kilitleme aktif!",
        ["lock_cancelled"] = "Otomatik kilitleme iptal edildi.",
        ["conn_error"] = "Sistem bağlantı hatası!",
        ["afk_on"] = "Anti-AFK Aktif",
        ["afk_off"] = "Anti-AFK Kapatıldı",
        ["lock_auto_reset"] = "Maç bittiğinde bir sonraki oyun için otomatik sıfırlanır",
        ["stealth_offline"] = "GÖRÜNMEZ MOD",
        ["stealth_btn"] = "ÇEVRİMDIŞI BAŞLAT (KEPSLOCK)",
        ["stealth_active_badge"] = "GÖRÜNMEZ MOD AKTİF",
        ["stealth_stop_btn"] = "GÖRÜNMEZ MODU DURDUR",
        ["stealth_minimal_btn"] = "SADECE ÇEVRİMDIŞI MOD",
        ["stealth_started"] = "KEPSLOCK Görünmez Mod devrede! Valorant başlatıldı.",
        ["stealth_stopped"] = "KEPSLOCK Görünmez Mod durduruldu.",
        ["stealth_error"] = "stealth_engine.dat bulunamadı veya başlatılamadı!",
        ["stealth_warning_title"] = "Çevrimdışı (Stealth) Mod Kuralları",
        ["stealth_warning_body"] = "1. Önceden VALORANT açıksa kapatılır ve KEPSLOCK proxy motoruyla yeniden başlatılır.\n2. Arkadaşlarınız sizi tamamen çevrimdışı görür.\n3. Oyundan çıktıktan sonra bildirim alanından Riot Client'ı tamamen kapatmayı unutmayın.",
        ["badge_standard"] = "STANDART",
        ["badge_knife"] = "★ BIÇAK",
        ["badge_premium"] = "★ ÖZEL SKİN",
        ["special_skins"] = "ÖZEL SKİN",
        ["party_group"] = "GRUP",
        ["party_solo"] = "SOLO",
        ["peak_rank"] = "ZİRVE",
        ["map"] = "HARİTA",
        ["unknown"] = "Bilinmiyor",
        ["hidden_player"] = "Gizli",
        ["hidden_level"] = "Gizli",
        ["selecting_agent"] = "Seçiyor...",
        ["groups_label"] = "GRUP",
        ["solo_label"] = "TEK",
        ["inspect_hint"] = "ENVANTER",
        ["no_inventory"] = "Envanter verisi henüz yüklenmedi veya lobi bekleniyor...",
        ["filter_all"] = "TÜMÜ",
        ["filter_premium"] = "ÖZEL SKİNLER",
        ["filter_melee"] = "BIÇAK",
        ["filter_rifles"] = "TÜFEKLER",
        ["filter_sidearms"] = "TABANCALAR",
        ["phase_WAITING"] = "BEKLENİYOR",
        ["phase_PREGAME"] = "KARAKTER SEÇİMİ",
        ["phase_INGAME"] = "OYUN OYNANIYOR",
        ["phase_MATCH_END"] = "MAÇ SONU",
        ["afk_modal_title"] = "ANTI-AFK SİSTEMİ BİLGİLENDİRMESİ",
        ["afk_card1_title"] = "🛡️ NASIL ÇALIŞIR?",
        ["afk_card1_desc"] = "Bilgisayar başından ayrıldığınızda veya oyunu simge durumuna küçülttüğünüzde, arka planda güvenli Windows API çağrıları üzerinden periyodik ve doğal insan ritminde tuş vuruşları simüle eder. Böylece Valorant'ın AFK / Hareketsizlik ceza sistemine takılmazsınız.",
        ["afk_card2_title"] = "⚙️ ÖNE ÇIKAN ÖZELLİKLER",
        ["afk_card2_desc"] = "• Arka Planda Çalışma: Oyun odakta olmasa dahi kesintisiz hareket sağlar (Pencereli Tam Ekran önerilir).\n• Akıllı Rastgele Aralıklar: Robotik tespiti engellemek için tuş basma aralıkları rastgele sürelerle değişkenlik gösterir.\n• Düşük Kaynak Tüketimi: %0 işlemci yükü ile arka planda sessiz çalışır.",
        ["afk_card3_title"] = "⚠️ KULLANIM TAVSİYESİ",
        ["afk_card3_desc"] = "Özellikle Ajan Seçim Ekranı beklerken, tur aralarında kısa süreli mola verirken veya ölüm maçı / derecesiz modlarda mola verirken açmanız önerilir. İhtiyacınız bittiğinde butondan kapatabilirsiniz.",
        ["info_modal_title"] = "PROJE BİLGİSİ // PROJECT INFORMATION",
        ["mode_dialog_title"] = "BAŞLATMA MODU SEÇİMİ",
        ["mode_normal_title"] = "Normal Mod + Masaüstü Paneli",
        ["mode_normal_desc"] = "Normal Valorant oturumu ile tam özellikli InstaLocker, Kariyer Zirvesi, Envanter & Parti analizi.",
        ["mode_stealth_dash_title"] = "Çevrimdışı Mod (KEPSLOCK) + Panel",
        ["mode_stealth_dash_desc"] = "Valorant görünmez (çevrimdışı) modda başlatılır + tüm masaüstü paneli özellikleri aktif kalır.",
        ["mode_stealth_only_title"] = "Sadece Çevrimdışı Mod (Minimal)",
        ["mode_stealth_only_desc"] = "Valorant'ı görünmez modda başlatır, minimal gizli mod görünümüne geçer.",
        ["back_to_dashboard"] = "Tam Panele Dön",
        ["refresh_assets"] = "Veritabanını Yenile",
        ["assets_loading"] = "Varlıklar yükleniyor...",
        ["assets_ready"] = "Hazır"
    };

    private static readonly Dictionary<string, string> En = new()
    {
        ["agent_selection"] = "AGENT SELECTION",
        ["btn_lock"] = "LOCK AGENT",
        ["btn_locked"] = "LOCKED",
        ["btn_cancel_lock"] = "CANCEL LOCK",
        ["select_agent_prompt"] = "Please select an agent",
        ["ally_team"] = "ALLY TEAM",
        ["enemy_squad"] = "ENEMY SQUAD",
        ["system_active"] = "SYSTEM ACTIVE",
        ["waiting_val"] = "WAITING FOR VALORANT",
        ["scanning"] = "SCANNING SYSTEM",
        ["waiting_data"] = "WAITING FOR MATCH DATA...",
        ["ready_to_lock"] = "ready!",
        ["locking"] = "LOCKING...",
        ["at_lock_active"] = "auto-lock is active!",
        ["lock_cancelled"] = "Auto-lock cancelled.",
        ["conn_error"] = "System connection error!",
        ["afk_on"] = "Anti-AFK Active",
        ["afk_off"] = "Anti-AFK Disabled",
        ["lock_auto_reset"] = "Automatically resets for your next match when the game ends",
        ["stealth_offline"] = "APPEAR OFFLINE",
        ["stealth_btn"] = "LAUNCH OFFLINE (KEPSLOCK)",
        ["stealth_active_badge"] = "STEALTH MODE ACTIVE",
        ["stealth_stop_btn"] = "STOP STEALTH MODE",
        ["stealth_minimal_btn"] = "STEALTH-ONLY VIEW",
        ["stealth_started"] = "KEPSLOCK Stealth Mode active! VALORANT launched.",
        ["stealth_stopped"] = "KEPSLOCK Stealth Mode stopped.",
        ["stealth_error"] = "stealth_engine.dat not found or failed to start!",
        ["stealth_warning_title"] = "Offline (Stealth) Mode Guidelines",
        ["stealth_warning_body"] = "1. Any existing VALORANT/Riot session is restarted through the KEPSLOCK proxy.\n2. Your friends list will see you completely offline.\n3. After quitting VALORANT, fully exit Riot Client from the system tray.",
        ["badge_standard"] = "STANDARD",
        ["badge_knife"] = "★ MELEE",
        ["badge_premium"] = "★ SPECIAL SKIN",
        ["special_skins"] = "SPECIAL SKIN",
        ["party_group"] = "PARTY",
        ["party_solo"] = "SOLO",
        ["peak_rank"] = "PEAK",
        ["map"] = "MAP",
        ["unknown"] = "Unknown",
        ["hidden_player"] = "Hidden",
        ["hidden_level"] = "Hidden",
        ["selecting_agent"] = "Selecting...",
        ["groups_label"] = "GROUPS",
        ["solo_label"] = "SOLO",
        ["inspect_hint"] = "LOADOUT",
        ["no_inventory"] = "Inventory data is not loaded yet or waiting for lobby...",
        ["filter_all"] = "ALL",
        ["filter_premium"] = "SPECIAL SKINS",
        ["filter_melee"] = "MELEE",
        ["filter_rifles"] = "RIFLES",
        ["filter_sidearms"] = "SIDEARMS",
        ["phase_WAITING"] = "WAITING",
        ["phase_PREGAME"] = "CHARACTER SELECTION",
        ["phase_INGAME"] = "IN PROGRESS",
        ["phase_MATCH_END"] = "MATCH END",
        ["afk_modal_title"] = "ANTI-AFK SYSTEM OVERVIEW",
        ["afk_card1_title"] = "🛡️ HOW DOES IT WORK?",
        ["afk_card1_desc"] = "When you step away from your PC or minimize the game, the system simulates periodic, human-like keystrokes via native Windows APIs in the background. This prevents Valorant from triggering idle/AFK penalties.",
        ["afk_card2_title"] = "⚙️ KEY ADVANTAGES",
        ["afk_card2_desc"] = "• Background Mode: Works even if Valorant is minimized or not in focus (Windowed Fullscreen recommended).\n• Human Randomized Intervals: Randomized key intervals eliminate robotic detection patterns.\n• Ultra Lightweight: Consumes 0% noticeable CPU and operates silently.",
        ["afk_card3_title"] = "⚠️ BEST PRACTICES",
        ["afk_card3_desc"] = "Recommended when queuing, during buy phases, or during short breaks in unrated/deathmatch lobbies. Toggle off once you return to your keyboard.",
        ["info_modal_title"] = "PROJECT INFORMATION // PROJE BİLGİSİ",
        ["mode_dialog_title"] = "LAUNCH MODE SELECTION",
        ["mode_normal_title"] = "Standard Mode + Desktop Dashboard",
        ["mode_normal_desc"] = "Standard VALORANT session with full InstaLocker, Career Peak Rank, Skin Inspector & Party detection.",
        ["mode_stealth_dash_title"] = "Offline Mode (KEPSLOCK) + Dashboard",
        ["mode_stealth_dash_desc"] = "Launches VALORANT in Stealth/Offline mode while keeping the full tactical dashboard active.",
        ["mode_stealth_only_title"] = "Standalone Offline Mode (Minimal)",
        ["mode_stealth_only_desc"] = "Launches VALORANT in Stealth mode and switches to a minimal low-footprint stealth view.",
        ["back_to_dashboard"] = "Return to Dashboard",
        ["refresh_assets"] = "Refresh Assets",
        ["assets_loading"] = "Loading assets...",
        ["assets_ready"] = "Ready"
    };

    public string T(string key)
    {
        var dict = _currentLang == "en" ? En : Tr;
        return dict.TryGetValue(key, out var val) ? val : key;
    }

    public string PhaseText(MatchPhase phase) => phase switch
    {
        MatchPhase.Pregame => T("phase_PREGAME"),
        MatchPhase.Ingame => T("phase_INGAME"),
        MatchPhase.MatchEnd => T("phase_MATCH_END"),
        _ => T("phase_WAITING")
    };
}
