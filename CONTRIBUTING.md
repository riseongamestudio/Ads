# Đóng góp RiseOn Ads

Tác giả và reviewer đọc chuẩn revision 1 tại [CONTRIBUTING](https://github.com/riseongamestudio/upm/blob/9c0b5e62cb4327e96d84d67125078c153baf3dba/CONTRIBUTING.md), [code](https://github.com/riseongamestudio/upm/blob/9c0b5e62cb4327e96d84d67125078c153baf3dba/docs/standards/code.md), [Editor UI](https://github.com/riseongamestudio/upm/blob/9c0b5e62cb4327e96d84d67125078c153baf3dba/docs/standards/editor-ui.md), [tài liệu](https://github.com/riseongamestudio/upm/blob/9c0b5e62cb4327e96d84d67125078c153baf3dba/docs/standards/documentation.md) và [phát hành](https://github.com/riseongamestudio/upm/blob/9c0b5e62cb4327e96d84d67125078c153baf3dba/docs/standards/release.md).

Tác giả giữ C# UTF-8 BOM, CRLF, không newline cuối, const PascalCase, field private/internal lowerCamelCase và comment tiếng Anh Mỹ. Helper chỉ có một owner là static local ở cuối owner; tham số context truyền instance tường minh. Tác giả đổi API trực tiếp, ghi cách nâng cấp trong CHANGELOG [Unreleased] và đề xuất semver; không thêm shim hoặc tự tăng version. Người sửa UI dùng Utils và kiểm ảnh/thao tác thực; lint chưa chứng minh native runtime hoặc UX.

## Kiểm local

Người kiểm cần Git, Python 3.11+, Unity 6000.3.19f1 với module Android/iOS và Odin có license. Người kiểm chạy từ gốc repo, đặt mọi output ngoài repo:

```powershell
$bundle = python tools/riseon.py bootstrap | ConvertFrom-Json
python -m pip install -r $bundle.requirements
python tools/riseon.py check --all --worktree --json-output D:/Temp/Ads-worktree.json
python tools/riseon.py check --all --ref HEAD --json-output D:/Temp/Ads-ref.json
```

Người kiểm dùng [sandbox recipe](https://github.com/riseongamestudio/upm/blob/9c0b5e62cb4327e96d84d67125078c153baf3dba/docs/sandbox.md), chép cả năm package vào project thử ngoài repo. Người kiểm chạy Unity batchmode với timeout hữu hạn, có Odin cho Editor/Android/iOS và thiếu Odin để xác nhận chỉ Requirements báo lỗi. Người sửa JNI kiểm consumer rules qua Gradle đến app minified; người sửa lifecycle chạy ca callback muộn, cancellation, Dispose và recovery SDK. Người thiếu module/license đọc [phân quyền](https://github.com/riseongamestudio/upm/blob/9c0b5e62cb4327e96d84d67125078c153baf3dba/docs/access.md) và ghi phần chưa kiểm.

Người bảo trì chỉ đổi pin sau review, đồng bộ SHA/digest trong riseon-tooling.json với uses/with.tooling-sha của lint và release. Người nhận pin kiểm bootstrap từ cache trống và các liên kết chuẩn tại cùng revision trước bàn giao; kiểm local không xác nhận Actions đã chạy. Người commit stage đúng file của mình, kiểm raw Git/archive với core.autocrlf=false và giữ file đang có owner khác. Người phát hành theo runbook chung, mỗi tag một package và một lần push; quyền phát hành được giao riêng.

## Kiểm naming và spelling trên source

Người sửa C# chạy bộ kiểm Roslyn trước commit. Bộ kiểm đọc toàn bộ năm package, kể cả nhánh `#if` bị tắt: const phải PascalCase; tên do preview sở hữu và comment dùng Gray/gray. Chuỗi rich-text và tên API bên ngoài được giữ nguyên. Bộ kiểm không thay thế compile Unity.

Người có .NET SDK 8 chạy:

```powershell
dotnet run --project tools/SourcePolicy -- --self-test
dotnet run --project tools/SourcePolicy -- . --worktree -
dotnet run --project tools/SourcePolicy -- . --ref HEAD
```

Người chỉ có Unity dùng compiler đi kèm, đặt output ngoài repo:

```powershell
python tools/check_source.py --unity-data "C:/Program Files/Unity/Hub/Editor/6000.3.19f1/Editor/Data" --workdir D:/Temp/Ads-source-policy
python tools/check_source.py --unity-data "C:/Program Files/Unity/Hub/Editor/6000.3.19f1/Editor/Data" --workdir D:/Temp/Ads-source-policy --ref HEAD
```

Người review kiểm lại raw commit, không dùng candidate hoặc bản chép đã sửa để kết luận HEAD đạt. Job `source-policy` trong lint chạy fixture và kiểm HEAD; tác giả giữ diff của owner khác ngoài index khi commit phần sửa riêng.
