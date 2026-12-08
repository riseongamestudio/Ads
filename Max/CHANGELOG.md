# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.ads.max` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

## [1.3.7] - 2026-12-08

### Sửa lỗi

- Developer cài vào project sạch nhận Ads Core 8.0.1 với đủ Unity module; khai báo các phụ thuộc Runtime/Editor dùng trực tiếp.
- Khai báo Unity Web Request mà AppLovin MAX SDK 8.6.5 dùng nhưng chưa khai trong manifest SDK, để project sạch biên dịch được.


## [1.3.6] - 2026-12-08


### Thay đổi

- Nâng dependency Ads Core lên 8.0.0 và các dependency RiseOn đúng version đã compile cùng; dev cấu hình lịch Ads ở profile Bootstrapper 4.0.0. Adapter không thêm BootStep hay đổi API công khai.

## [1.3.5] - 2026-12-07

### Thay đổi

- Developer cài Utils 5.1.3 theo bảng README; trang Ads của Project Settings rút nhãn dài bằng dấu ba chấm ở cửa sổ hẹp và giữ tên đầy đủ trong tooltip.

## [1.3.4] - 2026-12-06

### Thay đổi

- Developer dùng adapter với Ads 7.0.0, Consent 5.0.0 và Utils 5.1.1; developer hủy attempt qua Bootstrapper để dừng waiter SDK.
- Developer build desktop/WebGL không bị validator Swift/iOS chặn.

## [1.3.3] - 2026-12-05

### Thay đổi

- Dev dùng MAX cài Ads Core từ 6.0.0, Consent từ 4.0.1 và Utils từ 5.0.0 để nhận tích hợp RemoteConfig mới cùng hỗ trợ build desktop/WebGL không chạy SDK.
- Người bảo trì tìm phép đổi vị trí banner ngay cuối helper khởi động format; helper static local giữ nguyên SDK callbacks, retry và paid events.


## [1.3.2] - 2026-12-05

### Sửa

- Người bảo trì dùng StartFullScreen trong InitializeAsync.StartFormat và RetryAsync trong HandleLoadFailed dưới dạng static local, truyền context; giữ thứ tự SDK callback, retry và cancellation.

## [1.3.1] - 2026-12-04

### Cập nhật triển khai

- Dev đọc hướng dẫn Core qua liên kết GitHub khi mở riêng package từ tarball.

- Người bảo trì adapter dùng static local cho helper một owner, giữ đăng ký/hủy callback và khởi tạo format.
- Dev tìm lỗi Swift Package Manager cùng nút Use CocoaPods ở đầu trang Ads.
- Người bảo trì nhận source C# canonical trong Git và archive, không phụ thuộc core.autocrlf.
- Người bảo trì dùng tooling và workflow ghim cùng revision đã duyệt, kiểm năm package trước phát hành; manifest có repository đúng thư mục và README có block cài đặt được đánh dấu.

### Sửa

- Dev dùng MAX với Child Directed bật thấy lỗi ở đầu trang Ads, có nút mở Consent; prebuild chặn đúng target đang dùng MAX. Target hoặc mediation đang tắt không bị chặn bởi kiểm này.

### Nâng cấp

- Dev nâng Consent tối thiểu lên **3.1.0** để Editor MAX đọc `ConsentBuildSettings.ChildDirected` trước build. Core vẫn cần Consent tối thiểu 3.0.0.

### Đổi

- Dev bảo trì đọc helper của Networks ngay trong thao tác sử dụng; helper local là static và nhận context tường minh.

- Báo Loaded/LoadFailed cho Banner và MRec, giữ mã lỗi gốc. Dev thấy lỗi SPM, SDK key và ID của format được bật ở đầu trang Ads; build chỉ chặn lỗi của target đang build.
- Dev nâng dependency Ads Core lên bản major 5.0.0 và Utils lên 3.0.0; xem hướng dẫn nâng cấp của hai package đó.
- Dev dùng format section riêng đổi attribute thành `AdFormatSection(title, nameof(unitMember), order)`; không đổi key dữ liệu đã serialize.

## [1.3.0] - 2026-11-29

### Thêm

- Build iOS dừng khi External Dependency Manager bật Swift Package Manager mà có
  adapter AppLovin ghi phiên bản Swift package EDM không đọc được (như `8.2.1.0.0`,
  `{IOS_ADAPTER_VERSION}`): EDM lỗi sau khi export và project Xcode thiếu thư viện iOS.
  Trang **RiseOn > Ads** báo lỗi dưới mediation MAX kèm nút **Use CocoaPods**.

## [1.2.0] - 2026-11-27

Cần `com.riseon.ads` 4.0.0: adapter bản này không chạy với Core 3.0.0.

### Đổi

- Theo `com.riseon.ads` mới: `Show` của mediation nhận `close`.
- Phụ thuộc lên `com.riseon.ads` 4.0.0.

## [1.1.0] - 2026-11-26

Cần `com.riseon.ads` 3.0.0: adapter bản này không chạy với Core 2.0.0.

### Đổi

- Theo `com.riseon.ads` mới: `Show` của mediation nhận placement.
- Placement của lần show đi tới `MaxSdk` (`ShowInterstitial`, `ShowRewardedAd`, `ShowAppOpenAd`) và về `AdImpression.Placement` từ `AdInfo.Placement`.
- Trong mục Networks, nút vừa bấm quay tại chỗ trong lúc cài, gỡ chạy, thay cho dòng
  quay ở đầu mục (`PackageJobs` của `com.riseon.utils` 2.0.0).
- `Editor/MediationIcon.png`: logo MAX, Core vẽ nó trên ad giả trong Editor.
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
