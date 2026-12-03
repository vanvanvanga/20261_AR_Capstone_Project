# Phase 05 · Water Condition Experiment

**Plant Growth AR** · 28/11/2026

## Tiến độ

- Phiên trước đã tạo ba điều kiện nước, các trường Inspector, logic điều khiển và UI binding. Builder và bài kiểm thử đã có. Bảng Water Experiment chưa được lưu trong Scene và kiểm thử Phase 05 chưa hoàn tất.
- Phiên này đã lưu bảng Water Experiment trong Canvas hiện có, dùng cùng cửa sổ quan sát 30 giây cho cả ba điều kiện, hoàn thiện nhãn kết quả và kiểm tra bằng Play Mode với XR Simulation. Phần chọn điều kiện, tiến trình thực tế và kết quả nằm trong thẻ trên. Slider và các nút phát nằm ở dưới.

## Công thức mô phỏng

Gọi `t` là thời gian quan sát từ 0 đến 30 giây, `D` là thời lượng sinh trưởng chuẩn trong Inspector (mặc định 30 giây), `r` là hệ số nước và `L` là trần tiến trình. Model lấy mẫu `GrowthTimeline.Sample(30 × min(L, t × r / D))`. Slider chạy từ 0 đến 1, ánh xạ tuyến tính thành 0–30 giây quan sát. Tốc độ .5×, 1× hoặc 2× chỉ nhân với thời gian trôi giữa các frame khi đang phát. **Simulated Days** là phần nguyên của `5 × t / 30`. Giai đoạn và **Growth Progress** phản ánh model.

| Điều kiện | Hệ số và trần | Kết quả tại giây quan sát 30 |
|---|---|---|
| No Water | `r=0`, `L=0` | 0%. Hạt giữ nguyên, không có rễ hoặc thân. |
| Adequate Water | `r=1`, `L=1` | 100% với thời lượng mặc định. Cây mọc đầy đủ và hai lá mầm mở. |
| Excess Water | `r=0,5`, `L=0,6`, chỉnh được trong Inspector | 50% với thông số mặc định. Cây mới phát triển rễ. Trần 60% sẽ có tác dụng khi cấu hình khiến tiến trình chạm trần trong 30 giây. |

Các hệ số mô phỏng dùng cho bài học về nước và oxy. Chúng không phải số liệu thực nghiệm về đậu xanh.

Chọn điều kiện khác đưa về hạt và Pause. Reset và Replay giữ điều kiện đã chọn. Khi mất tracking, thời gian đứng yên. Nhận lại cùng instance giữ điều kiện, thời gian và Pause thủ công.

## File đã tạo và chỉnh sửa

- **Phiên trước tạo** [WaterCondition.cs](Assets/Scripts/PlantGrowth/WaterCondition.cs). **Hai phiên cập nhật** [PlantGrowthController.cs](Assets/Scripts/PlantGrowthController.cs), [GrowthUIController.cs](Assets/Scripts/PlantGrowth/GrowthUIController.cs), [BuildGrowthUI.cs](PlantGrowthTools/BuildGrowthUI.cs) và [VerifyGrowthUI.cs](PlantGrowthTools/VerifyGrowthUI.cs).
- **Phiên này lưu** [AR_BeanTracking.unity](Assets/Scenes/Main/AR_BeanTracking.unity) với một Water Experiment trong GrowthPanel. Giữ một Canvas và một EventSystem.
- **Phiên này sửa lỗi hiển thị** trong [GrowthTimeline.cs](Assets/Scripts/PlantGrowth/GrowthTimeline.cs). Bản cũ gửi trọng số cố định tới 100, trong khi đích blend shape của glTFast là 1. Bản sửa lấy hệ số từ frame cuối của mesh để dùng đúng hình dạng đã dựng. Đối chiếu hash xác nhận prefab sinh trưởng, GLB, marker, Reference Image Library, URP, ARCore, Build Settings và package không đổi.
- Tạo báo cáo này và ba ảnh Game View. Không tìm thấy `PROJECT_HANDOVER.md` ở thư mục gốc dự án hoặc thư mục làm việc.

## Kiểm thử Unity

Trong Scene AR, Unity Agent Plugin điều khiển camera của **XR Simulation** và dùng các control uGUI đã lưu. Đo trực tiếp mesh hạt bằng `BakeMesh` và đọc chiều dài rễ, thân, mức mở lá ở chín mốc.

| Điều kiện | Giây 0 | Giây 15 | Giây 30 |
|---|---|---|---|
| No Water | Hạt 12,50 mm | Hạt 12,50 mm, rễ 0 | Hạt 12,50 mm, rễ/thân 0 |
| Adequate Water | Hạt 12,50 mm | Hạt 12,94 mm, rễ 18,04 mm | Rễ 35,17 mm, thân 56,69 mm, lá mầm mở hết |
| Excess Water | Hạt 12,50 mm | Hạt 12,94 mm, rễ mầm 4,13 mm | Hạt 12,94 mm, rễ 18,04 mm, chưa có thân |

- **Đạt** thử một lượt Adequate Water đầy đủ ở 1×, kết thúc sau khoảng 30,001 giây thời gian Unity. Một model vẫn hiện ở pose cuối.
- **Đạt** tua tiến/lùi, lấy lại cùng pose, Play/Pause, Reset, Replay và ba tốc độ. Mốc giữa hiển thị Day 2 và mốc cuối Day 5 ở cả ba điều kiện. Hạ trần Excess Water xuống 40% chỉ trong Play Mode xác nhận model giữ cap và Slider vẫn tua tới giây 30.
- **Đạt** `Tracking → Limited → Tracking` với cùng instance. Khi mất tracking, thao tác bị khóa và tiến trình giữ nguyên. Pause thủ công và điều kiện Excess Water vẫn còn khi nhận lại.
- **Đạt** kiểm tra Canvas, nút, Slider và vùng model tại góc marker thử nghiệm trên **720 × 1280** và **720 × 1560**. Hai thẻ nằm ngoài vùng model. Góc quét khác có thể đưa model vào sát mép thẻ.
- **Console cuối:** biên dịch thành công, **0 lỗi, 0 cảnh báo**. Editor đã dừng Play Mode với `AR_BeanTracking` đang mở và Scene đã lưu.

## Ảnh Game View

Chụp tại giây quan sát 30. [No Water](PlantGrowthPreviews/Phase05/NoWater.png) · [Adequate Water](PlantGrowthPreviews/Phase05/AdequateWater.png) · [Excess Water](PlantGrowthPreviews/Phase05/ExcessWater.png)

Kiểm thử giới hạn ở Unity Editor và XR Simulation. Chưa kiểm tra camera thật, cảm ứng, Safe Area có notch hoặc hiệu năng trên Android. Phase này không tạo APK.
