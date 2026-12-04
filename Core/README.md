# RiseOn.Ads

Quảng cáo tự khởi động khi mở game theo thiết lập trong Project Settings: mediation
khởi động khi luồng consent cho phép quảng cáo, danh sách ưu tiên theo định dạng
(tại chỗ hoặc từ Remote Config), ad full-screen dưới màn che native, chuỗi
collapsible. Lõi là lớp static `AdsSdk`, không có luật
riêng; luật của game (remove-ads, giãn cách, end card, ad khi quay lại game) nằm
trong lớp manager duy nhất của game, field của nó chỉnh trên trang settings. Project
không có lớp manager riêng thì pack chạy `DefaultAdsManager`, các luật hay gặp.

Package `com.riseon.ads`, namespace `RiseOn.Ads`.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Tổng quan](#tổng-quan)
- [`AdsSdk`](#adssdk)
- [Cài đặt của project](#cài-đặt-của-project)
- [Lớp manager](#lớp-manager)
- [`DefaultAdsManager`](#defaultadsmanager)
- [Trong Editor](#trong-editor)
- [Nền tảng khác](#nền-tảng-khác)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Chừa chỗ cho banner](#chừa-chỗ-cho-banner)
- [Consent của SDK](#consent-của-sdk)
- [Thành phần](#thành-phần)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

| Phụ thuộc | Cách có | Dùng cho |
|---|---|---|
| Unity 6000.3 | | Bản đang dùng để phát triển |
| [Odin Inspector](https://odininspector.com) | Cài tay từ Asset Store | Các mục của trang cài đặt |
| `com.riseon.consent` 3.0.0 | Tự cài theo `package.json` | Luồng UMP và ATT mà mediation chờ |
| `com.riseon.utils` 3.0.0 | Tự cài theo `package.json` | Các mục của trang cài đặt |
| `com.riseon.serializables` 2.0.1 | Tự cài theo `package.json` | Thiết lập của từng format, danh sách mediation |
| `com.cysharp.unitask` 2.5.11 | Tự cài theo `package.json`, từ OpenUPM | Các hàm `async` |
| `com.unity.ugui` 2.0.0 | Tự cài theo `package.json` | Màn che và ad mẫu trong Editor, cửa sổ `AdsDebugger` |
| Ít nhất một adapter | `com.riseon.ads.admob`, `com.riseon.ads.max` hoặc `com.riseon.ads.levelplay` | Mediation chạy quảng cáo |
| `com.riseon.firebase.remoteconfig` (tùy chọn) | Cài tay | Mở các ô chọn key Remote Config: ô cuối dòng **Mediations** của mỗi format trong mục Formats, và ô cuối dòng của mỗi field `AdRemoteSetting` của lớp manager (giãn cách, end card... của `DefaultAdsManager`). Không có pack thì các ô đó mờ, ghi **No Remote Config** |

"Tự cài" là Package Manager tự lấy theo version từ Unity Registry và các registry khai
trong manifest, cả khi cài pack bằng git URL. Odin không có trên UPM nên phải cài vào
project trước. Thiếu Odin thì project báo một lỗi từ `RiseOn.Ads.Requirements`.

## Cài đặt

**Registry RiseOn** (khuyên dùng): thêm registry RiseOn với scope `com.riseon`, và
OpenUPM với scope `com.cysharp`, `com.google` (UniTask, External Dependency Manager
của `com.riseon.consent`), vào `Packages/manifest.json`, rồi thêm package và adapter
cần dùng:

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
    }
  ],
  "dependencies": {
    "com.riseon.ads": "5.0.1"
  }
}
```
<!-- /riseon:self-install -->

Mỗi adapter cần thêm registry của SDK nó dùng, xem README của adapter.

**Git URL**: phụ thuộc vẫn lấy theo version từ registry, nên manifest cần OpenUPM như ví
dụ trên; `com.riseon.utils`, `com.riseon.consent` và `com.riseon.serializables` lấy từ
registry RiseOn, hoặc cài bằng git URL trước theo thứ tự này. Rồi *Package Manager → + →
Add package from git URL*:

```
https://github.com/riseongamestudio/Ads.git?path=/Core
```

**Thư mục local**: `"com.riseon.ads": "file:D:/path/to/Ads/Core"`.

## Tổng quan

- **`AdsSdk`**: lớp static, lõi của pack. Trước scene
  đầu, pack đọc settings và tạo manager; rồi chốt danh sách ưu tiên của lần mở này,
  chờ luồng consent và khởi động cùng lúc mọi mediation có tên trong các danh sách;
  SDK nào khởi động chậm hay treo không giữ chân SDK khác. `AdsSdk` hiện đúng cái
  được gọi, không có luật riêng (giãn cách, remove-ads, end card... là việc của game,
  xem "Lớp manager"). Chỉ gọi trên thread Unity; mọi sự kiện cũng đến trên thread
  đó.
- **`IsInitialized`, `WaitUntilInitializedAsync()`**: xong khi consent xong và mọi
  mediation đã khởi động hoặc lỗi. Consent chưa cho quảng cáo thì xong ngay sau
  consent, và mediation tự khởi động sau, khi người chơi đổi lựa chọn cho phép (ví dụ
  trong form privacy). `WaitUntilInitializedAsync()` gọi lúc nào cũng được, kể cả
  trước scene đầu. Một SDK treo giữ nó (và `IsInitialized`) chờ mãi.
- **Lớp manager**: mỗi project có tối đa một lớp `partial` cài `IAdsManager`, chỗ
  của luật quảng cáo của game. Field của lớp hiện trong mục Manager của trang; pack
  tạo instance trước scene đầu và chỉ gọi `Started` của nó. Không có
  lớp riêng thì pack chạy `DefaultAdsManager`, các luật phần lớn game của studio chạy
  (xem "`DefaultAdsManager`"); game cần luật khác thì chép nó thành lớp riêng.
- **Công cụ cho luật của game**: `AdPacing` (giãn cách một format, field của
  manager), `AdCollapsiblePlan` và `AdCollapsiblePlan.Pick` (cách chạy collapsible,
  bốc theo weight), `AdsSdk.SetSuppressed` (chặn format, như khi người chơi mua
  remove-ads), `AdsSdk.Launches` (lần mở game thứ mấy trên máy),
  `AdsSdk.SecondsSinceDisplay` (số giây từ lần format hiện gần nhất),
  `AdRemoteSetting<T>` (giá trị trên trang, thay được bằng key Remote Config).
- **Mediation**: một SDK quảng cáo, là class C# thuần cài các interface định dạng nó
  phục vụ (`IAdMediationBanner`, `IAdMediationFullScreen`,
  `IAdMediationNativeCollapsible`...). Mọi class mediation trong project tự có một mục
  trong danh sách Mediations của trang.
- **`AdFullScreenFormat`**: các format full-screen, cùng giá trị với `AdFormat`; hàm
  chỉ phục vụ ad full-screen (`AdChain.Then`, `AdsSdk.Show`, `AdsSdk.IsReady`, sự kiện
  `Displayed`) nhận kiểu này, nên không truyền nhầm banner được; collapsible có hàm
  riêng (`AdsSdk.IsCollapsibleReady`...). `ToFormat()` đổi sang `AdFormat`; với một
  `AdFormat`, `IsFullScreen()` kiểm tra nó có full-screen không trước khi dev chọn
  `AdFullScreenFormat` cần dùng.
- **Danh sách ưu tiên**: mỗi định dạng có một danh sách id mediation, tốt nhất
  trước, chung cho Android và iOS, hoặc tách riêng từng nền tảng khi mỗi nền tảng
  dùng mediation khác. Danh sách trống là tắt định dạng đó. Thứ tự chốt trước khi
  mediation khởi động và giữ suốt lần mở; mỗi mediation chỉ load những định dạng có
  tên nó. Mediation không có tên trong danh sách nào thì không khởi động. Ad
  full-screen thử lần lượt và lấy mediation đầu tiên có ad sẵn; banner, MRec và ô
  native lấy mediation đầu tiên đã khởi động, nên mediation không có unit id của một
  nền tảng thì không đứng trong danh sách của nền tảng đó.
- **Thiết lập định dạng**: cách định dạng hiện (vị trí và kiểu banner, vị trí MRec,
  nút đóng của native...) đặt một lần trên trang, chung cho cả hai nền tảng;
  mediation nào phục vụ định dạng đó cũng làm theo. Màu của ad native theo theme sáng
  hay tối của máy, không có thiết lập.
- **Key Remote Config**: định dạng nào chọn key Remote Config ở ô cuối hàng
  mediation trên thanh của nó (xem dưới) thì đọc danh sách từ key đó, thay cho danh sách
  trên trang, trước khi mediation khởi động.
- **Consent**: pack [`com.riseon.consent`](https://github.com/riseongamestudio/Consent)
  tự chạy luồng UMP + ATT khi mở game. Pack trao `ConsentState` cho từng mediation
  trước khi khởi động, và trao lại khi người chơi đổi lựa chọn trong form privacy.
- **`AdChain`**: một hay nhiều ad full-screen nối nhau (interstitial rồi end card...).
  Màn che native full-screen màu đen nằm dưới các ad của chuỗi: chỗ ad không phủ (lề
  tai thỏ...) và khoảng giữa hai ad đều đen, game không lộ ra, và game dừng tới khi ad
  cuối đóng. Ad mà SDK báo đóng qua player loop của Unity
  (rewarded của AdMob trên iOS) thì không có màn che và không có bước sau. Chuỗi chỉ có
  một ad App Open cũng không có màn che, game lộ ra quanh ad; banner, MRec và ô native
  rời màn hình trong lúc nó hiện (xem [Chain](Runtime/Chain/README.md)).
- **`AdCollapsibleChain`**: các native collapsible nối nhau; ad đầu trượt vào, ad
  cuối trượt ra, giữa các ad không trượt. Màn che half-screen, màu nền panel theo
  theme của máy, chỉ hiện dưới ad chưa phải cuối. `AdsSdk.ShowCollapsibleAsync(plan)`
  dựng chuỗi theo các bước của một plan.
- **`NativeRectHandle`**: mỗi chỗ trong game hiện ô quảng cáo native gọi một lần
  `AdsSdk.CreateNativeMRec(sizePx, roundCornerPx)` (một khối native MRec, như chỗ MRec
  trên một màn) hay `AdsSdk.CreateNativeInFeed(sizePx, roundCornerPx)` (một dòng
  trong danh sách, một ô trong lưới), được một ô có cỡ đó; mỗi format có unit id và
  **Cache Size** riêng. Game đặt chỗ ô bằng `SetPosition(positionPx)` (pixel, tính từ
  góc trên trái màn hình), bật bằng `Show(onDisplayed)`, tắt bằng `Hide()`, bỏ ô bằng
  `Dispose()`. Game chỉ bật và tắt: ô bật lúc chưa có ad thì hiện ngay khi có ad, ô
  đang hiện tự đổi sang ad mới. `onDisplayed` đến khi ad đầu tiên của lần bật đó lên
  màn hình. Ô tắt không giữ ad chưa hiện nào: ad đó về lại kho cho ô khác dùng. Kho
  giữ sẵn số ad đặt ở ô **Cache Size** của format trên trang (kho chung hay riêng
  giữa các format tùy mediation, xem README của nó), nên màn nào hiện nhiều ô cùng
  lúc thì tăng số đó. Tạo ô trước khi mediation phục vụ format khởi động xong thì ô
  nhận khối khi có, giữ chỗ và trạng thái bật mà game đã đặt. Định dạng tắt hay
  mediation thiếu unit id thì ô không bao giờ nhận khối: mọi lời gọi không làm gì.
  `HasCell` là `true` khi ô đã nhận khối; ô tạo trước khi mediation khởi động xong là
  `false` tới lúc đó, và không có sự kiện báo lúc nó đổi, nên game không dựa vào
  `HasCell` để quyết định chừa chỗ; muốn biết format có mediation phục vụ thì dùng
  `AdsSdk.Serves(format)`.
- **`AdsDebugger`**: cửa sổ debug cho bản build test, game mở bằng
  `AdsDebugger.Show()` từ menu cheat. Cửa sổ hiện advertising ID của máy kèm nút
  copy, để đăng ký máy làm test device trên AdMob và LevelPlay (MAX bật test ads
  trong Mediation Debugger), và một nút mở công cụ debug của mỗi mediation đang chạy
  (Ad Inspector, Mediation Debugger, Test Suite).
- **Trong Editor**: Play mode không gọi SDK cho banner, MRec và ad full-screen; pack
  vẽ ad giả ghi tên mediation sẽ phục vụ nó (xem dưới). Native vẫn dùng bản xem
  trước của mediation.

## Thành phần

| Thành phần | Mục đích | Dành cho |
|---|---|---|
| [BannerInset](Runtime/BannerInset.cs) | Áp khoảng banner lên container nội dung, theo snapshot Ads | Dev UI |
| [AdBannerInset](Runtime/AdBannerInset.cs) và `AdsSdk.BannerInsetChanged` | Snapshot sticky gồm vị trí và chiều cao pixel Unity | Dev tự bố trí nội dung |
| [Chain](Runtime/Chain/README.md) | Nối ad full-screen và collapsible | Dev viết luồng hiển thị quảng cáo |
| [Cover](Runtime/Cover/README.md) | Màn che, pause và thứ tự lớp native | Dev tích hợp hoặc bảo trì cầu nối native |
| [Debugger](Runtime/Debugger/README.md) | Advertising ID và công cụ kiểm SDK | Dev kiểm quảng cáo trên thiết bị |
| [Mediations](Runtime/Mediations/README.md) | Contract adapter và callback SDK | Dev viết adapter mediation |


## `AdsSdk`

| Lời gọi | Làm gì |
|---|---|
| `ShowInterstitialAsync(placement)`, `ShowAppOpenAsync`, `ShowNativeInterstitialAsync`, `ShowNativeAppOpenAsync`, `ShowNativeEndCardAsync` | Hiện một ad của format; trả `true` khi ad đã hiện. Ad native đóng theo **Close** của format trong mục Formats |
| `ShowNativeInterstitialAsync(close, placement)`, `ShowNativeAppOpenAsync(close, …)`, `ShowNativeEndCardAsync(close, …)` | Như trên, ad đóng theo `close` truyền vào thay cho **Close** trên trang |
| `ShowRewardedAsync(placement)`, `ShowRewardedInterstitialAsync` | Như trên, trả `true` khi người chơi nhận thưởng |
| `Show(format, placement, onDisplayed)`, `Show(format, close, placement, onDisplayed)` | Một ad full-screen của format chỉ biết lúc chạy; trả `AdChainResult`. Ad native đóng theo `close` nếu truyền, không thì theo **Close** trên trang; format không phải native bỏ qua `close` |
| `IsReady(format)`, `IsCollapsibleReady` | Một mediation đã khởi động trong danh sách của format có ad sẵn, và format không bị chặn |
| `Chain()`, `CollapsibleChain()` | Chuỗi ad full-screen, chuỗi collapsible (xem [Chain](Runtime/Chain/README.md)) |
| `ShowCollapsibleAsync(onDisplayed)`, `ShowCollapsibleAsync(close, onDisplayed)` | Một collapsible, đóng theo `close` nếu truyền, không thì theo **Close** của Native Collapsible trong mục Formats. `onDisplayed` đến khi ad hiện; trả số ad đã hiện |
| `ShowCollapsibleAsync(plan, onDisplayed)` | Các bước của plan nối nhau, mỗi bước đóng theo bước đó; plan `null` (như khi `AdCollapsiblePlan.Pick` không bốc được plan nào) thì không hiện. `onDisplayed` đến một lần, khi ad đầu hiện; trả số ad đã hiện |
| `HideCollapsible()` | Trượt collapsible đang hiện ra và kết thúc chuỗi của nó |
| `ShowBanner()`, `HideBanner()`, `ShowMRec()`, `HideMRec()` | Banner, MRec ở chỗ chọn trong mục Formats; đã hiện thì ở đó tới khi gọi `Hide…`. Gọi lúc chưa mediation nào khởi động xong (màn đầu game) thì hiện khi mediation đầu tiên phục vụ format khởi động xong; mediation đứng trước nó trong danh sách khởi động xong sau thì chuyển sang mediation đó |
| `CreateNativeMRec(sizePx, roundCornerPx)`, `CreateNativeInFeed(sizePx, roundCornerPx)` | Ô native, xem `NativeRectHandle` ở trên |
| `SetSuppressed(format, on)`, `IsSuppressed(format)` | Chặn hay thả một format. Format full-screen bị chặn thì bước của nó bị bỏ khỏi mọi chuỗi, format có thưởng thì coi như người chơi đã nhận thưởng; banner, MRec và ô native rời màn hình, và hiện lại những gì game đã yêu cầu khi thả; chuỗi collapsible đang chạy bị cắt và không tự hiện lại. Không lưu: game đặt lại mỗi lần mở từ nguồn của nó (quyền sở hữu IAP, save), càng sớm càng tốt; gọi được trước khi pack chạy |
| `Serves(format)` | Danh sách ưu tiên của format có ít nhất một mediation trên nền tảng này (danh sách trên trang, rồi danh sách từ key Remote Config sau khi Remote Config xong); mediation đã khởi động chưa thì không tính. Cho lựa chọn của game, như ẩn nút của format không mediation nào phục vụ |
| `Launches` | Lần mở game này trên máy, 1 là lần đầu; pack tự đếm |
| `SecondsSinceDisplay(format)` | Số giây từ lần format hiện gần nhất, từ mọi chuỗi; với Native Collapsible là từ ad đầu của chuỗi gần nhất; `null` khi chưa hiện lần nào |
| `IsShowingFullScreen` | Đang có ad hay chuỗi full-screen, hoặc vừa xong chưa tới một giây (lần resume nó gây ra không phải của người chơi) |

| Sự kiện | Khi nào |
|---|---|
| `Paid` | Doanh thu từng impression, từ mọi mediation và format, kèm `Placement`. Doanh thu đã tự gửi tới analytics khi project cài `com.riseon.analytics` và ô **Link RiseOn Ads** ở dòng Ad Revenue của bảng Standard Events trên trang Analytics được tick (mặc định) |
| `Displayed` | Một ad full-screen lên màn hình, từ mọi chuỗi, kèm placement truyền vào lần show |
| `CollapsibleDisplayed` | Một ad collapsible trượt vào hay thay chỗ, từ mọi chuỗi |
| `Loaded`, `LoadFailed` | Một mediation (theo id) load xong hay lỗi một ad của format |
| `PlayerLeft`, `PlayerReturned` | Người chơi rời game và quay lại, kèm số giây ở ngoài; ad full-screen của pack chiếm màn hình, hay lúc cửa sổ `AdsDebugger` đang mở, thì không tính. `PlayerReturned` chỉ đến sau `IsInitialized` |

Placement là chuỗi game đặt cho chỗ hiện ad (như `revive`, `level_end`); nó đi tới
sự kiện `Displayed`, tới `AdImpression.Placement` của `Paid`, và tới SDK nhận
placement khi show (MAX).

## Cài đặt của project

Dev mở bằng menu **RiseOn > Ads**, hoặc Edit > Project Settings > RiseOn > Ads. Trang
này lưu vào `Assets/RiseOn/Resources/RiseOnAdsSettings.asset`: toggle và lựa chọn lưu
ngay, ô chữ lưu khi gõ xong; Ctrl+Z hoàn tác như mọi chỗ khác của Unity.
Inspector của asset chỉ có nút mở trang này.

| Mục | Ý nghĩa |
|---|---|
| Editor Sorting Order | Ô số trên thanh: sorting order chung của các canvas ad giả và preview native trong Editor, mặc định **30000**, nhận **30000–32767**. Dev đặt canvas game dưới số này; mở mục để xem từng canvas. Giá trị asset ngoài dải được báo lỗi tại field để dev chủ động sửa |
| Manager | Lớp manager của project: ô script trên thanh (chỉ đọc). Field của lớp hiện bên trong; lớp không có field nào thì thanh không gập mở |
| Mediations | Các SDK quảng cáo. Mỗi class mediation trong project, cả adapter của pack lẫn class game tự viết, tự có một dòng gập mở; trang tự thêm khi class mới compile, không có bước thêm vào danh sách. Mediation không format nào dùng thì không khởi động. Alt+click mở hay gập cả nhánh. Bên trong, trên cùng là thiết lập của mediation (như App Key của LevelPlay) và của SDK, phần của SDK đọc và ghi thẳng vào file settings của chính SDK (xem README của từng mediation); dưới đó là mục con **Networks**, gập sẵn: các network mà SDK của mediation mediate, phiên bản adapter của từng network trong project, và cài, cập nhật, gỡ adapter theo đúng cách của SDK đó (LevelPlay chỉ có nút mở Network Manager của nó; xem mục Network trong README của từng adapter); dưới cùng là mục con **Formats** của mediation, mỗi format một mục con, unit id Android và iOS nằm ngay trên thanh của mục con; format có thêm thiết lập (như **Cache Size** của format native AdMob) thì gập mở được, và format không có thì đứng trước. Adapter của pack (AdMob, MAX, LevelPlay) có dòng dù chưa cài, như network trong mục **Networks**: cột giá trị ghi phiên bản trong project (chưa cài thì **Not installed**), kèm nút cuối dòng. **Install** thêm package của adapter qua Package Manager. Core cài từ thư mục local thì lấy từ thư mục cùng tên adapter cạnh `Core`; thiếu thư mục đó thì dòng không có **Install**, tooltip ghi đường dẫn thiếu. Core cài từ registry thì **Install** hỏi phiên bản, liệt kê các phiên bản registry có, mới nhất trước; danh sách chưa đọc xong (đang đọc, registry lỗi) thì **Install** cài thẳng bản mới nhất. Đã cài từ registry thì bấm vào phiên bản để chọn phiên bản khác, cũ hơn cũng được; có phiên bản mới hơn thì cột ghi `cũ → mới` kèm nút **Update**, và **Update All** trên thanh cập nhật mọi adapter cũ. Danh sách phiên bản đọc từ registry lần đầu mở trang trong mỗi phiên Editor; nút làm mới trên thanh đọc lại. **Uninstall** (khi manifest có tên adapter) hỏi lại một lần, kèm danh sách format đang dùng mediation, bỏ mediation khỏi danh sách và khỏi mọi format, rồi gỡ package. Unit id và thiết lập format của nó trong asset của pack mất theo; file settings của SDK trong `Assets` giữ nguyên, và package SDK chỉ được gỡ theo khi manifest không ghi nó trực tiếp. Cài, cập nhật, gỡ lỗi (ví dụ manifest thiếu scoped registry của SDK, xem README của adapter) thì Console báo `Installing … failed: …` (hay `Updating`, `Uninstalling`). Từ lúc bấm tới khi Package Manager xong, nút vừa bấm quay tại chỗ (di chuột lên nó thì ghi việc đang chạy, như **Uninstalling LevelPlay**), và mọi nút cài, gỡ trên trang mờ đi, vì Package Manager resolve lại mọi package rồi Unity mới compile |
| Formats | Mỗi format một mục con, theo thứ tự Banner, MRec, Interstitial, Rewarded, Rewarded Interstitial, App Open, rồi các format native. Thanh của mục luôn một dòng: tên format, nút tách, ô mediation, rồi ô key Remote Config. Cột tên rộng bằng tên format dài nhất, nên mọi thanh thẳng cột. Ô mediation ghi các mediation phục vụ format theo thứ tự thử, như `AdMob → MAX`; ô hẹp không đủ chỗ cho tên thì mỗi tên thành icon của mediation, mũi tên giữ nguyên (mediation không có icon thì giữ tên, cắt bằng "…"); di chuột lên ô thì tooltip ghi đủ. Không mediation nào thì ô ghi **Off** và format tắt. Bấm ô thì mở drop-down chọn như mọi ô chọn của trang: các mediation đang dùng có dấu tích, theo thứ tự, cuối dòng có tay cầm; dưới đó là các mediation khác của trang phục vụ được format (format native chỉ AdMob; App Open có AdMob, MAX; Rewarded Interstitial chỉ AdMob). Bấm một dòng thì bỏ mediation khỏi format, hoặc thêm vào cuối; kéo một dòng có dấu tích lên xuống để đổi thứ tự, các dòng khác dạt ra nhường chỗ. Drop-down mở tới khi bấm ra ngoài hay Esc; mỗi thay đổi là một bước Ctrl+Z, và file asset chỉ ghi xuống đĩa một lần khi drop-down đóng. Nút tách (trước ô mediation) cho format mà mỗi nền tảng dùng mediation khác: bấm thì ô thành hai ô trên cùng dòng, ô sau icon Android và ô sau icon Apple, iOS bắt đầu bằng danh sách đang có; khi đã tách, nút là icon xích: bấm thì gộp lại, giữ danh sách Android. Phần sau nút chia ba phần bằng nhau cho ô Android, ô iOS và ô key, không kể icon và khoảng cách; chưa tách thì ô mediation lấy chỗ của hai ô ấy cùng icon và khoảng cách giữa chúng, nên ô key đứng cùng một cột ở mọi thanh và cả ba co giãn theo cửa sổ. Ô key ở cuối thanh chọn một key kiểu chuỗi của `com.riseon.firebase.remoteconfig` cho danh sách mediation (khai key ở trang **RiseOn > Firebase > Remote Config**), **No Remote Key** là không dùng key; project không có pack đó thì ô mờ, ghi **No Remote Config**. Một key dùng cho cả hai nền tảng; muốn mỗi nền tảng một giá trị thì đặt condition theo nền tảng trên console. Giá trị là id mediation cách nhau bằng dấu phẩy, tốt nhất trước, ví dụ `max,admob`; `off` tắt format; giá trị rỗng thì dùng danh sách trên thanh. Id không có trong Mediations bị bỏ, kèm cảnh báo trong Console; id nào cũng bị bỏ thì format tắt, như `off`. Có ít nhất một format chọn key thì mediation khởi động sau khi Remote Config xong lần mở game, theo giá trị nó có lúc đó. Format có cách hiện để chỉnh thì mục gập mở được, gập sẵn với format native; bên trong là cách hiện đó, mediation nào phục vụ format cũng làm theo, chung cho cả hai nền tảng: Banner có **Position** (bốn góc, giữa trên, giữa dưới, chính giữa vùng an toàn) và **Adaptive** (bật thì rộng hết màn hình, cao theo banner adaptive của mạng; tắt thì 320×50); MRec có **Position**; Native Interstitial, Native App Open, Native End Card có **Close** (số giây chờ, cạnh đặt nút đóng, chỗ đồng hồ, bấm đóng thì mở quảng cáo); Native Collapsible có **Height Ratio** (phần chiều cao màn hình panel chiếm, từ đáy) và **Close**. **Close** là cách đóng khi lời gọi hiện ad không truyền `close` của riêng nó (xem `AdsSdk`). Format không có gì để chỉnh thì mục chỉ có thanh. Màu ad native theo theme sáng hay tối của máy. |

Trang báo đỏ và build dừng khi:

| Trường hợp | Dev làm gì |
|---|---|
| Asset nằm ngoài thư mục Resources | Bấm **Move it** |
| Có hơn một lớp cài `IAdsManager` | Giữ một lớp |
| Lớp manager không có constructor rỗng | Thêm constructor rỗng |
| Lớp manager nằm trong assembly chỉ cho Editor: Play mode chạy được, bản build không có | Chuyển lớp sang assembly runtime |
| Settings chưa giữ lớp manager, thường khi lớp ra đời lúc script đang lỗi compile | Bấm **Take it** |
| Lớp mà settings giữ (mediation, hoặc manager cũ) đã đổi tên hay bị xóa | Bấm **Clear it** |
| Hai mediation cùng id, thường do merge file settings | Bấm **Remove extras** |
| Key Remote Config của một format không còn là key kiểu chuỗi của Remote Config (bị xóa hay đổi kiểu); ô của nó ghi **Missing** | Chọn key khác hoặc **No Remote Key** |
| Key Remote Config của một field `AdRemoteSetting` trong lớp manager (First After, Min Interval của `AdPacing`, Weight của plan...) không còn là key cùng kiểu trong Remote Config (bị xóa hay đổi kiểu); ô của nó ghi **Missing** | Chọn key khác hoặc **No Remote Key** |

Không có lớp riêng cài `IAdsManager` thì đầu trang có hộp thông tin: pack chạy
`DefaultAdsManager`. Thanh Manager có nút **Create Own** bên phải ô script (xem
"`DefaultAdsManager`"). Hộp này không phải lỗi, build không dừng và không in cảnh báo vì nó.

### Unit test của mạng

Mạng nào công bố unit test (hiện có AdMob) thì mỗi ô unit id của nó có nút **Test**
liền bên phải, riêng cho Android và cho iOS. Nút bật thì nền tảng đó lấy quảng cáo
test từ unit test của mạng cho đúng format; id đã điền vẫn nằm nguyên trong ô và dùng
lại khi tắt nút. MAX và LevelPlay không công bố unit test: dùng unit thật và đăng ký
máy làm test device (xem [Debugger](Runtime/Debugger/README.md)).

Còn ô nào bật Test thì trang báo vàng và lúc build Console in cảnh báo, kèm tên từng
ô và nền tảng. Bản build đó không có doanh thu từ các ô này, nên tắt nút trước khi
build bản store. Mediation tự viết khai unit test bằng `[AdUnitTest(android, ios)]`
trên field `AdUnitId`.

## Lớp manager

Luật quảng cáo của game (khi nào hiện, giãn cách, remove-ads, end card...) nằm trong
lớp manager của game, gọi `AdsSdk` bên dưới. Lớp là `partial`, tự khai `: IAdsManager`
(không qua interface khác), không abstract, không generic, không lồng trong lớp khác; mỗi
project có tối đa một lớp như vậy. Không có lớp nào thì pack chạy `DefaultAdsManager`.

Source generator của pack sinh thêm vào lớp lúc compile, không ra file:

- `sealed`, để không lớp nào kế thừa nó thành manager thứ hai.
- `Ins`: instance pack đang chạy. Đọc trước scene đầu, hoặc khi pack không chạy được
  manager nào (Console có lý do), thì ném `InvalidOperationException`.
- `[Serializable]`, nếu lớp chưa tự gắn.
- Lệnh đăng ký với pack, để IL2CPP không cắt lớp.

Compile báo lỗi khi:

| Mã | Trường hợp |
|---|---|
| `RISEONADS001` | Lớp không `partial`, generic hoặc lồng trong lớp khác |
| `RISEONADS003` | Có hơn một lớp cài `IAdsManager` |
| `RISEONADS004` | Một interface kế thừa `IAdsManager` |
| `RISEONADS005` | Lớp abstract cài `IAdsManager`: pack tự tạo manager nên không tạo được lớp abstract |
| `RISEONADS006` | Game đã có lớp riêng mà code vẫn gọi `DefaultAdsManager`, thứ lúc đó không chạy. Chỉ báo trong assembly thấy được lớp của game; xem [DefaultAdsManager](#defaultadsmanager) |

`IAdsManager` có một member, `protected internal`, nên lớp cài nó tường minh
(`void IAdsManager.Started()`) và chỉ pack gọi được:

| Member | Khi nào |
|---|---|
| `Started()` | Một lần, khi scene đầu đã load: chỗ manager đăng ký sự kiện của `AdsSdk` và hiện những gì game hiện từ đầu, như banner |

Trong Editor không SDK nào dừng Unity dưới ad full-screen, nên pack gọi
`IEditorPauseHandler.Pause()` của `com.riseon.utils` khi chuỗi bắt đầu hiện ad đầu và
`Resume()` khi ad cuối đóng: mặc định `Time.timeScale` về 0 và dừng âm thanh. Game
muốn dừng theo cách khác thì viết lớp cài `IEditorPauseHandler`, xem
[EditorPauseHandler](https://github.com/riseongamestudio/Utils/blob/com.riseon.utils/2.0.0/Core/Runtime/EditorPauseHandler/README.md).

Field của lớp hiện trong mục Manager của trang và lưu trong asset của pack. Field kiểu
`AdRemoteSetting<float>` hay `AdRemoteSetting<bool>`, kể cả bên trong `AdPacing` và
`AdCollapsiblePlan`, có ô chọn key Remote Config ở cuối dòng. Project không có
`com.riseon.firebase.remoteconfig` thì ô đó mờ, ghi **No Remote Config**, và lúc chạy
`Value` là giá trị trên trang. Có pack đó thì **No Remote Key** là dùng giá trị trên trang;
chọn một key cùng kiểu (float cho số, bool cho bật/tắt) thì lúc chạy
`Value` là giá trị của key, ô giá trị trên trang mờ đi; trước khi Remote Config xong
là giá trị mặc định khai trên trang Remote Config.

| Công cụ | Làm gì |
|---|---|
| `AdPacing` | Field giãn cách một format, trang vẽ mỗi `AdPacing` một mục gập mở mang nhãn của nó (tên field, hay tên key khi là giá trị của một `EnumMap`): **First After (s)** (số giây từ lúc mở game tới lần hiện đầu), **Min Interval (s)** (số giây từ lần hiện gần nhất), **After Rewarded (s)** (số giây từ lần một ad Rewarded hiện), mỗi ô có key Remote Config. `Allows(format)` đúng khi đã qua cả ba; nó đếm từ `AdsSdk.SecondsSinceDisplay`, không giữ trạng thái riêng. Hai format cùng lấp một lúc (interstitial và native interstitial ở cùng chỗ nghỉ) dùng chung một `AdPacing` qua `Allows(format, sharing)`, đếm từ lần một trong hai hiện gần nhất |
| `AdCollapsiblePlan` | Một cách chạy collapsible: tên, **Weight** (có key Remote Config) và **Close** của từng ad trong chuỗi. Gắn `[SectionList]` lên mảng plan thì trang vẽ mỗi plan một dòng gập mở, ô tên và Weight trên thanh. `AdCollapsiblePlan.Pick(plans)` bốc một plan có bước, cơ hội của plan bằng weight chia tổng weight; không plan nào có bước và weight lớn hơn 0 thì trả `null` |
| `AdsSdk.SetSuppressed(format, on)` | Chặn format, như mọi format gói remove-ads lấy đi (xem `AdsSdk`) |
| `AdsSdk.Launches`, `AdsSdk.SecondsSinceDisplay(format)` | Lần mở game thứ mấy, số giây từ lần format hiện gần nhất |

## `DefaultAdsManager`

Dev chưa viết manager riêng dùng `DefaultAdsManager.Ins` và chỉnh các luật trong mục
Manager. Dev cần thay luật bấm **Create Own** bên phải ô script trên thanh Manager,
chọn nơi lưu script runtime. Pack tạo bản chép `DefaultAdsManager` với tên lớp theo
tên file và root namespace của project nếu có. Khi lớp mới compile, pack chuyển
các giá trị đang đặt trong mục Manager sang field cùng tên rồi chạy lớp đó.

Dev tự cập nhật mọi caller của `DefaultAdsManager` sang lớp mới, trong `Assets`,
package nhúng và các assembly khác. Console ghi đường dẫn manager vừa tạo và nhắc
cập nhật caller; Create Own chỉ ghi file manager được chọn. Caller còn dùng
`DefaultAdsManager` nhận `RISEONADS006` nếu assembly thấy được lớp manager mới.
Caller không thấy lớp mới có thể compile nhưng `DefaultAdsManager.Ins` ném
`InvalidOperationException` lúc chạy; dev phải sửa cả caller đó và reference assembly.

Dev chọn tên lớp và root namespace hợp lệ. Pack báo lý do và không tạo file khi
tên không hợp lệ, nơi lưu thuộc assembly bị loại khỏi build (như thư mục `Editor`),
hoặc assembly nơi lưu nhìn thấy kiểu trùng tên lớp cần tạo. Dev sửa lỗi reference
do compiler báo khi:

- Assembly của manager thiếu reference mà mã chép dùng: `RiseOn.Ads`,
  `RiseOn.Utils`, `RiseOn.Serializables`, `UniTask`, và Odin
  (`Sirenix.OdinInspector.Attributes.dll`, ghi tay khi bật Override References).
- Assembly của caller không tham chiếu được assembly chứa manager. Dev có caller
  trong asmdef nên lưu manager vào asmdef mà caller tham chiếu được; asmdef không
  tham chiếu được `Assembly-CSharp` của script nằm ngoài asmdef.

Luật vào `DefaultAdsManager` theo một tiêu chí: phần lớn game của studio cùng có, hoặc
nhà phát triển SDK khuyến nghị. Chỗ các game chỉ khác nhau con số thì là field trên trang,
không phải nhánh code. Luật chỉ một game có (bộ đếm ad của level, sự kiện analytics riêng,
no-ads tạm thời...) nằm trong code của game, nghe sự kiện của `AdsSdk` và
`DefaultAdsManager`.

Field trên trang và giá trị mặc định, theo thứ tự trên trang: luật áp cho nhiều format
trước, áp cho càng nhiều format càng lên trên (Remove Ads, Pacing); rồi mục riêng của từng
format, mang tên format đó, theo thứ tự của `AdFormat` (Banner; Interstitial cho
Interstitial và Native Interstitial; App Open cho App Open và Native App Open, ad khi quay
lại game; Collapsible Plans; End Card):

| Field | Mặc định | Nguồn |
|---|---|---|
| Remove Ads | Mỗi định dạng một ô tick; tick mọi định dạng trừ Rewarded, Rewarded Interstitial | Gói remove-ads thường chỉ bỏ quảng cáo người chơi không tự chọn xem; format có thưởng bị chặn thì người chơi nhận thưởng không cần ad |
| Pacing | Một mục cho mỗi lúc hiện ad: Interstitial và Native Interstitial chung một mục, Rewarded Interstitial, App Open và Native App Open chung một mục, Native Collapsible, Native End Card. Hai format chung một mục thì đếm từ lần một trong hai hiện gần nhất | Hai format cùng lấp một lúc (interstitial của mạng hay native ở cùng chỗ nghỉ giữa màn, app open của mạng hay native khi quay lại), game hiện cái này hoặc cái kia, nên hai đồng hồ riêng sẽ cho cả hai hiện; preset studio giãn cách hai interstitial chung một đồng hồ. Rewarded do người chơi tự chọn xem nên không giãn cách |
| Pacing: Interstitial, Native Interstitial | First After 45, Min Interval 25 | Preset Remote Config phổ biến của studio |
| Pacing: Native Collapsible | 0, 15 | Như trên |
| Pacing: Rewarded Interstitial; App Open, Native App Open; Native End Card | 0, 0 | Không game nào của studio giãn cách các format này; 0 là không giãn cách |
| Pacing: After Rewarded | 0 | Preset studio không chờ thêm sau rewarded; dev đặt khoảng chờ phù hợp nhịp game |
| Banner: Auto Show | Bật | Banner của các game studio hiện từ đầu game; game cần ẩn banner ở vài màn thì tắt ô này và tự gọi `ShowBanner`, `HideBanner` |
| Interstitial: From Level | 1 | Preset studio hiện interstitial từ level đầu; dev tăng ngưỡng nếu cần bảo vệ phần hướng dẫn. Chỉ áp cho lời gọi có truyền `level` |
| App Open: Format | Native App Open, else App Open | Preset studio ưu tiên native app open ad trên Remote Config |
| App Open: From Launch | 1 | Preset studio hiện app open ad từ lần mở đầu; dev tăng ngưỡng nếu cần |
| App Open: On Launch | Bật | Phần lớn game của studio hiện app open ad trên scene chờ lúc mở game; Google [hướng dẫn](https://developers.google.com/admob/android/app-open#cold_starts_and_loading_screens) như vậy cho cold start |
| App Open: After Away (s) | 0 | Mọi game của studio hiện app open ad mỗi lần người chơi quay lại |
| Collapsible Plans | **Plain** (weight 0.6: một ad, nút đóng sau 3 giây ở cạnh ngẫu nhiên), **Chained** (weight 0.3: hai ad, đóng bên phải rồi bên trái), **Redirect** (weight 0.1: một ad, bấm đóng thì mở quảng cáo) | Ba plan và tỉ lệ trong preset Remote Config của studio |
| End Card: After Interstitial, After Rewarded | Bật | Phần lớn game của studio hiện end card sau interstitial và rewarded |
| End Card: After Native Interstitial | Tắt | Như trên |

Muốn tắt hẳn một format qua Remote Config (như các game đang bật tắt native app open hay
collapsible bằng key bool) thì đặt key Remote Config cho danh sách mediation của format đó
trong mục Formats và cho giá trị `off`.

**App Open › Format** chọn **Native App Open, else App Open** (native app
open ad khi nó sẵn sàng, không thì app open ad), **App Open**, **Native App Open**
hoặc **None** (không hiện). **On Launch** bật thì ad cũng hiện lúc mở game, đè lên
scene đầu, khi ad load xong trước lúc game rời scene đó; ad load muộn hơn thì chờ lần
quay lại sau. Game chỉ có một scene thì tắt, vì không có gì kết thúc lượt chờ. Lần
hiện lúc mở có placement `launch`, lúc quay lại có `return`.

End card nối sau ad khác theo giãn cách của chính nó: chưa tới thì bước end card bị
bỏ, ad trước vẫn hiện. Ad trước không hiện (bị chặn, chưa qua giãn cách) thì end
card cũng không hiện.

| Lời gọi | Làm gì |
|---|---|
| `ShowInterstitialAsync(placement, level)`, `ShowNativeInterstitialAsync` | Hiện khi format không bị chặn, giãn cách cho phép, và `level` (nếu truyền) đã tới From Level; thêm end card theo mục End Card; trả `true` khi đã hiện |
| `CanShowInterstitial(level)`, `CanShowNativeInterstitial(level)` | Giãn cách và From Level cho phép, và có ad sẵn |
| `ShowRewardedAsync(placement)`, `ShowRewardedInterstitialAsync` | Như trên, trả `true` khi người chơi nhận thưởng; format bị chặn thì thưởng luôn, không hiện ad |
| `CanShowRewarded`, `CanShowRewardedInterstitial` | Có ad sẵn (Rewarded Interstitial thì giãn cách cũng phải cho phép), hoặc format bị chặn, khi đó thưởng không cần ad. Dùng để bật nút xem quảng cáo |
| `ShowAsync(format, placement, level)`, `Allows(format, level)` | Đường chung của các hàm trên, cho format chỉ biết lúc chạy; `Allows` là giãn cách của format, và From Level với interstitial |
| `Opportunity` | Sự kiện `(format, placement)` khi luật cho một lần hiện đi qua (không bị chặn, giãn cách và From Level cho phép), kể cả khi chưa có ad sẵn: lúc analytics tính là một cơ hội hiện ad, như sự kiện "interstitial triggered" của các game |
| `SetAdsRemoved(removed)`, `AdsRemoved` | Chặn hay thả các format của mục Remove Ads. Gọi theo quyền sở hữu gói remove-ads (`IapSdk.Owns` lúc bắt đầu, rồi `IapSdk.OwnershipChanged` của `com.riseon.iap`), và khi no-ads tạm thời của game hết hạn. `Owns` là `false` tới khi cửa hàng trả lời, nên trong lúc đó banner tự hiện và ad lúc mở game vẫn hiện với người đã mua. Game muốn tránh thì tắt **Banner: Auto Show** và **App Open: On Launch** trong mục Manager, chờ `IapSdk.WaitUntilReadyAsync()` rồi đọc quyền sở hữu remove-ads qua `IapSdk.Owns`, rồi tự gọi `ShowBanner`; ad lúc mở game thì chờ thêm `AdsSdk.WaitUntilInitializedAsync()` và tới khi `ReturnFormat` khác `null` (ad đã nạp), rồi mới gọi `ShowReturnAdAsync("launch")`, vì lúc chưa có ad sẵn nó trả `false` mà không hiện gì |
| `AdsOff` | Switch của tester: bật thì không format nào hiện, format có thưởng thì thưởng luôn; tắt thì Remove Ads giữ như đã đặt. Hai cái cùng quyết định việc chặn ở một chỗ, nên không cái nào gỡ chặn của cái kia |
| `ReturnAdBlocked` | Đặt `true` khi game tự đưa người chơi ra ngoài (bảng mua hàng, share, trang store), vì lần quay lại đó không phải lượt mở mới |
| `ReturnFormat`, `ShowReturnAdAsync(placement)` | Format ad khi quay lại sẽ hiện lúc này, và hiện nó, cho game tự hiện ad đó, ví dụ trên màn loading của mình. `ReturnFormat` là `null` khi Format là **None**, chưa tới From Launch, format bị chặn (Remove Ads, `AdsOff`), giãn cách App Open chưa cho phép, hoặc chưa có ad sẵn |
| `ShowCollapsibleAsync(onDisplayed)` | Không hiện khi collapsible bị chặn hay giãn cách của Native Collapsible chưa cho phép; không thì bốc một plan theo weight và hiện các bước của nó nối nhau. Không plan nào bốc được (danh sách rỗng, hay không plan nào vừa có bước vừa có weight trên 0) thì hiện một collapsible đóng theo **Close** của Native Collapsible trong mục Formats. Trả số ad đã hiện |
| `CanShowCollapsible` | Giãn cách cho phép và có ad sẵn |
| `ShowBanner()`, `HideBanner()` | Như của `AdsSdk` |

Nếu khởi tạo IAP lỗi hoặc chưa hoàn tất, dev điều tra nguyên nhân theo contract IAP và giữ bước chờ readiness; chỉ bật quảng cáo sau khi đã có kết quả quyền sở hữu.

## Trong Editor

Play mode không gọi SDK cho banner, MRec và ad full-screen. Danh sách ưu tiên nào
tách nền tảng thì Editor dùng danh sách của build target đang chọn (iOS, hay Android
cho mọi target khác); unit id thì dùng của Android, ô Android trống thì của iOS.
Mediation có tên trong các danh sách ưu tiên coi như khởi động không cần SDK và có ad
sẵn cho các định dạng đó; mediation có cả native thì ad giả có sau khi SDK của nó
khởi động xong cho native, và không có nếu lần khởi động đó lỗi. Pack vẽ ad giả ghi
tên mediation đang phục vụ, cùng bố cục với ad native của pack AdMob.Native:

- Interstitial: phủ cả màn hình trên màu mặt của theme, như ad full-screen của các
  mạng (ảnh rộng hết màn hình, logo, tên, nhà quảng cáo, mô tả, nút Install hình viên
  thuốc ở đáy, badge Ad và AdChoices trên góc ảnh), nút đóng tròn ở góc
  phải trên.
- Rewarded và rewarded interstitial: trang app (icon, tên, điểm, thể loại, video,
  nút Install ở đáy) với nhãn "Reward in N seconds" ở góc phải trên. Video có nút dừng
  rồi nút loa (dấu trắng) trong ô chữ nhật 72×40 point phủ đen 30%, sát góc trái dưới,
  như player của ad video. Hai nút bấm được: nút dừng dừng bộ đếm thưởng và đổi thành
  dấu chạy, bấm lại thì đếm tiếp; nút loa đổi giữa dấu loa và dấu tắt tiếng (ad giả
  không có tiếng). Badge Ad và AdChoices sát hai góc trên. Màn dọc thì dải
  video cao hết phần trang còn trống, chỗ video không phủ là bản mờ của video, đồng
  tâm với video, không tối đi; màn ngang thì bản mờ chạy từ mép trái màn hình tới mép
  phải video, cao hết màn hình. Hết 5 giây nhãn thành "Reward granted", end card hiện
  lên và ad đóng được; đóng là nhận thưởng. End card đứng trên trang làm mờ nhẹ (vẫn
  nhận ra hình trang) và phủ đen 60% (trang còn khoảng 40% độ sáng), như end card của
  Google; badge Ad ở góc trái trên của thẻ end card, lùi vừa đủ khỏi góc bo.
- App open: thanh trên cùng có icon và tên game, spinner trong 2 giây đầu rồi
  "Continue to app"; bấm thanh để đóng. Dưới thanh là một thẻ bo góc (cùng nội dung
  như interstitial) giữa màn hình, game tối đi phía sau.
- Banner 320×50 point (Adaptive thì rộng hết vùng an toàn, cao theo bảng chiều cao
  anchored adaptive banner của Google Mobile Ads SDK cho chiều rộng đó, trong khoảng 50
  đến 90 point và không quá 15% chiều cao màn hình) và MRec 300×250 point, mỗi
  cái ở chỗ chọn trong mục Formats; hai cái cùng chỗ thì đè lên nhau, như trên máy.
  MRec có badge Ad và AdChoices trên hai góc trên của ảnh, dòng nhà quảng cáo thẳng
  hàng với headline; banner không có ảnh nên badge Ad đứng trước dòng nhà quảng cáo.

Bản mờ của creative trong ad giả làm như trên máy: creative giả (gradient, đĩa sáng,
chữ) vẽ nhỏ còn 48px cạnh dài rồi box-blur 3 lượt bán kính 2px, nên thấy được màu và
hình nhòe của creative, cùng độ sáng với creative.

Badge Ad và AdChoices của mọi ad giả theo build target đang chọn: Android thì vuông
góc, iOS thì bo góc, như ad thật trên từng nền tảng.

Theme của Editor (sáng/tối) chọn màu cho mọi ad giả. Kích thước tính như trên điện
thoại rộng 360 point. Game view nằm ngang thì interstitial và thẻ app open để ảnh bên
trái, chữ bên phải, và rewarded để video bên trái, trang app bên phải. Chữ và nút của
interstitial không rộng quá 560 point, thẻ app open không rộng quá 440 point (ngang
760 point), nên trên tablet chúng đứng giữa thay vì kéo hết bề ngang. Nút Install mở
trang của mediation phục vụ ad (AdMob, MAX, LevelPlay), như ad thật mở trang của nhà
quảng cáo; ad vẫn ở trên màn hình. Native vẫn dùng bản xem trước của mediation, nên
mediation phục vụ native vẫn khởi động SDK cho các định dạng native.

Dev đặt canvas game dưới **Editor Sorting Order**. Các canvas Screen Space Overlay
của ad giả dùng trực tiếp số này, mặc định **30000**, trong dải OS **30000–32767**:

| Canvas | Sorting order |
|---|---|
| Banner, MRec, view không đánh dấu | Editor Sorting Order |
| Native in-feed, native MRec | Editor Sorting Order |
| Màn che half-screen | Editor Sorting Order |
| Collapsible | Editor Sorting Order |
| Màn che full-screen | Editor Sorting Order |
| Ad full-screen | Editor Sorting Order |

Dev dùng `AdsEditorLayers` để lấy số cho từng canvas; các lớp cùng số,
`AdsEditorLayers.Step` bằng **0**, nên không đặt canvas game xen giữa các lớp ad.
Adapter AdMob gán số tương ứng cho preview native; Native dùng riêng cũng mặc định
**30000**. Debugger dùng **25000**, bên dưới các canvas ad. Với mặc định, ad preview
nằm dưới hộp Consent **31000** và fake store IAP **32000**; dev tự cân nhắc thứ tự
khi chọn số khác. Asset cũ có số ngoài dải giữ nguyên dữ liệu và báo lỗi; dev sửa
**Editor Sorting Order** trên trang Ads, không có bước tự di chuyển canvas game.

Dev dùng ad giả để kiểm luồng game; native AdMob có preview riêng của
`com.riseon.ads.admob.native`. Người chơi trên bản build Android/iOS nhận giao diện
SDK hoặc native, nên ảnh giả không chứng nhận creative mạng sẽ gửi. Trong preview,
creative và thông tin nằm trong safe area, nền/blur phủ phần ngoài; chữ, nút đóng,
đồng hồ và AdChoices giữ chỗ theo form đang hiện. Banner adaptive dùng chiều rộng
safe area, cao 50–90pt và không quá 15% chiều cao; MRec chỉ có một badge Ad.

## Nền tảng khác

Dev build game dùng Ads Core chọn **Android hoặc iOS**. Dependency bắt buộc
`com.riseon.consent` chặn build cho WebGL và desktop ở bước kiểm trước build.
Dev kiểm luồng và giao diện quảng cáo trong Play mode của Unity Editor dùng
[preview](#trong-editor); preview không mở hỗ trợ build desktop hoặc WebGL.

## Hướng dẫn nhanh

Game không có lớp manager riêng chạy `DefaultAdsManager`, luật chỉnh trong mục Manager
của trang:

```csharp
using RiseOn.Ads;
using RiseOn.Iap;

// Lúc mở game, và mỗi khi quyền sở hữu gói remove-ads đổi
DefaultAdsManager.Ins.SetAdsRemoved(IapSdk.Owns(IapProductId.NoAds));
IapSdk.OwnershipChanged += (product, owned) => {
    if (product is IapProductId.NoAds) DefaultAdsManager.Ins.SetAdsRemoved(owned);
};

// Hết level: interstitial theo giãn cách và From Level, end card theo mục End Card
await DefaultAdsManager.Ins.ShowInterstitialAsync("level_end", level);

// Nút xem quảng cáo hồi sinh
reviveButton.interactable = DefaultAdsManager.Ins.CanShowRewarded;
var rewarded = await DefaultAdsManager.Ins.ShowRewardedAsync("revive");
```

Game có lớp manager riêng, tự viết luật của mình, ví dụ interstitial chỉ từ level 3,
giãn cách chỉnh trên trang:

```csharp
using Cysharp.Threading.Tasks;
using RiseOn.Ads;
using Sirenix.OdinInspector;
using UnityEngine;

public partial class AdsManager : IAdsManager {
    [SerializeField, LabelText("Interstitial Pacing")]
    private AdPacing interstitialPacing = new(45, 25);

    public async UniTask<bool> ShowInterstitialAsync(string placement) {
        if (Save.Level < 3 || !interstitialPacing.Allows(AdFullScreenFormat.Interstitial)) return false;

        return await AdsSdk.ShowInterstitialAsync(placement);
    }

    void IAdsManager.Started() { }
}

// Gói remove-ads chặn interstitial và banner, theo quyền sở hữu mà com.riseon.iap báo
// (using RiseOn.Iap;)
void ApplyAdsRemoved(bool removed) {
    AdsSdk.SetSuppressed(AdFormat.Interstitial, removed);
    AdsSdk.SetSuppressed(AdFormat.Banner, removed);
}

ApplyAdsRemoved(IapSdk.Owns(IapProductId.NoAds));
IapSdk.OwnershipChanged += (product, owned) => {
    if (product is IapProductId.NoAds) ApplyAdsRemoved(owned);
};

// Ở chỗ khác của game
var shown    = await AdsManager.Ins.ShowInterstitialAsync("level_end");
var rewarded = await AdsSdk.ShowRewardedAsync("revive");
```

## Chừa chỗ cho banner

Dev làm UI gắn `RiseOn.Ads.BannerInset` lên container nội dung stretch kín cha;
để nền ngoài container đó. Component đặt anchors theo `AdsSdk.BannerInsetChanged`,
không load/show/hide Ads, không animation và không có chiều cao cấu hình riêng.
Dùng screen-space Canvas; cha không xoay/skew. Không lồng nhiều BannerInset trên
cùng nhánh để né cùng banner. Top, bottom và các góc được hỗ trợ; Center báo lỗi
vì không có cạnh để inset.

Dev dùng SafeArea đặt SafeArea ở cha và BannerInset ở con: SafeArea xử lý safe
margin, BannerInset chỉ xử lý chiều cao Ads cung cấp. Component không tự cộng
notch. Khi disable, component unsubscribe, nhả driven properties và trả về
stretch với offset 0. Khi enable, snapshot hiện tại được áp ngay. CanvasScaler
và thay đổi rect cha được quy đổi qua pixel màn hình, không trừ dồn.

Dev cần tự bố trí có thể subscribe `AdsSdk.BannerInsetChanged` trên Unity thread:
nhận ngay `AdBannerInset` hiện tại (`Position`, `HeightPx`), rồi nhận khi giá trị
đổi. `HeightPx` là pixel Unity Player, không chứa safe margin. Giá trị ban đầu,
chưa có nguồn/size, lỗi size, format không có mediation hoặc bị suppression là 0.
Host chọn mediation banner đã khởi tạo theo danh sách ưu tiên; chưa biết size của
nguồn đó thì xuất 0, không mượn size của nguồn thấp hơn. Hide, load lỗi và no-fill
không đổi inset. Viewport, safe area, Adaptive hay Position đổi thì Ads tính lại
slot; component luôn áp snapshot, kể cả 0.

Tester dùng Editor thấy placeholder và inset dùng chung chiều cao mô phỏng;
số này không phải số đo thiết bị. Dev viết adapter xem hợp đồng
[ReportBannerHeight và RefreshBanner](Runtime/Mediations/README.md).

## Consent của SDK

App id AdMob, câu xin tracking (ATT) và việc tắt consent flow riêng của từng SDK
do pack `com.riseon.consent` quản: trang **RiseOn > Consent** liệt kê chỗ sai kèm
nút sửa, và build dừng khi còn sai. Xem README của pack đó, mục "Khi build".

## Lịch sử thay đổi

Xem [CHANGELOG.md](CHANGELOG.md).

## Giấy phép

MIT, xem [LICENSE.md](LICENSE.md).