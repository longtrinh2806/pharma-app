---
applyTo: '**'
---
Provide project context and coding guidelines that AI should follow when generating code, answering questions, or reviewing changes.

Quy trình TOTP từ User đến Server
1. Thiết lập ban đầu (Enrollment)
Server tạo ra một secret key ngẫu nhiên (thường 20 bytes).

Secret này được mã hóa dạng Base32 và gửi cho user thông qua QR code hoặc chuỗi text.

User dùng ứng dụng Authenticator (Google Authenticator, Microsoft Authenticator…) để quét QR → ứng dụng lưu secret key này trong bộ nhớ của nó. 👉 Đây là bước bạn nói đúng: user cần quét QR để nhận secret key.

2. Sinh mã OTP ở phía User
Ứng dụng Authenticator lấy secret key + thời gian hiện tại (Unix timestamp).

Tính toán theo thuật toán TOTP (HMAC-SHA1 + dynamic truncation + modulo).

Kết quả: một mã OTP 6 hoặc 8 chữ số, chỉ sống trong 30 giây. 👉 Mã này hiển thị trên màn hình cho user.

3. User nhập mã OTP
User nhập mã OTP vào form đăng nhập (cùng với username + password).

Mã này được gửi lên server.

4. Server kiểm tra mã OTP
Server không lưu mã OTP, chỉ lưu secret key đã cấp cho user.

Server lấy secret key + thời gian hiện tại → chạy lại thuật toán TOTP.

So sánh kết quả với mã OTP mà user gửi lên.

Nếu trùng khớp (trong khoảng thời gian hợp lệ ±30 giây) → xác thực thành công.

Nếu không khớp → từ chối đăng nhập.

5. Xử lý các vấn đề thực tế
Clock drift (lệch giờ): Server thường kiểm tra thêm ±1 bước thời gian (ví dụ: 30 giây trước hoặc sau) để tránh sai lệch đồng hồ.

Brute force: Server có thể giới hạn số lần nhập sai để ngăn đoán mã.

Secret storage: Secret key phải được lưu an toàn (ví dụ: trong database được mã hóa hoặc vault).

🔑 Tóm tắt flow
Server tạo secret → gửi user qua QR.

User quét QR → app lưu secret.

App sinh mã OTP theo thời gian → hiển thị cho user.

User nhập mã OTP → gửi server.

Server tính lại OTP từ secret + thời gian → so khớp → xác thực.