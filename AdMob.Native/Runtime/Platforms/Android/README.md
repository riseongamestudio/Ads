# AdMob.Native trên Android

[← Contract tích hợp](../../README.md) · [← README chính](../../../README.md)

Dev build Android chọn **Standard** trong Assets > Google Mobile Ads > Settings.
Bridge dùng class native-ad của Google Mobile Ads classic; bước kiểm build chặn
Next-Gen trước khi export. `androidlib` là source Java, không đóng gói thêm bản SDK
Google: project nhận SDK từ plugin Google Mobile Ads.

## Thread và lifecycle

Người bảo trì giữ lệnh thao tác view trên main Handler và event C# trên
HandlerThread `RiseOnAdMobNativeEvents`. Unity bị pause dưới ad Activity vẫn cần
nhận completion; gọi listener C# ngay trên UI thread có thể chặn UI. Giá trị event,
kể cả generation của rect, được chụp trước khi đưa vào queue. Tên/chữ ký interface
Java và `AndroidJavaProxy` C# phải khớp; người bảo trì kiểm listener trong build minified.

Dev giữ orientation của game; ad toàn màn hình dùng Activity theo host. Activity
quản navigation/back và restore presentation khi người chơi quay lại từ màn SDK;
pack không gọi `UnityPlayer.pause()` trực tiếp.

## Xếp lớp

| Form | Cơ chế |
|---|---|
| Rect | Window `TYPE_APPLICATION_PANEL` |
| Nửa màn hình | Dialog `TYPE_APPLICATION_SUB_PANEL` |
| Toàn màn hình | Activity |

Dev add màn che nửa màn hình cùng type SUB_PANEL trước khi gọi `Show` của ad và giữ
window đó trong cây, chỉ đổi visibility. Không suy thứ tự subwindow từ trị số type.
Window dùng cùng bề mặt edge-to-edge với game; nội dung native được fit trong safe
area, nền/blur phủ dưới insets. Tọa độ rect là pixel từ góc trên trái màn hình.
`HalfScreenAd.PanelHeight` trả pixel Android; dev dùng nguyên số để đặt lớp kề panel.

## Khi sửa bridge

Người bảo trì kiểm callback cũ sau Hide/Show hoặc resize, metadata cỡ không vừa qua
nhiều consumer và lỗi load code 0. Error 0 từ SDK được đổi sang -1, kèm mã SDK và
message trong chi tiết. Layout/creative có test riêng trên máy; javac hay compile
C# không xác nhận video delivery, SDK interaction hoặc safe area trên thiết bị.