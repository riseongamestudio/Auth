using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using RiseOn.Platform;
using UnityEngine;

namespace RiseOn.Auth {
    /// <summary>The device's dialog that names the way to the account of the game, in the language of the device.</summary>
    internal static class AccountGuide {
        // The player looks for these words on the next screens, so they are the systems' own: read from Google Play services 26 and from iOS.
        private static readonly (string Language, string PlayGames, string Account, string Change, string Save, string Cancel, string Settings, string CancelOnIOS)[] words = {
            ("en", "Play Games", "Sign in account", "Change", "Save", "Cancel", "Settings", "Cancel"),
            ("vi", "Play Games", "Tài khoản đăng nhập", "Thay đổi", "Lưu", "Hủy", "Cài đặt", "Hủy"),
            ("es", "Play Juegos", "Cuenta de inicio de sesión", "Cambiar", "Guardar", "Cancelar", "Ajustes", "Cancelar"),
            ("es-419", "Play Juegos", "Cuenta de acceso", "Cambiar", "Guardar", "Cancelar", "Configuración", "Cancelar"),
            ("pt-BR", "Play Games", "Conta de login", "Mudar", "Salvar", "Cancelar", "Ajustes", "Cancelar"),
            ("pt-PT", "Play Games", "Conta de início de sessão", "Alterar", "Guardar", "Cancelar", "Definições", "Cancelar"),
            ("fr", "Play Jeux", "Compte de connexion", "Changer", "Enregistrer", "Annuler", "Réglages", "Annuler"),
            ("de", "Play Spiele", "Konto für die Anmeldung", "Ändern", "Speichern", "Abbrechen", "Einstellungen", "Abbrechen"),
            ("it", "Play Giochi", "Account di accesso", "Cambia", "Salva", "Annulla", "Impostazioni", "Annulla"),
            ("nl", "Play Games", "Inlogaccount", "Wijzigen", "Opslaan", "Annuleren", "Instellingen", "Annuleer"),
            ("pl", "Gry Play", "Konto używane do logowania", "Zmień", "Zapisz", "Anuluj", "Ustawienia", "Anuluj"),
            ("ru", "Play Игры", "Аккаунт для входа", "Изменить", "Сохранить", "Отмена", "Настройки", "Отменить"),
            ("uk", "Play Ігри", "Обліковий запис для входу", "Змінити", "Зберегти", "Скасувати", "Параметри", "Скасувати"),
            ("tr", "Play Games", "Oturum açılan hesap", "Değiştir", "Kaydet", "İptal", "Ayarlar", "Vazgeç"),
            ("id", "Play Game", "Akun login", "Ubah", "Simpan", "Batal", "Pengaturan", "Batalkan"),
            ("ms", "Play Games", "Akaun log masuk", "Tukar", "Simpan", "Batal", "Seting", "Batal"),
            ("th", "Play Games", "บัญชีที่ลงชื่อเข้าใช้", "เปลี่ยน", "บันทึก", "ยกเลิก", "การตั้งค่า", "ยกเลิก"),
            ("ja", "Play Games", "ログイン アカウント", "変更", "保存", "キャンセル", "設定", "キャンセル"),
            ("ko", "Play 게임즈", "로그인 계정", "변경", "저장", "취소", "설정", "취소"),
            ("zh-Hans", "Play Games", "登录账号", "更改", "保存", "取消", "设置", "取消"),
            ("zh-Hant", "Play 遊戲", "登入帳戶", "變更", "儲存", "取消", "設定", "取消"),
            ("ar", "ألعاب Play", "الحساب المستخدَم لتسجيل الدخول", "تغيير", "حفظ", "إلغاء", "الإعدادات", "إلغاء"),
            ("hi", "Play Games", "इस खाते से साइन इन किया गया है", "बदलें", "सेव करें", "रद्द करें", "सेटिंग", "रद्द करें"),
            ("cs", "Hry Play", "Účet pro přihlašování", "Změnit", "Uložit", "Zrušit", "Nastavení", "Zrušit"),
            ("ro", "Jocuri Play", "Contul folosit la conectare", "Schimbă", "Salvează", "Anulați", "Configurări", "Anulați"),
            ("hu", "Play Játékok", "Bejelentkezési fiók", "Módosítás", "Mentés", "Mégse", "Beállítások", "Mégsem"),
            ("sv", "Play Spel", "Inloggningskonto", "Ändra", "Spara", "Avbryt", "Inställningar", "Avbryt"),
            ("da", "Play Spil", "Konto til login", "Skift", "Gem", "Annuller", "Indstillinger", "Annuller"),
            ("nb", "Play Spill", "Påloggingskonto", "Endre", "Lagre", "Avbryt", "Innstillinger", "Avbryt"),
            ("fi", "Play Pelit", "Sisäänkirjautumistili", "Vaihda", "Tallenna", "Peru", "Asetukset", "Kumoa"),
            ("el", "Play Games", "Λογαριασμός σύνδεσης", "Αλλαγή", "Αποθήκευση", "Ακύρωση", "Ρυθμίσεις", "Ακύρωση"),
            ("he", "Play Games", "חשבון לכניסה", "שינוי", "שמירה", "ביטול", "הגדרות", "ביטול")
        };

        /// <summary>True when the player asks to open the settings.</summary>
        internal static async UniTask<bool> ShowAsync(bool ios) {
            var word  = words[Find(DeviceLanguage())];
            var title = ios ? "Game Center" : word.Account;
            var path  = ios ? $"{word.Settings} › Game Center" : $"{word.PlayGames} › {word.Account} › {Application.productName} › {word.Change} › {word.Save}";
            return await PlatformSdk.ShowAlertAsync(new PlatformAlert(title, path, new[] {
                new PlatformAlertAction(ios ? word.CancelOnIOS : word.Cancel, PlatformAlertActionStyle.Cancel),
                new PlatformAlertAction(ios ? word.Settings : word.PlayGames)
            })) == 1;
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
                // Java's old codes.
                "iw"         => "he",
                "in"         => "id",
                _            => language
            };
            return Math.Max(0, Array.FindIndex(words, word => word.Language == wanted));

            bool Has(string part) => parts.Skip(1).Contains(part, StringComparer.OrdinalIgnoreCase);
        }

        #if UNITY_ANDROID && !UNITY_EDITOR
        private static string DeviceLanguage() {
            using var locales = new AndroidJavaClass("java.util.Locale");
            using var locale  = locales.CallStatic<AndroidJavaObject>("getDefault");
            return locale.Call<string>("toLanguageTag");
        }
        #elif UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern string ROAuthLanguage();
        private static string DeviceLanguage() => ROAuthLanguage();
        #else
        private static string DeviceLanguage() => "en";
        #endif
    }
}