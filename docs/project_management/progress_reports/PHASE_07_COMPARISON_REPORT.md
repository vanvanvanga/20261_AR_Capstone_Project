# PHASE 07 – Experiment Result Comparison

## Tiến độ

- **Trước khi gián đoạn** đã tạo model dữ liệu `ExperimentResult`, bộ lưu theo phiên `ExperimentResultManager` và `ExperimentComparisonUI`. Scene AR đã lưu hai nút **Save Result** và **Compare Results**, bảng so sánh và hộp xác nhận **Clear Results** trên Canvas hiện có. Lượt XR Simulation đã kiểm tra lưu cả sáu tổ hợp, thay thế bản ghi cùng tổ hợp và giữ dữ liệu qua mất hoặc remove marker.
- **Trong phiên tiếp tục** đã giữ và hoàn thiện UI đã có. Đổi nhãn thành **Experiment A/B**, làm rõ phạm vi xóa theo phiên và bổ sung kết luận cho trường hợp đã đo được thân nhưng lá mầm chưa phát triển. Kiểm tra thao tác Dropdown, hồi quy Phase 04–06 và chụp Game View từ Scene đã lưu.

## Lưu và đo kết quả

`Save Result` bật khi model được tracking và thời gian quan sát chạm 30 giây. Lưu thành công hiện **Result Saved**. Manager lưu trong RAM tối đa sáu bản ghi theo cặp Water × Light. Lưu lại cùng cặp thay bản ghi và cấp ID mới. Reset, Replay, đổi điều kiện hoặc remove trackable giữ nguyên những kết quả đã lưu.

Mỗi snapshot giữ ID, Water Condition, Light Condition, Observation Time, Simulated Day, Growth Progress, Growth Stage, Primary Root Length, Hypocotyl Length, Cotyledon Opening, Cotyledon Color và Experiment Conclusion. `PlantGrowthController` cung cấp trạng thái và thời điểm quan sát. Hai chiều dài lấy từ đường tâm hiện tại do `GrowthAxis` tính, đổi từ mét sang milimét. Mức mở và màu lấy từ mẫu hiện tại của `GrowthCanopy`. Khi lá chưa phát triển, snapshot để trống hai trường và UI hiện **Not Developed**. Các số liệu phản ánh model mô phỏng với tham số Inspector lúc lưu.

## Comparison Panel

`ExperimentActions` nằm ở đáy Safe Area. `ExperimentComparisonPanel` là lớp toàn màn hình trên `GrowthUICanvas` hiện có, dùng chung EventSystem. Hai Dropdown chọn **Experiment A** và **Experiment B**. Bảng hiện giai đoạn, ngày mô phỏng, màu lá và bốn cặp thanh ngang bằng `Image`. A dùng xanh lá, B dùng xanh lam lục. Thanh tiến trình và mở lá theo thang 0–100%. Mỗi hàng chiều dài lấy giá trị lớn hơn trong cặp làm chiều dài thanh tối đa, kèm số đo mm cho cả hai giá trị.

Bảng hướng dẫn lưu thêm khi có dưới hai kết quả. Mở bảng tạm dừng playback, **Back** giữ trạng thái Pause và **Clear Results** cần xác nhận. Khi chỉ đổi nước, kết luận giải thích vai trò của nước và tình trạng hạn chế oxy do ngập kéo dài. Khi chỉ đổi ánh sáng, kết luận giải thích hạt đủ nước có thể nảy mầm trong bóng tối và so sánh bộ phận đã phát triển. Khi đổi cả hai, kết luận hướng dẫn giữ cố định một yếu tố. Bảng hiện ghi chú **Results are educational simulation outputs, not experimental measurements.**

## Kiểm thử Unity

| Kiểm thử | Kết quả |
|---|---|
| Lưu trước mốc 30 giây, lưu sáu tổ hợp, cập nhật một tổ hợp | Đạt. Bản ghi cũ giữ nguyên khi Reset, Replay và đổi điều kiện. Thử đổi hệ số thân trong Inspector chỉ ở Play Mode, mẫu mới đo được 85,03 mm so với 73,69 mm của mẫu cũ. |
| Biểu đồ và kết luận | Đạt. Đối chiếu nhãn với số đo và tỉ lệ thanh ở các cặp kiểm thử. Đã thử ba cách đổi điều kiện, mẫu chưa có thân/lá và mẫu có thân nhưng chưa có lá. |
| Marker, playback và xóa kết quả | Đạt. Provider XR Simulation cho `Tracking → Limited → Tracking` trên cùng ID và instance. Phép thử gọi callback remove của tracker để xác nhận bảng vẫn giữ kết quả sau khi dọn instance. Đã thử Pause khi mở/đóng bảng, hướng dẫn khi có 0 hoặc 1 kết quả, hủy và xác nhận xóa. |
| Game View 720 × 1280 và 720 × 1560 | Đạt. Hai Dropdown mở và chọn được bằng sự kiện con trỏ, Back và Clear Results nhận raycast, nội dung nằm trong Safe Area của Editor. Kiểm tra một Canvas hoạt động và một EventSystem. |
| Hồi quy Phase 04–06 | Đạt. Kiểm tra Time Slider hai chiều, Play/Pause, Reset/Replay, 0.5×/1×/2×, Growth Stage, Simulated Days, ba điều kiện nước và hai điều kiện ánh sáng. Kiểm tra mất và nhận lại tracking, giữ Pause thủ công, chọn đúng model và giữ nguyên material dùng chung. Năm nút điều kiện nhận raycast ở hai độ phân giải. |
| Scene và Console cuối | `AR_BeanTracking` đã lưu và đang mở ở Edit Mode. Unity báo `compilationFailed=false`, 0 lỗi và 0 cảnh báo hiện tại. |

[Ảnh Game View 720 × 1280](PlantGrowthPreviews/Phase07/Comparison.png) chụp kết quả **Adequate Water** với **No Light** và **Adequate Light**. Hai mẫu đều hoàn thành timeline 30 giây, với thân 73,7 mm và 56,7 mm, lá mở 40% và 100%.

## File của Phase 07

- Tạo ba script và các `.meta` tương ứng. [ExperimentResult.cs](Assets/Scripts/PlantGrowth/ExperimentResult.cs) · [ExperimentResultManager.cs](Assets/Scripts/PlantGrowth/ExperimentResultManager.cs) · [ExperimentComparisonUI.cs](Assets/Scripts/PlantGrowth/ExperimentComparisonUI.cs)
- Tạo công cụ dựng UI và cập nhật công cụ kiểm thử. [BuildExperimentComparison.cs](PlantGrowthTools/BuildExperimentComparison.cs) · [VerifyGrowthUI.cs](PlantGrowthTools/VerifyGrowthUI.cs)
- Lưu Scene AR, ảnh PNG và báo cáo này. [AR_BeanTracking.unity](Assets/Scenes/Main/AR_BeanTracking.unity) · [Comparison.png](PlantGrowthPreviews/Phase07/Comparison.png)

## Chạy thử và giới hạn

Mở `AR_BeanTracking` và nhấn **Play**. Đưa camera XR Simulation tới `SimulatedBeanImage` để nhận `MungBean_Target`. Chọn một cặp Water/Light, chạy thí nghiệm đến 30 giây hoặc tua đến cuối, rồi chọn **Save Result**. Lặp lại với cặp khác và mở **Compare Results**.

Có lượt vào lại Play Mode mà XR Simulation không nhận marker dù subsystem vẫn chạy. Nạp lại domain Unity Editor đã khôi phục nhận diện để chạy bộ kiểm thử chính. Console lưu lịch sử cảnh báo subsystem trong lượt chuyển trạng thái đó. Phép đo khoảng trống quanh model đạt với pose marker dùng cho bài kiểm tra bố cục. Lượt đo bổ sung với mẫu ở giây 30 tại cả hai độ phân giải chưa hoàn tất do gián đoạn nhận marker, dù model và số đo cuối đã được xác nhận trong bộ kiểm thử chính.

Kết quả trong RAM hết khi kết thúc phiên. Chưa kiểm tra camera, cảm ứng, Safe Area có notch hoặc hiệu năng trên Android thật.

Đối chiếu SHA-256 xác nhận các file kiểm tra gồm prefab và GLB sinh trưởng, code animation hiện có, marker, Reference Image Library, cấu hình URP, ARCore, Android Build Settings và package giữ nguyên. So với bản Scene trước Phase 07, các đối tượng có sẵn được chỉnh đều thuộc UI. Kết thúc phạm vi ở Phase 07, chưa tạo APK.
