# RiseOn.Ads.AdMob.Native

Native ad của AdMob hiển thị theo ba kiểu: toàn màn hình, nửa màn hình
(collapsible) và ô hình chữ nhật game đặt chỗ (ô trong danh sách, MRec). Chạy trên
Android và iOS, có bản xem trước trong Editor.

Package `com.riseon.ads.admob.native`, namespace `RiseOn.Ads.AdMob.Native`. Pack
phụ thuộc Ads Core 8.0.1 và plugin Google Mobile Ads như bảng yêu cầu bên dưới.
Developer có thể dùng API renderer trực tiếp để tự quản lý placement, hoặc dùng
adapter AdMob của Ads để điều phối quảng cáo. Developer dùng AdsSdk.Boot khi
khởi tạo qua adapter; cài renderer riêng không tự chạy mediation.
Developer đối chiếu [thứ tự lớp](#thứ-tự-lớp) khi xếp preview với UI khác.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Tổng quan](#tổng-quan)
- [Giao diện người chơi thấy](#giao-diện-người-chơi-thấy)
- [Build và khởi tạo](#build-và-khởi-tạo)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
  - [Tạo placement](#tạo-placement)
  - [Nửa màn hình: chiều cao và trượt](#nửa-màn-hình-chiều-cao-và-trượt)
  - [Pause](#pause)
  - [Callback đến trên thread native](#callback-đến-trên-thread-native)
  - [Ô hình chữ nhật](#ô-hình-chữ-nhật)
  - [Trong Editor](#trong-editor)
- [Thứ tự lớp](#thứ-tự-lớp)
- [Thành phần](#thành-phần)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

Các phụ thuộc dưới đây được Package Manager tự cài theo `package.json`; project không cần bật thêm module thủ công.

| Phụ thuộc | Phiên bản | Dùng cho |
| --- | --- | --- |
| `com.unity.modules.androidjni` | 1.0.0 | Cầu nối Android Java của Runtime |
| `com.unity.modules.uielements` | 1.0.0 | UIDocument, preview và debugger |
| `com.unity.modules.imgui` | 1.0.0 | Inspector và trang cấu hình trong Editor |


| Phụ thuộc | Cách có | Dùng cho |
|---|---|---|
| Unity 6000.3 | | Bản đang dùng để phát triển |
| [Odin Inspector](https://odininspector.com) | Cài tay từ Asset Store | Pack không dùng Odin, nhưng mọi pack RiseOn đều cần nó, để cài đặt như nhau |
| `com.google.ads.mobile` 11.5.0 | Tự cài theo `package.json`, từ OpenUPM | Plugin Google Mobile Ads cho Unity. Plugin này mang theo SDK native (Android `play-services-ads`, iOS pod `Google-Mobile-Ads-SDK`) |
| `com.riseon.ads` 8.0.1 | Tự cài theo `package.json`, từ registry RiseOn | Renderer preview dùng chung |
| `com.unity.ugui` 2.0.0 | Tự cài theo `package.json` | Bản xem trước trong Editor |

"Tự cài" là Package Manager tự lấy theo version từ Unity Registry và các registry khai
trong manifest, cả khi cài pack bằng git URL. Odin không có trên UPM nên phải cài vào
project trước. Thiếu Odin thì project báo một lỗi từ
`RiseOn.Ads.AdMob.Native.Requirements`.

## Cài đặt

**Registry RiseOn** (khuyên dùng): thêm registry RiseOn với scope `com.riseon`, và
OpenUPM với scope `com.google`, `com.cysharp` (plugin Google Mobile Ads và UniTask của Core), vào `Packages/manifest.json`,
rồi thêm package:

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
      "scopes": ["com.google", "com.cysharp"]
    }
  ],
  "dependencies": {
    "com.riseon.ads.admob.native": "5.1.3"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: phụ thuộc vẫn lấy theo version từ registry, nên manifest cần registry RiseOn và OpenUPM như ví
dụ trên. Rồi *Package Manager → + → Add package from git URL*:

```
https://github.com/riseongamestudio/Ads.git?path=/AdMob.Native
```

**Thư mục local**:
`"com.riseon.ads.admob.native": "file:D:/path/to/Ads/AdMob.Native"`.

## Tổng quan

| Kiểu | Lớp | Dùng cho |
|---|---|---|
| Toàn màn hình | `FullScreenAd` | App open, interstitial, end card |
| Nửa màn hình | `HalfScreenAd` | Collapsible ở nửa dưới màn hình; `HeightRatio` là phần bị che |
| Ô hình chữ nhật | `RectAd` | Một ô game đặt chỗ và cỡ: một ô trong danh sách (in-feed), một khối như MRec; mỗi ô một instance |

Ad được vẽ bằng view native của hệ điều hành, đè lên Unity. Assembly core giữ API
và máy trạng thái; hai assembly transport Android/iOS cùng biên dịch trong Editor; player chỉ chứa
transport của nền tảng đích. Dev dùng preview UIDocument/UI Toolkit để tương tác,
uGUI để vẽ trong Editor. Bootstrap tự cắm platform đúng vào core lúc khởi động. Pack chỉ lo nạp và
hiển thị; chính sách của game (gói bỏ quảng cáo, tần suất, remote config) nằm ở
phía game, trước khi gọi pack.

## Giao diện người chơi thấy

Dev chọn form bằng `FullScreenLayout`, `HeightRatio` hoặc cỡ của `RectAd`; pack tự
xếp creative, listing (icon, chữ và CTA) trong safe area. Dev kiểm theme sáng/tối
trên máy; preview dùng theme của Editor.

| Form | Dev kiểm khi tích hợp |
|---|---|
| Interstitial / End card | Creative nằm cạnh hoặc trên listing theo diện tích có thể dùng; cả ảnh sắc và listing nằm trong safe area. |
| App open | Thẻ trên nền game tối; pill “Continue to app” là lối ra, có spinner khi chờ và chevron khi hết chờ, không có X riêng. Dev dùng `RedirectOnClose` để chọn việc mở quảng cáo khi bấm pill. |
| Panel nửa màn hình / ô hình chữ nhật | Ảnh/video nằm cạnh hoặc trên listing; ảnh tĩnh có thể làm nền với scrim. Dev kiểm quy tắc góc và vùng listing của Plain/Background bên dưới. |
| Hàng compact | Với safe height dưới 120 dp/pt và bố cục Plain, dev kiểm một hàng icon–chữ–CTA giữa hai nhóm dấu/control. Video phải vừa vùng media; bố cục không vừa bị từ chối. |

Dev kiểm fallback theo thứ tự: media ở cỡ chữ recipe → media ở tier cuối → icon
thay ảnh khi `MediaAspect <= 0` và có icon → Plain (chỉ listing), ở cỡ recipe rồi
tier cuối. Mỗi lần thử media xét Side/Stack, rồi Background cho ảnh tĩnh trong
panel đủ cao. Ảnh không xếp vừa sẽ bị bỏ; icon không thay một ảnh có sẵn.
Dev kiểm icon thay ảnh chỉ xuất hiện trong Side/Stack ở cỡ chữ recipe, dùng sàn
120 dp/pt mỗi chiều như media và không làm nền Background. Dev kiểm identity icon ở
vị trí icon trong listing, kể cả Plain và khi icon cũng đứng thay ảnh.

Khi cả Side và Stack đều vừa, dev kiểm Stack ưu tiên khung dọc, Side ưu tiên
khung ngang hoặc vuông, trừ khi kiểu kia cho diện tích creative lớn hơn ×1,2.
Với cùng creative và nội dung, dev đối chiếu từng cỡ khung; tăng cả chiều rộng
và chiều cao có thể đổi kiểu nhiều lần.
Dev kiểm Stack giữ sàn ảnh 120 dp/pt mỗi chiều trước khi giữ thêm chữ; icon trong
listing kiểu cột phải vừa chiều rộng vùng nội dung.

Dev kiểm nền mờ phủ phần trống quanh creative và giữ độ sáng; video dùng ảnh
tĩnh SDK cung cấp, hoặc màu theme khi thiếu ảnh tĩnh. Trong Side, blur phủ cả
cột media, gồm phần ngoài safe area; ảnh sắc căn giữa trong phần safe của cột.
Dev kiểm ảnh sắc giữ trọn hình, tránh góc bo; chỉ nền/blur phủ dưới notch.

### Kiểm kích thước và fallback

Dev kiểm chữ giữ các dòng trọn và dấu … ở dòng cuối vượt khung. Với headline
không cuộn, dev kiểm 25 ký tự đầu cùng dấu … hoặc toàn bộ tên ngắn hơn. Dev kiểm
Row thu icon trước khi bớt nội dung và listing giữ identity icon khi ad có icon.

Dev kiểm CTA giữ nhãn chữ khi khung hẹp. Ở tier cuối, chữ listing dùng 11 sp/pt;
Row có thể thu CTA/icon theo chiều cao và dùng `HeadlineScroll`/`ActionScroll`
để cuộn headline một dòng rồi cuộn nhãn CTA khi cần. Dev kiểm chuyển động chữ
trong preview và trên máy bằng quan sát theo thời gian.

Dev kiểm Ad/AdChoices theo hai góc trên creative sắc trong Side/Stack, kể cả icon
thay ảnh. Với panel Collapsible/InFeed ở Plain và Background, dev kiểm hai dấu
ở hai góc trên panel trong safe area; X/timer dưới dấu phía nó. Hai góc cắt bằng
nhau và đều dành chỗ cho control khi có control, để listing giữ vị trí khi timer
và X nằm khác phía. Dấu và ảnh sắc đều tránh góc bo của khung.

Dev kiểm cách chọn vùng listing của panel Plain/Background ở mỗi mức bớt nội dung:

1. Dev kiểm listing rộng hết khi căn giữa cả panel có chạm hai vùng góc không;
   nếu không chạm, giữ nguyên nội dung đã thử và hiển thị ở giữa phần panel dưới
   dải góc.
2. Nếu chưa có kết quả, dev kiểm vùng hẹp giữa hai góc, cao hết vùng trong panel,
   với listing căn giữa theo chiều dọc.
3. Nếu vùng hẹp không vừa, dev kiểm vùng rộng hết dưới hai góc, căn giữa trong
   phần thấp đó.

Dev kiểm đủ các lần thử ở mỗi mức trước khi bớt thêm nội dung. Với Background,
dev kiểm listing cao tối đa nửa safe height và ảnh sắc tránh cả hai vị trí control,
kể cả phía đối diện control đang hiện. Với Plain toàn màn hình đủ cao, dev kiểm
dấu ở trên listing và control ở góc safe area; app open dùng pill làm lối ra.

Dev kiểm hàng compact chừa gap giữa vùng nội dung và nhóm dấu/control mỗi bên.
Khi không có control, hoặc control nằm cạnh dấu, hai dấu căn giữa theo chiều dọc
hàng. Với safe height từ 32 dp/pt, control nằm dưới dấu; dưới ngưỡng này, control
nằm bên phải Ad hoặc bên trái AdChoices. Dev kiểm dấu, glyph control và chữ số
co theo khung; padding dọc nhường chỗ cho CTA khi hàng thấp. Dev dùng `PanelHeight`
để đặt UI game sát panel; kích thước chi tiết và kiểm capture nằm trong
[tools/native-layout/README.md](https://github.com/riseongamestudio/Ads/blob/6218b5a719053249f038dfeabb49d2eaeee2db63/tools/native-layout/README.md).

Dev kiểm X/timer có cùng hình thức trên Android, iOS và Editor, đọc đúng số đếm
ngay khi hiện và qua các lần xếp lại. Dev dùng nút pause/sound của SDK khi xem
video thật; chạm video là click mở store/link của quảng cáo.

Dev dùng preview để kiểm bố cục, theme, chữ dài, safe area và lớp canvas ở các cỡ
Game view; creative và AdChoices là nội dung tổng hợp. Dev kiểm badge Ad vuông
trong preview Native; icon app trên pill bo 6 pt với target iOS và tròn với target
khác, spinner dùng màu chữ theme. Dev kiểm creative thực tế trên máy.

## Build và khởi tạo

Dev phát quảng cáo thật chọn Android hoặc iOS. Dev build desktop hoặc WebGL vẫn
giữ package, không cần cấu hình ID mobile; pack ghi một lỗi khi khởi tạo trước
scene đầu tiên và không tạo native client. Các lần gọi API sau không lặp lỗi nền
tảng, readiness giữ false và lệnh hiện overlay trả sự kiện lỗi không hỗ trợ.
Android dùng **Standard** trong Assets > Google Mobile Ads > Settings; Next-Gen
thiếu class native-ad classic nên bị chặn. Khi cài adapter AdMob, trang Ads hiển
thị lỗi này ở đầu trang với nút **Use Standard**. Preview vẫn chạy trong Editor.
Dev tạo ad sau `SubsystemRegistration` và sau khi Google Mobile Ads khởi tạo;
thiếu bootstrap gây `InvalidOperationException` tại constructor.

## Hướng dẫn nhanh

### Tạo placement

Mỗi placement toàn màn hình hay nửa màn hình là một instance sống trọn đời
app, tạo một lần lúc khởi động, sau khi Google Mobile Ads đã khởi tạo:

```csharp
using RiseOn.Ads.AdMob.Native;

var interstitial = new FullScreenAd(new FullScreenAd.Settings {
    AdUnitId = "ca-app-pub-xxxxxxxx/yyyyyyyy",
    Format   = "interstitial",                 // tên placement, đi kèm mọi OnAdPaid
    Close    = new CloseSettings { Cooldown = 3 },
});
interstitial.OnAdPaid   += info => LogRevenue(info.Format, info.Value, info.Currency);
interstitial.OnAdHidden += OnInterstitialClosed;
interstitial.Load();      // gọi một lần; pack tự nạp tiếp

// khi cần hiện
if (interstitial.IsReady()) interstitial.Show();
```

- Kết quả hiển thị về qua `OnAdDisplayed`, `OnAdDisplayFailed`, `OnAdHidden`.
- `OnAdLoadFailed` với `AdError.PoolStalled` (-3): 5 ad liên tiếp của unit không vừa
  chỗ nào đang xin ad, nên pack ngừng nạp unit đó. Log lỗi ghi các cỡ đã thử. Nới ô
  hay panel cho đủ chỗ; unit gửi video mà chỗ hiện ad dưới 120dp thì đặt Media type
  của ad unit là Image trên AdMob. Pack nạp lại khi có chỗ xin ad ở một cỡ chưa thử.
- Màu không đặt được: nền, chữ và nút theo theme sáng tối của máy; thẻ app open
  thì game tối đi phía sau. Ô hình chữ nhật và panel nửa màn hình cũng
  mang màu mặt của theme.
- Placement nào hiện ad thứ hai ngay khi ad đầu đóng thì đặt `CacheSize = 2`.
- `CloseSettings` quyết nút đóng: thời gian chờ (`Cooldown`), cạnh đặt nút
  (`CloseSide`), vị trí đồng hồ (`TimerSide`), bấm đóng có mở quảng cáo không
  (`RedirectOnClose`); đổi sau được bằng `SetClose`.
- `Layout` chọn cách xếp; bỏ trống là
  `Interstitial`. Đặt lúc tạo, không đổi sau.

  Cách xếp mỗi form và các trường hợp thiếu media ở
  [Giao diện người chơi thấy](#giao-diện-người-chơi-thấy). Ad xoay theo game.

### Nửa màn hình: chiều cao và trượt

```csharp
var collapsible = new HalfScreenAd(new HalfScreenAd.Settings {
    AdUnitId    = "ca-app-pub-xxxxxxxx/wwwwwwww",
    HeightRatio = .5f,
});

float height = collapsible.PanelHeight;   // có ngay, trước cả khi nạp ad
collapsible.Show(slideIn: true, slideOutOnClose: true);
collapsible.Hide(slideOut: true);         // ẩn bằng code
```

- Dev dùng `PanelHeight` để đặt nội dung khít sau panel, theo **đơn vị của nền tảng**:
  pixel trên Android, point trên iOS, pixel `Screen` trong Editor. Lấy đúng số này:
  chiều cao không phụ thuộc creative. Khi đối chiếu theo dp/pt, dev dùng
  `min(screenHeight, max(requestedSafeHeight + bottomInset, 15 + bottomInset, 32))`,
  với `requestedSafeHeight = normalizedRatio * screenHeight` và `bottomInset`
  là safe inset đáy. Dev chuẩn hóa `HeightRatio` trước phép nhân: giá trị hữu hạn
  được clamp vào `[0,1]`, còn `NaN` hoặc vô cực dùng `0.5` làm `normalizedRatio`.
  Phân biệt sàn safe height 15 dp/pt (`NativeLayout.PanelFloor`)
  và sàn toàn view 32 dp/pt (`NativeLayout.AdMin`). Khi đối chiếu pixel, tính cả việc
  Android làm tròn chiều cao yêu cầu tới pixel gần nhất và Android/Editor làm tròn
  mỗi mức sàn lên pixel.
- Dev kiểm tra panel ở chiều cao đã resolve khi creative render được. Nếu sàn nâng
  chiều cao toàn view yêu cầu trước bước giới hạn theo màn hình, đọc cảnh báo qua
  `Log.w` trên Android, `NSLog` trên iOS hoặc `Debug.LogWarning` trong Editor.
  Ví dụ với chiều cao safe yêu cầu 20 pt và inset đáy 20 pt, dev nhận `PanelHeight`
  40 pt khi màn hình đủ cao và không có cảnh báo sàn. Các lần tính với ratio đã
  chuẩn hóa trùng ratio cảnh báo gần nhất không lặp cảnh báo; ratio đã chuẩn hóa
  khác phát cảnh báo sẽ cho phép ratio đầu cảnh báo lại. Dev kiểm log với màn hình
  cao 800 dp/pt, inset đáy 0, density/scale 1 và chưa có ratio cảnh báo: chuỗi
  `0 -> 0.01 -> 0` cho `PanelHeight` 32 ở cả ba lần và phát ba cảnh báo.
  Dev dùng quy tắc ratio cảnh báo gần nhất khi đếm log; host không lưu tập hợp
  mọi ratio đã cảnh báo trong phiên. Video không vừa các chiều cao
  tối thiểu này nên panel không hiển thị; dev tăng `HeightRatio` để đủ chỗ cho media
  tối thiểu 120 dp/pt và phần nội dung, hoặc đặt Media type của ad unit là Image
  trên AdMob.
- `slideIn`: panel trượt lên từ mép dưới. `OnAdDisplayed` bắn khi trượt xong,
  đồng hồ của nút đóng bắt đầu đếm từ lúc đó; trong lúc trượt mọi chạm lên panel
  bị nuốt.
- `slideOutOnClose`: người chơi bấm đóng thì panel trượt xuống, trượt xong mới
  bắn `OnAdHidden`. Đóng kiểu `RedirectOnClose` luôn ẩn ngay, không trượt.
- Panel không đổi kích thước khi trượt, chỉ dịch nội dung; mép màn hình cắt phần
  đã ra ngoài.

### Pause

Ad toàn màn hình cư xử như mọi SDK quảng cáo: trên Android nó là một Activity
nên hệ thống tự pause Unity; trên iOS nó gọi `UnityPause(1)` khi hiện và
`UnityPause(0)` khi đóng. `UnityPause` là cờ chứ không đếm, nên thứ khác muốn giữ
game dừng xuyên qua ad thì phải tự giữ pause của mình và đặt lại sau khi ad đóng.
Bản xem trước trong Editor **không** đổi `Time.timeScale`. Ad nửa màn hình và ô
hình chữ nhật không pause gì.

### Callback đến trên thread native

Event trên máy giữ nguyên thread callback native và **không được tự chuyển** sang
thread Unity; preview gọi trực tiếp trên thread Editor. Việc gì
đụng tới Unity trong handler phải tự đưa về main thread (`UniTask.Post`,
`SynchronizationContext`...). Giá trị cần đọc trong callback thì tính sẵn từ
trước, đừng để nó được ghi qua một lệnh post sang main thread.

### Ô hình chữ nhật

```csharp
var cell = new RectAd(new RectAd.Settings {
    AdUnitId  = "ca-app-pub-xxxxxxxx/zzzzzzzz",
    Format    = "in_feed",                                         // tên placement, đi kèm mọi OnAdPaid
    CacheSize = 2,                                                  // ad nhờ kho giữ sẵn
});

cell.SetSize(new Vector2Int(widthPx, heightPx));                    // dev gọi khi đo được ô và khi ô đổi cỡ
cell.SetPosition(new Vector2Int(xPx, yPxFromTop));                   // tọa độ pixel, gốc trên-trái
cell.Show();
cell.Hide();                                                          // khi ô rời màn hình
cell.Dispose();                                                       // khi bỏ ô khỏi giao diện
```

- Ô tự nạp từ lúc tạo, kể cả khi chưa đặt cỡ; tạo sớm để ad kịp sẵn trước khi ô
  hiện. Các ô cùng ad unit dùng chung một kho, giữ số lớn nhất trong các
  `CacheSize` của chúng: màn hiện ba ô cùng lúc thì đặt `CacheSize = 3`.
- Ô ẩn không giữ ad chưa hiện: `Hide` trả ad đó về kho cho ô khác; ad vừa hiện
  chưa đủ 4s thì ở lại cho lần hiện sau của chính ô đó.
- Phải `SetSize` trước `SetPosition` và `Show`; `SetSize` lần nữa thì ô ẩn đi, gọi
  `Show` lại để hiện theo cỡ mới. `Hide`, `SetSize` và `Dispose` hủy callback
  `onDisplayed` đang chờ; callback của lần show cũ không hoàn tất lần show mới.
- Chỉ show khi ô nằm trọn trong khung nhìn. Pack không vẽ gì khi chưa có ad, nên
  giữ một placeholder của game bên dưới ô.
- Dev đo ô từ uGUI và đổi kích thước, tọa độ sang pixel theo
  [contract tích hợp, mục A11](Runtime/README.md#a11-tích-hợp).
  Dev dùng bán kính do recipe InFeed quyết định ở 12 dp/pt; tham số
  `roundCornerPx` không thay đổi bán kính.

### Trong Editor

Dev dùng bản xem trước có UIDocument/UI Toolkit nhận click, không cần EventSystem
của game. Phần vẽ dùng canvas uGUI Screen Space Overlay; sorting order lấy từ
`NativeAdEditorLayers` (xem [thứ tự lớp](#thứ-tự-lớp)), panel nhận input đứng ngay trên
canvas tương ứng (+0.5). Canvas của game phải nằm dưới số nhỏ nhất trong đó.
Dev bấm CTA để mở AdMob, bấm AdChoices để mở trang giải thích. Dev kiểm click
video mở store/link trên thiết bị riêng: chạm creative/icon trong preview không
mở URL; nền và khoảng trống không nhận click. Chi tiết:
[Runtime/Platforms/Editor/README.md](Runtime/Platforms/Editor/README.md).

## Thứ tự lớp

Nhiều package cùng vẽ lên Unity (pack này, màn che của một package khác, banner
của SDK khác...). Không package nào gọi package nào; thứ tự giữ bằng một bảng
chung, mỗi package tự đặt lớp của mình theo bảng:

| Lớp | iOS: bậc trong `layer.name` | Editor: `NativeAdEditorLayers` | Android |
|---|---|---|---|
| Ad toàn màn hình (pack này) | không có bậc: controller được present luôn trên mọi subview | `FullScreen` | Activity |
| Màn che toàn màn hình | `3000` | bên hiện ad đặt cùng giá trị stub full-screen | Activity |
| Ad nửa màn hình (pack này) | `2000` | `HalfScreen` | window `TYPE_APPLICATION_SUB_PANEL` |
| Màn che nửa màn hình | `1000` | bên hiện ad đặt cùng giá trị stub half-screen | window `TYPE_APPLICATION_SUB_PANEL` |
| View không đánh dấu (vd. banner của SDK khác) | `0` | bên hiện ad đặt theo canvas stub | |
| Ô hình chữ nhật (pack này) | `-1000` | `RectAd` | window `TYPE_APPLICATION_PANEL` |

- **iOS**: mọi lớp là subview trực tiếp của view Unity. View đặt
  `layer.name = @"riseon.layer.<bậc>"` rồi chèn ngay dưới subview đầu tiên (đếm
  từ dưới lên) có bậc **cao hơn**; không có thì `addSubview`. View không đánh
  dấu tính là bậc `0`. Cùng bậc thì cái đến sau nằm trên. Mỗi package tự viết
  hàm chèn của mình (ở đây là `RANLayerOrder.h`).
- **Android**: window xếp theo type rồi theo thứ tự add, không có API chèn. Hai
  lớp nửa màn hình cùng type, nên window nào muốn nằm dưới ad nửa màn hình phải
  được **add trước** khi ad `Show`, và từ đó tới khi gỡ chỉ được ẩn/hiện, không
  được add lại. Hợp đồng này do bên điều phối giữ.
- **Editor**: dev đặt canvas game dưới các field `NativeAdEditorLayers`.
  Cả `FullScreen`, `HalfScreen` và `RectAd` mặc định **30000** trong dải OS.
  Adapter AdMob gán số của stub tương ứng từ Ads Core; dev dùng Native riêng có
  thể đặt ba field trước khi tạo preview, trong giới hạn sorting order signed 16-bit.
  Preview mặc định nằm dưới hộp Consent **31000** và fake store IAP **32000**.

## Thành phần

| Tài liệu | Nội dung |
|---|---|
| [Runtime/README.md](Runtime/README.md) | Contract tích hợp: thread, callback, cache, lỗi, build, xếp lớp và tọa độ |
| [Runtime/Platforms/Android/README.md](Runtime/Platforms/Android/README.md) | Riêng Android: Activity, window type, luồng giao sự kiện, cổng javac, adb |
| [Runtime/Platforms/iOS/README.md](Runtime/Platforms/iOS/README.md) | Riêng iOS: ABI, pt/px, UIKit, doanh thu, subview và UnityPause |
| [Runtime/Platforms/Editor/README.md](Runtime/Platforms/Editor/README.md) | Preview Editor: tương tác UI Toolkit, phần vẽ uGUI, theme, control và sorting order |

## Lịch sử thay đổi

Xem [CHANGELOG.md](CHANGELOG.md).

## Profile khởi động

Dev cấu hình lịch khởi tạo Ads trong profile Bootstrapper 4.0.0. Adapter này giữ cấu hình mediation và SDK riêng; bước Ads của Core khởi tạo các mediation được chọn. Dev chờ `AdsSdk.Boot.WhenReady()` sau kích hoạt boot để đọc kết quả chung.

## Giấy phép

MIT, xem [LICENSE.md](LICENSE.md).
