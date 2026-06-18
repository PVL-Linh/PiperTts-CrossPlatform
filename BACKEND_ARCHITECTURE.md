# TtsHub - Tài Liệu Kiến Trúc Backend (Backend Architecture)

Tài liệu này mô tả chi tiết cách thức hoạt động của phần Backend (`TtsHub.Core`), luồng đi của dữ liệu từ khi nhận văn bản cho đến khi phát ra loa, và chức năng của từng file quan trọng trong hệ thống.

---

## 1. Tổng Quan Luồng Xử Lý (TTS Flow)

Khi người dùng nhập văn bản và bấm "Speak", dữ liệu sẽ đi qua các bước sau:

1. **Nhận diện ngôn ngữ (`LanguageDetector`)**: Quét văn bản để tự động chọn ngôn ngữ và giọng đọc phù hợp.
2. **Cắt câu (`TextChunker`)**: Chia đoạn văn bản dài thành các câu ngắn (10-20 chữ) dựa trên dấu câu để tối ưu RAM và cho phép đọc cuốn chiếu (streaming).
3. **Điều phối (`TtsService`)**: Nhận các câu ngắn, gửi từng câu cho Engine xử lý thông qua `IAsyncEnumerable` (luồng bất đồng bộ).
4. **Tổng hợp âm thanh (`Engine`)**: `PiperEngine` hoặc `SupertonicEngine` sẽ biến văn bản thành file âm thanh `.wav`.
5. **Phát âm thanh (`AudioPlayer`)**: Nhận file `.wav`, đưa vào hàng đợi (Queue) và gọi trình phát của hệ điều hành (`aplay` trên Linux) để phát ra loa. File phát xong sẽ bị xóa ngay để giải phóng ổ cứng.

---

## 2. Chi Tiết Các File Cốt Lõi (Core Files)

### 2.1. `TtsService.cs` (Trái tim của hệ thống)
- **Vị trí**: `TtsHub.Core/Services/TtsService.cs`
- **Nhiệm vụ**: Là cầu nối giữa Frontend (UI) và Backend.
- **Hàm quan trọng**:
  - `SynthesizeStreamAsync`: Nhận văn bản, gọi `TextChunker.Split()`, sau đó dùng vòng lặp để gọi Engine tổng hợp từng câu. Nếu có lệnh Hủy (ngắt lời), nó sẽ chủ động ném ra `OperationCanceledException` để báo cho toàn hệ thống biết tiến trình đã bị hủy, ngăn chặn việc báo cáo sai trạng thái.
  - `GetAllVoices` / `DiscoverPiperVoices`: Quét thư mục `LocalModels/piper_voices` để tự động nhận diện và nạp các model ONNX mới tải về.

### 2.2. `AudioPlayer.cs` (Quản lý Loa và Hàng Đợi)
- **Vị trí**: `TtsHub.Core/Services/AudioPlayer.cs`
- **Nhiệm vụ**: Quản lý việc phát âm thanh không bị vấp, chồng chéo.
- **Cơ chế hoạt động**:
  - Sử dụng `ConcurrentQueue<string>` để chứa đường dẫn các file `.wav` nháp.
  - Vòng lặp `RunQueueAsync` liên tục lấy file ra và đưa vào `Process.Start("aplay")`.
  - **Quản lý Tiến trình (Process)**: Mỗi đoạn âm thanh được gán một "chìa khóa" tiến trình riêng (biến `process` cục bộ). Điều này giúp hệ thống có thể "Kill" chính xác âm thanh đang phát khi người dùng bấm ngắt lời, mà không làm chết nhầm các tiến trình âm thanh mới.

### 2.3. Các TTS Engines (`PiperEngine.cs` & `SupertonicEngine.cs`)
- **Vị trí**: `TtsHub.Core/Engines/`
- **`PiperEngine.cs`**:
  - Gọi file thực thi `piper` dưới dạng Subprocess.
  - Truyền văn bản qua luồng `StandardInput` (stdin) và nhận file output `.wav`.
  - Tự động điều chỉnh tham số `--length-scale` để thay đổi tốc độ đọc (Speed).
- **`SupertonicEngine.cs` (Mock Mode)**:
  - Do model thật của Supertone chưa khả dụng nguyên khối, Engine này đang được giả lập (Mock Mode).
  - Nó "mượn" trực tiếp `piper` và các model tiếng Việt/Anh của Piper để phát ra tiếng người thật nhằm mục đích demo giao diện luồng đa ngôn ngữ (chạy model qua ID: 0 cho Anh, 1 cho Việt).

### 2.4. `LanguageDetector.cs` (Trí tuệ nhân tạo nhận diện)
- **Vị trí**: `TtsHub.Core/Services/LanguageDetector.cs`
- **Nhiệm vụ**: Tự động nhận diện ngôn ngữ.
- **Thuật toán**: Quét các ký tự Unicode đặc trưng.
  - Cyrillic (`0x0400` - `0x04FF`) -> Tiếng Nga (`ru`)
  - Chữ Hán / Kana -> Trung, Nhật, Hàn (`zh`, `ja`, `ko`)
  - Ký tự có dấu đặc biệt (œ, ä, ñ) -> Pháp, Đức, Tây Ban Nha (`fr`, `de`, `es`)

### 2.5. `TextChunker.cs` (Tối ưu RAM)
- **Vị trí**: `TtsHub.Core/Services/TextChunker.cs`
- **Nhiệm vụ**: Tách đoạn văn bản 20.000 chữ thành các mảng ngắn.
- **Hoạt động**: Dùng Regex `(?<=[.!?\n])\s+` để tách câu chính xác mà không làm vỡ ngữ pháp. Đảm bảo RAM hệ thống luôn dao động ở mức an toàn (100MB - 200MB) bất kể độ dài văn bản.

---

## 3. Quản Lý Ngắt Lời và Xóa Cache (Interruption & Cache Clearing)

Hệ thống được thiết kế đặc biệt để hỗ trợ thao tác "Bấm phát ngay" liên tục mà không gây lỗi đụng độ:

1. **Nhận lệnh mới**: Khi bấm "Speak" đoạn mới, UI tạo ra một `CancellationToken` mới, đồng thời gửi tín hiệu `Cancel()` cho Token cũ.
2. **AudioPlayer phản ứng**: Hàm `StartStream()` lập tức gọi `Stop()`. Hàm này sẽ xóa rỗng hàng đợi `_chunkQueue`, đồng thời xóa vật lý toàn bộ các file `.wav` chưa kịp đọc trong `/tmp`. Cuối cùng, nó bắn lệnh `.Kill()` vào tiến trình `aplay` đang kêu.
3. **TtsService phản ứng**: Bắt được tín hiệu Cancel, vòng lặp tạo âm thanh lập tức ném lỗi, thoát tiến trình và không tạo thêm bất kỳ file `.wav` rác nào nữa.
4. **An toàn tiến trình (Thread-safe)**: Luồng cũ sẽ tự chết trong im lặng nhờ logic kiểm tra chéo (`if (_cts.Token == token)` trong ViewModels), đảm bảo không ghi đè trạng thái UI hay tắt nhầm loa của luồng mới.

---

## 4. Cấu Trúc File Model Trên Ổ Cứng

Để Backend nhận diện được giọng nói, các file phải được đặt đúng vị trí:
- `LocalModels/piper/piper`: File chạy thực thi của Piper.
- `LocalModels/piper_voices/`: Thư mục chứa các model ONNX. Mỗi giọng cần có 2 file:
  - `[tên_model].onnx` (File dữ liệu mạng nơ-ron - vài chục MB).
  - `[tên_model].onnx.json` (File config chứa thông số ngôn ngữ và sample rate).

**Lưu ý:** Backend dùng chính tên file (ví dụ `vi_VN-vais1000-medium`) để trích xuất ra mã ngôn ngữ `vi` và map vào hệ thống.
