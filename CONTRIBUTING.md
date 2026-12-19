# Contributing

Tác giả và reviewer đọc [luật RiseOn](https://github.com/riseongamestudio/upm/blob/f2dcb42dfeb35108ad7bb104513df4f76eb5b317/CONTRIBUTING.md), kiểm sandbox và ghi thay đổi trong CHANGELOG trước khi phát hành.


Người kiểm chạy contract checks bằng .NET SDK 9.0.321 từ repo Auth: `dotnet run --project Tests~/ActionContracts/ActionContractChecks.csproj -c Release -- Auth Friend Leaderboard`. Roslyn kiểm nguồn tên thao tác trên toàn source C# và tài liệu; mutation checks đưa lỗi vào file mới để kiểm bộ chặn. Người bảo trì sửa tên trong FriendsActions và cập nhật tài liệu cùng lượt.
