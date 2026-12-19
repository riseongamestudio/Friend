# RiseOn Friends

Lập trình viên game dùng `com.riseon.friends` để đọc danh sách bạn Play Games v2/Game Center, xin quyền và mở UI kết bạn của nền tảng. Game tự vẽ danh sách từ `FriendPlayer`; pack không sở hữu quan hệ bạn bè hoặc backend.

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
| Unity | 6000.7.0f1 | Unity Hub | Editor, Android, iOS; desktop trả Unsupported |
| Odin Inspector | License của project | Asset Store, bật `ODIN_INSPECTOR_4_1_1` | Gate mọi assembly và controls Editor |
| `com.riseon.auth` | 5.0.5 | Registry RiseOn | Session và AuthPlayer |
| `com.riseon.bootstrap` | 6.0.11 | Registry RiseOn | BootStep và thứ tự khởi động |
| `com.riseon.debug` | 5.0.8 | Registry RiseOn | Menu kiểm cho dev |
| `com.riseon.core` | 8.0.19 | Registry RiseOn | Controls Editor và CodeRename |
| `com.google.play.games` | 2.3.0 | Registry RiseOn | Play Games v2 trên Android |
| `com.unity.modules.androidjni` | 1.0.0 | Module Unity | Module runtime của pack |
| `com.unity.modules.uielements` | 1.0.0 | Module Unity | Module runtime của pack |
| `com.unity.modules.unitywebrequesttexture` | 1.0.0 | Module Unity | Module runtime của pack |
| `com.unity.modules.imageconversion` | 1.0.0 | Module Unity | Module runtime của pack |
| `com.unity.modules.imgui` | 1.0.0 | Module Unity | Module runtime của pack |
| `com.annulusgames.lit-motion` | 2.0.2 | OpenUPM | Fade overlay mô phỏng |
| `com.apple.unityplugin.gamekit` | 4.1.0 | Dev iOS cài thêm trên Mac | Xác thực và Game Center |
| `com.apple.unityplugin.core` | 3.3.0 | Dev iOS cài thêm trên Mac | Native interop Apple |

## Cài đặt

Người tích hợp thêm các registry vào `Packages/manifest.json`; scope cụ thể của RiseOn thắng scope `com.google` của OpenUPM:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon", "com.google.play.games"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": { "com.riseon.friends": "4.0.4" }
}
```
<!-- /riseon:self-install -->

Người phát triển dùng `file:D:/Unity/Projects/Friends` cho checkout local. Người cài qua Git dùng `https://github.com/riseongamestudio/Friend.git`. Người tích hợp dùng version Friends đã phát hành trong ví dụ trên.

## Tổng quan

Dev cài Friends 2.0.0 và các dependency bằng version registry trong package.json. Dev nâng từ 1.0.0 đọc cách đổi public result và đường dẫn asset trong CHANGELOG.

Game đọc `FriendsResult<T>.Succeeded`, `Value`, `Error`; game đọc lỗi native bằng `Code`, `Operation`, `Platform`, `Message`, `VendorDomain`, `VendorCode`.

Dev mở các mô phỏng đồng thời trong Play Mode rồi chọn tab Auth, Friends hoặc Leaderboard trong một dock UI Toolkit. Tab đang chọn là vùng điều khiển duy nhất; dev bấm **Bring controls forward** để nâng dock lên order 32767. Dev chọn Overlay order trong settings pack để đặt order khi chọn lại tab; dock cuộn dọc khi cửa sổ hẹp. Dev bấm Hide simulation controls trong Auth/Friends hoặc Close simulated native UI trong Leaderboard để đóng vùng của pack đó.

Game chạy startup qua `AuthSdk.Boot` rồi các BootStep phụ thuộc; gọi `AuthSdk.ConnectAsync` trước Boot trả NotStarted. Game build desktop/WebGL vẫn qua validator và nhận Unsupported từ API; Boot trả NotApplicable kèm lý do và mỗi pack ghi một lỗi lúc khởi tạo.


Lập trình viên đặt `FriendsSdk.Boot` sau `AuthSdk.Boot` trong boot plan; bước Friends chỉ dựng adapter và đăng ký snapshot Auth. Boot LocalOnly vẫn dựng Friends; mọi operation dịch vụ trả `NotSignedIn`.

Game gọi `LoadFriendsAsync(count)` với số lượng dương do game chọn. Game truyền đúng `FriendCursor` trả về vào lần Next; cursor được tiêu thụ một lần, gắn session/query và không phải token của nền tảng. Game dùng `forceReload: true` ở trang đầu khi người chơi yêu cầu refresh. Caller hủy waiter bằng `CancellationToken`; native vẫn chạy và giữ gate Busy đến khi hoàn tất.

Game gọi `RequestFriendsAccessAsync()` từ thao tác người chơi. Load và resume không mở consent. Android xin resolution mới mỗi lần bấm; hủy consent trả Denied. iOS giữ Denied và Restricted riêng. Game nhận lỗi gốc qua `FriendsError.Operation`, `Platform`, `VendorDomain`, `VendorCode`, `Message`; lỗi mạng không trở thành Denied.

Game gọi `ShowAddFriendAsync(target)` để mở compare profile Android; target null mở search. iOS bỏ qua target và mở Messages để người chơi chọn người nhận. Game không dùng Presented/Closed làm bằng chứng đã gửi/chấp nhận lời mời hoặc đã kết bạn. Game chủ động refresh khi cần cập nhật danh sách. Game Center chỉ trả bạn cùng cấp quyền cho game có cùng bundle ID. Game không có API đếm lời mời đang chờ hoặc tìm tên rồi nhận dữ liệu; người chơi dùng UI nền tảng, với layout/màu do hệ điều hành quản lý.

## Hướng dẫn nhanh

Lập trình viên gắn subscription vào vòng đời view và bỏ mọi bản sao khi `InvalidationVersion` đổi:

```csharp
using System;
using RiseOn.Friends;

long invalidation = -1;
IDisposable subscription = FriendsSdk.ObserveState(state => {
    if (invalidation == state.InvalidationVersion) return;
    invalidation = state.InvalidationVersion;
    // Clear the game's friends, photos, and derived data here.
});

var page = await FriendsSdk.LoadFriendsAsync(count: 20);
if (page.Succeeded) {
    foreach (var player in page.Value.Players) {
        // DisplayName can be null. Photo completion validates this friend query.
        var version = FriendsSdk.State.InvalidationVersion;
        var photo = await player.LoadPhotoAsync();
        if (version != FriendsSdk.State.InvalidationVersion) continue;
        // Display the photo only while this query remains valid.
    }
    var next = page.Value.Next;
}

// Dispose when the view closes.
subscription.Dispose();
```

Game đọc phần tử `FriendPage.Players` bằng `FriendPlayer`. Game vẫn gọi `player.LoadPhotoAsync(token)` để nhận `RiseOn.Auth.AuthResult<AuthPhoto>`. Friends kiểm lease sau khi toàn bộ lời gọi Auth hoàn tất: reload, thay đổi quyền, request consent, resume Android, đổi/mất session, shutdown hoặc hết hạn đều chặn Success cũ, kể cả ảnh null. Lỗi native giữ nguyên instance/domain/code; hủy một waiter không hủy native hay waiter khác.

Game truyền `player.Identity` vào `FriendsSdk.ShowAddFriendAsync` hoặc API dịch vụ nhận `AuthPlayer`; ID/platform/generation/tên được giữ nguyên. `Identity` chỉ làm target và từ chối tải ảnh bằng lỗi `InvalidPlayer` có hướng dẫn. Game tải ảnh bạn qua `FriendPlayer.LoadPhotoAsync`, không gọi `Identity.LoadPhotoAsync`. Người tích hợp vẫn bỏ kết quả đã nhận nếu view/query bị invalidated trước lúc dùng; pack không thu hồi các bản sao game đã giữ.

Game chỉ dùng friend data Google cho chức năng bạn bè hiển thị cho người chơi; không gửi analytics/quảng cáo/nghiên cứu/bên thứ ba. Pack chỉ giữ dữ liệu trong bộ nhớ. Game xóa cả dữ liệu dẫn xuất/ảnh/bản sao khi invalidated, iOS denied/restricted hoặc quá hạn. Game không lưu friend data vào save/cloud. Android kiểm hạn 30 ngày lịch tại load/resume; ảnh cũng chặn dữ liệu hết hạn. Refresh lỗi không trả cache quá hạn thành success. Reload iOS xóa dữ liệu đã thu thập trước khi nhận danh sách mới, kể cả bạn không còn chia sẻ.

Người cấu hình mở **Project Settings > RiseOn > Friends** hoặc **RiseOn/Friends/Settings**, nhập lý do iOS, bấm **Preview reason changes**, kiểm file/tác động rồi bấm **Apply access reason**. Build xuất đúng lý do đã **Apply access reason** sang `NSGKFriendListUsageDescription`; lý do trống chặn build iOS. Game tự localize bằng `InfoPlist.strings`. Khi export có key khác, người cấu hình chọn **Use export as draft** rồi **Preview reason changes** / **Apply access reason**, hoặc **Replace access reason in export** theo thông tin file đang hiển thị. Import/mở trang/build không tự sửa xung đột hoặc AppId/entitlement.

Người kiểm Editor chọn Android/iOS khớp Auth simulation. Fixture ở `Library/RiseOn/FriendsSimulation`; overlay dùng UIDocument, theo Editor skin và sortingOrder mặc định 30010, sửa được trong 30000–32767 theo quy ước studio. Người kiểm dùng scenario Paged/Empty/HiddenName/PhotoError, consent/revoke, lỗi refresh, Pending và lỗi Messages/OS cũ; account switch/loss dùng Auth simulation. Người kiểm hoàn tất callback Pending bằng nút explicit. Debug chỉ hiển thị state/error/count, không identity; Load/Next/Refresh/Request access/Show đều do người kiểm bấm.

Lập trình viên xử lý warning **ROFR001** bằng API FriendsSdk tương ứng. Analyzer chỉ áp dụng assembly tham chiếu Friends; game trùng namespace vẫn được kiểm. Lập trình viên dùng `#pragma warning disable ROFR001` tại đoạn bypass có chủ đích. Runtime kiểm session trước operation; analyzer/guard không chứng minh bắt mọi bypass.

Dev mở trang với reason trống thấy gợi ý trung tính; sau khi sửa field hoặc thử **Apply access reason** với reason rỗng/khoảng trắng, dev thấy lỗi đỏ cạnh field và nút **Apply access reason** bị vô hiệu; lỗi ghi asset hiện cạnh field và draft còn khi quay lại trang. Dev **Apply access reason** thành công lấy lại reason hiện tại từ asset khi mở lại trang. Dev rời trang với draft không hợp lệ chọn **Keep draft** hoặc **Discard unapplied reason**; với draft hợp lệ chọn **Apply access reason** hoặc **Discard unapplied reason**; dev thay reason trong export qua **Replace access reason in export** riêng.

## Thành phần

| Người bảo trì đọc | Trách nhiệm |
|---|---|
| [Runtime/State](Runtime/State/README.md) | Main thread, sticky state, invalidation và lỗi |
| [Runtime/Platforms](Runtime/Platforms/README.md) | Native buffers/consent/UI và ownership ảnh |
| [Editor](Editor/README.md) | **Preview reason changes** / **Apply access reason**, build validation, simulation |
| [Generator~](https://github.com/riseongamestudio/Friend/blob/v2.0.0/Generator~/README.md) | Source/build/check analyzer |
| Tests/Editor, Tests/PlayMode | Người kiểm chạy Unity Test Runner với package testable |

Người nghiệm thu phân biệt tests Editor/compile với runtime native. Nhánh SignedIn, consent/revoke, ảnh, phân trang thực, compare/search/Messages cần tài khoản test/console/provisioning đúng game và thiết bị iOS thật; simulator không thay thế kiểm đó.

Người bảo trì đối chiếu [PlayersClient](https://developers.google.com/android/reference/com/google/android/gms/games/PlayersClient), [PGS Friends](https://developer.android.com/games/pgs/android/friends), [Google terms](https://developer.android.com/games/pgs/terms#privacy_and_data_protection), [GameKit friends](https://developer.apple.com/documentation/gamekit/connecting-players-with-their-friends-in-your-game) và [Messages friend request](https://developer.apple.com/documentation/gamekit/gklocalplayer/presentfriendrequestcreator(from:)-7j1kn).

## Lịch sử thay đổi

Người nâng cấp đọc [CHANGELOG](CHANGELOG.md).

## Profile khởi động

Dev cấu hình bật/tắt, chặn/nền, predecessor, weight, text, action lỗi và ngưỡng chậm trong **Project Settings > RiseOn > Bootstrap**, theo từng profile. Pack chỉ khai `CreateDefaults()` và dependency bắt buộc; settings nghiệp vụ vẫn thuộc pack này.

Auto mặc định kích hoạt boot một lần từ scene đầu tiên (scene chưa gán dùng Default). Dev muốn kích hoạt chủ động tắt Auto và gọi `BootstrapSdk.Start(BootProfiles.Gameplay)` sau khi sinh key profile tr?n trang Bootstrap; hàm trả ngay cùng `BootRun` khi gọi lại cùng profile. Dev `await BootstrapSdk.Completed` để chờ bước chặn hoặc gọi `WhenReady()` trên BootStep tương ứng của pack để đọc kết quả bước. Chờ trước kích hoạt hoặc bước bị tắt báo lỗi rõ; profile khác sau kích hoạt bị từ chối. Dev đọc Snapshot/Report để xem cả bước nền.

## Giấy phép

Người phân phối đọc [MIT](LICENSE.md); SDK vendor giữ giấy phép riêng của vendor.
