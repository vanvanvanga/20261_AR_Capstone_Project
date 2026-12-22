# Phase 06 · Light Condition Experiment

**Plant Growth AR** · 28/11/2026

Trong `AR_BeanTracking`, thẻ **Experiment Conditions** có ba lựa chọn nước và hai lựa chọn ánh sáng. **Adequate Light** là mặc định. Đổi nước hoặc ánh sáng bắt đầu lại ở hạt và tạm dừng. Reset, Replay và nhận lại marker giữ các điều kiện đã chọn.

## Tham số và cách lấy mẫu

| Ánh sáng | Hệ số chiều dài thân mầm | Hệ số mở lá mầm | Màu đích sRGB |
|---|---:|---:|---|
| No Light | 1,3× | 0,4× | Vàng nhạt `#F4E8AB` |
| Adequate Light | 1,0× | 1,0× | Xanh lá `#85A64B` |

Sáu tham số chỉnh được trong Inspector của `PlantGrowthController`. Công thức tiến trình nước vẫn là `min(L, t × r / D)` trên cửa sổ quan sát 30 giây. Ánh sáng được áp dụng khi lấy mẫu hình thái. Các giá trị là giả định giáo dục. Nghiên cứu đậu xanh về độ dài mầm và sự hình thành chlorophyll là tham khảo định tính. [Nghiên cứu trên đậu xanh](https://pmc.ncbi.nlm.nih.gov/articles/PMC10025981/)

`GrowthAxis` kéo dài phần đường tâm thân mầm tính từ điểm nối với rễ. Phần rễ giữ cùng đường tâm, đầu rễ và chiều dài. Rễ và thân dùng chung vòng 16 đỉnh. `GrowthCanopy` cập nhật lá và mảnh vỏ theo ngọn thân, giảm góc mở bằng hệ số của điều kiện. Màu nội suy theo mức phát triển của lá và được áp bằng `MaterialPropertyBlock` lên từng renderer. Material trắng ngà của thân và material nguồn vẫn được dùng. Hệ số mở chuẩn hóa 0–1 mô tả chuyển động quanh pivot lá, không phải số đo góc thực địa.

## Kết quả Day 5 trong XR Simulation

| Nước | Ánh sáng | Tiến trình | Rễ chính | Thân mầm | Lá mầm |
|---|---|---:|---:|---:|---|
| No Water | No Light | 0% | 0 mm | 0 mm | Chưa xuất hiện |
| No Water | Adequate Light | 0% | 0 mm | 0 mm | Chưa xuất hiện |
| Adequate Water | No Light | 100% | 35,17 mm | 73,69 mm | Mở 40%, vàng nhạt `#F4E8AB` |
| Adequate Water | Adequate Light | 100% | 35,17 mm | 56,69 mm | Mở 100%, xanh `#85A64B` |
| Excess Water | No Light | 50% | 18,04 mm | 0 mm | Chưa xuất hiện |
| Excess Water | Adequate Light | 50% | 18,04 mm | 0 mm | Chưa xuất hiện |

Rễ và thân được đo dọc đường tâm trong Unity. Màu đọc trực tiếp từ tham số shader trên renderer lá. Excess Water vẫn dùng tốc độ 0,5× và trần 60%, nên trong cửa sổ mặc định đạt 50%.

## Kiểm thử và ảnh

- Đã kiểm tra sáu tổ hợp qua các nút uGUI, hoạt động ở thời điểm giữa và cuối timeline. Đã kiểm tra vòng đỉnh chung của rễ–thân, pivot lá theo ngọn tại mẫu giữa và cuối, màu chuyển dần, cùng pose/màu khi tua lùi rồi trở về cùng thời điểm. Material dùng chung giữ nguyên.
- Hồi quy Phase 04–05 đạt cho Slider, Play/Pause, Reset, Replay, các tốc độ 0.5×, 1× và 2×, ngày mô phỏng, trần nước và `Tracking → Limited → Tracking`. Cùng instance giữ Pause thủ công và điều kiện ánh sáng. Một model được tạo cho marker thử nghiệm.
- Bố cục đã kiểm tra trên **720 × 1280** và **720 × 1560**. Năm nút điều kiện đều nhận raycast. Canvas, EventSystem và bảng thí nghiệm dùng chung. Vùng bao của model nằm giữa hai thẻ tại góc marker kiểm tra.
- Unity biên dịch thành công. Console cuối có **0 lỗi, 0 cảnh báo hiện tại**. Bộ đệm Plugin lưu 30 cảnh báo đăng ký trùng descriptor của XR Simulation trong các lượt biên dịch và Play Mode.
- Hai ảnh Game View tại Day 5 với Adequate Water. [No Light](PlantGrowthPreviews/Phase06/NoLight.png) · [Adequate Light](PlantGrowthPreviews/Phase06/AdequateLight.png)

## File và phạm vi

- Tạo [LightCondition.cs](Assets/Scripts/PlantGrowth/LightCondition.cs) và cập nhật [PlantGrowthController.cs](Assets/Scripts/PlantGrowthController.cs), [GrowthTimeline.cs](Assets/Scripts/PlantGrowth/GrowthTimeline.cs), [GrowthAxis.cs](Assets/Scripts/PlantGrowth/GrowthAxis.cs), [GrowthCanopy.cs](Assets/Scripts/PlantGrowth/GrowthCanopy.cs).
- Cập nhật [GrowthUIController.cs](Assets/Scripts/PlantGrowth/GrowthUIController.cs), [AR_BeanTracking.unity](Assets/Scenes/Main/AR_BeanTracking.unity), [công cụ dựng UI](PlantGrowthTools/BuildGrowthUI.cs) và [công cụ kiểm thử](PlantGrowthTools/VerifyGrowthUI.cs). Tạo báo cáo này và hai ảnh PNG.
- Đối chiếu SHA-256 xác nhận các prefab và GLB được kiểm tra, marker, Reference Image Library, URP, ARCore, package và Build Settings giữ nguyên. Scene AR đã lưu và đang mở ở Edit Mode.
- Phép thử dùng Unity Editor và XR Simulation. Chưa đo cảm ứng, màu hiển thị và hiệu năng Android thật hoặc thử các góc marker sát mép màn hình. Phase này chưa có APK.
