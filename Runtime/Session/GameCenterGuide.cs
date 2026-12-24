#if UNITY_IOS && !UNITY_EDITOR
using System.Linq;
#endif
using Cysharp.Threading.Tasks;
using RiseOn.Platform;

namespace RiseOn.Auth {
    /// <summary>The way to Settings > Game Center, in the device's dialog and in the words of iOS, for an iPhone where no link opens that page.</summary>
    internal static class GameCenterGuide {
        // As iOS itself writes them, in the language of the device: the player looks for these words in Settings.
        private static readonly (string Language, string Settings, string Cancel)[] words = {
            ("en", "Settings", "Cancel"),
            ("vi", "Cài đặt", "Hủy"),
            ("es", "Ajustes", "Cancelar"),
            ("es-419", "Configuración", "Cancelar"),
            ("pt-BR", "Ajustes", "Cancelar"),
            ("pt-PT", "Definições", "Cancelar"),
            ("fr", "Réglages", "Annuler"),
            ("de", "Einstellungen", "Abbrechen"),
            ("it", "Impostazioni", "Annulla"),
            ("nl", "Instellingen", "Annuleer"),
            ("pl", "Ustawienia", "Anuluj"),
            ("ru", "Настройки", "Отменить"),
            ("uk", "Параметри", "Скасувати"),
            ("tr", "Ayarlar", "Vazgeç"),
            ("id", "Pengaturan", "Batalkan"),
            ("ms", "Seting", "Batal"),
            ("th", "การตั้งค่า", "ยกเลิก"),
            ("ja", "設定", "キャンセル"),
            ("ko", "설정", "취소"),
            ("zh-Hans", "设置", "取消"),
            ("zh-Hant", "設定", "取消"),
            ("ar", "الإعدادات", "إلغاء"),
            ("hi", "सेटिंग", "रद्द करें"),
            ("cs", "Nastavení", "Zrušit"),
            ("ro", "Configurări", "Anulați"),
            ("hu", "Beállítások", "Mégsem"),
            ("sv", "Inställningar", "Avbryt"),
            ("da", "Indstillinger", "Annuller"),
            ("nb", "Innstillinger", "Avbryt"),
            ("fi", "Asetukset", "Kumoa"),
            ("el", "Ρυθμίσεις", "Ακύρωση"),
            ("he", "הגדרות", "ביטול")
        };

        /// <summary>True when the player asks for the settings. Without <paramref name="canOpen"/> the dialog only names the way.</summary>
        internal static async UniTask<bool> ShowAsync(bool canOpen) {
            var word    = words[Language()];
            var path    = $"{word.Settings} › Game Center";
            var actions = canOpen
                ? new[] { new PlatformAlertAction(word.Cancel, PlatformAlertActionStyle.Cancel), new PlatformAlertAction(word.Settings) }
                : new[] { new PlatformAlertAction("OK") };
            return await PlatformSdk.ShowAlertAsync(new PlatformAlert("Game Center", path, actions)) == 1;
        }

        #if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int ROAuthLanguage(string languages);

        private static int Language() => ROAuthLanguage(string.Join(" ", words.Select(word => word.Language)));
        #else
        private static int Language() => 0;
        #endif
    }
}