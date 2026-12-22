# Phase 03 · Nảy mầm theo marker AR

**Plant Growth AR** · 27/11/2026

`MungBean_Target` tạo một `BeanAnchor_Runtime` cho mỗi trackable. Hạt tự nảy mầm khi trạng thái là `Tracking`, dừng ở hình dạng giá đỗ sau 30 giây mặc định và giữ tiến trình khi tạm mất tracking.

## Tiến độ Phase 02

Khi bắt đầu Phase 03, dự án đã có hình biến dạng của hạt trong Blender/GLB và các script animation. Prefab, Scene preview và báo cáo Phase 02 chưa được lưu hoàn chỉnh. Đã hoàn tất các asset đó, kiểm chứng Play Mode tự chạy đến 30 s rồi dừng và thử 301 mẫu trước khi gắn vào AR. Animation sử dụng vỏ cùng topology của Stage 02–03, rễ/thân procedural và lá/mảnh vỏ từ Stage 04. [Báo cáo Phase 02](PHASE_02_ANIMATION_REPORT.md)

## File và cấu trúc

- Mới trong Phase 03 gồm [PlantGrowthController.cs](Assets/Scripts/PlantGrowthController.cs), [công cụ tích hợp](PlantGrowthTools/IntegratePlantGrowthAR.cs), [công cụ kiểm thử](PlantGrowthTools/VerifyPlantGrowthAR.cs) và báo cáo này. Danh sách asset animation được ghi trong báo cáo Phase 02.
- Cập nhật [BeanAnchor.prefab](Assets/Prefabs/BeanAnchor.prefab) và [BeanImageTracker.cs](Assets/Scripts/BeanImageTracker.cs). Kiểm tra SHA-256 xác nhận trong các file cũ được đối chiếu, chỉ hai file này đổi. Scene AR, marker, ARCore, URP, Android Build Settings, khóa package và tài liệu các phase trước giữ nguyên.
- `BeanAnchor` giữ GUID `ec6b66e9a2351e848a8f17d3996cb030`. Prefab giữ Transform gốc và tỷ lệ 1×. Khi spawn, tracker vẫn đặt local position về 0, rotation identity và scale 1 như trước. Việc phóng to hiển thị trên điện thoại chưa được đánh giá.

~~~text
BeanAnchor                           [PlantGrowthController, Duration Seconds = 30]
└── BeanModel
    ├── Stage_01_Seed                [tắt]
    ├── Stage_02_Radicle             [tắt]
    ├── Stage_03_Root                [tắt]
    ├── Stage_04_Sprout              [tắt]
    └── PlantGrowth_Animation        [prefab lồng, bật]
        ├── Seed attachment
        ├── Growth axis
        └── Canopy
~~~

Bốn stage tĩnh và các prefab sao lưu vẫn có trong dự án.

## Growth Controller và tracker

`PlantGrowthController` nhận thời lượng ở Inspector và lấy mẫu timeline tại `CurrentProgress × 30 s`. `CurrentProgress` nằm trong khoảng 0–1. `CurrentStage` và `CurrentStageName` xác định Seed, Radicle, Root Development hoặc Sprout. `IsPlaying` phản ánh việc tiến trình thực sự có thể chạy.

`SetProgress(float)` lấy mẫu tiến hoặc lùi theo cùng một timeline. `Play()` yêu cầu chạy, `Pause()` giữ nguyên mẫu hiện tại, `ResetGrowth()` đưa về hạt ở trạng thái tạm dừng và `Replay()` đưa về hạt rồi chạy khi có tracking. Khi tiến trình đạt 1, model giữ pose cuối.

`BeanImageTracker` vẫn dùng cùng điều kiện lọc tên, dictionary theo `TrackableId`, parenting và xử lý remove. Thay đổi là chuyển cờ tracking qua `SetTrackingAvailable(bool)`. Cờ này chỉ mở hoặc khóa đồng hồ, nên trạng thái Pause thủ công và tiến trình vẫn còn khi model bị ẩn. Một ID mới bắt đầu ở 0.

## Kết quả kiểm thử

| Phép thử | Kết quả |
|---|---|
| Nhận diện trong Scene AR chính | **Đạt với XR Simulation.** `SimulationLoader` và `SimulationImageTrackingSubsystem` chạy khi Android vẫn là Build Target. `MungBean_Target` vào `Tracking`, có duy nhất một model và tự chạy đến progress 1 trước khi can thiệp kiểm thử. |
| Mất và nhận lại marker | **Đạt với XR Simulation.** Xoay camera mô phỏng cho `Tracking → Limited → Tracking`. Cùng ID và cùng instance, model ẩn lúc Limited. Progress giữ khoảng 0,01050 trong Limited rồi tăng lên khoảng 0,01127 khi tracking trở lại. Công cụ khôi phục pose camera sau phép thử. |
| Mốc 0, 5, 10, 15, 20, 25, 30 s | **Đạt khi lấy mẫu trong Play Mode.** Hạt nguyên ở 0, vỏ nứt ở 5, rễ mầm khoảng 9,37 mm ở 10, rễ chính khoảng 18,04 mm và có một rễ bên ở 15, hai rễ bên ở 20, thân đang vươn và lá bắt đầu mở ở 25, bốn rễ bên và lá mở hết ở 30. Các mốc cũng được lấy mẫu qua Controller trên trackable thử nghiệm. Kiểm tra trực quan mẫu cuối bằng camera của Scene preview. |
| Gating, Pause, replay và remove | **Đạt với trackable thử nghiệm qua callback tracker.** Limited lúc mới tạo giữ progress 0. Pause thủ công vẫn giữ khi nhận lại. Tua, reset và replay hoạt động. Remove giải phóng instance và state, ID kế tiếp bắt đầu ở hạt. |
| Pose và số lượng model | **Đạt trong các phép thử trên.** Offset/rotation/scale local runtime giữ identity. Model kế thừa pose của chính trackable và cùng ID giữ một instance sau reacquire. Đây là kiểm tra phép gắn và vòng đời, chưa đo jitter trên điện thoại. |
| Biên dịch, Console | `compilationFailed=false` và 0 error trong lần kiểm tra cuối. Sau khi thoát Play Mode, Console có 10 cảnh báo đăng ký trùng descriptor của XR Simulation. `NullReferenceException` không xuất hiện trong các phép thử. |

## Chạy thử và giới hạn

1. Mở [AR_BeanTracking.unity](Assets/Scenes/Main/AR_BeanTracking.unity) và nhấn **Play**. Trong Game View, đưa camera XR Simulation về `SimulatedBeanImage` nếu marker chưa nằm trong khung.
2. Mở [PlantGrowth_Animation_Preview.unity](Assets/Scenes/Main/PlantGrowth_Animation_Preview.unity) và nhấn **Play** để xem animation riêng. Chỉnh `Duration Seconds` trên root của `BeanAnchor.prefab` để đổi tốc độ trong AR.
3. Chưa thử quyền Camera, độ ổn định pose, hiệu năng hoặc độ dễ nhìn trên Android thật. Marker giữ nguyên và lần đánh giá nguồn ở báo cáo ban đầu cho điểm `arcoreimg` 0/100. Các phép thử trên dùng marker mô phỏng và trackable thử nghiệm. Time Slider, nước, ánh sáng điều khiển sinh trưởng, Quiz và APK nằm ngoài phase này.
