# RiseOn Auth

Dev dùng `com.riseon.auth` để kết nối Google Play Games v2 trên Android hoặc Game Center trên iOS. Game nhận trạng thái phiên và người chơi qua namespace `RiseOn.Auth`; game tự quyết định lúc dùng cloud, bảng hạng, thành tựu hoặc bạn bè.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Tổng quan](#tổng-quan)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Thành phần](#thành-phần)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

| Phụ thuộc | Version | Dev lấy từ | Dev dùng cho |
|---|---|---|---|
| Unity | 6000.3 | Unity Hub | Editor, Android, iOS; desktop trả Unsupported |
| Odin Inspector | License của project | Asset Store, bật `ODIN_INSPECTOR` | Gate mọi assembly và controls Editor |
| `com.riseon.bootstrapper` | 4.0.0 | Registry RiseOn | BootStep và thứ tự khởi động |
| `com.riseon.debug` | 3.0.1 | Registry RiseOn | Menu kiểm cho dev |
| `com.riseon.utils` | 6.1.0 | Registry RiseOn | Controls Editor và CodeRename |
| `com.google.play.games` | 2.3.0 | Registry RiseOn | Play Games v2 trên Android |
| `com.unity.modules.uielements` | 1.0.0 | Module Unity | Module runtime của pack |
| `com.unity.modules.unitywebrequesttexture` | 1.0.0 | Module Unity | Module runtime của pack |
| `com.unity.modules.imageconversion` | 1.0.0 | Module Unity | Module runtime của pack |
| `com.unity.modules.androidjni` | 1.0.0 | Module Unity | Module runtime của pack |
| `com.apple.unityplugin.gamekit` | 4.1.0 | Dev iOS cài thêm trên Mac | Xác thực và Game Center |
| `com.apple.unityplugin.core` | 3.3.0 | Dev iOS cài thêm trên Mac | Native interop Apple |

Dev Android đặt min SDK ít nhất API 24, chạy Google setup bằng ID từ Play Console và cấu hình đúng signing/tester. Dev iOS dùng Apple Build Settings với Apple.GameKit và automatic entitlements bật; console và provisioning cần kiểm trên build thật.

Dev Windows dùng dependency mặc định của Auth để phát triển Android và mô phỏng cả Android/iOS; không cài Apple GameKit/Core vào project Windows. Apple release 27.0 có hook native không hỗ trợ Windows. Dev tiếp tục project cũ phải bỏ các entry Apple trực tiếp khỏi manifest của project Windows; dependency lock được Unity resolve lại. Dev iOS dùng project trên Mac với các dependency Apple bên dưới. Auth không sửa source/gate vendor, không chặn exception hoặc tắt log vendor.

## Cài đặt

Dev cài Auth và các dependency đã phục vụ qua registry RiseOn theo manifest dưới đây.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon", "com.google.play.games", "com.apple.unityplugin"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.google", "com.cysharp", "com.annulusgames"]
    }
  ],
  "dependencies": {
    "com.riseon.auth": "3.0.1"
  }
}
```
<!-- /riseon:self-install -->

Dev lấy Play Games 2.3.0 từ [GooglePlayGamesMirror](https://github.com/riseongamestudio/GooglePlayGamesMirror), giữ source, GUID, license và notice chính chủ. Dev iOS cài thêm Apple GameKit/Core trong manifest project trên Mac bằng version đã phục vụ hoặc tarball đã build có provenance; project Windows không thêm Apple. Scope `com.google.play.games` cụ thể giữ EDM4U ở OpenUPM; dev không chuyển cả `com.google` sang registry RiseOn và không import thêm EDM4U DLL.

Dev tạo UPM Google bằng cách khôi phục package con `Assets/GooglePlayGames/com.google.play.games` từ unitypackage 2.3.0, giữ metadata, license và notice. Dev Apple dùng build script chính chủ `python3 build.py -p Core GameKit`, giữ native libraries trong tarball; source C# chưa build không đủ để chạy iOS. Hướng dẫn vendor: [Google](https://github.com/playgameservices/play-games-plugin-for-unity), [Apple](https://github.com/apple/unityplugins/tree/27.0).

Dev iOS thêm hai entry sau vào `dependencies` của project trên Mac khi registry đã phục vụ đúng artifact; nếu chưa có mirror thì dùng đường dẫn tarball local thay version. Auth chỉ compile assembly `RiseOn.Auth.GameKit` khi SDK tương ứng có mặt và target là iOS. Adapter đăng ký factory nội bộ trước Boot, không xác thực từ getter. Thiếu/sai version SDK sẽ thành issue có nút hướng dẫn và chặn build iOS; Auth không tự cài package hoặc chuyển sang mô phỏng trong Player.

```json
{
  "com.apple.unityplugin.gamekit": "4.1.0",
  "com.apple.unityplugin.core": "3.3.0"
}
```

Dev dùng Git URL `https://github.com/riseongamestudio/Auth.git`; dependencies của Git package vẫn lấy từ manifest/registry. Dev dùng thư mục local bằng `"com.riseon.auth": "file:D:/path/to/Auth"`.

## Tổng quan

Dev cài Auth 2.0.0 và các dependency bằng version registry trong package.json. Dev nâng từ 1.0.0 đọc cách đổi public result và đường dẫn asset trong CHANGELOG.

Game đọc `AuthResult<T>.Succeeded`, `Value`, `Error`; game đọc lỗi native bằng `Code`, `Operation`, `Platform`, `Message`, `VendorDomain`, `VendorCode`.

Dev mở các mô phỏng đồng thời trong Play Mode rồi chọn tab Auth, Friends hoặc Leaderboard trong một dock UI Toolkit. Tab đang chọn là vùng điều khiển duy nhất; dev bấm **Bring controls forward** để nâng dock lên order 32767. Dev chọn Overlay order trong settings pack để đặt order khi chọn lại tab; dock cuộn dọc khi cửa sổ hẹp. Dev bấm Hide simulation controls trong Auth/Friends hoặc Close simulated native UI trong Leaderboard để đóng vùng của pack đó.

Game chạy startup qua `AuthSdk.Boot` rồi các BootStep phụ thuộc; gọi `AuthSdk.ConnectAsync` trước Boot trả NotStarted. Game build desktop/WebGL vẫn qua validator và nhận Unsupported từ API; Boot trả NotApplicable kèm lý do và mỗi pack ghi một lỗi lúc khởi tạo.


Dev dùng bước Auth đã đăng ký trong boot plan của Bootstrapper; `AuthSdk.Boot` là tham chiếu chung để bước khác khai dependency. Auth tự nhận kết quả auto sign-in native Play Games hoặc authenticate Game Center. Android gọi GamesSignInClient trực tiếp: Boot dùng isAuthenticated, retry thủ công dùng signIn rồi đọc lại native authentication/current player. Auth không lấy SignedIn hoặc ảnh self từ cache người dùng của Unity plugin PGS; adapter nghiệp vụ vẫn phải dùng guard và không được coi cache C# vendor là danh tính hiện thời. Người chơi chỉ thấy UI do nền tảng cung cấp. `LocalOnly` cho phép chơi và lưu local; lỗi cấu hình/linkage là `Failed`.

Game đọc `AuthSdk.State` hoặc giữ subscription từ `ObserveState`. Subscription nhận ngay snapshot hiện tại, sau đó mỗi version một lần trên Unity main thread. Game dispose subscription khi màn hình/đối tượng không dùng nữa. Getter không khởi động SDK.

Game có thể đặt nút kết nối trong settings của game và gọi `ConnectAsync`. Các caller cùng chờ một attempt; hủy một waiter chỉ hủy phần chờ đó. Khi SDK không callback, attempt tiếp tục chờ; Auth không tạo timeout thành công hoặc retry timer. Người chơi quản lý đăng nhập/đổi tài khoản trong nền tảng.

## Hướng dẫn nhanh

1. Dev cài dependencies, mở **Project Settings > RiseOn > Auth**, xử lý Issues và dùng các nút mở tool vendor.
2. Dev Android chạy Google setup rồi bấm **Apply suppression** ở issue. Thao tác chỉ sửa metadata suppression trong manifest Google; auto sign-in, welcome UI và lịch sử Play Games vẫn có thể xuất hiện. Import, mở settings và build chỉ kiểm cấu hình.
3. Dev kiểm bước Auth trong boot plan; consumer dùng `Requires(AuthSdk.Boot)` khi cần thứ tự khởi động. `SignedIn` trả `Succeeded`; `LocalOnly` trả `Degraded` và cho phép các bước phụ thuộc tiếp tục. Auth không tạo settings asset riêng cho lịch chạy; **Open boot plan** mở profile Bootstrapper.
4. Game đăng ký trạng thái; game chỉ gửi lệnh dịch vụ khi `SignedIn`.

```csharp
using System;
using RiseOn.Auth;

public class AuthManager : IDisposable {
    private readonly IDisposable subscription;

    public AuthManager() {
        subscription = AuthSdk.ObserveState(state => {
            // Update service availability; local play remains available.
        });
    }

    public void Dispose() { subscription.Dispose(); }
}
```

Dev adapter dịch vụ chụp `state.Generation` rồi `await AuthSdk.ValidateSessionAsync(generation)` ngay trước operation. Game hoặc adapter nhận `StaleSession` khi tài khoản đổi/mất auth; không tiếp tục gửi lệnh bằng dữ liệu phiên cũ. Resume chỉ đọc native state, không yêu cầu sign-in UI. Guard không chứng minh cloud usable và không phát hiện mọi bypass của SDK cùng một tài khoản.

Game dùng `state.Self.Id`, `DisplayName` nullable và `await state.Self.LoadPhotoAsync()`. Ảnh thành công có thể là null; ảnh có dữ liệu PNG managed, game tự tạo/huỷ Texture2D khi cần hiển thị. Dev adapter dùng `AuthPlayer.FromPlatformId` với ID opaque thật, đúng platform và generation; iOS player khác self cần loader managed của adapter đang sở hữu GKPlayer vì binding Apple không có lookup player tuỳ ý bằng ID. Adapter giữ native handle qua hết await và release trong finally; không dispose singleton vendor. Game không dùng tên, rank hoặc ID game làm ID nền tảng.

Dev Editor chọn Android/iOS và scenario trong **Editor simulation**, rồi vào Play Mode. Fixture nằm ở `Library/RiseOn/AuthSimulation`; overlay có nhãn mô phỏng, UIDocument, theme Editor và sorting order 30000–32767, không cần EventSystem. Overlay cho phép hoàn tất callback đang chờ, đổi/mất account và phát event trùng. Reset fixture chỉ có ở Editor và kết thúc session cũ.

Dev dùng Debug **Show session status** để đọc status/native error và **Connect** để thử lại có chủ đích. Debug không in full identity, photo URL hoặc credential. Dev xử lý `ROAU001` bằng AuthSdk và `ROAU002` bằng AuthPlayer; khi adapter bắt buộc gọi native identity guard, dev dùng `#pragma warning disable ROAU001` hoặc `ROAU002` đúng tác vụ, cục bộ kèm lý do. Analyzer chỉ chạy ở assembly tham chiếu Auth, phân biệt symbol thật với tên/namespace giống nhau và không cấm API nghiệp vụ GameKit khác.

## Thành phần

| Thành phần | Việc của người dùng | Chi tiết |
|---|---|---|
| AuthSdk và Boot | Game kết nối theo boot plan; nhận trạng thái và hủy waiter | [Boot](Runtime/Boot/README.md) |
| Session | Dev adapter xác nhận generation trước operation | [Session](Runtime/Session/README.md) |
| AuthPlayer | Game dùng ID/tên nullable/ảnh managed | [Players](Runtime/Players/README.md) |
| Settings và simulation | Dev setup vendor và thử scenario Editor | [Editor](Editor/README.md) |
| ROAU001 / ROAU002 | Dev tránh bypass session / managed-player API tương ứng | [Analyzer](https://github.com/riseongamestudio/Auth/blob/v2.0.0/Generator~/README.md) |

## Lịch sử thay đổi

Dev đọc [CHANGELOG](CHANGELOG.md) để xem bề mặt API và thay đổi của package.

## Profile khởi động

Dev cấu hình bật/tắt, chặn/nền, predecessor, weight, text, action lỗi và ngưỡng chậm trong **Project Settings > RiseOn > Bootstrapper**, theo từng profile. Pack chỉ khai `CreateDefaults()` và dependency bắt buộc; settings nghiệp vụ vẫn thuộc pack này.

Auto mặc định kích hoạt boot một lần từ scene đầu tiên (scene chưa gán dùng Default). Dev muốn kích hoạt chủ động tắt Auto và gọi `BootSdk.Start(BootProfiles.Gameplay)` sau khi sinh key profile tr?n trang Bootstrapper; hàm trả ngay cùng `BootRun` khi gọi lại cùng profile. Dev `await BootSdk.Completed` để chờ bước chặn hoặc gọi `WhenReady()` trên BootStep tương ứng của pack để đọc kết quả bước. Chờ trước kích hoạt hoặc bước bị tắt báo lỗi rõ; profile khác sau kích hoạt bị từ chối. Dev đọc Snapshot/Report để xem cả bước nền.

## Giấy phép

Dev dùng mã RiseOn theo [MIT](LICENSE.md). Dev phân phối SDK vendor theo license Apache-2.0 và điều kiện dịch vụ tương ứng của Google/Apple; package này không chứa binary vendor.
