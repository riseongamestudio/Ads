# RiseOn.Ads.Max

Mediation AppLovin MAX cho `com.riseon.ads`.

Package `com.riseon.ads.max`, namespace `RiseOn.Ads.Max`, mediation id `max`.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Tổng quan](#tổng-quan)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Định dạng](#định-dạng)
- [Những điều cần biết](#những-điều-cần-biết)
- [Setting của SDK](#setting-của-sdk)
- [Network](#network)
- [Thành phần](#thành-phần)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

Các phụ thuộc dưới đây được Package Manager tự cài theo `package.json`; project không cần bật thêm module thủ công.

| Phụ thuộc | Phiên bản | Dùng cho |
| --- | --- | --- |
| `com.cysharp.unitask` | 2.5.11 | API bất đồng bộ của provider |
| `com.unity.modules.imgui` | 1.0.0 | Inspector và trang cấu hình trong Editor |
| `com.unity.modules.unitywebrequest` | 1.0.0 | Runtime và Integration Manager của AppLovin MAX SDK |


| Phụ thuộc | Cách có | Dùng cho |
|---|---|---|
| Unity 6000.3 | | Bản đang dùng để phát triển |
| [Odin Inspector](https://odininspector.com) | Cài tay từ Asset Store | Các mục của MAX trên trang Ads |
| `com.riseon.ads` 8.0.1 | Tự cài theo `package.json` | Lõi quảng cáo mà adapter cắm vào |
| `com.riseon.consent` 6.0.0 | Tự cài theo `package.json` | Editor đọc cấu hình Child Directed để kiểm trước build |
| `com.riseon.utils` 6.0.0 | Tự cài theo `package.json` | Các mục của MAX trên trang Ads |
| `com.applovin.mediation.ads` 8.6.5 | Tự cài theo `package.json`, từ registry AppLovin | AppLovin MAX SDK |

"Tự cài" là Package Manager tự lấy theo version từ Unity Registry và các registry khai
trong manifest, cả khi cài pack bằng git URL. Odin không có trên UPM nên phải cài vào
project trước. Thiếu Odin thì project báo một lỗi từ `RiseOn.Ads.Max.Requirements`.

## Cài đặt

**Registry RiseOn** (khuyên dùng): thêm registry RiseOn với scope `com.riseon`,
OpenUPM với scope `com.cysharp`, `com.google` (phụ thuộc của `com.riseon.ads`), và
registry AppLovin với scope `com.applovin`, vào `Packages/manifest.json`, rồi thêm
package:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.cysharp", "com.google"]
    },
    {
      "name": "AppLovin MAX",
      "url": "https://unity.packages.applovin.com/",
      "scopes": ["com.applovin"]
    }
  ],
  "dependencies": {
    "com.riseon.ads.max": "1.3.7"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: phụ thuộc vẫn lấy theo version từ registry, nên manifest cần OpenUPM và
registry AppLovin như ví dụ trên; `com.riseon.utils`, `com.riseon.consent`,
`com.riseon.serializables` và `com.riseon.ads` lấy từ registry RiseOn, hoặc cài bằng git
URL trước theo thứ tự này. Rồi *Package Manager → + → Add package from git URL*:

```
https://github.com/riseongamestudio/Ads.git?path=/Max
```

**Thư mục local**: `"com.riseon.ads.max": "file:D:/path/to/Ads/Max"`.

## Tổng quan

Dev tích hợp dùng adapter này qua Ads Core: Core chờ consent, chọn mediation theo thứ tự của từng format và chạy manager của project. Dev bảo trì adapter sửa phần chuyển đổi cấu hình và callback SDK trong Runtime.

## Hướng dẫn nhanh

Dev tích hợp mở **RiseOn > Ads**, điền khóa SDK và ID quảng cáo cho Android/iOS trong mediation vừa cài. Trong **Formats**, dev chọn mediation cho từng định dạng cần dùng; danh sách trống tắt định dạng đó. Dev sửa các lỗi ở đầu trang trước khi build, bật Test khi SDK cung cấp test unit, rồi gọi manager của project theo [hướng dẫn Core](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md).

## Định dạng

`Banner`, `MRec`, `Interstitial`, `Rewarded`, `AppOpen`. Mỗi định dạng có ad unit id
riêng cho Android và iOS.

## Những điều cần biết

- Sự kiện của SDK đến trên thread của SDK (`InvokeEventsOnUnityMainThread = false`),
  nên ad MAX đứng đầu một `AdChain` được. MAX chỉ cho gọi API trên thread Unity, nên
  không đứng sau bước khác.
- Consent: `SetHasUserConsent` và `SetDoNotSell` theo trạng thái chung.
- Game cho trẻ em (Child Directed ở RiseOn > Consent): trang Ads báo lỗi có nút mở Consent và chặn build khi target dùng MAX; runtime cũng không khởi động và
  log lỗi, vì điều khoản của AppLovin cấm khởi tạo SDK cho trẻ em. Bỏ MAX khỏi danh
  sách ưu tiên của game đó.
- Doanh thu MAX báo bằng USD.
- Placement game truyền khi hiện ad full-screen đi vào `MaxSdk.Show…`, nên dashboard
  MAX tách số liệu theo placement đó.

## Setting của SDK

Dưới mediation trên trang **RiseOn > Ads** hiện, đọc và ghi thẳng vào file
`AppLovinSettings` của SDK:

| Mục | Ý nghĩa |
|---|---|
| SDK Key | Lấy ở MAX dashboard: Account > General > Keys |
| Ad Review | "Enable MAX Ad Review" của AppLovin |
| AdMob App ID | App id AdMob mà adapter Google của MAX cần. Chính là ô ở trang **RiseOn > Consent**: sửa ở đâu cũng là một bản, và pack Consent ghi nó vào `AppLovinSettings` |

**Consent flow của MAX phải tắt** (Integration Manager > Privacy Settings), vì nó hiện
form và popup ATT lần nữa. Khi nó bật, trang **RiseOn > Consent** báo lỗi kèm nút
**Turn it off**, và build dừng.

**Build iOS kéo thư viện qua CocoaPods.** Nhiều adapter của AppLovin ghi phiên bản
Swift package mà External Dependency Manager không đọc được, như `8.2.1.0.0` và
`{IOS_ADAPTER_VERSION}`. Khi EDM bật Swift Package Manager (Assets > External
Dependency Manager > iOS Resolver > Settings), bước resolve của nó lỗi sau khi export,
và project Xcode thiếu thư viện iOS. Lúc đó, đầu trang **RiseOn > Ads**
có lỗi kèm tên các package ấy và nút **Use CocoaPods** (tắt Swift Package Manager của
EDM), và build iOS dừng.

## Network

Mục con **Networks** của mediation (gập sẵn) là danh sách network trong Integration
Manager của AppLovin. Trang Ads mở mà chưa có danh sách thì pack đọc ngay từ server
của AppLovin, kể cả khi mục còn gập. Unity compile làm mất danh sách; pack đọc lại khi
trang mở hoặc khi thanh Networks hiện trên trang. Nút ↻ trên thanh đọc lại.

- Mỗi dòng: tên network; phiên bản adapter trong project theo từng nền tảng, ví dụ
  `Android 25.5.0.0, iOS 13.13.0.0`, hoặc **Not installed**; khi AppLovin báo có
  bản mới hơn thì thêm mũi tên tới bản đó. Tên có tooltip khi AppLovin báo adapter
  không chạy với plugin MAX trong project.
- Nút cuối dòng: **Install** khi chưa cài, **Update** khi có bản mới hơn,
  **Uninstall** khi đã cài. **Update All** trên thanh cập nhật lần lượt mọi adapter
  cũ, như **Upgrade All** của Integration Manager; mờ khi không có adapter nào cũ.
- Chọn nhiều dòng: bấm vào chỗ trống của dòng để chọn riêng dòng đó, bấm lại để bỏ
  chọn; Ctrl (macOS: Cmd) thêm hay bớt từng dòng; Shift chọn cả dải từ dòng bấm trước,
  Ctrl+Shift thêm cả dải đó vào các dòng đang chọn. Khi mục đang mở và có từ hai dòng
  được chọn, thanh thay **Update All** bằng các nút cho chúng: **Install n** (dòng
  chưa cài), **Update n** (dòng có bản mới hơn), **Uninstall n** (dòng gỡ được), mỗi
  nút chỉ hiện khi có dòng hợp; tooltip liệt kê tên. Cài và cập nhật lấy bản mới nhất.
  Cài và cập nhật chạy lần lượt như **Update All**; gỡ bỏ mọi dòng trong một request
  khi plugin là package. Bấm xong thì bỏ chọn.
- Cài và cập nhật gọi hàm cài của Integration Manager. Plugin MAX nằm trong `Assets`
  thì hàm đó tải và import adapter vào `Assets`. Plugin MAX là package thì hàm đó ghi
  các package của adapter vào manifest, rồi pack gửi một request Package Manager với
  đúng các package ấy, để biết lúc xong và lý do khi lỗi.
- Gỡ: plugin trong `Assets` thì gọi hàm gỡ của Integration Manager; plugin là package
  thì pack gửi request bỏ các package của network mà manifest ghi trực tiếp (hàm gỡ
  của AppLovin bỏ thêm bản beta của chúng, pack thì không). Plugin là package mà
  network không có package nào trong manifest thì dòng của nó không có **Uninstall**.
- Plugin là package thì trong lúc hàm cài của AppLovin resolve, Editor không phản hồi
  (đo trên một project thử, cài Moloco: khoảng 14 giây); nút vừa bấm đã quay trước đó.
- Package của AppLovin không có chữ ký, nên sau khi cài Unity có thể hiện hộp
  **Missing Signature**. Đó là hộp của Unity, không phải của pack.
- Trong lúc chờ, nút vừa bấm quay tại chỗ (di chuột lên ghi việc đang chạy) và mọi
  nút cài, gỡ trên trang mờ đi. Plugin là package mà request lỗi thì Console báo `<việc> failed: …`,
  như `Installing Pangle failed: …`.
- Không chọn được phiên bản: Integration Manager chỉ đưa bản mới nhất của mỗi adapter.
- Không đọc được danh sách thì mục báo kiểm tra kết nối mạng.

## Thành phần

| Thành phần | Dành cho |
|---|---|
| [Runtime](Runtime) | Dev bảo trì adapter và callback SDK |
| [Editor](Editor) | Dev cấu hình SDK, network và lỗi trước build |
| [Core](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md) | Dev tích hợp manager, format và chuỗi quảng cáo |

## Lịch sử thay đổi

Xem [CHANGELOG.md](CHANGELOG.md).

## Profile khởi động

Dev cấu hình lịch khởi tạo Ads trong profile Bootstrapper 4.0.0. Adapter này giữ cấu hình mediation và SDK riêng; bước Ads của Core khởi tạo các mediation được chọn. Dev chờ `AdsSdk.Boot.WhenReady()` sau kích hoạt boot để đọc kết quả chung.

## Giấy phép

MIT, xem [LICENSE.md](LICENSE.md).
