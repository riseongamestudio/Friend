# Lịch sử thay đổi

Người tích hợp và người bảo trì đọc thay đổi theo [Keep a Changelog](https://keepachangelog.com/vi/1.1.0/).

## [Unreleased]

## [4.0.6] - 2026-12-19


- Published the Unity 6000.7 package as `com.riseon.friend`.
- Standardized all assemblies on `ODIN_INSPECTOR_4_1`.
- Updated the Android and iOS adapters to the singular package namespace.
- Removed obsolete package references and historical compatibility metadata.

## [4.0.4] - 2026-12-19


- Added the current friend session and native adapter contracts.
## [3.0.6] - 2026-12-18

- Release with the exclusive `ODIN_INSPECTOR_4_1` gate and current UPM validation.



## [3.0.4] - 2026-12-18

- Publish with the corrected Odin 4.1 release tooling and the exclusive `ODIN_INSPECTOR_4_1` gate.



## [3.0.3] - 2026-12-18

- Release the exclusive `ODIN_INSPECTOR_4_1` gate using the corrected UPM tooling.



- Require the licensed Odin Inspector 4.1 symbol `ODIN_INSPECTOR_4_1` exclusively.

## [3.0.2] - 2026-12-18

- Normalize the Odin Inspector 4.1 symbol gate across source, tests and generated evidence.

## [3.0.1] - 2026-12-09

- Dev dùng Auth 3.0.1 để dock giả lập chung phủ theme mọi control con; CI kiểm contract tên thao tác trên từng commit và tag.

## [3.0.0] - 2026-12-08


### Thay đổi

- Dev cấu hình lịch boot theo profile của Bootstrapper 4.0.0; pack khai mặc định qua `CreateDefaults()` và giữ cấu hình nghiệp vụ riêng.
- Consumer nhận lỗi rõ khi chờ trước kích hoạt hoặc khi profile tắt step; dependency RiseOn khớp các version đã kiểm trong sandbox local.

## [2.0.1] - 2026-12-07

### Thay đổi

- Dev tích hợp cài `com.riseon.utils` tối thiểu 5.1.3 theo bản registry đã served.

- Dev tích hợp dùng các bản cùng đợt: `com.riseon.auth` 2.0.1.

- Dev tích hợp cài `com.riseon.bootstrapper` 3.0.1 theo bảng dependency trong README.

## [2.0.0] - 2026-12-06

Người nâng từ 1.0.0 đổi tên public result theo hướng dẫn bên dưới (major 2.0.0).

### Thay đổi

- Dev thấy **Apply access reason** trong nhóm Undo sau khi ghi reason; người kiểm xác nhận Undo/Redo phục hồi đúng giá trị.

- Người bảo trì dùng FriendsActions làm nguồn tên thao tác cho nút, dialog, Undo và chỉ dẫn; người kiểm chạy contract checks để bắt tên rời rạc trên source và tài liệu toàn pack.

- Dev mở trang với reason trống thấy gợi ý trung tính và **Apply access reason** bị khóa; lỗi đỏ chỉ hiện sau khi sửa field hoặc thử **Apply access reason**. Dev bấm **Apply access reason** thành công lấy lại reason từ asset khi quay lại, không giữ draft cũ.
- Dev sửa reason rỗng/khoảng trắng thấy lỗi đỏ cạnh field; **Apply access reason** bị vô hiệu. Dev giữ draft không hợp lệ khi rời trang bằng Keep draft; lỗi ghi asset vẫn hiện và draft được giữ khi quay lại.

- Dev xuất iOS với DTD plist hợp lệ cho Xcode; Friends giữ nguyên các key ngoài lý do truy cập bạn bè.
- The game uses `FriendsResult<T>` instead of the old result wrapper.
- Game dùng `Succeeded`, `Value`, `Error` cho kết quả và `VendorDomain`/`VendorCode` cho metadata lỗi native; game có thể using cả ba namespace social mà không cần alias.
- Dev chọn tab trong dock mô phỏng chung, cuộn vùng điều khiển khi hẹp và bấm Bring controls forward để nâng dock; dev vẫn cấu hình Overlay order của pack.
- Dev chạy startup qua BootStep; API trước startup trả lỗi rõ. Game trên desktop/WebGL nhận Unsupported, Boot báo NotApplicable và không gọi SDK native.
- Dev cài Bootstrapper 3.0.0, Debug 3.0.0 và Utils 5.1.1.
- Dev cài Auth 2.0.0 từ registry RiseOn.
- Game đổi FriendsError.Domain/NativeCode thành VendorDomain/VendorCode. Dev chọn **Apply access reason** hoặc **Discard unapplied reason** cho reason draft khi rời trang; thao tác thay reason trong export có nút riêng.
- Dev chuyển `Assets/Resources/RiseOnFriendsSettings.asset` sang `Assets/RiseOn/Friends/Resources/RiseOnFriendsSettings.asset` bằng Project window và giữ `.meta`; tool không tự chuyển asset.

## [1.0.0] - 2026-12-05

### Added

- Game dùng FriendsSdk để đọc danh sách, xin quyền đọc và mở UI kết bạn nền tảng qua session Auth 1.0.0.
- Game theo dõi sticky state/invalidation có version, cursor dùng một lần, Busy/cancel waiter và dữ liệu quá hạn 30 ngày lịch.
- Người cấu hình Preview/Apply lý do iOS; Friends tự xuất NSGKFriendListUsageDescription và chặn build khi thiếu/xung đột.
- Người kiểm dùng simulation UIDocument, DebugElement, Unity tests và analyzer semantic ROFR001.
- Người bảo trì kiểm completion ảnh public qua ma trận 90 tổ hợp invalidation/thời điểm/kết quả, cùng ảnh hợp lệ, target identity, hủy waiter và callback từ worker thread.

### Changed

- The game receives the public `FriendPlayer` API through `FriendPage.Players` and uses `FriendPlayer.Identity` as the service target.

### Fixed

- Game không nhận ảnh Success sau khi lease Friends kết thúc trong lần await Auth cuối; Friends kiểm hiệu lực tại completion của `FriendPlayer.LoadPhotoAsync` trên Auth 1.0.0, giữ nguyên lỗi native.

- Người bảo trì kiểm DLL analyzer bằng build xác định, không phụ thuộc đường dẫn clone hoặc Git revision.
- Người tích hợp chọn adapter Android theo runtime platform; mã managed Android cũng được kiểm compile ở iOS.
- Người bảo trì dùng static local helper với context rõ ràng cho Debug và ảnh iOS; field fixture mô phỏng giữ tên với SerializeField và quyền internal.

### Migration

- Người nâng cấp đổi khai báo phần tử `AuthPlayer` lấy từ trang sang `FriendPlayer`, giữ `player.LoadPhotoAsync(token)` và truyền `player.Identity` khi API khác cần `AuthPlayer`. `Identity.LoadPhotoAsync` trả `InvalidPlayer` có hướng dẫn; không có alias/shim/implicit conversion. Bản phát hành đầu tiên dùng API FriendPlayer; không có bản AuthPlayer cũ trên registry.

- Người tích hợp mới thêm AuthSdk.Boot rồi FriendsSdk.Boot, đăng ký invalidation và xóa mọi bản sao/ảnh/derived data khi version invalidation đổi. Người tích hợp cài Apple SDK xác thực trên macOS theo Auth và chuẩn bị lý do iOS trước build.
