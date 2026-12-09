# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.ads` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

## [8.0.2] - 2026-12-09

- Dev dùng theme control chung của Utils cho toàn bộ control con trong view giả lập, kể cả thanh cuộn khi nội dung tràn.

## [8.0.1] - 2026-12-08

### Sửa lỗi

- Khai báo các Unity module dùng bởi code Runtime/Editor (Screen Capture, Audio, Android JNI, JSON Serialize và IMGUI) để developer cài package vào project sạch biên dịch được.


## [8.0.0] - 2026-12-08


### Thay đổi

- Dev cấu hình lịch boot theo profile của Bootstrapper 4.0.0; pack khai mặc định qua `CreateDefaults()` và giữ cấu hình nghiệp vụ riêng.
- Consumer nhận lỗi rõ khi chờ trước kích hoạt hoặc khi profile tắt step; dependency RiseOn khớp các version đã kiểm trong sandbox local.

## [7.0.1] - 2026-12-07

### Thay đổi

- Developer cài Bootstrapper 3.0.1, Utils 5.1.3 và Serializables 3.0.0 theo bảng README. Developer mở trang Ads ở cửa sổ Project Settings hẹp thấy nhãn dài như Rewarded Interstitial và Editor Sorting Order rút bằng dấu ba chấm, tên đầy đủ nằm trong tooltip.

## [7.0.0] - 2026-12-06

### Thay đổi

- Developer đọc README gốc để cấu hình `AdsSdk.Boot` qua Bootstrapper, cài đủ dependency Core và dùng RemoteConfig tùy chọn từ 2.0.0 trở lên.
- Developer đọc tài liệu debugger theo UIDocument, EventSystem do game sở hữu và Debugger Order trên trang Ads.
- Developer cấu hình và chạy `AdsSdk.Boot` qua Bootstrapper thay cho startup tự động; step mặc định Background, Requires Consent và Requires RemoteConfig khi cài integration tùy chọn.
- Developer chờ kết quả Boot rồi kiểm `IsInitialized` trước khi gọi API ad; API thao tác trước ready báo lỗi rõ. SDK được khởi tạo trong step, không chờ tải ad; lỗi từng SDK có nguồn, lỗi toàn bộ giữ exception gốc và hỗ trợ Retry.
- Developer mở debugger UIDocument không cần EventSystem; game giữ ownership EventSystem. Developer chỉnh Debugger Order trên trang Ads; debugger theo light/dark của Editor hoặc nền tảng mobile.
- Developer bấm Create Ads settings để tạo `Assets/RiseOn/Ads/Resources/RiseOnAdsSettings.asset`; developer tự chuyển asset cũ từ `Assets/RiseOn/Resources/` sang vị trí này, pack không tự di chuyển.
- Developer giữ pack trong desktop/WebGL build; validator bỏ kiểm credentials mobile, Boot trả NotApplicable có lý do và ghi một lỗi unsupported mỗi phiên.
- Người bảo trì kiểm catalog dùng đúng object AdsSdk.Boot để WhenReady hoàn tất theo attempt; settings mới tạo được ưu tiên hơn bộ mặc định tạm.
- Người bảo trì dùng const PascalCase trong creative preview và chạy SourcePolicy cho worktree cùng Git snapshot trước phát hành.
- Developer cài Bootstrapper 3.0.0, Consent 5.0.0, Utils 5.1.1 và Serializables 2.3.1 theo bảng README; developer chờ các dependency cùng đợt được served trước khi phát hành.

## [6.1.0] - 2026-12-06

### Changed

- Maintainers compare solver results with 642 golden cases and fixed text metrics in tests; populate internal control placement through `NativeLayoutInput.Control` and `ControlLeft`.

- Maintainers check fallback in order: media at recipe text sizes → media at the final tier → icon stand-in only for `MediaAspect <= 0` with an icon → Plain at recipe sizes and the final tier. Stand-ins use Side/Stack at recipe sizes, a 120 dp/pt floor on both axes and no Background layout. Images that cannot fit yield to Plain; listing icons stay in place. Video requires a fitting media layout.
- Maintainers check Plain and Background Collapsible/InFeed panels with Ad/AdChoices at the safe top corners and X/timer under its own mark. Both corners use equal exclusions and reserve both control positions when a control is present. At each content-shedding limit, test full-width content centered on the whole panel against both corner exclusions. If it clears them, center that same content below the corner band. Otherwise try a full-height centered band between the corners, then full width centered below them, before raising the shedding limit. Background listings occupy at most half the safe height; sharp images avoid both control positions.
- Maintainers check compact Plain rows below 120 dp/pt between the corner groups, with marks vertically centered when there is no control or the control is beside its mark. Below 32 dp/pt safe height, check side-by-side controls and row-height CTA/icon sizing; otherwise check controls below their marks. Check scaled marks, control glyphs and countdown digits.
- When both Side and Stack fit, maintainers check Stack for portrait frames and Side for landscape or square frames, unless the other yields more than 1.2 times the creative area. With creative and copy fixed, check each frame size; increasing both dimensions can change the arrangement more than once. Check Stack preserving the 120 dp/pt creative floor before retaining extra copy, and Column listing icons fitting their region width.
- Maintainers check Side blur over the full media column, including insets, and sharp creatives centered in its safe portion. For full-screen Plain layouts of at least 120 dp/pt safe height, check marks above the listing and controls at the safe-area corner; app open uses its return pill.
- Maintainers retain identity icons through listing attempts and check smaller Row icons before content shedding. At the final tier, check 11 sp/pt text and text CTA labels, with `HeadlineScroll`/`ActionScroll` for constrained rows. Check each renderer's scrolling over time as well as its geometry.
- Developers check Editor app open with a black 50% backdrop and a one-line “Continue to app” exit pill, spinner while waiting and chevron when ready, without a separate X. Check app-icon corners for the selected build target and spinner ink against the theme.
- Developers checking rewarded and rewarded-interstitial Editor stubs receive `OnRewarded` once the countdown completes. Check the centered Google-style end card over a blurred, darkened store page and the “Reward granted ✕” close pill; the card has no Ad badge.
- Developers checking rewarded Editor playback pause the countdown, moving bubbles and code-generated music together, and mute music with the sound button. Maintainers check creative blur against Android/iOS settings: 48-pixel long-side sample, radius 2 and three box-blur passes. Developers open the mediation URL through Install; the rewarded video has no URL click handler. Validate SDK video taps opening the store/link on device.
- Maintainers check Editor placeholder drawing at Game view pixel density and close/timer controls with countdown values retained through relayouts.

## [6.0.0] - 2026-12-05

### Thay đổi

- Người bảo trì placeholder xem các helper tạo video, nhãn banner và nút thưởng ngay cuối hàm sử dụng; các helper dùng chung vẫn ở cấp class, giữ nguyên hành vi và callback.
- Dev tích hợp Remote Config cài `com.riseon.remoteconfig` từ 1.0.1; picker và runtime dùng assembly `RiseOn.RemoteConfig`, giữ nguyên ID số của key và dữ liệu asset.
- Dev nâng từ tích hợp cũ gỡ `com.riseon.firebase.remoteconfig`, cài `com.riseon.remoteconfig`, rồi đổi `using RiseOn.Firebase.RemoteConfig` trong code game thành `using RiseOn.RemoteConfig`. Dev không cài đồng thời hai ID vì asset của chúng trùng GUID. Core không giữ bridge cho package cũ; đề xuất phát hành major 6.0.0.
- Dev build desktop/WebGL giữ các package Ads và không cần ID mobile; Core kết thúc khởi tạo sau một lỗi nền tảng, không chạy mediation/SDK. Consent dependency tối thiểu là 4.0.1.
- Dev dùng Utils cài từ 5.0.0 theo API hiện hành; helper generator, advertising ID và placeholder nằm cuối hàm sử dụng dưới dạng static local; sáu method đứng lẻ dùng thân block, giữ nguyên hành vi.


### Added

- One native layout reference engine and 612 shared golden cases, with fixed text metrics restricted to tests.

### Changed

- Editor interstitial, rewarded end card, app open and MRec placeholders apply the shared engine's rectangles, real font metrics, whole text lines and fitted creative. Native previews share this renderer.
- Người bảo trì phát hành Core major 6.0.0 cho tích hợp RemoteConfig mới; version package giữ nguyên tới bước phát hành.

## [5.0.1] - 2026-12-05

### Sửa

- Dev tích hợp màn che đọc hướng dẫn Editor dùng chung Editor Sorting Order trong dải 30000–32767 và đặt canvas game dưới số đã chọn; bảng native Android/iOS giữ thứ tự riêng.
- Dev dùng Create Own nhận file manager và dữ liệu cùng tên; dev tự cập nhật caller trong mọi assembly và reference cần thiết theo hướng dẫn README.
- Dev xem Ads trong Editor nhận mặc định 30000 cho mọi canvas stub và preview native qua adapter; debugger dùng 25000. Field Editor Sorting Order chỉ nhận 30000–32767, lỗi trỏ đúng field và giữ nguyên asset cũ.
- Dev nâng cấp asset có số ngoài dải chủ động sửa Editor Sorting Order; đặt UI game dưới số đã chọn. Các layer cùng số, Step bằng 0; không dùng khoảng +100 để xen UI game giữa các lớp ad.
- Người bảo trì dùng Build, ReadIdAsync, EnsureEventSystem và ShowLaunchAdAsync dưới dạng static local tại owner; enum Repaint dùng pattern comparison, giữ callback và lifetime.

## [5.0.0] - 2026-12-04

### Cập nhật triển khai

- Dev dùng Serializables tối thiểu 2.0.1 để Editor kiểm tên member EnumMap bằng `nameof`; giữ serialized keys và dữ liệu hiện có.
- Dev build game chọn Android hoặc iOS theo dependency Consent 3.0.0; WebGL và desktop bị chặn trước build. Dev vẫn dùng preview trong Unity Editor.
- Dev build Android bật Minify Release nhận consumer rules của cover qua androidlib.
- Người bảo trì dùng generator được rebuild từ source, helper static local ở owner và const PascalCase; C# trong Git và archive giữ BOM + CRLF, không newline cuối.
- Dev đọc README có bảng Thành phần và minimum khớp manifest; Create Own yêu cầu dev tự đổi caller, catalog tải khi mở trang Ads.
- Người bảo trì dùng tooling và workflow ghim cùng revision đã duyệt, kiểm năm package trước phát hành; manifest có repository đúng thư mục và README có block cài đặt được đánh dấu.

### Đổi

- Người bảo trì preview dùng helper static local tại hàm sở hữu và member nội bộ đúng phạm vi; các form, thao tác nút và nội dung preview giữ nguyên.

- Ad giả trong Editor: bản mờ của creative là chính creative giả làm mờ (gradient, đĩa
  sáng, chữ), cùng độ sáng với creative, thay cho dải gradient kéo dài sẫm dần ra mép.
- Ad giả rewarded: nút dừng rồi nút loa là dấu trắng trong ô chữ nhật 72×40 point phủ
  đen 30%, sát góc trái dưới video, như player của ad video; badge Ad và AdChoices sát
  hai góc trên video. Hai nút bấm được: nút dừng dừng bộ đếm thưởng, bấm lại đếm tiếp;
  nút loa đổi dấu tắt tiếng. End card làm mờ trang nhẹ hơn, vẫn nhận ra hình trang, và
  lớp tối đậm hơn, đen 60% (trang còn khoảng 40% độ sáng), như end card của Google;
  badge Ad nằm ở góc trái trên của thẻ end card thay cho góc màn hình.
- Ad giả rewarded: trang app và end card bỏ dòng tên cửa hàng.
- Ad giả: badge Ad và AdChoices vuông góc khi build target là Android, bo góc khi là
  iOS.

- Dev nâng Utils tối thiểu lên 3.0.0, Serializables lên 2.0.1 và Consent lên 3.0.0 khi dùng Ads Core mới.
- Dev nhận `AdChainSkip.Busy` khi một chain khác đang giữ lượt full-screen; lời gọi bị từ chối không thay listener hoặc cover của lượt đang chạy.
- Sau khi dùng Create Own, dev tự sửa caller từ danh sách lỗi RISEONADS006; nút chỉ tạo file được chọn, không đổi script hoặc chuỗi khác.
- Dev viết manager dùng class thường, partial, không generic/nested và có constructor public không tham số; record bị chặn bằng diagnostic Error. Generator hỗ trợ tên escaped C#.
- Dev bảo trì adapter đăng ký nguồn lỗi với `AdsSetupIssues` để trang Ads và bước kiểm build dùng cùng contract.

### Sửa

- Ad giả rewarded màn ngang: video không còn đứng trên nền trắng; bản mờ của video chạy
  từ mép trái màn hình tới mép phải video, cao hết màn hình.
- MRec giả không còn badge Ad thứ hai cạnh tên nhà quảng cáo.
- Banner giả bật Adaptive cao theo chiều cao anchored adaptive banner của Google cho
  chiều rộng vùng an toàn (50 đến 90 point, không quá 15% chiều cao màn hình) thay cho 50
  point cố định.

- Host giữ ownership duy nhất trước cover/listener; close, SDK failure, exception và dispose trả ownership, completion và pause đúng một lần.
- Callback collapsible session cũ không gỡ cover của session mới.
- Generator dùng hint name an toàn độc lập identifier, escape tên emit và DLL được rebuild từ source.
- Dev thấy đủ bulk action qua drop-down ở trang hẹp; icon priority giữ trong field.
- Hai assembly cover Android/iOS đều compile trong Editor, chỉ bootstrap ở platform đúng.
- Preview giải phóng texture bản chụp do holder tạo trước khi thay ảnh và khi đóng hoặc hủy holder; texture mượn giữ ownership của caller. Ảnh chụp tạm được giải phóng cả khi blur lỗi.
- Dev bảo trì drawer đọc helper static ngay trong owner với context tường minh; `steps` dùng internal và nameof, giữ nguyên key/initializer serialize. Const nội bộ dùng PascalCase.

### Nâng cấp lên 5.0.0

- `AdPacing.FirstSeconds`, `MinIntervalSeconds`, `AfterRewardedSeconds` đổi thành private; dev dùng `Allows(...)` cho quyết định pacing và chỉnh dữ liệu qua settings.
- `DefaultAdsManager.PacedAd` và `ReturnAd` đổi thành private; dev bỏ lời gọi hai enum này từ tool ngoài class. Tên và giá trị key serialize giữ nguyên.
- `AdFormatUtils.ToFullScreen` được bỏ; dev kiểm `IsFullScreen()` trước khi chọn `AdFullScreenFormat` cần dùng.
- Dev thay constructor attribute format section bằng `AdFormatSection(title, nameof(unitMember), order)` để chỉ rõ member unit ID của format.
- Dev nâng project theo migration của Utils 3.0.0, Serializables 2.0.0 và Consent 3.0.0.

## [4.1.0] - 2026-11-29

### Thêm

- WebGL và bản build desktop: game build được mà không phải gỡ pack. Trên nền tảng ngoài
  Android và iOS, `AdsSdk` ghi một lỗi lúc khởi động rồi xong khởi động mà không khởi
  động mediation nào, nên không hiện ad nào. Xem mục Nền tảng khác của README.

### Đổi

- Phụ thuộc `com.riseon.consent` 2.1.0, bản build được cho WebGL. Consent 2.0.0 là bản
  major: game đang dùng Consent 1.x cần xem CHANGELOG của gói đó.
- Ad giả trong Editor: badge "Ad" và AdChoices bo cả 4 góc như nhau, trên mọi build
  target và mọi format.
- Ad giả toàn màn hình: ảnh đứng trên bản mờ của chính nó ở mọi cỡ màn hình, như trên
  máy; bản mờ không bị làm tối và đồng tâm với ảnh.
- Ad giả rewarded: end card hiện trên bản mờ của trang app dưới một lớp tối.
- Ad giả app open: thanh trên cùng chạy tới mép màn hình.

## [4.0.0] - 2026-11-27

Bản lớn: màu của ad không còn là setting, cách đóng ad native đi theo từng lần hiện,
và `IAdMediationFullScreen.Show` đổi chữ ký. Xem "Nâng cấp từ 3.0.0" ở cuối bản này.

### Thêm

- `AdsSdk` nhận cách đóng của riêng một lần hiện: `Show(format, close, ...)`,
  `ShowNativeInterstitialAsync(close, ...)`, `ShowNativeAppOpenAsync(close, ...)`,
  `ShowNativeEndCardAsync(close, ...)`, `ShowCollapsibleAsync(close, ...)`, và trong chuỗi
  `AdChain.Then(format, close, ...)`, `ThenIf(condition, format, close, ...)`,
  `AdCollapsibleChain.Then(close, ...)`. Không truyền thì ad đóng theo **Close** của
  format trong mục **Formats**.
- `AdsSdk.ShowCollapsibleAsync(onDisplayed)`: một collapsible, không cần plan.
  `DefaultAdsManager` không có plan nào rút được thì hiện đúng một collapsible như vậy,
  thay vì không hiện gì.
- Mục **Native Collapsible** của Formats có **Close**, như ba format native toàn màn hình.

### Đổi

- `IAdMediationFullScreen.Show(format, placement, listener)` thành
  `Show(format, placement, in AdCloseSettings close, listener)`: `close` là cách đóng của
  lần hiện (của lời gọi, không có thì của trang), cho format native; format khác bỏ qua.
- Màu đi theo theme sáng tối của máy, không còn setting: ô **Cover** của trang, ô màu
  nền của các format native (`AdNativeFullScreenSettings.BackgroundColor`,
  `AdCollapsibleSettings.BackgroundColor`) và lớp `AdNativeRectSettings` (Native MRec,
  Native In-Feed) không còn. Màn che dưới chuỗi ad toàn màn hình là màu đen, như sau ad
  toàn màn hình của các mạng; màn che dưới chuỗi collapsible là màu mặt của theme, đúng
  màu panel collapsible. Ô Native MRec, Native In-Feed mặc định trong suốt, giờ luôn
  mang màu mặt đục của theme: hình game vẽ dưới ô không còn lộ ra.
- Các lớp ad trong Editor cách nhau 100 sorting order (trước là 1), để canvas của game
  chen được giữa hai lớp. `AdsEditorLayers.Step` (100) cho mediation vẽ lớp riêng.
- Trang settings: mục **Display** không còn; **Editor Sorting Order** là một mục riêng,
  ô số nằm trên thanh, mở ra thì thấy từng lớp ad với sorting order của nó.
- Mục **Formats**: thanh của mỗi format là một dòng gồm nút tách, ô mediation, ô key
  Remote Config; cột tên rộng bằng tên format dài nhất. Bấm ô mediation mở drop-down
  chọn như mọi ô chọn của trang: bấm một dòng để thêm hay bỏ mediation, kéo dòng có dấu
  tích để đổi thứ tự. File asset ghi xuống đĩa một lần khi drop-down đóng. Ô Android và
  ô iOS của danh sách tách nền tảng mang icon nền tảng thay cho chữ.
- Ad giả interstitial trong Editor phủ cả màn hình trên màu mặt của theme, như ad
  full-screen của các mạng; app open giữ thẻ giữa màn hình, game tối đi phía sau.
- Ad giả trong Editor: nút đóng của mọi format cùng một dấu ✕ (cỡ và nét như của
  Google); nhà quảng cáo và rating nằm một dòng, cách nhau bằng dấu `·`.
- Phụ thuộc `com.riseon.utils` 2.1.0.

### Sửa

- Hiệu ứng trên trang (gập mở, chuyển giữa một và hai dòng) không còn đứng giữa chừng
  tới khi di chuột.

### Nâng cấp từ 3.0.0

1. Mediation game tự viết: thêm tham số `in AdCloseSettings close` vào
   `IAdMediationFullScreen.Show`; format native dùng nó để đặt nút đóng.
2. Code đọc `AdNativeFullScreenSettings.BackgroundColor`,
   `AdCollapsibleSettings.BackgroundColor`, `AdFormatSettings.NativeMRec`,
   `AdFormatSettings.NativeInFeed` hay `AdNativeRectSettings` thì bỏ đi; màu theo theme
   máy, không đặt được. `new AdNativeFullScreenSettings(color, close)` thành
   `new AdNativeFullScreenSettings(close)`.
3. `AdsSdk.ShowCollapsibleAsync(null)` báo CS0121 (cả `(Action)` lẫn
   `(AdCollapsiblePlan)` đều nhận `null`): bỏ đối số, hoặc ghi rõ kiểu, ví dụ
   `ShowCollapsibleAsync((Action)null)`.
4. Ô Native MRec, Native In-Feed giờ đục: game nào để hình game lộ qua nền trong suốt
   của ô thì hình đó không còn lộ. Placeholder cho lúc chưa có ad vẫn cần.
5. Canvas của game đặt sorting order theo bước 1 giữa các lớp ad trong Editor thì đặt lại
   theo bước 100 (xem bảng lớp trong README).
6. Giá trị **Cover** và màu nền đã đặt trên trang mất khi asset lưu lại; không cần làm gì.

## [3.0.0] - 2026-11-26

Bản lớn: luật của game rời pack sang lớp manager, lớp nền `AdsManagerBase` không còn.
Xem "Nâng cấp từ 2.0.0" ở cuối bản này.

### Đổi

- Pack không còn luật của game: `AdsSdk` hiện đúng cái được gọi. Remove-ads, giãn cách
  (First After, Min Interval, After Rewarded), end card nối sau ad, ad khi quay lại game
  và lúc mở game (mục **On Return To Game** của trang, giờ là Manager > App Open của
  `DefaultAdsManager`), Auto Show của banner và các plan collapsible rời trang settings và
  lớp nền; chúng nằm trong `DefaultAdsManager`, lớp manager pack chạy khi game không có
  lớp riêng. Ô **Included In Remove Ads**, **Use Native End Card** và các ô giãn cách của
  mục Formats không còn; giá trị đã đặt trên trang không chuyển sang, game đặt lại trong
  mục Manager.
- `AdsManagerBase` thay bằng interface `IAdsManager`. Lớp manager cài nó (`public
  partial class AdsManager : IAdsManager`) và cài tường minh `Started` (`void
  IAdsManager.Started()`), chỉ pack gọi được, một lần khi scene đầu đã load. Dừng game
  trong Editor dưới ad full-screen là `IEditorPauseHandler` của `com.riseon.utils`.
  Source generator gắn thêm `sealed`; lỗi mới: lớp abstract (`RISEONADS005`), interface
  kế thừa `IAdsManager` (`RISEONADS004`); `RISEONADS006` xem `DefaultAdsManager` ở
  dưới. Các member `virtual` của lớp nền
  (`AdsRemoved`, `PacingAllows`, `OnDisplayed`...) không còn: game viết luật của mình
  trong lớp, và nghe sự kiện thẳng từ `AdsSdk`.
- `AdsSdk` có hàm show riêng cho từng format full-screen, nhận placement:
  `ShowInterstitialAsync`, `ShowRewardedAsync`, `ShowRewardedInterstitialAsync`,
  `ShowAppOpenAsync`, `ShowNativeInterstitialAsync`, `ShowNativeAppOpenAsync`,
  `ShowNativeEndCardAsync`; `ShowCollapsibleAsync(plan, onDisplayed)` hiện các bước
  của một plan.
- `CreateNativeMRec`, `CreateNativeInFeed` gọi trước `IsInitialized` không còn ném:
  ô nhận khối khi mediation phục vụ format khởi động xong, giữ chỗ và trạng thái bật
  game đã đặt. Vì vậy `HasCell` cũng là `false` tới lúc đó, không chỉ khi format tắt;
  game muốn biết format có mediation phục vụ thì dùng `AdsSdk.Serves(format)`.
- Danh sách mediation tách nền tảng không còn ô **Editor uses**: Editor dùng danh
  sách của build target đang chọn (iOS, hay Android cho mọi target khác).
- Ad giả trong Editor vẽ lại: interstitial là một thẻ (ảnh, logo, tên, mô tả, nút
  Install hình viên thuốc) cùng bố cục với ad native của AdMob.Native, nút đóng tròn;
  rewarded là trang app với nhãn "Reward in N seconds" và end card, màn dọc thì dải
  video cao hết phần trống của trang; app open có thanh
  "Continue to app" trên cùng thẻ đó, game tối đi phía sau; banner và MRec có logo,
  chữ, nút và dấu AdChoices; màu theo theme sáng/tối của Editor. Game view nằm ngang
  thì ad giả xếp ngang (ảnh hay video bên trái); thẻ không rộng quá 440 point nên trên
  tablet đứng giữa. Nút Install mở trang của mediation phục vụ ad.
- `IAdMediationFullScreen.Show(format, listener)` thành `Show(format, placement,
  listener)`; constructor `AdImpression` nhận thêm `placement` (tùy chọn). Mediation
  game tự viết thêm tham số này và truyền placement cho SDK nếu SDK nhận.
- `AdChainSkip`: `Removed` và `Pacing` bỏ, thêm `Suppressed` (format bị
  `AdsSdk.SetSuppressed` chặn). Chuỗi lấy từ `AdsSdk.Chain()`; giãn cách là việc của
  lớp manager (`DefaultAdsManager.Allows`), không còn trong chuỗi.
- Chuỗi chỉ có một ad App Open không có màn che: game lộ ra quanh ad, banner, MRec và
  ô native rời màn hình trong lúc nó hiện.
- Trên trang, khi cài, cập nhật, gỡ adapter hay network, nút vừa bấm quay tại chỗ thay
  cho dòng quay ở đầu danh sách (`PackageJobs` của `com.riseon.utils` 2.0.0).
- Phụ thuộc lên bản phát hành cùng đợt: `com.riseon.utils` 2.0.0,
  `com.riseon.serializables` 1.0.6.

### Thêm

- `AdsSdk.SetSuppressed(format, on)`, `IsSuppressed(format)`: chặn một format, như
  khi người chơi mua remove-ads. Format full-screen bị chặn thì bị bỏ khỏi mọi chuỗi,
  format có thưởng thì thưởng luôn; banner, MRec và ô native rời màn hình và quay
  lại khi thả; chuỗi collapsible đang chạy bị cắt.
- `AdPacing`: field giãn cách một format cho lớp manager, mỗi ô có key Remote Config,
  trang vẽ mỗi field một mục gập mở; `Allows(format, sharing)` cho hai format cùng lấp
  một lúc dùng chung một giãn cách. `AdCollapsiblePlan.Pick(plans)` bốc một plan theo
  weight.
- `AdsSdk.Launches` và `AdsSdk.SecondsSinceDisplay(format)` thành public.
- `AdsSdk.Serves(format)`: danh sách ưu tiên của format có mediation trên nền tảng này,
  cho lựa chọn của game như ẩn nút của format không mediation nào phục vụ.
- `DefaultAdsManager`: lớp manager pack chạy khi game không có lớp riêng, các luật
  phần lớn game của studio chạy, game gọi qua `DefaultAdsManager.Ins`. Ngoài các luật
  rời lớp nền ở trên: interstitial từ level nào (**From Level**), interstitial và
  native interstitial chung một giãn cách (app open và native app open cũng vậy),
  `AdsOff` cho tester, sự kiện `Opportunity` mỗi lần luật cho một lần hiện đi qua.
  Nút **Create Own**, bên phải ô script trên thanh Manager, chép nó thành lớp của game
  cùng các giá trị đang đặt, và đổi các chỗ gọi `DefaultAdsManager` trong `Assets` sang
  lớp đó; lời gọi còn sót trong assembly thấy được lớp của game báo lỗi `RISEONADS006`.
  Trang không còn hộp vàng kèm nút **New script** khi project chưa có manager: thay vào đó
  là hộp thông tin, không dừng build, không in cảnh báo.
- `AdImpression.Placement`: placement của lần show đi cùng doanh thu.
- Mọi field `AdRemoteSetting` của lớp manager có ô chọn key Remote Config, và build
  dừng khi key của nó không còn trong Remote Config. Project không có
  `com.riseon.firebase.remoteconfig` thì ô đó mờ, ghi **No Remote Config**.
- Ô chọn key Remote Config cho danh sách mediation của một format nằm ở cuối dòng
  **Mediations** (dòng tên khi đã tách theo nền tảng), như ô key của mọi field khác;
  dòng **Mediations Remote Key** riêng không còn, và không còn bị ẩn khi thiếu pack
  Remote Config.

### Bỏ

- `AdsManagerBase` cùng mọi member của nó (xem Nâng cấp).
- `AdPacingSettings` (thay bằng `AdPacing`), `AdReturnSettings`, `AdReturnFormat`
  (thay bằng `DefaultAdsManager.ReturnAd`), `AdPlatform`.
- `AdFormatSettings.RemoveAdsTakes`, `PacingOf`, `EndCardFollows`, và các property
  giãn cách `Interstitial`, `RewardedInterstitial`, `AppOpen`;
  `AdBannerSettings.AutoShow`; `AdCollapsibleSettings.Pacing`, `Plans`;
  `AdNativeFullScreenSettings.Pacing` và tham số `pacing` của constructor;
  `AdsSettings.ReturnToGame`. `AdsSettings.Manager` có kiểu `IAdsManager`.

### Nâng cấp từ 2.0.0

1. Cất code riêng trong lớp `AdsManager : AdsManagerBase` của game ra chỗ khác rồi xóa
   lớp đó. Pack chạy `DefaultAdsManager`; đặt lại giãn cách, end card, remove-ads, ad
   khi quay lại game trong mục Manager của trang (giá trị cũ trên trang không chuyển
   sang).
2. Đổi lời gọi `AdsManager.Ins.…` để project compile lại:
   - sang `DefaultAdsManager.Ins`: `ShowInterstitialAsync`, `ShowRewardedAsync`,
     `ShowRewardedInterstitialAsync`, `ShowNativeInterstitialAsync`, `CanShowRewarded`,
     `CanShowRewardedInterstitial`, `ShowCollapsibleAsync`, `CanShowCollapsible`,
     `ShowBanner`, `HideBanner`, `ReturnAdBlocked`; `ShowAppOpenAsync`,
     `ShowNativeAppOpenAsync`, `ShowNativeEndCardAsync` thành
     `ShowAsync(AdFullScreenFormat.AppOpen, placement)` (`NativeAppOpen`,
     `NativeEndCard`), vẫn theo giãn cách;
     `CanShowInterstitial`, `CanShowNativeInterstitial` giờ là hàm nhận `level`;
   - sang `AdsSdk`: `IsInitialized`, `WaitUntilInitializedAsync`, `IsShowingFullScreen`,
     `ShowMRec`, `HideMRec`, `CreateNativeMRec`, `CreateNativeInFeed`, `Chain()`,
     `CollapsibleChain()`, `HideCollapsible()`, và các sự kiện (`Paid`, `Displayed`,
     `PlayerReturned`...), cùng tên;
   - `CanShowAppOpen`, `CanShowNativeAppOpen`, `CanShowNativeEndCard`: dùng
     `DefaultAdsManager.Ins.ReturnFormat`, hay `AdsSdk.IsReady(format) &&
     DefaultAdsManager.Ins.Allows(format)`;
   - `override AdsRemoved` và `RefreshAdsRemoved()`: gọi `SetAdsRemoved(owned)` mỗi lần
     mở game và khi quyền sở hữu đổi;
   - `OnShowRequested`: nghe `DefaultAdsManager.Ins.Opportunity`, đến sau khi luật cho
     qua (không còn trước luật);
   - `Launches`, `SecondsSinceDisplay`, `SecondsSinceCollapsible`: `AdsSdk.Launches`,
     `AdsSdk.SecondsSinceDisplay(format)` (`AdFormat.NativeCollapsible` cho collapsible);
     `DrawCollapsiblePlan`: `AdCollapsiblePlan.Pick`.
3. Game cần luật riêng thì bấm **Create Own** trên thanh Manager (nút chỉ hiện khi
   project chưa có lớp manager, và từ chối khi đã có type cùng tên). Nút chép
   `DefaultAdsManager` thành lớp của game và đổi các lời gọi `DefaultAdsManager` ở bước 2
   sang lớp đó; đưa code đã cất ở bước 1 vào lớp này.
4. `OnAttached` thay bằng `void IAdsManager.Started()`, chạy sau khi scene đầu load
   (không còn trước scene đầu).
5. `override PauseInEditor` thay bằng một lớp cài `IEditorPauseHandler`
   (`OnPause`, `OnResume`) của `com.riseon.utils`.
6. Code đọc `AdChainResult.Skip` thì đổi `Removed`, `Pacing` sang `Suppressed`.

## [2.0.0] - 2026-11-20

### Đổi

- `AdFormatExt` đổi tên thành `AdFormatUtils`, theo luật đặt tên lớp extension của các
  pack RiseOn. Gọi kiểu extension (`format.IsFullScreen()`) không phải sửa; code gọi
  `AdFormatExt.X(...)` thì đổi tên lớp.
- `AdUnitTestAttribute.Ios` đổi tên thành `IOS`, theo luật viết hoa từ viết tắt hai chữ.
  Adapter tự viết đọc field này thì đổi theo.
- Cần Unity 6000.3, bản đang dùng để phát triển, thay cho 6000.0 chưa từng được thử:
  `package.json` ghi `unity`, nên Package Manager không cài pack vào project Unity cũ
  hơn.
- Phụ thuộc RiseOn lên bản phát hành cùng đợt: `com.riseon.consent` 1.0.2,
  `com.riseon.utils` 1.0.18, `com.riseon.serializables` 1.0.5.

## [1.0.1] - 2026-11-20

### Sửa

- Project chưa có Odin Inspector: mọi assembly của pack dùng Odin được bỏ qua, và chỉ còn một lỗi
  nói pack cần Odin; trước đó project báo thêm hàng loạt lỗi compile khó hiểu.

## [1.0.0] - 2026-11-20

Bản đầu tiên.