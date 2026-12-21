# Hướng dẫn đóng góp

Tài liệu này quy định cách cả nhóm 3 người cùng làm việc trên dự án **AR Plant Growth Time-Lapse** (Unity 6 + AR Foundation). Mục tiêu: tránh xung đột file, tránh mất công việc của nhau, và giữ cho nhánh `main` luôn mở được và chạy được.

> Cả nhóm đều là người mới với Unity, Git và GitHub, nên hãy đọc kỹ file này một lần và hỏi ngay nếu có gì chưa rõ. Làm sai Git rất dễ sửa nếu phát hiện sớm.

---

## 1. Môi trường bắt buộc

| Công cụ | Yêu cầu |
|---|---|
| Unity | **Cùng một phiên bản Unity 6 chính xác** (xem `ProjectSettings/ProjectVersion.txt`, ví dụ `6000.0.7f1`). Ghi lại trong `README.md`. |
| Module Unity | Android Build Support (kèm OpenJDK, Android SDK & NDK) cài qua **Unity Hub**. |
| Git | Bản mới nhất, đã cài **Git LFS** (`git lfs install` chạy một lần trên mỗi máy). |
| Công cụ khác | Figma (thiết kế UI), Blender (chỉnh sửa model cơ bản). |

**Không tự ý nâng cấp Unity hoặc package** (AR Foundation, URP, v.v.) khi chưa báo và được cả nhóm đồng ý. Nâng cấp lẻ sẽ làm hỏng project của người khác.

### Cài đặt lần đầu

```bash
git clone <URL-repo>
cd <ten-repo>
git lfs install
git lfs pull
```

Sau đó mở thư mục dự án bằng Unity Hub (đúng phiên bản Unity đã quy định). Lần mở đầu tiên có thể mất vài phút để import. Console phải **không có lỗi đỏ** trước khi bắt đầu làm việc.

---

## 2. Cấu trúc thư mục

```
.
├── PlantGrowth_AR/                  # Dự án Unity
│   ├── Assets/
│   │   ├── Markers/                 # Ảnh marker và Reference Image Library (BeanImageLibrary)
│   │   ├── Materials/
│   │   ├── Models/                  # Model 3D hạt và mầm (.glb)
│   │   ├── Prefabs/                 # BeanAnchor: cây được gắn lên marker
│   │   ├── Resources/               # PlantQuiz.json (câu hỏi quiz)
│   │   ├── Scenes/
│   │   │   ├── Main/                # AR_BeanTracking: scene chính (chỉ 1 người sửa tại một thời điểm)
│   │   │   └── Dev/                 # Scene cá nhân để thử nghiệm
│   │   ├── Scripts/
│   │   │   ├── BeanImageTracker.cs  # Nhận marker, gắn cây
│   │   │   ├── PlantGrowthController.cs  # Trạng thái mô phỏng, điều kiện nước/ánh sáng
│   │   │   └── PlantGrowth/         # Animation, giao diện, hotspot, cử chỉ, so sánh, quiz
│   │   ├── Settings/                # URP, Build Profiles
│   │   ├── Textures/
│   │   ├── UI/                      # Sprite giao diện
│   │   └── XR/                      # Cấu hình ARCore và XR Simulation
│   ├── Packages/
│   ├── ProjectSettings/
│   └── PlantGrowthTools/            # Script dựng/kiểm tra scene và tạo model (không build vào app)
└── docs/
    ├── design/                      # Tổng quan, yêu cầu, sơ đồ
    ├── project_management/          # Kế hoạch theo tuần
    └── asset-log.md                 # Nguồn và giấy phép asset
```

Đặt tên: thư mục và file **không dấu, không khoảng trắng** (dùng `PascalCase` cho script/prefab, `kebab-case` hoặc `snake_case` cho tài liệu).

---

## 3. Quy trình làm việc với nhánh (branch)

### Quy tắc chính

1. **Không bao giờ commit trực tiếp lên `main`.** Nhánh `main` được bảo vệ, mọi thay đổi phải qua Pull Request (PR).
2. Mỗi công việc = một nhánh riêng, đặt tên: `feature/<viet-tat>-<chu-de>`
   - Ví dụ: `feature/a-ar-placement`, `feature/b-growth-stage-so`, `feature/c-wireframes`
   - Sửa lỗi: `fix/<viet-tat>-<mo-ta>`; tài liệu: `docs/<viet-tat>-<mo-ta>`
3. Nhánh nên **ngắn hạn** (làm xong trong vài ngày) và nhỏ, để dễ review và ít xung đột.

### Các bước cho mỗi công việc

```bash
# 1. Cập nhật main
git checkout main
git pull

# 2. Tạo nhánh mới
git checkout -b feature/a-ar-placement

# 3. Làm việc, rồi commit thường xuyên
git add <cac-file-can-thiet>
git commit -m "Add tap-to-place for plant prefab"

# 4. Đẩy nhánh lên GitHub
git push -u origin feature/a-ar-placement

# 5. Mở Pull Request trên GitHub
```

Trước khi mở PR, hãy kéo thay đổi mới nhất của `main` vào nhánh của bạn để phát hiện xung đột sớm:

```bash
git fetch origin
git merge origin/main
```

---

## 4. Quy tắc riêng cho Unity (rất quan trọng)

Unity dùng file YAML cho scene và prefab nên **rất dễ xung đột** nếu hai người cùng sửa một file.

1. **Mỗi lần chỉ một người sửa một scene.** Thông báo trong nhóm chat trước khi sửa `Scenes/Main/*.unity`.
2. Mỗi người có **scene cá nhân** trong `Scenes/Dev/` để thử nghiệm. Không sửa scene của người khác.
3. **Ưu tiên prefab thay vì sửa trực tiếp scene.** Làm tính năng trong prefab riêng, sau đó mới thả vào scene chính. Hai người sửa hai prefab khác nhau sẽ không xung đột.
4. **Luôn commit file `.meta` cùng với asset của nó.** Thiếu `.meta` sẽ làm mất liên kết (missing reference) trên máy người khác. Không đổi tên, di chuyển asset bên ngoài Unity Editor; hãy làm trong cửa sổ Project của Unity.
5. **Không commit**: `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Builds/`, file `.apk`/`.aab`/`.ipa` (đã có trong `.gitignore`).
6. Cài đặt bắt buộc (đã thiết lập, không đổi): *Asset Serialization = Force Text*, *Version Control Mode = Visible Meta Files*.
7. Sau khi `git pull` có thay đổi, hãy để Unity import xong rồi mới bấm Play hoặc sửa tiếp. Kiểm tra Console không có lỗi mới.
8. Trước khi commit, **lưu scene (Ctrl/Cmd + S)** và chắc chắn bạn chỉ commit file bạn thực sự có ý định thay đổi (kiểm tra bằng `git status`). Tránh commit hàng loạt file thay đổi do vô tình (ví dụ scene bị đánh dấu "dirty").

### Git LFS cho file nhị phân lớn

Các định dạng sau được theo dõi bằng Git LFS (cấu hình trong `.gitattributes`):

`*.fbx`, `*.blend`, `*.glb`, `*.png`, `*.jpg`, `*.psd`, `*.wav`, `*.mp3`

- Hạn mức LFS miễn phí của GitHub khoảng 1 GB, vì vậy **đừng commit file nguồn quá lớn** (ví dụ texture 8K, bản `.blend` nặng hàng trăm MB, video).
- Nếu thấy file hiển thị là "pointer" nhỏ thay vì nội dung thật, chạy `git lfs pull`.
- Chưa chắc có cần LFS cho một file hay không: hỏi người phụ trách repo (Thành viên A) trước khi commit.

---

## 5. Quy tắc commit

- Viết thông điệp commit **ngắn gọn, thể mệnh lệnh, bằng tiếng Anh** (để thống nhất với code), tối đa khoảng 70 ký tự cho dòng đầu.
  - Tốt: `Add GrowthStage ScriptableObject`, `Fix slider not updating stage label`
  - Không tốt: `update`, `fix bug`, `asdf`
- Mỗi commit chỉ làm **một việc logic**. Commit thường xuyên thay vì dồn một commit khổng lồ cuối ngày.
- Không commit code đang lỗi biên dịch (Console có lỗi đỏ) lên nhánh dùng chung. Nếu cần lưu tạm, hãy commit trên nhánh cá nhân và ghi `WIP:` ở đầu thông điệp.
- Không commit thông tin nhạy cảm (khóa ký ứng dụng/keystore, mật khẩu, token).

---

## 6. Pull Request và review

### Khi mở PR

- Tiêu đề rõ ràng, ví dụ: `Add tap-to-place for plant prefab`.
- Mô tả ngắn gồm: **làm gì**, **cách kiểm tra**, và ảnh chụp màn hình hoặc video ngắn nếu liên quan đến giao diện hoặc AR.
- Liên kết với task trên GitHub Project (ví dụ `Closes #12`).
- Gán một người review (khác người viết).

### Checklist trước khi yêu cầu review

- [ ] Project mở được, **Console không có lỗi đỏ**
- [ ] Đã thử chạy scene liên quan (trong Editor, hoặc trên điện thoại nếu liên quan AR)
- [ ] Không có file rác (`Library/`, build, file tạm); `.meta` đầy đủ
- [ ] Đã merge `origin/main` vào nhánh và giải quyết xung đột
- [ ] Code có comment ở chỗ khó hiểu, đặt tên rõ nghĩa
- [ ] Nếu thêm asset bên ngoài: đã ghi nguồn và giấy phép vào `docs/asset-log.md`

### Khi review

- Review trong vòng **24 giờ** nếu có thể; PR nhỏ thì review nhanh hơn.
- Bình luận lịch sự, cụ thể, tập trung vào code (không nhắm vào người). Gợi ý cách sửa nếu có thể.
- Cần **ít nhất 1 approval** mới được merge. Người viết PR tự bấm merge sau khi được duyệt, dùng **Squash and merge** để lịch sử `main` gọn.
- Sau khi merge, **xóa nhánh** trên GitHub và cập nhật `main` ở máy của bạn.

---

## 7. Xử lý xung đột (merge conflict)

1. **Đừng hoảng.** Báo trong nhóm chat trước khi xử lý nếu xung đột nằm trong file scene/prefab.
2. Với file **code (`.cs`) và tài liệu**: mở file, tìm các dấu `<<<<<<<`, `=======`, `>>>>>>>`, giữ phần đúng, xóa các dấu, rồi commit.
3. Với file **scene/prefab (`.unity`, `.prefab`)**: rất khó sửa bằng tay. Cách an toàn nhất là **giữ một phiên bản** (của bạn hoặc của `main`) và làm lại phần thay đổi còn lại bằng Unity Editor:
   ```bash
   git checkout --theirs path/to/file.unity   # lấy bản của nhánh đang merge vào
   # hoặc
   git checkout --ours path/to/file.unity     # giữ bản của nhánh hiện tại
   ```
   Sau đó mở Unity và áp dụng lại thay đổi cần thiết.
4. Nếu bị rối, **dừng lại và hỏi**. Đừng dùng `git push --force` lên `main` hoặc nhánh của người khác.

---

## 8. Quy ước viết code C#

- Mỗi class một file; tên file trùng tên class (`PlantView.cs` chứa `PlantView`).
- Đặt tên: `PascalCase` cho class, phương thức, thuộc tính; `camelCase` cho biến cục bộ và tham số; trường private dùng `_camelCase`.
- Dùng `[SerializeField] private` để hiển thị trường trong Inspector thay vì để `public` không cần thiết.
- **Tách logic và giao diện** theo thiết kế MVC của dự án: lớp dữ liệu (Model) không tham chiếu trực tiếp đến UI. Dùng **event** (`OnStageChanged`, `OnHealthChanged`) để View lắng nghe thay vì kiểm tra liên tục trong `Update()`.
- Dữ liệu giai đoạn sinh trưởng và câu hỏi quiz lưu bằng **ScriptableObject**, không viết cứng trong code.
- Không để `Debug.Log` thừa trong bản cuối; xóa code bị comment không dùng.
- Comment bằng tiếng Việt hoặc tiếng Anh đều được, nhưng **thống nhất trong từng file**.

---

## 9. Asset, bản quyền và tài liệu

- Chỉ dùng asset **miễn phí có giấy phép rõ ràng** (CC0, CC-BY, v.v.). Mỗi asset phải được ghi vào `docs/asset-log.md`: tên, URL nguồn, tác giả, giấy phép, số tam giác (triangle).
- Asset yêu cầu ghi nhận tác giả (CC-BY) phải được liệt kê trong màn hình "About" của app.
- Giới hạn tài nguyên theo yêu cầu phi chức năng: mỗi model cây ≤ 10k tam giác.
- File thiết kế (Figma) giữ trên Figma; chỉ xuất ảnh wireframe/sơ đồ cuối cùng vào `docs/design/`.
- Cập nhật `README.md` và tài liệu liên quan khi bạn thay đổi cách chạy hoặc thiết lập dự án.

---

## 10. Quản lý công việc và giao tiếp

- Mọi task nằm trên **GitHub Project board** (cột: *Backlog → In Progress → In Review → Done*). Tự kéo task của mình sang cột phù hợp.
- Mức ưu tiên theo MoSCoW: **Must** làm trước, **Should/Could** chỉ làm khi các mục Must đã chạy được trên điện thoại thật.
- Họp nhóm ngắn mỗi tuần (demo và retrospective), ghi biên bản vào `docs/meeting-notes/`.
- Gặp vấn đề quá **1 giờ** mà chưa giải quyết được: hỏi nhóm. Ghép cặp (pair programming) cho các phần khó như AR hoặc build lên điện thoại.
- Sau mỗi tuần, đảm bảo bản build mới nhất từ `main` chạy được trên ít nhất một điện thoại thật.

---

## 11. Tóm tắt nhanh (cheat sheet)

| Việc cần làm | Lệnh / Hành động |
|---|---|
| Lấy code mới nhất | `git checkout main && git pull` |
| Tạo nhánh mới | `git checkout -b feature/<viet-tat>-<chu-de>` |
| Xem thay đổi | `git status` |
| Thêm và commit | `git add <file>` → `git commit -m "Add ..."` |
| Đẩy nhánh | `git push -u origin <ten-nhanh>` |
| Cập nhật nhánh từ main | `git fetch origin && git merge origin/main` |
| Lấy file LFS | `git lfs pull` |
| Hoàn tác file chưa commit | `git restore <file>` |

**Ba điều quan trọng nhất:** (1) không commit thẳng lên `main`, (2) mỗi lần một người sửa một scene, (3) luôn commit `.meta` cùng asset.