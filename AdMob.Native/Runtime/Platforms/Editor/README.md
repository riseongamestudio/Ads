# Preview AdMob.Native trong Editor

[← Contract tích hợp](../../README.md) · [← README chính](../../../README.md)

Dev dùng preview trong Play mode để xem form, chữ, theme và vị trí trên game.
UIDocument/UI Toolkit nhận tương tác; uGUI chỉ vẽ, không có Button hay
GraphicRaycaster và không cần EventSystem của game. Nút đóng, CTA, creative,
icon, AdChoices và thanh trở về app giữ vị trí nhận click theo phần đang vẽ,
kể cả khi panel trượt, ẩn/hiện lại, đổi kích thước hoặc safe area.
Preview tạo creative tổng hợp ngay khi show; không giả lập network, dwell, retry
hay vòng quay ad. Dev kiểm creative mạng thực và video trên thiết bị riêng.
Các form đáp ứng theo cỡ màn hình/ô như
[mô tả giao diện](../../../README.md#giao-diện-người-chơi-thấy); hai transport native
vẫn là các hiện thực độc lập, không lấy pixels của preview làm chứng nhận native.

## Assembly và thread

Người bảo trì giữ preview là assembly runtime với constraint `UNITY_EDITOR` và
`ODIN_INSPECTOR_4_1`, `includePlatforms` rỗng. Unity cần assembly runtime để gắn
MonoBehaviour uGUI bằng AddComponent; constraint loại preview khỏi player.
Bootstrap chỉ cài khi chạy Editor. Callback chạy trực tiếp trên thread Editor.

## Xếp lớp

Dev đặt canvas của game dưới số nhỏ nhất trong `NativeAdEditorLayers`, hoặc chủ động đặt
lại ba field trước khi tạo ad theo thứ tự canvas của ứng dụng:

| Tầng | Field | Mặc định |
|---|---|---|
| Full-screen | `FullScreen` | `30000` |
| Nửa màn hình | `HalfScreen` | `30000` |
| Rect | `RectAd` | `30000` |

Dev dùng mặc định nhận preview trong dải OS, dưới Consent 31000 và fake store IAP 32000.
PanelSettings nhận input dùng order canvas +0.5. Adapter AdMob đặt các số này bằng sorting order stub tương ứng của Ads Core, không cộng offset. Preview không
đổi `Time.timeScale`; lớp điều phối game tự giữ pause. Panel trượt chỉ dịch vị trí,
giữ kích thước; callback displayed và cooldown bắt đầu khi trượt vào xong.

## Hình và control

Dev xem màu theo theme Editor, dấu vuông Android hoặc bo góc iOS theo build target.
Creative tổng hợp có gradient, đĩa sáng và chữ; blur lấy từ cùng hình, giữ độ sáng.
Safe area chỉ chứa nội dung, còn nền/blur phủ phần ngoài. CTA chuẩn và các hàng chật
dùng cùng thứ tự ưu tiên headline → nhà quảng cáo/sao → body như các form native.
Icon identity hiện trong ô vuông/bo góc và hàng thấp; ô nhỏ không giữ slot media tí
hon. Chữ nhiều dòng chỉ hiện dòng trọn, chữ một dòng cuộn trong khung khi hết chỗ
xuống dòng. Đồng hồ hết giờ trả chỗ cho nội dung; dấu/control tránh nhau.

Dev bấm creative, icon hoặc CTA để mở trang AdMob, bấm AdChoices để mở trang giải thích.
Nền và khoảng trống không kích hoạt quảng cáo. Khi panel đang trượt vào/ra,
phần panel còn hiện giữ chạm để UI game bên dưới không nhận thao tác; các action
quảng cáo chỉ hoạt động sau khi trượt vào xong. Khi panel ẩn, vùng giữ chạm được gỡ.
Dev đổi hướng preview full-screen nhận vùng input mới theo card vừa dựng lại;
control và thanh trở về app giữ vòng đời riêng. Đây là thao tác kiểm tích hợp Editor,
không tạo impression quảng cáo thật.

Người bảo trì giữ control tròn theo theme ở mọi form, kể cả trên blur.
Control chỉ giữ chỗ khi đang hiện; hết timer xếp lại nội dung ngay trong frame đó.
Preview thử vị trí trên blur trước, dành strip 42 đơn vị khi control giao asset;
bước đặt theo dấu không kéo control trở lại creative. Icon media aspect-fit theo
slot và hình học, không bị chặn bởi số pixel bitmap. Scrim dim đều toàn panel.