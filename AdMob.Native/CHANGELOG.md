# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.ads.admob.native` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

## [5.1.3] - 2026-12-08

### Sửa lỗi

- Developer cài vào project sạch nhận Ads Core 8.0.1 với đủ Unity module; khai báo các phụ thuộc Runtime/Editor dùng trực tiếp.


## [5.1.2] - 2026-12-08


### Thay đổi

- Nâng dependency Ads Core lên 8.0.0 và các dependency RiseOn đúng version đã compile cùng; dev cấu hình lịch Ads ở profile Bootstrapper 4.0.0. Adapter không thêm BootStep hay đổi API công khai.

## [5.1.1] - 2026-12-06

### Thay đổi

- Developer đọc dependency Ads Core 7.0.0 trong phần giới thiệu; dùng API renderer riêng hoặc điều phối qua adapter AdMob.
- Developer dùng renderer native cùng Ads 7.0.0; dependency tối thiểu khớp bản đã kiểm cùng đợt.

## [5.1.0] - 2026-12-06

### Changed

- Maintainers check fallback in order: media at recipe text sizes → media at the final tier → icon stand-in only for `MediaAspect <= 0` with an icon → Plain at recipe sizes and the final tier. Stand-ins use Side/Stack at recipe sizes, a 120 dp/pt floor on both axes and no Background layout. Images that cannot fit yield to Plain; listing icons stay in place. Video requires a fitting media layout.
- Maintainers check Plain and Background Collapsible/InFeed panels with Ad/AdChoices at the panel's safe top corners, X/timer below its own mark, and equal corner exclusions reserving both control positions when a control is present. At each content-shedding limit, test full-width content centered on the whole panel against both corner exclusions. If it clears them, center that same content below the corner band. Otherwise try a full-height centered band between the corners, then full width centered below them, before raising the shedding limit. Background listings occupy at most half the safe height; the sharp image clears both control positions.
- Maintainers check compact Plain rows below 120 dp/pt between the corner groups. Marks center vertically on the row when there is no control or the control sits beside its mark. At safe heights below 32 dp/pt, check side-by-side control placement and row-height CTA/icon sizing; otherwise check the control below its mark. Check scaled marks, glyphs and countdown digits.
- When both Side and Stack fit, maintainers check Stack for portrait frames and Side for landscape or square frames, unless the other yields more than 1.2 times the creative area. With creative and copy fixed, check each frame size; increasing both dimensions can change the arrangement more than once. Check Stack preserving the 120 dp/pt creative floor before retaining extra copy, and Column listing icons fitting their region width.
- Maintainers check Side blur across the entire media column, including device insets, with the sharp creative centered in its safe portion. Check Side/Stack marks at the sharp creative's top corners and fitted creatives clear of frame curves. For full-screen Plain layouts at least 120 dp/pt high in the safe area, check marks above the listing and control at a safe-area corner; app open uses the return pill.
- Developers check app open with a black 50% backdrop and a one-line “Continue to app” exit pill: spinner while waiting, chevron when ready, without a separate X. Use `RedirectOnClose` for the pill's close behavior. Check 6 pt continuous app-icon corners on iOS.
- Developers position game UI using `PanelHeight`. Hosts clamp finite `HeightRatio` to `[0,1]` and use `0.5` for nonfinite values; whole-view height is capped to the screen and respects the 15 dp/pt safe-height and 32 dp/pt whole-view floors. Check platform rounding and floor warnings when testing small ratios; increase the ratio or select Image in AdMob for media that cannot fit.
- Maintainers check retained identity icons, smaller Row icons before content shedding, and 11 sp/pt listing text at the final tier. CTA labels remain text; constrained final-tier rows use `HeadlineScroll`/`ActionScroll` as needed. Check scrolling over time on each renderer.
- Maintainers populate control placement through `NativeLayoutInput.Control` and `ControlLeft`. Check drawing-font measurements, whole text lines, final-line ellipses and countdown values through relayouts. Use the 642 shared golden cases and Java 8 compilation check for solver comparison, and production captures for visual assessment.
- Developers check video clicks on device for the SDK store/link action. In Editor, use CTA for the AdMob preview URL and AdChoices for its explanation page; tapping creative/icon surfaces does not open a URL.
- Maintainers check Android overlay inputs against the full host window, including display cutouts, and verify SDK AdChoices and return-pill bounds in landscape. In Editor, check text, rounded edges and control strokes at the Game view's pixel density.

## [5.0.0] - 2026-12-05

### Thay đổi

- Dev dùng Native AdMob cài Ads Core từ 6.0.0 theo renderer preview dùng chung hiện hành.

- Dev build desktop/WebGL giữ package mà không cấu hình ID mobile; Native AdMob ghi một lỗi khi khởi tạo, không tạo native client và không lặp lỗi ở từng API. Lệnh hiện overlay báo lỗi không hỗ trợ qua callback, readiness giữ false.
- Dev build Android vẫn phải chọn Standard trong Google Mobile Ads Settings; Next-Gen vẫn dừng build với lỗi cấu hình.
- Người bảo trì tìm helper tạo input preview ngay cuối `Show` với context tường minh; helper xóa action không còn caller được bỏ sau khi owner thay layout chung.


### Changed

- Android, iOS and Editor native forms use the shared reference layout for interstitials, end cards, app open, collapsible panels and in-feed cells. Media uses a blurred backdrop and a complete fitted creative; icon stand-ins keep the identity icon, and compact controls use the returned tab.
- Production text measurement shares the renderer's fonts and whole-line settings. Java and Objective-C ports have 612 golden cases each; retired per-form layout searches and fallbacks are removed.
- Editor previews now require `com.riseon.ads` 6.0.0 for the shared solver and renderer. In-feed corner radius follows the 12 dp/pt recipe; `roundCornerPx` no longer changes AdMob Native cells. Existing slot sizes and positions remain in pixels.
- Người bảo trì phát hành Native AdMob major 5.0.0 khi gộp layout hiện hành: `RectAd.SetSize(..., roundCornerPx)` giữ tham số nhưng không còn đổi bán kính; dev dùng recipe 12 dp/pt. Version package giữ nguyên tới bước phát hành.

## [4.0.3] - 2026-12-05

### Phát hành

- Người bảo trì dùng tooling và workflow ghim cùng revision b403a171, áp dụng ignore chuẩn cho meta của công cụ; dev tiếp tục dùng API và hành vi preview của 4.0.2.

## [4.0.2] - 2026-12-05

### Sửa

- Dev đổi hướng preview full-screen vẫn tương tác được với card mới; timer và resize không truy cập asset đã hủy.
- Dev thấy phần panel còn hiện giữ chạm khi trượt, khóa action quảng cáo trong chuyển tiếp và trả input cho game khi panel ẩn.


## [4.0.1] - 2026-12-05

### Sửa

- Dev tương tác preview qua UIDocument/UI Toolkit trong scene không có EventSystem; phần vẽ uGUI giữ form, callback, sorting order và chuyển động panel. Nền/khoảng trống không nhận click, asset và control nhận click đúng phần đang hiện.
- Người chơi thấy icon thay media aspect-fit theo slot, safe area và góc bo trên Android/iOS/Editor, không bị chặn bởi độ phân giải bitmap.
- Dev thấy nút đóng/timer tránh creative, chữ, CTA và dấu; preview chỉ dành strip khi vị trí trên blur giao asset. Control theo cùng palette theme ở mọi form, scrim phủ dim đều toàn panel.
- Dev thấy cột timer ẩn được trả lại và nội dung xếp lại ngay trong frame timer chuyển sang nút đóng; cấu hình cạnh của control không hiện không chiếm chỗ.
- Người chơi thấy Android/iOS dùng theme surface phủ rail, creative blur liền mép, scrim đồng nhất và CTA theo cùng hình học.
- Người bảo trì preview đọc comment phân biệt mặc định standalone 30000, cấu hình NativeAdEditorLayers trước khi tạo preview và mapping dùng chung sorting order qua adapter AdMob.
- Dev dùng Native riêng nhận mặc định 30000 cho cả ba canvas preview trong dải OS, dưới Consent 31000 và fake store IAP 32000. Adapter AdMob tiếp tục gán sorting order stub tương ứng từ Ads Core.
- Dev từng đặt canvas game theo các số mặc định gần 32767 cần đặt chúng dưới 30000, hoặc chủ động đặt lại NativeAdEditorLayers trước khi tạo preview; Native giữ API ba field và không phụ thuộc Ads Core.

## [4.0.0] - 2026-12-04

### Cập nhật triển khai

- Dev build Android bật Minify Release nhận consumer rules cho bridge JNI và listener từ androidlib.
- Người bảo trì wrapper dùng static local tại OnShowCompleted, giữ lock, generation và thứ tự hoàn tất show; local const trong EditorAd dùng PascalCase.
- Người bảo trì preview dùng PascalCase cho năm local const trong EditorAd.Card và dùng Gray thống nhất cho Palette, initializer, caller và comment; giá trị màu và hình học giữ nguyên.
- Người bảo trì dùng tooling và workflow ghim cùng revision đã duyệt, kiểm năm package trước phát hành; manifest có repository đúng thư mục và README có block cài đặt được đánh dấu.

### Đổi

- Người bảo trì preview dùng helper static local tại hàm sở hữu và member nội bộ đúng phạm vi; các form, thao tác nút và nội dung preview giữ nguyên.

- Người chơi thấy layout thống nhất trên Android, iOS và Editor: interstitial/end card/app open dùng creative cùng nhóm chữ–CTA; màn dọc căn giữa cả khối khi creative đã đạt bề rộng tối đa, màn ngang dành chỗ cho chữ cạnh ảnh.
- Panel nửa màn hình dùng ảnh trên chữ, scrim hoặc hàng identity theo chiều cao; ô hình chữ nhật chọn ảnh/video cạnh hoặc trên rail để dùng diện tích hợp lý. Form thiếu cả ảnh và icon căn giữa chữ.
- Người chơi thấy blur của chính creative phủ kín phần trống, giữ độ sáng; video dùng poster SDK, icon đứng thay ảnh aspect-fit theo slot và giới hạn hình học.
- Safe area chứa creative, chữ, CTA, dấu và control; chỉ nền/blur phủ dưới notch. Headline, nhà quảng cáo/sao rồi body dùng hết các dòng trọn trước khi rút gọn; một dòng chỉ cuộn khi không còn chỗ xuống dòng.
- CTA chuẩn là viên 48dp/pt, chữ 16sp/pt, rộng tối đa 360dp/pt; hàng chật dùng 32–44dp/pt và giữ bề rộng cho cột chữ. Nền/chữ/nút theo theme sáng/tối.
- Người chơi thấy một badge Ad và AdChoices theo góc creative hoặc slot thay ảnh; form identity dùng Ad cạnh nhà quảng cáo. Android dùng dấu vuông, iOS bo góc; dấu tránh góc bo và safe area.
- Đồng hồ/nút đóng giữ chỗ theo vị trí đang hiện, cách dấu 4dp/pt; hết giờ trả lại chỗ và xếp lại nội dung. App open không redirect dùng thanh chờ rồi “Continue to app”.
- Dev dùng preview có tương tác UI Toolkit và phần vẽ uGUI, blur từ creative tổng hợp, CTA và bố cục co giãn theo form; dấu theo build target Android/iOS, màu theo theme Editor.

### Sửa

- Người chơi không còn thấy viền sáng trong panel scrim, khe hở giữa creative và nền hoặc chữ/CTA bị đẩy khỏi panel thấp.
- Preview giữ icon identity trong ô vuông/bo góc và hàng thấp, giữ các dòng body trọn khi còn chỗ; control không giữ cột trống sau khi biến mất.

### Sửa bridge và build

- Dev nhận `OnAdLoadFailed` khi SDK iOS trả lỗi mã 0; chi tiết giữ domain, mã vendor và description, không phát sự kiện nạp thành công.
- Dev dùng `RectAd.Show(onDisplayed)` theo generation xuyên C#/Android/iOS/Editor. Hide, resize và dispose hủy callback đang chờ; callback/lỗi trình bày cũ không lấy callback của lượt mới.
- Pool Android/iOS giữ toàn bộ tập cỡ không vừa theo identity ad qua các lần lấy/trả, để ad không quay lại cỡ đã bị từ chối.
- Dev build AdMob.Native dùng độc lập được kiểm target Android/iOS và Standard Android SDK; adapter AdMob dùng cùng checker Next-Gen. Hai transport cùng compile trong Editor và chỉ bootstrap trên platform đúng.
- Dev nhận lỗi rõ ngay tại constructor khi bootstrap chưa cài. Tài liệu callback mô tả thread native được giữ nguyên.

### Nâng cấp lên 4.0.0

- Dev lấy `AdInfo` từ `OnAdPaid`; constructor đổi thành internal. Dev bỏ lời gọi `new AdInfo(...)` ngoài package và dùng dữ liệu của game cho impression do game tự tạo.
- Dev bỏ AdMob.Native khỏi manifest khi build player ngoài Android/iOS; Editor preview vẫn dùng được.
- Người bảo trì cập nhật cả C# và native cùng phiên bản vì chữ ký configure/show/hide và callback rect mang generation. Không trộn bridge biên dịch từ phiên bản cũ.

## [3.1.0] - 2026-11-29

### Thêm

- `AdError.PoolStalled` (-3): pool native ngừng nạp sau 5 ad liên tiếp không vừa chỗ
  nào đang xin ad trên máy, ghi log lỗi kèm các cỡ đã thử, rồi báo qua `OnAdLoadFailed` với mã này. Pool nạp lại khi có chỗ xin một cỡ chưa thử.

### Đổi

- Ảnh chỉ hiện trong MediaView từ 120dp. Ad không có ảnh, hoặc ảnh không vừa chỗ nào từ
  120dp, hiện icon ở chỗ của ảnh, cùng layout như khi có ảnh: icon lấp ô theo tỉ lệ của
  nó, không bo, trên bản mờ của chính icon. Áp cho mọi format. Ad toàn màn hình và panel nửa màn hình giữ cả ô icon cạnh tên; ô hình chữ nhật thì không, để icon chỉ hiện một lần.
- Icon đứng thay ảnh được định cỡ theo tỉ lệ của chính nó, không theo dải 1.91: ô rộng
  mà thấp đặt icon bên trái cao gần hết ô thay vì dải trên với icon nhỏ, và chữ hiện
  đủ trước khi icon to thêm. Panel nửa màn hình không đặt icon cạnh chữ.
- Body của ô hình chữ nhật dưới ảnh và cạnh ảnh không còn trần 2–3 dòng: ô còn chỗ thì
  body hiện đủ thay vì cuộn, ảnh chỉ lớn vào phần chữ để lại. Icon đứng cạnh chữ thu nhỏ
  lại (không dưới sàn) để chữ hiện đủ, thay vì để chữ cuộn hay bỏ body.
- Ảnh và icon lớn tới sát cung bo và nút điều khiển. Icon xa góc bo thì chạm mép thẻ;
  ảnh hẹp hơn khe giữa nút đóng và đồng hồ thì lên tới đỉnh, rộng hơn thì dừng đúng
  chỗ góc gặp đĩa nút. Ảnh trên thẻ app open dọc rộng hết thẻ, bắt đầu thấp xuống một
  bán kính bo; ảnh hẹp hơn thì lên cao tới chỗ góc gặp cung bo.
- Icon không bao giờ làm nền scrim: panel không đủ cho icon trên chữ thì bỏ ô media,
  chữ đứng một mình trên nền theme.
- Video không vừa chỗ nào từ 120dp thì trả về pool cho chỗ khác và log lỗi khuyên đặt
  Media type của ad unit là Image. Video không bao giờ hiện nhỏ hơn 120dp hay sau chữ.
- Ô hình chữ nhật không còn template hàng gọn và cột gọn: ô nhỏ dùng icon thay ảnh.
- Panel nửa màn hình: không còn layout icon lớn và ticker. Panel không đủ cho ảnh trên
  chữ thì dùng scrim (ảnh phủ cả panel sau lớp tối, chữ và nút đè lên). Panel thấp hơn
  120dp thì là một hàng trên nền theme: icon, tên một dòng (dài thì chạy chữ), nút; nút
  đóng và đồng hồ ngang hàng hai bên. Panel 48dp vẫn hiện được.
- Trên scrim, badge "Ad" và AdChoices ở hai góc trên của panel, nút đóng và đồng hồ
  đứng cạnh chúng, không đè lên nhau.
- Badge "Ad": Android vuông cả 4 góc, iOS bo cả 4 góc 4pt, ở mọi chỗ đặt. Bản xem trước
  trong Editor theo build target đang chọn.
- Badge "Ad" và AdChoices ở hai góc trên của media đang hiện: góc video ở ô hình chữ
  nhật có video, góc icon khi icon đứng thay ảnh.
- Ảnh trong khung bo góc đứng trên bản mờ của chính nó (interstitial, end card, thẻ app
  open, panel nửa màn hình, ô hình chữ nhật), để góc bo cắt bản mờ chứ không cắt
  creative. Ô có ảnh bên cạnh và nút ở hàng riêng bên dưới: bản mờ dừng ở chân hàng
  ảnh, không chạy dưới nút. iOS: app open đặt trên ảnh chụp game tối đi thay vì nền
  đen; thẻ ngang chừa đủ góc bo.
- Bản mờ của creative không còn bị làm tối, giữ màu của creative. Nút đóng và đồng hồ
  đứng trên nó có đĩa tối trong mờ và dấu trắng, đọc được trên mọi màu.
- Bản mờ đồng tâm với creative: tâm bản sao trùng tâm ảnh, bản sao to bằng ảnh hoặc hơn
  cho đủ phủ phần nền, thay vì cắt giữa theo phần nền (lệch khỏi ảnh khi phần nền chạy
  về một phía, như banner của end card). Preview trong Editor cũng vậy.

### Sửa

- iOS: chữ và ảnh đứng cạnh nhau hẹp hơn so với Android; giờ rộng bằng Android.
- Ô hình chữ nhật có chữ phải co nhẹ mới hiện đủ giờ dựng chữ đúng cỡ đã co. Trước đó
  layout thật dựng chữ ở cỡ gốc nên chữ bị cắt, layout bị loại, ô rơi về layout kém
  hơn hoặc không hiện.
- Android: nút trong cột chữ hẹp không còn phình mãi. Chữ nút xuống dòng làm nút cao
  lên, nút cao lên lại làm chữ to thêm, nên layout cạnh ảnh bị loại oan.

## [3.0.0] - 2026-11-27

Bản lớn: màu của ad theo theme sáng tối của máy, các setting màu không còn.

### Đổi

- `Interstitial` phủ cả màn hình, như ad full-screen của các mạng. Nút đóng và đồng hồ
  ở hai góc trên. Ảnh to nhất có thể ở giữa: dưới hàng control với cả bề rộng, hoặc
  vươn lên đỉnh màn hình giữa hai cột control, cách nào cho ảnh to hơn (màn ngang: ảnh
  bên trái). Dải app ở chân đọc từ trái: icon cạnh tên, mô tả, nút bấm. Chữ và nút rộng
  tối đa 560dp trên tablet. `AppOpen` vẫn là thẻ giữa màn hình, game tối đi phía sau.
- `EndCard` là trang store của app: creative làm banner trên cùng (tối đa 40% chiều cao),
  đặt trên bản mờ tối của chính nó trải từ mép trên màn hình tới chân ảnh; dưới đó icon
  cạnh tên và nhà quảng cáo, hàng số liệu sao | giá | store (chỉ những thứ ad có), mô
  tả, nút bấm ở đáy. Màn ngang: banner bên trái, trang store bên phải. Android dưới 12
  không làm mờ được (`RenderEffect` có từ API 31): bản nền chỉ tối đi.
- `FullScreenAd.Settings.BackgroundColor`, `HalfScreenAd.Settings.BackgroundColor`,
  `RectAd.Settings.BackgroundColor` và `AdColor` không còn. Ad toàn màn hình, panel
  nửa màn hình, ô hình chữ nhật và thanh app open mang màu mặt của theme máy (sáng
  `#FFFFFF`, tối `#29292B`), chữ và nút theo cùng theme; nút bấm `#0A57D1` ở theme
  sáng, `#1A73E8` ở theme tối.
- Ảnh (không phải video) cần ít nhất 120dp mỗi chiều ở mọi format: ô hay panel nhỏ hơn
  thì ad hiện không có ảnh. Ô nào cần ảnh thì cho ô ít nhất 120dp.
- Thẻ app open có viền trắng 20%, để thẻ tối hay ảnh tối vẫn tách khỏi game tối đi.
- Thanh app open cao 48dp, ôm icon, tên game (tối đa 40% bề rộng màn hình) và trạng
  thái, neo mép phải, đầu phải chạy ra ngoài màn hình.
- Panel nửa màn hình chừa dải control cao 42dp cho nút đóng và đồng hồ.
- Chữ của ad toàn màn hình theo cỡ chữ của máy, tối đa gấp 1.3; tên app trên thẻ tối đa
  3 dòng.
- Rating vẽ một kiểu ở mọi ad: năm ngôi sao tô vàng `#FBBC04` tới điểm của app, sao
  cuối tô một phần, sao trống xám theo theme, rồi điểm số màu xám, ví dụ ★★★★☆ 4.3.
- Badge "Ad" là ô xám `#5F6368` chữ trắng, góc bo 4dp (trước là ô vàng chữ đen); chữ
  đậm cỡ 11 ở ad toàn màn hình và nửa màn hình, cỡ theo ô ở ô hình chữ nhật.
- Badge "Ad" và dấu AdChoices nằm sát hai góc trên của ảnh ở ad toàn màn hình, panel nửa
  màn hình xếp ảnh trên chữ, và template ảnh trái/phải của ô hình chữ nhật; "Ad" khi đó
  vuông theo hai cạnh góc ảnh, chỉ bo góc thò vào ad. Template ảnh nền của ô hình chữ
  nhật: tên ngắn hơn icon đủ chỗ thì badge đứng cạnh icon, trên tên, thay vì ở góc ô.
- Ảnh chạm góc bo (thẻ app open, template ảnh nền của ô hình chữ nhật) đứng lùi khỏi góc
  bo một khoảng R(1−1/√2), 6dp với góc 20dp, nên không pixel nào của creative bị cắt:
  chính sách native chỉ cho ảnh mất bề ngang, video không được mất gì.
- Nút đóng và đồng hồ dùng chung một đĩa, theo tông của thứ nằm dưới: trên nền tối
  (game tối đi quanh thẻ app open, bản mờ của end card ở màn dọc, theme tối) đĩa trắng
  mờ, dấu sáng `#E3E3E3`; trên theme sáng đĩa đen mờ, dấu tối `#444746`. Dấu ✕ cùng cỡ
  và nét ở mọi format, như của Google và ad giả của `com.riseon.ads`.
- Dấu AdChoices không bị góc bo cắt. iOS: dấu vẽ trong `GADAdChoicesView` của pack, gán
  vào `GADNativeAdView.adChoicesView`.
- Bản xem trước trong Editor vẽ theo theme sáng tối của Editor, cùng màu với máy.

### Nâng cấp từ 2.1.0

1. Bỏ các dòng gán `BackgroundColor` trong `FullScreenAd.Settings`,
   `HalfScreenAd.Settings` và `RectAd.Settings`, và mọi chỗ dùng `AdColor`.
2. Ô hình chữ nhật giờ luôn đục, mang màu mặt của theme: game nào để ô trong suốt cho
   hình game lộ qua ad thì hình đó không còn lộ. Placeholder cho lúc chưa có ad vẫn cần.
3. Ô hay panel nhỏ hơn 120dp mà cần ảnh thì nới ra ít nhất 120dp.

## [2.1.0] - 2026-11-26

### Thêm

- `FullScreenAd.Settings.Layout` (`FullScreenLayout`): `Interstitial`, `AppOpen`,
  `EndCard`. Khi `RedirectOnClose` tắt, `AppOpen` có thanh "Continue to app" ở đầu
  màn hình với icon và tên game, thay nút đóng và đồng hồ; bật thì như
  `Interstitial`. `EndCard` đưa app lên trước ảnh.

### Đổi

- Ad toàn màn hình là một tấm thẻ trắng bo góc giữa màn hình:
  ảnh, icon, tên, mô tả căn giữa và nút bấm hình viên thuốc; màn hình ngang thì ảnh
  bên trái, chữ bên phải; màn hình xoay sau khi ad đã nạp, hay cửa sổ đổi cỡ khi ad
  đang hiện (xoay, máy gập, chia đôi màn hình), thì thẻ xếp lại theo cỡ mới.
- Ad toàn màn hình trên Android xoay theo game như trên iOS, thay vì luôn dọc.
- Nút bấm là viên thuốc `#1A73E8` không viền, icon bo góc, badge "Ad" bo góc, ở
  mọi kiểu ad. Nút đóng và đồng hồ của ad toàn màn hình và nửa màn hình là hình tròn.
- Sao trống của rating thành xám trên nền sáng (trước là trắng, mất hút trên nền
  sáng và trên thẻ).
- Bản xem trước trong Editor vẽ theo kiểu mới: thẻ, thanh app open, dấu AdChoices
  và creative mẫu. Bấm vào ad mở trang AdMob.

### Sửa

- iOS: game văng khi lấy một ad native đã nạp ra dùng, thường ngay lúc một ad toàn
  màn hình hiện và nạp ad kế: ad bị giải phóng trước khi được đọc.

## [2.0.1] - 2026-11-20

### Đổi

- Cần Unity 6000.3, bản đang dùng để phát triển: `package.json` ghi `unity`, nên Package
  Manager không cài pack vào project Unity cũ hơn.

## [2.0.0] - 2026-11-20

### Đổi

- Cần Odin Inspector như mọi pack RiseOn: mọi assembly chỉ compile khi có
  `ODIN_INSPECTOR`, thiếu Odin thì project báo một lỗi từ
  `RiseOn.Ads.AdMob.Native.Requirements`. Pack không dùng Odin; luật chung để
  mọi pack cài đặt như nhau.

## [1.0.0] - 2026-11-20

Bản đầu tiên.