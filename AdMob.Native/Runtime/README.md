# Contract tích hợp AdMob.Native

[← README chính](../README.md)

Dev tích hợp dùng tài liệu này cho vòng đời, thread, cache và tọa độ. Người bảo trì
xem [Android](Platforms/Android/README.md), [iOS](Platforms/iOS/README.md) và
[Editor](Platforms/Editor/README.md) cho các ràng buộc nền tảng. Bố cục từng form,
theme, chữ, safe area, CTA và AdChoices ở
[Giao diện người chơi thấy](../README.md#giao-diện-người-chơi-thấy).

## Thread và callback

Dev giữ handler an toàn trên thread gọi: pack giữ nguyên thread callback native,
không tự post về Unity. Android giao event qua HandlerThread riêng để callback C#
vẫn chạy khi Unity pause dưới ad toàn màn hình; iOS dùng trampoline static tra
client theo instance ID. Editor gọi trực tiếp trên thread Editor. Handler cần
Unity API tự post về player loop và tính sẵn dữ liệu cần đọc đồng bộ.

Dev dùng `RectAd.Show(onDisplayed)` cho đúng lượt show: callback chỉ được nhận một
lần cho generation hiện tại. `Hide`, `SetSize` và `Dispose` hủy callback đang chờ;
callback display hoặc lỗi trình bày của lượt cũ không lấy callback của lượt mới.
Overlay mang show ID trong completion, nên completion cũ không kết thúc show mới.
Event nạp và doanh thu thuộc unit/placement, không phải callback riêng của một ô.

## Cache và lỗi

Dev tạo placement sớm, dùng `CacheSize` theo số ad đồng thời cần sẵn. Các placement
cùng unit và chế độ tắt tiếng dùng chung pool; dung lượng là mức lớn nhất chúng
yêu cầu. Overlay gọi `Load` một lần rồi tự nạp tiếp; rect tham gia pool ngay khi
tạo, kể cả trước khi đặt cỡ. Ad hết hạn sau một giờ; ad chưa hiển thị được trả về
kho theo tuổi và giữ toàn bộ tập cỡ đã bị từ chối qua các lần lấy/trả.

Dev giữ placeholder dưới rect vì `Show` có thể chờ ad. `Hide` trả ad chưa hiển thị;
ad đã hiện chưa đủ 4 giây được giữ cho chính ô đó. Ô đang hiện xoay ad theo dwell
và chỉ đổi sau khi có presentation thay thế sẵn. Video cần media ít nhất 120dp/pt;
unit thường trả video cho ô nhỏ thì dev tăng cỡ ô hoặc chọn Media type Image.

| Kết quả dev nhận | Ý nghĩa và việc dev làm |
|---|---|
| `OnAdLoaded` | Nạp thành công; dùng số cache trong `LoadedAdInfo` nếu cần trạng thái. |
| `OnAdLoadFailed`, mã SDK khác 0 | Giữ mã SDK; đọc `Message` để xem lỗi gốc, trạng thái pool và lịch retry. Không coi mọi lỗi là no-fill. |
| `OnAdLoadFailed`, mã -1 | Lỗi nạp nội bộ hoặc lỗi SDK mã 0; lỗi SDK giữ mã gốc/domain nếu có và message trong chi tiết. |
| `OnDisplayFailed` / `OnAdDisplayFailed`, mã -2 hoặc -1 | Presentation native thất bại hoặc yêu cầu show bị từ chối; đọc message, kiểm readiness và chỗ hiển thị trước khi yêu cầu mới. |
| `AdError.PoolStalled` (-3) | Năm ad liên tiếp không vừa các chỗ đang xin; dev sửa cỡ hoặc media type. Pool thử lại khi có cỡ chưa thử. |

Dev đọc `AdInfo` từ `OnAdPaid` để ghi source, unit, placement, giá trị và tiền tệ;
constructor thuộc nội bộ package. iOS gửi giá trị theo đơn vị tiền, Android đổi
micros sang đơn vị tiền trước khi callback tới game.

## Build và khởi tạo

Dev cài Google Mobile Ads và Odin theo README chính. Player desktop/WebGL đi qua
bước kiểm build mà không cần cấu hình ID mobile. Pack ghi một lỗi khi khởi tạo,
không tạo native client trên player này; API sau không lặp lỗi nền tảng. Dev phát
quảng cáo thật dùng Android/iOS; preview dùng được trong Editor. Android
phải chọn Standard trong Google Mobile Ads Settings. Nếu adapter AdMob được cài,
trang Ads đưa cùng lỗi lên đầu và có nút **Use Standard**.

Dev tạo ad sau bootstrap `SubsystemRegistration` và sau khi SDK Google khởi tạo.
Thiếu platform bootstrap trên nền tảng hỗ trợ ném `InvalidOperationException` ngay khi tạo. Người bảo
trì giữ `AlwaysLinkAssembly` cho hai transport: không có scene reference trực tiếp
tới bootstrap. Editor compile cả Android/iOS để lộ lỗi C# sớm; player chỉ chứa
transport của nền tảng đích. Assembly preview dùng constraint `UNITY_EDITOR` cùng
Odin và là assembly runtime để gắn được MonoBehaviour uGUI.

## Xếp lớp, pause và control

Dev điều phối view của các pack theo [bảng lớp](../README.md#thứ-tự-lớp). Android
add window màn che nửa màn hình trước ad, rồi chỉ ẩn/hiện để giữ thứ tự. iOS dùng
bậc `layer.name`; Editor đặt canvas của game dưới các số `NativeAdEditorLayers`.

Ad toàn màn hình Android dùng Activity để hệ điều hành pause Unity; iOS dùng
`UnityPause(1/0)`. Dev tự giữ pause khác của game vì `UnityPause` không đếm owner.
Preview không đổi `Time.timeScale`; panel và rect không pause. `OnAdDisplayed` của
panel có trượt tới khi panel trượt xong mới phát, rồi mới bắt đầu cooldown.
RedirectOnClose ẩn ngay khi chuyển sang màn SDK; dev chờ event thay vì tự suy
thời điểm chuyển từ thao tác chạm. Pack không tự gọi hành vi click mà SDK không
hỗ trợ.

## A11. Tích hợp

Pack chỉ lo nạp và hiển thị ad. Mọi chính sách của game — gói bỏ quảng cáo,
tần suất, cờ remote config, chế độ test — nằm ở phía game, trước khi gọi pack.

**Tạo placement.** Mỗi placement là một instance sống trọn đời app, tạo một
lần lúc khởi động, sau khi Google Mobile Ads đã khởi tạo:

| Placement thường gặp | Type | Ghi chú |
|---|---|---|
| App open, interstitial, end card | `FullScreenAd` | `Close` quyết nút đóng và đếm ngược |
| Collapsible (nửa dưới màn) | `HalfScreenAd` | `HeightRatio` là phần màn hình bị che |
| Ô trong danh sách, MRec | `RectAd` | một instance mỗi ô, cỡ đặt bằng `SetSize` |

- `Format` là tên placement do game tự đặt; nó đi kèm mọi `OnAdPaid` để game
  ghi doanh thu theo placement.
- Placement nào bày ad thứ hai ngay khi ad đầu đóng (chuỗi ad) nên để
  `CacheSize` 2; màn hiện nhiều ô cùng lúc thì `CacheSize` của ô bằng số ô.
- Overlay: gọi `Load()` một lần sau khi tạo; pack tự nạp tiếp và tự retry
  . Ô tự nạp từ lúc tạo — tạo sớm để ad kịp ấm trước khi ô hiện. Các
  placement cùng ad unit id và cùng chế độ tắt tiếng dùng chung một pool .
- `Show()` khi `IsReady()`; kết quả về qua `OnAdDisplayed` /
  `OnAdDisplayFailed` / `OnAdHidden`.

**Luồng callback.** Mọi event của pack đến trên thread native, có thể khác
thread Unity . Việc gì đụng tới Unity trong handler phải tự đưa về main
thread (`UniTask.Post`, `SynchronizationContext`…). Giá trị nào cần đọc trong
một callback bắn trên thread lạ thì ghi ngay trong callback của SDK hoặc tính
sẵn từ trước — đừng để nó được ghi qua một lệnh post sang main thread, vì lúc
đọc lệnh đó có thể chưa chạy.

**Thứ đứng sau ad nửa màn hình** . Lớp nào phải khít mép panel (vd. một
màn che trơn giữ chỗ khi chuỗi ad đổi ad) lấy `HalfScreenAd.PanelHeight`
nguyên đơn vị nền tảng, đừng tự tính. Trên Android lớp đó phải là window
`TYPE_APPLICATION_SUB_PANEL` **add trước** `Show` của ad, cùng một phía thread
gọi (để hai lệnh post giữ thứ tự), và từ đó chỉ ẩn/hiện; trên iOS đặt bậc
`1000` theo bảng.

**Trượt** . `Show(slideIn: true, ...)`: `OnAdDisplayed` bắn khi trượt
xong, nên thứ gì muốn đổi theo lúc ad *thật sự* lên màn thì chờ event đó.

**Ô từ uGUI.**
- Mỗi chỗ là một `RectAd`: `SetSize(sizePx, roundCornerPx)` khi đã đo được ô
  (gọi lại khi ô đổi cỡ), rồi `SetPosition(positionPx)` và
  `Show(onDisplayed)`; `Hide()` khi ô rời màn hình hay màn hình chứa nó đóng,
  `Dispose()` khi chỗ đó không còn.
- Đo ô sau `Canvas.ForceUpdateCanvases()`. Với canvas Screen Space Overlay,
  tọa độ world của `RectTransform` chính là pixel màn hình: nhân các góc của
  rect (đã trừ padding) với `localToWorldMatrix`. Pack nhận tọa độ **gốc
  trên-trái**, nên `y = Screen.height − top`.
- Bán kính bo góc tính theo đơn vị canvas thì đổi sang px bằng hệ số của chính
  rect: `scale = (topRight.x − topLeft.x) / bề rộng rect đã trừ padding`
  (= `lossyScale.x`), `roundCornerPx = round(radius × scale)`.
- Chỉ show khi ô nằm **trọn** trong khung nhìn; ô bị cắt thì hide.
- Pack không vẽ gì khi chưa có ad — ô trống tới lúc fill — nên giữ một
  placeholder của game bên dưới ô.

**Editor.** Canvas của game phải nằm dưới số nhỏ nhất của
`NativeAdEditorLayers` (README Editor, mục Xếp lớp).