# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.ads.admob` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

## [1.2.8] - 2026-12-08

### Sửa lỗi

- Developer cài vào project sạch nhận Ads Core 8.0.1 với đủ Unity module; khai báo các phụ thuộc Runtime/Editor dùng trực tiếp.


## [1.2.7] - 2026-12-08


### Thay đổi

- Nâng dependency Ads Core lên 8.0.0 và các dependency RiseOn đúng version đã compile cùng; dev cấu hình lịch Ads ở profile Bootstrapper 4.0.0. Adapter không thêm BootStep hay đổi API công khai.

## [1.2.6] - 2026-12-07

### Thay đổi

- Developer cài Utils 5.1.3 theo bảng README; trang Ads của Project Settings rút nhãn dài bằng dấu ba chấm ở cửa sổ hẹp và giữ tên đầy đủ trong tooltip.

## [1.2.5] - 2026-12-06

### Thay đổi

- Developer dùng adapter với Ads 7.0.0, AdMob.Native 5.1.1 và Utils 5.1.1; developer khởi tạo mediation qua AdsSdk.Boot, hủy attempt sẽ dừng waiter SDK.

## [1.2.4] - 2026-12-05

### Thay đổi

- Dev dùng AdMob cài Ads Core từ 6.0.0, Native AdMob từ 5.0.0 và Utils từ 5.0.0 để nhận tích hợp RemoteConfig mới cùng hỗ trợ build desktop/WebGL không chạy SDK.
- Dev cấu hình cache hoặc tra lỗi thiếu fill của video mở liên kết tới mục Cache và lỗi trong Runtime README của Native AdMob, kể cả khi chỉ đọc package AdMob riêng.


## [1.2.3] - 2026-12-05

### Sửa

- Người bảo trì adapter đọc comment preview native dùng chung sorting order với placeholder và màn che Core, khớp mapping ba field hiện tại.

## [1.2.2] - 2026-12-04

### Cập nhật triển khai

- Dev đọc hướng dẫn Core qua liên kết GitHub khi mở riêng package từ tarball.

- Người bảo trì adapter dùng static local cho helper một owner và const PascalCase, giữ thứ tự callback và retry.
- Người bảo trì nhận source C# canonical trong Git và archive, không phụ thuộc core.autocrlf.
- Người bảo trì dùng tooling và workflow ghim cùng revision đã duyệt, kiểm năm package trước phát hành; manifest có repository đúng thư mục và README có block cài đặt được đánh dấu.

### Đổi

- Dev cài AdMob.Native tối thiểu 4.0.0; trang Ads và bước kiểm build native dùng chung checker Standard/Next-Gen trên Android. Dev dùng nút Use Standard để sửa cấu hình.

- Dev bảo trì đọc helper tạo network row ngay trong thao tác poll Package Manager; helper static nhận catalog tường minh và giữ đúng delegate unsubscribe.

- Dev thấy nhóm tùy chọn Android rõ ràng. Build Android bị chặn khi native bridge cài cùng GMA Next-Gen; nút Use Standard sửa lựa chọn SDK với Undo. Poll network giữ đúng delegate để gỡ đăng ký.
- Dev nâng dependency Ads Core lên bản major 5.0.0 và Utils lên 3.0.0; xem hướng dẫn nâng cấp của hai package đó.
- Dev dùng format section riêng đổi attribute thành `AdFormatSection(title, nameof(unitMember), order)`; không đổi key dữ liệu đã serialize.

## [1.2.1] - 2026-11-29

### Đổi

- Phụ thuộc `com.riseon.ads.admob.native` 3.1.0: chữ của ô hình chữ nhật hiện đủ,
  icon đứng thay ảnh khi ad không có ảnh vừa chỗ. Xem CHANGELOG của gói đó.

## [1.2.0] - 2026-11-27

Cần `com.riseon.ads` 4.0.0: adapter bản này không chạy với Core 3.0.0.

### Đổi

- Theo `com.riseon.ads` mới: `Show` của mediation nhận `close`.
- Native toàn màn hình đặt nút đóng theo `close` của lần hiện, không còn đọc **Close**
  từ mục Formats; màu theo theme máy, adapter không còn truyền màu.
- Phụ thuộc lên bản phát hành cùng đợt: `com.riseon.ads` 4.0.0,
  `com.riseon.ads.admob.native` 3.0.0.

## [1.1.0] - 2026-11-26

Cần `com.riseon.ads` 3.0.0: adapter bản này không chạy với Core 2.0.0.

### Đổi

- Theo `com.riseon.ads` mới: `Show` của mediation nhận placement.
- Placement của lần show gần nhất của mỗi format đi cùng `AdImpression.Placement`, cả với native.
- Native app open và native end card dùng layout riêng của `com.riseon.ads.admob.native`
  (`FullScreenLayout.AppOpen`, `EndCard`); native interstitial giữ `Interstitial`.
- Trong mục Networks, nút vừa bấm (hay chữ phiên bản vừa chọn) quay tại chỗ trong lúc
  Package Manager chạy, thay cho dòng quay ở đầu mục.
- `Editor/MediationIcon.png`: logo AdMob, Core vẽ nó trên ad giả trong Editor.
- Phụ thuộc lên bản phát hành cùng đợt: `com.riseon.ads` 3.0.0,
  `com.riseon.ads.admob.native` 2.1.0 (cần `FullScreenLayout`), `com.riseon.utils` 2.0.0.

## [1.0.1] - 2026-11-20

### Đổi

- Cần Unity 6000.3, bản đang dùng để phát triển, thay cho 6000.0 chưa từng được thử:
  `package.json` ghi `unity`, nên Package Manager không cài pack vào project Unity cũ
  hơn.
- Phụ thuộc RiseOn lên bản phát hành cùng đợt: `com.riseon.ads` 2.0.0,
  `com.riseon.ads.admob.native` 2.0.1, `com.riseon.utils` 1.0.18.

## [1.0.0] - 2026-11-20

Bản đầu tiên.