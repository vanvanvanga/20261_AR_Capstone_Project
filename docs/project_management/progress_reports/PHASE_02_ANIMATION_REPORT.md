# Phase 02 · Animation nảy mầm

Animation 30 giây chạy một lần trong Unity. Hạt dùng shape key `Hydrate` và `Crack` trên cùng topology tái tạo từ Stage 01 và vỏ chung Stage 02–03. Rễ và thân dùng mesh tiết diện liên tục theo đường cong Phase 01, với chung một vòng đỉnh ở chỗ nối. Rễ bên bám vào đường tâm rễ chính. Lá mầm và mảnh vỏ dùng mesh và material Stage 04, mở quanh pivot gốc. `GrowthTimeline.Sample(seconds)` áp trực tiếp pose tại thời điểm yêu cầu.

| Thời gian | Hình dạng |
|---|---|
| 0–5 s | Hạt phình nhẹ, nứt quanh rốn hạt và lộ phần bên trong. |
| 5–10 s | Rễ mầm mọc ra liên tục, dài khoảng 9,37 mm ở giây 10. |
| 10–20 s | Rễ chính cong và dài tới 28,74 mm. Hai rễ bên đã xuất hiện ở giây 20. |
| 20–30 s | Thân vươn, vỏ tách và thu dần, lá mầm mở. Ở giây 30, thân khoảng 56,69 mm và có bốn rễ bên. |

## File mới

- [SeedGrowth.blend](Assets/Models/PlantGrowth/Animation/Source~/SeedGrowth.blend), [SeedGrowth.glb](Assets/Models/PlantGrowth/Animation/SeedGrowth.glb) và [generate_seed_growth.py](PlantGrowthTools/generate_seed_growth.py). Blender 5.2.2 tạo hai hình biến dạng của vỏ từ dữ liệu Phase 01, giữ UV và PNG gốc.
- [GrowthTimeline.cs](Assets/Scripts/PlantGrowth/GrowthTimeline.cs), [GrowthAxis.cs](Assets/Scripts/PlantGrowth/GrowthAxis.cs), [GrowthCanopy.cs](Assets/Scripts/PlantGrowth/GrowthCanopy.cs) và [GrowthPreviewCamera.cs](Assets/Scripts/PlantGrowth/GrowthPreviewCamera.cs).
- [PlantGrowth_Animation.prefab](Assets/Prefabs/PlantGrowth/PlantGrowth_Animation.prefab), [PlantGrowth_Animation_Preview.unity](Assets/Scenes/Main/PlantGrowth_Animation_Preview.unity) và [công cụ dựng và kiểm thử](PlantGrowthTools/BuildPlantGrowthAnimation.cs). Mở Scene preview và nhấn Play để xem.

## Kiểm thử và giới hạn

- Unity Agent Plugin nhập đủ ba mesh morph, biên dịch sạch và chạy Play Mode. Quan sát playback đang chạy ở giây 19,18 và đã dừng đúng giây 30. Console giai đoạn preview có 0 lỗi và 0 cảnh báo.
- Lấy mẫu 301 điểm cách nhau 0,1 s. Đầu rễ và ngọn di chuyển tối đa khoảng 0,37 mm và 0,85 mm giữa các mẫu. Tua qua giây 30 rồi 0 và trở lại 17,625 cho cùng vị trí đầu rễ và ngọn.
- Animation dùng thời gian lấy mẫu theo procedural mesh và blend shape. Tách vỏ và mở lá là chuyển động mô phỏng. Chưa có phép đo hiệu năng Android. Preview nằm ngoài danh sách Build.
