# Công cụ Friend

Người cấu hình nhập draft trên trang Friend, bấm **Preview reason changes** rồi **Apply access reason** vào Assets/RiseOn/Friend/Resources/RiseOnFriendsSettings.asset. Dev dùng Undo cho reason đã ghi bằng **Apply access reason** và simulation; DeferredSave ghi asset khi hết thao tác. Build iOS chỉ thêm key còn thiếu/đúng giá trị; xung đột giữ nguyên file và báo lỗi. Người cấu hình chọn nguồn của export bằng các nút có đường dẫn/tác động hiển thị. Game tự quản lý nội dung dịch InfoPlist.strings.

Người kiểm chọn platform khớp Auth simulation. Scenario chỉ chạy trong Editor; fixture nằm Library, overlay không vào build, không tạo EventSystem. Game tự vẽ danh sách và không có prefab tùy biến cho native search/profile/Messages. Người kiểm ảnh trang 300–360 px dùng desktop Windows ẩn; không mở cửa sổ trên desktop người dùng.

Dev mở trang lần đầu với reason trống thấy gợi ý trung tính và nút **Apply access reason** bị khóa. Dev sửa field hoặc thử **Apply access reason** với reason rỗng/khoảng trắng thấy lỗi đỏ; **Apply access reason** thất bại giữ draft và lỗi. Dev **Apply access reason** thành công sẽ lấy lại reason từ asset khi mở trang lần sau.
