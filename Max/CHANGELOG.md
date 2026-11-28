# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.ads.max` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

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