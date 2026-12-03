# Preview AdMob.Native trong Editor

[← Contract tích hợp](../../README.md) · [← README chính](../../../README.md)

Dev dùng preview uGUI trong Play mode để xem form, chữ, theme và vị trí trên game.
Preview tạo creative tổng hợp ngay khi show; không giả lập network, dwell, retry
hay vòng quay ad. Dev kiểm creative mạng thực và video trên thiết bị riêng.
Các form đáp ứng theo cỡ màn hình/ô như
[mô tả giao diện](../../../README.md#giao-diện-người-chơi-thấy); hai transport native
vẫn là các hiện thực độc lập, không lấy pixels của preview làm chứng nhận native.

## Assembly và thread

Người bảo trì giữ preview là assembly runtime với constraint `UNITY_EDITOR` và
`ODIN_INSPECTOR`, `includePlatforms` rỗng. Unity cần assembly runtime để gắn
MonoBehaviour uGUI bằng AddComponent; constraint loại preview khỏi player.
Bootstrap chỉ cài khi chạy Editor. Callback chạy trực tiếp trên thread Editor.

## Xếp lớp

Dev đặt canvas của game dưới số nhỏ nhất trong `NativeAdEditorLayers`, hoặc đặt
lại ba field trước khi tạo ad để xen màn che vào giữa:

| Tầng | Field | Mặc định |
|---|---|---|
| Full-screen | `FullScreen` | `short.MaxValue` |
| Nửa màn hình | `HalfScreen` | `short.MaxValue - 2` |
| Rect | `RectAd` | `short.MaxValue - 4` |

Adapter AdMob đặt các số này theo Editor Sorting Order của Ads Core. Preview không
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

Dev click ad preview để mở trang AdMob; đây là thao tác kiểm tích hợp của Editor,
không tạo impression quảng cáo thật.