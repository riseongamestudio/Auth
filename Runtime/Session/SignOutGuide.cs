using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using RiseOn.Platform;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace RiseOn.Auth {
    /// <summary>The device's dialog that names the way to the sign-out, in the language of the device.</summary>
    internal static class SignOutGuide {
        // The player looks for these words in the settings, so they are the vendors' own: Apple's from iOS, Google's from its help page about Play Games profiles.
        private static readonly (string Language, string SignOut, string Cancel, string Settings, string PlayGames, string PlayAccount)[] words = {
            ("en", "Sign Out", "Cancel", "Settings", "Play Games", "Sign in account"),
            ("vi", "Đăng xuất", "Hủy", "Cài đặt", "Play Games", "Tài khoản đăng nhập"),
            ("es", "Cerrar sesión", "Cancelar", "Ajustes", "Play Juegos", "Cuenta de inicio de sesión"),
            ("es-419", "Cerrar sesión", "Cancelar", "Configuración", "Play Juegos", "Cuenta de acceso"),
            ("pt-BR", "Finalizar Sessão", "Cancelar", "Ajustes", "Play Games", "Fazer login na conta"),
            ("pt-PT", "Terminar sessão", "Cancelar", "Definições", "Play Games", "Fazer login na conta"),
            ("fr", "Se déconnecter", "Annuler", "Réglages", "Play Jeux", "Compte de connexion"),
            ("de", "Abmelden", "Abbrechen", "Einstellungen", "Play Spiele", "Konto für die Anmeldung"),
            ("it", "Esci", "Annulla", "Impostazioni", "Play Giochi", "Account di accesso"),
            ("nl", "Log uit", "Annuleer", "Instellingen", "Play Games", "Inloggen op account"),
            ("pl", "Wyloguj się", "Anuluj", "Ustawienia", "Gry Play", "Konto używane do logowania"),
            ("ru", "Выйти", "Отменить", "Настройки", "Play Игры", "Аккаунт для входа"),
            ("uk", "Вийти", "Скасувати", "Параметри", "Play Ігри", "Обліковий запис для входу"),
            ("tr", "Çıkış Yap", "Vazgeç", "Ayarlar", "Play Games", "Oturum açılan hesap"),
            ("id", "Keluar", "Batalkan", "Pengaturan", "Play Game", "Akun login"),
            ("ms", "Daftar Keluar", "Batal", "Seting", "Play Games", "Akaun log masuk"),
            ("th", "ลงชื่อออก", "ยกเลิก", "การตั้งค่า", "Play Games", "บัญชีที่ลงชื่อเข้าใช้"),
            ("ja", "サインアウト", "キャンセル", "設定", "Play Games", "ログイン アカウント"),
            ("ko", "로그아웃", "취소", "설정", "Play 게임즈", "로그인 계정"),
            ("zh-Hans", "退出登录", "取消", "设置", "Play Games", "登录账号"),
            ("zh-Hant", "登出", "取消", "設定", "Play 遊戲", "登入帳戶"),
            ("ar", "تسجيل الخروج", "إلغاء", "الإعدادات", "ألعاب Play", "الحساب المستخدَم لتسجيل الدخول"),
            ("hi", "साइन आउट करें", "रद्द करें", "सेटिंग", "Play Games", "इस खाते से साइन इन किया गया है"),
            ("cs", "Odhlásit se", "Zrušit", "Nastavení", "Hry Play", "Účet pro přihlašování"),
            ("ro", "Ieșiți", "Anulați", "Configurări", "Jocuri Play", "Conectează-te la cont"),
            ("hu", "Kijelentkezés", "Mégsem", "Beállítások", "Play Játékok", "Bejelentkezési fiók"),
            ("sv", "Logga ut", "Avbryt", "Inställningar", "Play Spel", "Inloggningskonto"),
            ("da", "Log ud", "Annuller", "Indstillinger", "Play Spil", "Konto til login"),
            ("nb", "Logg av", "Avbryt", "Innstillinger", "Play Spill", "Påloggingskonto"),
            ("fi", "Kirjaudu ulos", "Kumoa", "Asetukset", "Play Pelit", "Sisäänkirjautumistili"),
            ("el", "Αποσύνδεση", "Ακύρωση", "Ρυθμίσεις", "Play Games", "Λογαριασμός σύνδεσης"),
            ("he", "התנתקות", "ביטול", "הגדרות", "Play Games", "כניסה לחשבון")
        };

        /// <summary>True when the player asks to open the settings. Without <paramref name="canOpen"/> the dialog only names the way.</summary>
        internal static async UniTask<bool> ShowAsync(bool canOpen) {
            var word    = words[Find(DeviceLanguage())];
            var place   = PlatformSdk.IsIOS ? word.Settings : word.PlayGames;
            var path    = PlatformSdk.IsIOS ? $"{place} › Game Center › {word.SignOut}" : $"{place} › {word.PlayAccount}";
            var actions = canOpen
                ? new[] { new PlatformAlertAction(word.Cancel, PlatformAlertActionStyle.Cancel), new PlatformAlertAction(place) }
                : new[] { new PlatformAlertAction("OK") };
            return await PlatformSdk.ShowAlertAsync(new PlatformAlert(word.SignOut, path, actions)) == 1;
        }

        /// <summary>The place in the list for a tag such as vi-VN or zh-Hant-TW, or 0, English, for a language that is not there.</summary>
        internal static int Find(string tag) {
            var parts    = tag.Split('-', '_');
            var language = parts[0].ToLowerInvariant();
            var wanted   = language switch {
                "es"         => parts.Length < 2 || Has("ES") ? "es" : "es-419",
                "pt"         => Has("PT") ? "pt-PT" : "pt-BR",
                "zh"         => Has("Hant") || !Has("Hans") && (Has("TW") || Has("HK") || Has("MO")) ? "zh-Hant" : "zh-Hans",
                "no" or "nn" => "nb",
                _            => language
            };
            return Math.Max(0, Array.FindIndex(words, word => word.Language == wanted));

            bool Has(string part) => parts.Skip(1).Contains(part, StringComparer.OrdinalIgnoreCase);
        }

        #if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern string ROAuthLanguage();

        private static string DeviceLanguage() => ROAuthLanguage();
        #elif UNITY_ANDROID && !UNITY_EDITOR
        private static string DeviceLanguage() {
            using var locales = new AndroidJavaClass("java.util.Locale");
            using var locale  = locales.CallStatic<AndroidJavaObject>("getDefault");
            return locale.Call<string>("toLanguageTag");
        }
        #else
        private static string DeviceLanguage() => "en";
        #endif
    }
}