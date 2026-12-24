using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using RiseOn.Platform;
using UnityEngine;

namespace RiseOn.Auth {
    /// <summary>The device's dialog that names the way to the sign-out in Google's Play Games settings, in the language of the device.</summary>
    internal static class SignOutGuide {
        // The player looks for these words on Google's screens, so they are Google's own, read from Google Play services 26.
        private static readonly (string Language, string PlayGames, string Account, string Change, string SignOut, string Save, string Cancel)[] words = {
            ("en", "Play Games", "Sign in account", "Change", "Sign out", "Save", "Cancel"),
            ("vi", "Play Games", "Tài khoản đăng nhập", "Thay đổi", "Đăng xuất", "Lưu", "Hủy"),
            ("es", "Play Juegos", "Cuenta de inicio de sesión", "Cambiar", "Cerrar sesión", "Guardar", "Cancelar"),
            ("es-419", "Play Juegos", "Cuenta de acceso", "Cambiar", "Salir", "Guardar", "Cancelar"),
            ("pt-BR", "Play Games", "Conta de login", "Mudar", "Sair", "Salvar", "Cancelar"),
            ("pt-PT", "Play Games", "Conta de início de sessão", "Alterar", "Terminar sessão", "Guardar", "Cancelar"),
            ("fr", "Play Jeux", "Compte de connexion", "Changer", "Se déconnecter", "Enregistrer", "Annuler"),
            ("de", "Play Spiele", "Konto für die Anmeldung", "Ändern", "Abmelden", "Speichern", "Abbrechen"),
            ("it", "Play Giochi", "Account di accesso", "Cambia", "Esci", "Salva", "Annulla"),
            ("nl", "Play Games", "Inlogaccount", "Wijzigen", "Uitloggen", "Opslaan", "Annuleren"),
            ("pl", "Gry Play", "Konto używane do logowania", "Zmień", "Wyloguj się", "Zapisz", "Anuluj"),
            ("ru", "Play Игры", "Аккаунт для входа", "Изменить", "Выйти", "Сохранить", "Отмена"),
            ("uk", "Play Ігри", "Обліковий запис для входу", "Змінити", "Вийти", "Зберегти", "Скасувати"),
            ("tr", "Play Games", "Oturum açılan hesap", "Değiştir", "Oturumu kapat", "Kaydet", "İptal"),
            ("id", "Play Game", "Akun login", "Ubah", "Logout", "Simpan", "Batal"),
            ("ms", "Play Games", "Akaun log masuk", "Tukar", "Log keluar", "Simpan", "Batal"),
            ("th", "Play Games", "บัญชีที่ลงชื่อเข้าใช้", "เปลี่ยน", "ออกจากระบบ", "บันทึก", "ยกเลิก"),
            ("ja", "Play Games", "ログイン アカウント", "変更", "ログアウトする", "保存", "キャンセル"),
            ("ko", "Play 게임즈", "로그인 계정", "변경", "로그아웃", "저장", "취소"),
            ("zh-Hans", "Play Games", "登录账号", "更改", "退出账号", "保存", "取消"),
            ("zh-Hant", "Play 遊戲", "登入帳戶", "變更", "登出", "儲存", "取消"),
            ("ar", "ألعاب Play", "الحساب المستخدَم لتسجيل الدخول", "تغيير", "تسجيل الخروج", "حفظ", "إلغاء"),
            ("hi", "Play Games", "इस खाते से साइन इन किया गया है", "बदलें", "साइन आउट करें", "सेव करें", "रद्द करें"),
            ("cs", "Hry Play", "Účet pro přihlašování", "Změnit", "Odhlásit se", "Uložit", "Zrušit"),
            ("ro", "Jocuri Play", "Contul folosit la conectare", "Schimbă", "Deconectează-te", "Salvează", "Anulați"),
            ("hu", "Play Játékok", "Bejelentkezési fiók", "Módosítás", "Kijelentkezés", "Mentés", "Mégse"),
            ("sv", "Play Spel", "Inloggningskonto", "Ändra", "Logga ut", "Spara", "Avbryt"),
            ("da", "Play Spil", "Konto til login", "Skift", "Log ud", "Gem", "Annuller"),
            ("nb", "Play Spill", "Påloggingskonto", "Endre", "Logg av", "Lagre", "Avbryt"),
            ("fi", "Play Pelit", "Sisäänkirjautumistili", "Vaihda", "Kirjaudu ulos", "Tallenna", "Peru"),
            ("el", "Play Games", "Λογαριασμός σύνδεσης", "Αλλαγή", "Αποσύνδεση", "Αποθήκευση", "Ακύρωση"),
            ("he", "Play Games", "חשבון לכניסה", "שינוי", "יציאה", "שמירה", "ביטול")
        };

        /// <summary>True when the player asks to open the settings.</summary>
        internal static async UniTask<bool> ShowAsync() {
            var word = words[Find(DeviceLanguage())];
            var path = $"{word.PlayGames} › {word.Account} › {Application.productName} › {word.Change} › {word.SignOut} › {word.Save}";
            return await PlatformSdk.ShowAlertAsync(new PlatformAlert(word.SignOut, path, new[] { new PlatformAlertAction(word.Cancel, PlatformAlertActionStyle.Cancel), new PlatformAlertAction(word.PlayGames) })) == 1;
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
        #else
        private static string DeviceLanguage() => "en";
        #endif
    }
}