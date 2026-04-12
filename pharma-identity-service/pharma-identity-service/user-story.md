# Pharmacity — User Stories
### Kafka + Apache Flink Features

---

## 📦 Feature 1: Theo dõi đơn hàng real-time

### User Story
```
AS A     khách hàng
I WANT   theo dõi trạng thái đơn hàng theo thời gian thực
SO THAT  tôi biết đơn hàng đang ở bước nào mà không cần refresh trang
```

### Acceptance Criteria

**AC1 — Hiển thị trạng thái đơn hàng**
```
GIVEN  khách hàng đã đặt đơn hàng thành công
WHEN   trạng thái đơn hàng thay đổi
THEN   UI cập nhật tự động trong vòng 3 giây
       không cần refresh trang
```

**AC2 — Các trạng thái hợp lệ**
```
GIVEN  một đơn hàng tồn tại trong hệ thống
THEN   đơn hàng phải đi qua đúng thứ tự:

       Chờ xác nhận
            ↓
       Đang chuẩn bị hàng
            ↓
       Đang giao hàng
            ↓
       Giao thành công / Giao thất bại
```

**AC3 — Thông báo push**
```
GIVEN  khách hàng đã bật thông báo
WHEN   đơn hàng chuyển sang "Đang giao hàng"
THEN   khách hàng nhận push notification trong vòng 5 giây
       nội dung: "Đơn hàng #[ID] đang được giao đến bạn"
```

**AC4 — Giao thất bại**
```
GIVEN  đơn hàng ở trạng thái "Đang giao hàng"
WHEN   shipper cập nhật "Giao thất bại"
THEN   khách hàng nhận thông báo trong vòng 5 giây
       hệ thống tự động tạo yêu cầu giao lại
```

---

## 💊 Feature 2: Phát hiện thuốc sắp hết hàng real-time

### User Story
```
AS A     quản lý cửa hàng
I WANT   nhận cảnh báo ngay khi thuốc sắp hết hàng
SO THAT  tôi có thể đặt hàng bổ sung kịp thời
         tránh tình trạng hết thuốc ảnh hưởng khách hàng
```

### Acceptance Criteria

**AC1 — Ngưỡng cảnh báo**
```
GIVEN  mỗi loại thuốc có ngưỡng tồn kho tối thiểu
WHEN   số lượng tồn kho <= ngưỡng tối thiểu
THEN   hệ thống gửi cảnh báo đến quản lý trong vòng 10 giây

Ngưỡng mặc định:
  Thuốc thông thường : 20 hộp
  Thuốc cần kê đơn  : 10 hộp
  Thuốc đặc trị     : 5 hộp
```

**AC2 — Cảnh báo không spam**
```
GIVEN  thuốc A đã được cảnh báo hết hàng
WHEN   chưa có nhập hàng mới
THEN   hệ thống KHÔNG gửi cảnh báo lặp lại trong vòng 24 giờ
```

**AC3 — Nội dung cảnh báo**
```
GIVEN  hệ thống phát hiện thuốc sắp hết
THEN   cảnh báo phải bao gồm:
       - Tên thuốc
       - Số lượng tồn kho hiện tại
       - Ngưỡng tối thiểu
       - Lần nhập hàng gần nhất
       - Nút "Đặt hàng ngay"
```

**AC4 — Phát hiện mua đột biến**
```
GIVEN  một loại thuốc đang có tồn kho bình thường
WHEN   số lượng bán ra tăng đột biến > 200%
       so với trung bình 7 ngày trước trong vòng 30 phút
THEN   hệ thống cảnh báo sớm "Nguy cơ hết hàng"
       dù chưa chạm ngưỡng tối thiểu
```

---

## ⏰ Feature 3: Cảnh báo thuốc gần hết hạn sử dụng

### User Story
```
AS A     dược sĩ / nhân viên cửa hàng
I WANT   nhận cảnh báo khi thuốc sắp hết hạn sử dụng
SO THAT  tôi có thể xử lý kịp thời
         tránh bán thuốc hết hạn cho khách hàng
```

### Acceptance Criteria

**AC1 — Cảnh báo theo mốc thời gian**
```
GIVEN  thuốc có ngày hết hạn trong hệ thống
THEN   hệ thống gửi cảnh báo tự động theo các mốc:

       Còn 90 ngày → LOW      "Cân nhắc giảm giá để đẩy hàng"
       Còn 30 ngày → MEDIUM   "Cần xử lý trong tháng này"
       Còn 7 ngày  → HIGH     "Cần xử lý ngay hôm nay"
       Hết hạn     → CRITICAL "Không được bán — cần tiêu hủy"
```

**AC2 — Tự động khóa sản phẩm hết hạn**
```
GIVEN  thuốc đã hết hạn sử dụng
WHEN   hệ thống phát hiện
THEN   sản phẩm bị khóa khỏi hệ thống bán hàng trong vòng 1 phút
       không thể thêm vào giỏ hàng
       hiển thị badge "Hết hạn" trên màn hình quản lý
```

**AC3 — Nội dung cảnh báo**
```
GIVEN  hệ thống phát hiện thuốc sắp hết hạn
THEN   cảnh báo phải bao gồm:
       - Tên thuốc + mã SKU
       - Ngày hết hạn
       - Số lượng tồn kho còn lại
       - Mức độ cảnh báo (LOW / MEDIUM / HIGH / CRITICAL)
       - Đề xuất hành động
```

**AC4 — Không cảnh báo trùng lặp**
```
GIVEN  thuốc A đã được cảnh báo ở mức MEDIUM
WHEN   hệ thống chạy lại lần sau
THEN   KHÔNG gửi lại cảnh báo MEDIUM đã gửi rồi
       Chỉ gửi khi leo thang lên mức HIGH hoặc CRITICAL
```