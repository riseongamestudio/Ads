# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.ads.levelplay` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

### Thêm

- BannerInset của Core nhận CreateAdaptiveAdSize theo safe width, cùng size truyền SetSize trước LoadAd, đổi dp/point sang pixel Unity. Banner bật respect safe area trên Android; đổi viewport giữ show/hide.

### Nâng cấp

- Dùng cùng Core có ReportBannerHeight/RefreshBanner và adapter trong đợt này; không ghép adapter này với Core 5.x đã phát hành. Game không cần đổi lời gọi show/hide.


## [1.2.2] - 2026-12-05

### Sửa

- Người bảo trì dùng RetryAsync trong FullScreenEvents.OnLoadFailed và PlacementOf trong ReportPaid dưới dạng static local; giữ lifetime, khóa đọc placement và callback SDK.

## [1.2.1] - 2026-12-04

### Cập nhật triển khai

- Dev đọc hướng dẫn Core qua liên kết GitHub khi mở riêng package từ tarball.

- Dev mở game khi offline giữ init đang chờ qua lỗi SDK tự retry; success muộn khởi tạo format. Hủy token hoặc Dispose hủy task và gỡ listener; lỗi terminal giữ code/message gốc và kết thúc init thất bại.
- Dev build Android bật Minify Release nhận consumer rules cho FullScreenAd và FullScreenAdListener từ androidlib.
- Người bảo trì dùng static local tại owner, rootNamespace đúng tên assembly nền tảng và source C# canonical trong Git/archive.
- Người bảo trì dùng tooling và workflow ghim cùng revision đã duyệt, kiểm năm package trước phát hành; manifest có repository đúng thư mục và README có block cài đặt được đánh dấu.

### Đổi

- Dev phải tắt auto-init SDK để RiseOn khởi tạo sau consent; trang Ads có nút tắt với Undo. Build kiểm app key và ID theo target/format được bật. Bridge Android/iOS nằm trong assembly riêng cùng compile ở Editor; lỗi init giữ cả code và message.
- Dev nâng dependency Ads Core lên bản major 5.0.0 và Utils lên 3.0.0; xem hướng dẫn nâng cấp của hai package đó.
- Dev dùng format section riêng đổi attribute thành `AdFormatSection(title, nameof(unitMember), order)`; không đổi key dữ liệu đã serialize.

## [1.2.0] - 2026-11-27

Cần `com.riseon.ads` 4.0.0: adapter bản này không chạy với Core 3.0.0.

### Đổi

- Theo `com.riseon.ads` mới: `Show` của mediation nhận `close`.
- Phụ thuộc lên `com.riseon.ads` 4.0.0.

## [1.1.0] - 2026-11-26

Cần `com.riseon.ads` 3.0.0: adapter bản này không chạy với Core 2.0.0.

### Đổi

- Theo `com.riseon.ads` mới: `Show` của mediation nhận placement.
- Placement của lần show gần nhất của mỗi format đi cùng `AdImpression.Placement`; pack không truyền nó cho SDK LevelPlay.
- `Editor/MediationIcon.png`: logo LevelPlay, Core vẽ nó trên ad giả trong Editor.
- Phụ thuộc lên bản phát hành cùng đợt: `com.riseon.ads` 3.0.0, `com.riseon.utils` 2.0.0.

## [1.0.1] - 2026-11-20

### Đổi

- Cần Unity 6000.3, bản đang dùng để phát triển, thay cho 6000.0 chưa từng được thử:
  `package.json` ghi `unity`, nên Package Manager không cài pack vào project Unity cũ
  hơn.
- Phụ thuộc RiseOn lên bản phát hành cùng đợt: `com.riseon.ads` 2.0.0,
  `com.riseon.utils` 1.0.18.

## [1.0.0] - 2026-11-20

Bản đầu tiên.