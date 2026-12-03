# AdMob.Native trên iOS

[← Contract tích hợp](../../README.md) · [← README chính](../../../README.md)

Dev dùng pod Google Mobile Ads do plugin Unity đưa vào export. Bridge C# gọi
Obj-C++ qua `DllImport("__Internal")`; header và trampoline phải có cùng thứ tự,
kiểu tham số và cách marshal bool/string. Handle được retain lúc create và release
một lần; dev không tái sử dụng wrapper sau khi giải phóng.

## Đơn vị và thread

Dev truyền rect theo pixel từ góc trên trái màn hình. Bridge đổi pixel sang point
bằng `UIScreen.nativeScale` tại biên; `HalfScreenAd.PanelHeight` trả point.
Obj-C++ thao tác UIKit trên main queue, callback C# giữ nguyên thread gọi native.
Người bảo trì giữ delegate anchor static và `[MonoPInvokeCallback]` để IL2CPP có
trampoline sống suốt thời gian native giữ function pointer.

Dev đọc doanh thu theo đơn vị tiền từ `GADAdValue.value`; không chia micros.
NSError mã 0 được chuyển thành mã thất bại -1, còn domain/mã gốc/description nằm
trong `Message`. No-fill và các lỗi SDK khác giữ mã vendor; dev đọc chi tiết thay
vì gom mọi lỗi thành mất mạng.

## View, lớp và pause

Người bảo trì đăng ký asset view sau khi chúng đã gắn trong `GADNativeAdView`;
view tùy chọn không gắn thì không đăng ký. Asset view iOS tắt nhận chạm để SDK xử
lý click. AdChoices do SDK vẽ trong view được cung cấp trước khi bind native ad;
creative, dấu và control theo safe area như README chính. Giữ view do Auto Layout
của SDK quản ngoài vòng gán frame thủ công của package.

Dev chèn các subview bằng bậc `layer.name = riseon.layer.<bậc>` theo bảng lớp ở
README chính; full-screen present controller trên Unity, panel/rect là subview.
Ad toàn màn hình gọi `UnityPause(1)` khi hiện và `UnityPause(0)` khi đóng; dev tự
giữ lý do pause khác của game vì cờ này không đếm owner. Panel/rect không pause.

## Khi sửa bridge

Người bảo trì giữ generation rect qua configure/show/hide và callback displayed/
presentation-failed; kiểm cả Show A → Hide → Show B → callback A. Pool giữ record
cùng identity trong lúc ad được consumer giữ, rồi trả đúng record về kho. Kiểm
compile C# hoặc so chữ ký trên Windows không thay cho Xcode/IL2CPP và thiết bị iOS.