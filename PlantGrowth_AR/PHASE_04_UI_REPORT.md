# Phase 04 · Interactive Growth UI

Giao diện tiếng Anh đã được lưu trong Scene `AR_BeanTracking`. Khi chưa có model, màn hình hiển thị **Plant Growth AR**, **Mung Bean Germination**, khung quét và lời nhắc hướng camera vào marker. Khi nhận `MungBean_Target`, khung quét ẩn, thẻ sinh trưởng xuất hiện phía trên và điều khiển xuất hiện phía dưới. Phần giữa giữ nền camera và model AR.

## Canvas và kết nối

~~~text
AR_BeanTracking
├── Directional Light
├── AR Session                      [ARCameraDiagnostic, Show Debug Hud mặc định tắt]
├── XR Origin                        [BeanImageTracker]
├── GrowthUICanvas                   [Canvas, CanvasScaler, GraphicRaycaster, GrowthUIController]
│   └── SafeArea
│       ├── ScanPanel                [ScanHeader, MarkerScanFrame, ScanPrompt]
│       ├── GrowthPanel              [trạng thái, giai đoạn, Day, mô tả]
│       └── ControlsPanel            [time readout, Slider, Play/Pause, Reset, Replay, tốc độ]
└── EventSystem                      [InputSystemUIInputModule]
~~~

Canvas dùng **Screen Space – Overlay**. Canvas Scaler có `Scale With Screen Size`, tham chiếu **1080 × 1920**, Match 0,5. Component Safe Area của uGUI giữ nội dung trong cả bốn mép. Text dùng `LegacyRuntime.ttf` vì project chưa có TMP Essentials. EventSystem dùng UI action map sẵn có.

`GrowthUIController` nhận đúng instance runtime qua `BeanImageTracker.GrowthSelectionChanged`. Khi marker mất tracking, UI giữ thông tin đang xem và khóa điều khiển. Khi remove giải phóng lựa chọn cuối cùng, UI trở về màn hình quét. Nếu còn một trackable đang Tracking, UI có thể chuyển quyền điều khiển sang instance đó.

Slider 0–1 gọi `SetProgress` khi người dùng tua. Pointer down tạm dừng ngay và thả Slider giữ Pause. Khi đang phát, UI dùng `SetValueWithoutNotify` để cập nhật vị trí Slider. Reset đưa về hạt và giữ Pause. Replay chạy lại từ đầu. 0.5×, 1× và 2× chỉ đổi tốc độ tiến trình. Thời gian hiển thị vẫn là thời gian mô phỏng của timeline. Thẻ thông tin ghi **Simulated Days**, tính Day 0–5 bằng phần nguyên của `progress × 5`. Đây là mốc giáo dục.

## File đã tạo và chỉnh sửa

- Cập nhật Scene và ba script kết nối tracking, tốc độ và debug HUD. [AR_BeanTracking.unity](Assets/Scenes/Main/AR_BeanTracking.unity) · [BeanImageTracker.cs](Assets/Scripts/BeanImageTracker.cs) · [PlantGrowthController.cs](Assets/Scripts/PlantGrowthController.cs) · [ARCameraDiagnostic.cs](Assets/Scripts/ARCameraDiagnostic.cs)
- Tạo controller Canvas và hai sprite UI tùy chỉnh. [GrowthUIController.cs](Assets/Scripts/PlantGrowth/GrowthUIController.cs) · [RoundedSurface.asset](Assets/UI/PlantGrowth/RoundedSurface.asset) · [LeafMark.asset](Assets/UI/PlantGrowth/LeafMark.asset)
- Tạo công cụ dựng Scene và kiểm thử Editor. [BuildGrowthUI.cs](PlantGrowthTools/BuildGrowthUI.cs) · [VerifyGrowthUI.cs](PlantGrowthTools/VerifyGrowthUI.cs)
- Đối chiếu SHA-256 trên nhóm asset cần bảo toàn. Prefab, model, mã animation, marker, Reference Image Library, URP, ARCore, Android Build Settings và package không đổi. Trong các object có sẵn của Scene, delta chỉ gồm danh sách root và trường mặc định của debug HUD.

## Kiểm thử XR Simulation

| Kiểm tra | Kết quả |
|---|---|
| Quét và nhận diện | Màn hình quét trở về khi remove lựa chọn. XR Simulation nhận marker thật của môi trường mô phỏng, tạo một model và tự chạy. |
| Slider, thời gian, giai đoạn | Slider bám playback. Kéo bằng sự kiện uGUI tới 80% cho `0:24`, **Sprout Formation**, Day 4. Kéo lùi tới 20% cho `0:06`, **Radicle Emergence**, Day 1. Reset cho Seed Hydration, Day 0. Root Development và Day 5 cũng được kiểm tra. |
| Play/Pause, Reset, Replay và tốc độ | Các nút nhận sự kiện và cập nhật đúng trạng thái. Đo tiến trình theo thời gian Play Mode được khoảng 0.500×, 1.000× và 2.000×. Chọn tốc độ khi đang Pause giữ cùng pose. |
| Mất và nhận lại tracking | Điều khiển khóa khi mất tracking. Cùng instance tiếp tục từ tiến trình đã giữ nếu trước đó đang chạy. Pause thủ công giữ nguyên qua reacquire. |
| Nhiều trackable | Kiểm tra với một trackable bổ sung qua callback thử nghiệm. UI giữ lựa chọn hợp lệ, chuyển sang instance đang Tracking khi cần và Slider chỉ đổi instance đang chọn. |
| Màn hình dọc | **720 × 1280** và **720 × 1560** đều đạt kiểm tra kích thước panel, khoảng giữa, núm Slider, vùng Safe Area và raycast nút. Có đúng một EventSystem. |
| Console | Biên dịch thành công, **0 error**, không gặp `NullReferenceException`. Còn 10 cảnh báo đăng ký trùng descriptor của XR Simulation. Hai cảnh báo importer lúc tạo sprite ban đầu không lặp lại khi nhập lại đồng bộ. |

Đã dùng tài liệu uGUI đi kèm package cho Canvas, Canvas Scaler, RectTransform, Safe Area và EventSystem. Kích thước xem thử chỉ áp dụng ở Game View trong Editor. [Tham chiếu mã Unity Editor Game View](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/GameView/GameView.cs)

## Game View

Hai ảnh chụp từ Unity Play Mode ở 720 × 1280. Ảnh đang quét được lấy khi camera mô phỏng quay khỏi marker và lựa chọn được remove qua callback thử nghiệm.

- [Đang quét marker](PlantGrowthPreviews/Phase04/Searching.png)
- [Đã nhận marker tại 0:28](PlantGrowthPreviews/Phase04/Tracking.png)

Editor đã trở về Edit Mode với `AR_BeanTracking` đang mở và Scene đã lưu. Các bài kiểm tra dùng Unity Editor và XR Simulation. Hai kích thước kiểm tra đều báo Safe Area toàn màn hình, nên chưa có bằng chứng thực tế trên thiết bị có notch, cử chỉ cảm ứng Android hoặc APK.
