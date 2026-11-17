# Quickstart | AR Plant Growth Time-Lapse

> [!info] Repo này là gì?
> Repo này chứa mã nguồn cho một ứng dụng AR trên điện thoại giúp người học:
> - Quan sát **vòng đời của cây** theo thời gian
> - Đặt cây ảo lên mặt phẳng thật, kéo thanh thời gian để xem cây lớn qua từng giai đoạn
> - Thay đổi **ánh sáng** và **nước** để xem ảnh hưởng đến sự sinh trưởng
> - Làm **bài quiz** để kiểm tra kiến thức.
>
> Đây là sản phẩm của dự án môn học (nhóm 3 người, 5 tuần), phát triển bằng Unity 6 và AR Foundation.

> [!info] Thiết bị được hỗ trợ
> - **Android** - điện thoại hỗ trợ ARCore (có *Google Play Services for AR*), Android 7.0 (API 24) trở lên. Danh sách thiết bị: <https://developers.google.com/ar/devices>
> - **Mục tiêu mở rộng: iOS**  - iPhone 6s trở lên (build iOS cần máy Mac có Xcode).

> [!info] Trạng thái
> Đang phát triển (Tuần 1/5).

---

## I. Bắt đầu nhanh (dành cho thành viên mới)

### 1. Yêu cầu cài đặt

1. **Git** và **Git LFS** ([git-lfs.com](https://git-lfs.com)).
2. **Unity Hub** và **Unity 6000.6.4f1**, kèm module:
   - Android Build Support, gồm *OpenJDK* và *Android SDK & NDK Tools*
   - (Tuỳ chọn) iOS Build Support nếu dùng Mac
3. Một điện thoại Android hỗ trợ ARCore, bật **Developer Options** và **USB debugging**.

### 2. Clone dự án

```bash
git lfs install
git clone https://github.com/vanvanvanga/20261_AR_Capstone_Project.git
cd __AR_Capstone_Project
git lfs pull
```

### 3. Mở dự án

1. Mở **Unity Hub** → **Add** → chọn thư mục vừa clone.
2. Mở bằng **đúng phiên bản Unity** đã quy định (nếu Hub báo lệch phiên bản, **đừng** nâng cấp, hãy cài đúng bản).
3. Lần đầu import có thể mất vài phút. Đảm bảo **Console không có lỗi đỏ**.
4. Mở scene `Assets/Scenes/Main/` (hoặc scene thử nghiệm trong `Assets/Scenes/Dev/`).
5. Mở `Assets/Prefabs`, click đúp vào Prefab đầu tiên.

### 4. (Tuỳ chọn) Cấu hình merge cho scene/prefab của Unity

Unity đi kèm công cụ `UnityYAMLMerge` giúp tự động gộp scene và prefab, giảm xung đột. Cấu hình một lần trên mỗi máy, thay `<DUONG-DAN>` bằng đường dẫn tới công cụ trong thư mục cài Unity của bạn (ví dụ trên Windows nằm trong `Unity\Hub\Editor\6000.6.4f1\Editor\Data\Tools\UnityYAMLMerge.exe`):

```bash
git config merge.tool unityyamlmerge
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config merge.unityyamlmerge.driver "'<DUONG-DAN>/UnityYAMLMerge' merge -p %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

Nếu bỏ qua bước này, Git vẫn dùng cách merge văn bản thông thường. Xem thêm quy tắc tránh xung đột ở [`CONTRIBUTING.md`](CONTRIBUTING.md).

### 5. Build và chạy trên Android

1. Cắm điện thoại bằng cáp USB, chấp nhận hộp thoại "Allow USB debugging" trên máy.
2. Trong Unity: **File → Build Profiles** (hoặc *Build Settings*) → chọn **Android** → **Switch Platform**.
3. Kiểm tra **Project Settings → Player → Android**:
   - Minimum API Level: **API 24** trở lên
   - Scripting Backend: **IL2CPP**, Target Architectures: **ARM64**
   - **Project Settings → XR Plug-in Management → Android**: bật **ARCore**
4. Thêm scene cần build vào danh sách *Scenes In Build*.
5. Bấm **Build And Run** và chọn thư mục `Builds/` (thư mục này đã được `.gitignore`).

**Lỗi thường gặp**

| Hiện tượng | Cách xử lý |
|---|---|
| Điện thoại báo thiết bị không hỗ trợ AR | Kiểm tra danh sách thiết bị ARCore; cài/cập nhật *Google Play Services for AR* |
| Lỗi Gradle hoặc không tìm thấy SDK/JDK | Cài module Android qua Unity Hub thay vì cài riêng; kiểm tra **Preferences → External Tools** |
| Unity không thấy điện thoại | Bật USB debugging, đổi cáp/cổng USB, chọn chế độ truyền file |
| Màn hình đen khi mở AR | Kiểm tra quyền Camera, có `AR Session` và `XR Origin` trong scene |

---

## II. Cấu trúc thư mục

```
.
├── PlantGrowth_AR         # Thư mục dự án trong Unity
├── ├── Assets/
│   │   ├── Scenes/        # Main/ (scene chính) và Dev/ (scene cá nhân)
│   │   ├── Scripts/       # Data/, Controllers/, Views/
│   │   ├── Prefabs/
│   │   ├── Models/
│   │   ├── Materials/
│   │   ├── Textures/
│   │   ├── UI/
│   │   └── Data/          # ScriptableObject (giai đoạn, câu hỏi quiz)
│   ├── Packages/
│   ├── ProjectSettings/
├── docs/              # Tài liệu
│   ├── design/        # Sơ đồ lớp, wireframe
│   ├── design/        # Bảng giai đoạn
│   ├── asset-log.md   # nguồn và giấy phép)
├── CONTRIBUTING.md
├── README.md
└── .gitattributes
```

---

## III. Hướng dẫn đóng góp

Mọi thành viên cần đọc [Hướng dẫn đóng góp `CONTRIBUTING.md`](CONTRIBUTING.md) trước khi làm việc. Tóm tắt:

1. Không commit trực tiếp lên `main`; làm việc trên nhánh `feature/<viet-tat>-<chu-de>`.
2. Mỗi lần chỉ một người sửa một scene; ưu tiên làm việc trên prefab.
3. Luôn commit file `.meta` cùng asset; không commit `Library/`, `Temp/`, `Builds/`.
4. Mọi thay đổi vào `main` phải qua Pull Request và có ít nhất 1 người duyệt.

---

## Giấy phép

Chỉ dùng cho mục đích học tập.

Các asset bên thứ ba tuân theo giấy phép riêng của từng tác giả như ghi trong `asset-log.md`.