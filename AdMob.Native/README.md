# RiseOn.Ads.AdMob.Native

Native ad của AdMob hiển thị theo ba kiểu: toàn màn hình, nửa màn hình
(collapsible) và ô hình chữ nhật game đặt chỗ (ô trong danh sách, MRec). Chạy trên
Android và iOS, có bản xem trước trong Editor.

Package `com.riseon.ads.admob.native`, namespace `RiseOn.Ads.AdMob.Native`. Pack
đứng riêng: không phụ thuộc package quảng cáo nào khác ngoài plugin Google Mobile
Ads, và không biết gì về thứ được vẽ trên dưới nó ngoài bảng
[thứ tự lớp](#thứ-tự-lớp).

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

| Phụ thuộc | Cách có | Dùng cho |
|---|---|---|
| Unity 6000.3 | | Bản đang dùng để phát triển |
| [Odin Inspector](https://odininspector.com) | Cài tay từ Asset Store | Pack không dùng Odin, nhưng mọi pack RiseOn đều cần nó, để cài đặt như nhau |
| `com.google.ads.mobile` 11.5.0 | Tự cài theo `package.json`, từ OpenUPM | Plugin Google Mobile Ads cho Unity. Plugin này mang theo SDK native (Android `play-services-ads`, iOS pod `Google-Mobile-Ads-SDK`) |
| `com.unity.ugui` 2.0.0 | Tự cài theo `package.json` | Bản xem trước trong Editor |

"Tự cài" là Package Manager tự lấy theo version từ Unity Registry và các registry khai
trong manifest, cả khi cài pack bằng git URL. Odin không có trên UPM nên phải cài vào
project trước. Thiếu Odin thì project báo một lỗi từ
`RiseOn.Ads.AdMob.Native.Requirements`.

## Cài đặt

**Registry RiseOn** (khuyên dùng): thêm registry RiseOn với scope `com.riseon`, và
OpenUPM với scope `com.google` (plugin Google Mobile Ads), vào `Packages/manifest.json`,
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
      "scopes": ["com.google"]
    }
  ],
  "dependencies": {
    "com.riseon.ads.admob.native": "4.0.3"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: phụ thuộc vẫn lấy theo version từ registry, nên manifest cần OpenUPM như ví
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
xếp creative, thông tin và CTA theo diện tích có thể dùng. Người chơi thấy màu nền,
chữ và nút theo theme sáng/tối của máy; Editor dùng theme của Editor.

| Form | Cách người chơi thấy nội dung |
|---|---|
| Interstitial | Creative và nhóm thông tin/CTA dùng phần màn hình trong safe area. Màn dọc có ảnh đã rộng hết chỗ thì cả khối căn giữa theo chiều dọc; màn ngang đặt ảnh cạnh thông tin. |
| End card | Trang giới thiệu app gồm creative, icon, headline, nhà quảng cáo/sao và các thông tin SDK cung cấp; CTA đi cùng nhóm chữ. Màn ngang dành chiều cao cho các dòng chữ trước khi rút gọn. |
| App open | Người chơi thấy thẻ trên nền game tối, thanh “Continue to app” và control đồng hồ/nút đóng theo thời gian chờ. Dev dùng `RedirectOnClose` để chọn hành vi khi bấm đóng. Creative và thông tin nằm trong safe area. |
| Panel nửa màn hình | Panel ở đáy. Đủ cao thì ảnh trên, thông tin và CTA dưới; body có thể dùng hai dòng khi ảnh vẫn đạt sàn 120dp/pt. Panel chật dùng ảnh nền với lớp bảo vệ đen sau chữ (scrim), hoặc hàng identity khi không đủ chỗ cho media. |
| Hàng panel thấp | Icon cạnh headline và nhà quảng cáo/sao, CTA dạng viên bên cạnh; hàng dùng chiều cao còn lại với lề 8dp/pt. Icon thu dần tới 32dp/pt để giữ bề rộng cho tên; hàng thử icon nhỏ trước khi bớt nội dung. CTA thu nhỏ khi cần, không kéo thành khối cao bằng hàng. |
| Ô hình chữ nhật | Người chơi thấy ảnh/video cạnh hoặc trên nhóm thông tin theo cỡ ô. Với ảnh tĩnh, khi cách xếp cạnh/trên không vừa và vùng an toàn cao ít nhất 120 dp/pt, pack thử ảnh nền có scrim; nếu vẫn không vừa thì thử icon thay ảnh rồi bố cục identity/chữ/CTA. Không có ảnh lẫn icon thì nhóm chữ căn giữa. Video phải vừa vùng media; nếu không vừa thì bố cục bị từ chối. |

Người chơi thấy phần trống quanh ảnh/video là nền mờ của ảnh được chọn, giữ độ
sáng. Với video, nền dùng ảnh tĩnh SDK cung cấp; khi thiếu ảnh tĩnh, nền dùng màu
theo theme. Icon đứng thay ảnh giữ tỉ lệ, có sàn 72 dp/pt mỗi chiều (media có sàn
120 dp/pt) và fit theo slot,
safe area, không bị chặn bởi độ phân giải bitmap; icon nằm giữa bản mờ của chính nó.
Creative sắc nét giữ trọn hình, các góc không bị khung bo cắt, kể cả khi dùng ảnh nền.
Chỉ nền/blur phủ dưới notch và góc màn hình; creative, chữ, CTA, attribution và control
được bố trí trong safe area ngay từ đầu.

Người chơi thấy bố cục dành chỗ cho headline trước, rồi nhà quảng cáo/sao, rồi body.
Khi form xếp chồng chật, headline có thể bị giới hạn còn một dòng để dành chỗ
cho creative.
Chữ nhiều dòng giữ các dòng trọn; nhãn bị giới hạn dòng rút gọn bằng dấu … khi vượt
khung. CTA cao 48 dp/pt; khi thiếu chiều cao có thể thu theo diện tích còn lại, với
sàn 32 dp/pt. Chữ CTA 16 sp/pt trên form toàn màn hình, 15 sp/pt ở panel/ô và
14 sp/pt ở hàng compact. CTA rộng tối đa 360 dp/pt; bề rộng mong muốn gồm bề rộng
nhãn và tổng đệm 48 dp/pt. Khi chạm giới hạn bề rộng, phần đệm thực tế có thể nhỏ hơn
24 dp/pt mỗi bên. Bố cục cột
(Column) căn giữa CTA, rail đặt ở mép trái và row đặt ở cuối hàng. Trong column/rail,
khoảng cách dọc chữ–CTA là 24 dp/pt ở form toàn màn hình, 12 dp/pt ở panel/ô và có thể
giảm còn 8 dp/pt khi thiếu chiều cao. Row dùng khoảng cách ngang 8 dp/pt trước CTA.
Cột chữ giữ tối thiểu min(120 dp/pt, 40% bề rộng nội dung). Hàng có thể thử icon
nhỏ hơn; nếu vẫn thiếu bề rộng thì pack thử bố cục hoặc mức rút gọn nội dung khác.

Người chơi thấy đúng một badge **Ad** và AdChoices do SDK cung cấp. Khi có
creative sắc nét, hai dấu theo hai góc trên creative, kể cả icon đứng thay ảnh
và bố cục ảnh nền. Hàng panel thấp không có creative sắc nét đặt dấu theo góc
khung; form cao hơn chỉ có nhóm thông tin/CTA đặt dấu
phía trên nhóm này, không vẽ thẻ riêng. Dấu tại góc khung bo được lùi vào để không
bị cắt. Badge Ad vuông trên Android, bo góc trên iOS, có kích thước cố định
26×18 dp/pt.

Người chơi thấy nút đóng và đồng hồ giống nhau trên Android và iOS, trên mọi
nền và theme: đĩa đường kính 30 dp/pt đen 60%, nét trắng dày 3 dp/pt, cánh X 5 dp/pt;
đồng hồ là cung 270° bán kính 12 dp/pt từ 12 giờ theo chiều kim đồng hồ, đầu tròn,
chữ số 15 sp/pt. Số đếm đúng ngay khi hiện và giữ qua mỗi lần xếp lại. Đồng hồ chỉ
giữ chỗ khi đang hiện; hết giờ hoặc control chuyển vị trí thì nội dung xếp lại ngay.
Video thật dùng nút pause/sound của SDK.

Người chơi thấy icon app trên thanh “Continue to app” của iOS bo 6 pt kiểu continuous.

Dev dùng preview trong Editor để kiểm tra bố cục, theme, chữ dài, safe area và lớp
canvas ở các cỡ Game view; preview dùng creative tổng hợp. Badge Ad trong Editor
luôn vuông, AdChoices là glyph tổng hợp. Icon trên thanh “Continue to app” bo 6 pt
với target iOS, tròn với target khác; spinner dùng màu chữ của theme. Chữ giữ các
dòng trọn trong khung ở tỉ lệ pixel của canvas. Preview không chứng nhận creative
mà mạng sẽ phân phối.

## Build và khởi tạo

Dev build player cho Android hoặc iOS; bước kiểm build dừng các target khác.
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

  Cách xếp từng form và các trường hợp thiếu media ở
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

- `PanelHeight` là chiều cao panel theo **đơn vị của nền tảng**: pixel trên
  Android, point trên iOS, pixel `Screen` trong Editor. Nó chỉ phụ thuộc
  `HeightRatio` và màn hình (sàn 48dp/pt), không phụ thuộc creative, nên thứ gì
  phải đứng khít sau panel thì lấy đúng số này, đừng tự tính lại.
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

cell.SetSize(new Vector2Int(widthPx, heightPx), roundCornerPx: 24);  // khi đã đo được ô, gọi lại khi ô đổi cỡ
cell.SetPosition(new Vector2Int(xPx, yPxFromTop));                   // tọa độ pixel, gốc trên-trái
cell.Show();
cell.Hide();                                                          // khi ô rời màn hình
cell.Dispose();                                                       // khi chỗ đó không còn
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
- Cách đo ô từ uGUI và đổi bán kính bo góc sang pixel:
  [tài liệu core, mục A11](Runtime/README.md#a11-tích-hợp).

### Trong Editor

Dev dùng bản xem trước có UIDocument/UI Toolkit nhận click, không cần EventSystem
của game. Phần vẽ dùng canvas uGUI Screen Space Overlay; sorting order lấy từ
`NativeAdEditorLayers` (xem [thứ tự lớp](#thứ-tự-lớp)), panel nhận input đứng ngay trên
canvas tương ứng (+0.5). Canvas của game phải nằm dưới số nhỏ nhất trong đó.
Dev bấm creative, icon hoặc CTA để mở AdMob, bấm AdChoices để mở trang giải thích;
nền và khoảng trống không nhận click. Chi tiết:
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

## Giấy phép

MIT, xem [LICENSE.md](LICENSE.md).