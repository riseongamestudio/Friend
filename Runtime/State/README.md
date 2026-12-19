# State và dữ liệu

Game dùng FriendsState.Access riêng với SignedIn của Auth. Game theo dõi InvalidationVersion, xóa mọi dữ liệu bạn/ảnh/dẫn xuất mỗi khi đổi và dispose subscription của view. Pack replay snapshot trên main thread; observer reentrant được giao theo thứ tự version. Game không giữ cursor sau reload, request consent, Android resume hoặc đổi tài khoản.

Người bảo trì giữ native operation sau khi caller hủy waiter. Gate Busy chỉ nhả khi native hoàn tất; callback thuộc session cũ không publish state/data mới. Game giữ `FriendPlayer` theo query và bỏ bản sao khi invalidated. Friend xóa loader khi lease kết thúc; `FriendPlayer.LoadPhotoAsync` kiểm lease trên main thread trước request và sau await Auth cuối cùng, không await sau lần kiểm cuối. Một điều kiện hiệu lực dùng cho mọi nguồn invalidation, generation và hạn 30 ngày; lỗi native/canceled đã có không bị thay bằng lỗi lease.

Người bảo trì dùng Auth 2.0.1 cho session, native photo loader, cancellation và FriendsResult; Friend sở hữu completion public của ảnh bạn. Game lấy `FriendPlayer.Identity` khi API khác cần target AuthPlayer; identity không mang loader ảnh bạn và từ chối tải ảnh trực tiếp. Người nâng cấp đổi kiểu phần tử trang, giữ lời gọi `player.LoadPhotoAsync`, thêm `.Identity` ở nơi truyền target.


| Điểm · writer → reader | Lỗi | Hành vi cho người dùng |
|---|---|---|
| F01 · vendor/build → adapter | SDK/linkage/OS | Boot báo cấu hình hoặc operation trả Configuration/Unsupported; không fallback giả |
| F02 · Auth/native → operation | Account đổi/callback muộn | Game nhận invalidation; kết quả cũ StaleSession, không publish lại dữ liệu |
| F03 · consent → cache/game | Deny/restrict/revoke | Pack xóa resource của mình, game xóa mọi bản sao; chỉ explicit Request mở prompt |
| F04 · native page → DTO/cursor | Busy/count/cursor/overflow | Game nhận lỗi riêng; bridge copy rồi release, pack giữ overflow theo query |
| F05 · dev reason/plist → build | Thiếu/lệch/không ghi được | Người cấu hình thấy issue+nút; build chặn, draft còn để sửa |
| F06 · cache/refresh → game | Quá hạn/refresh lỗi/bạn thu hồi | Game bỏ cache khi invalidated; forced refresh stale không thành công |
| F07 · native UI → caller | Busy/cancel/Messages lỗi | Caller nhận outcome/lỗi gốc; Presented/Closed không là xác nhận kết bạn |
| F08 · lifecycle/bypass → dev | Listener leak/bypass | Pack teardown; view dispose subscription; ROFR001 cảnh báo trong phạm vi semantic |
