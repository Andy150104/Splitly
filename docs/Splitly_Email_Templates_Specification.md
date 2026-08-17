# Splitly — Email Templates & Specification Guide

## 1. Tổng Quan Hệ Thống Gửi Email (Email System Architecture)

Hệ thống Splitly sử dụng mô hình **Transactional Outbox Pattern** cho Email:
- Khi có sự kiện xảy ra (Publish bill, Webhook thu tiền, Thêm member...), Backend ghi một dòng ghi nhận công việc vào bảng CSDL `EmailJobs` với trạng thái `Pending`.
- Khung dịch vụ ngầm `EmailJobWorker` quét bảng `EmailJobs` mỗi 10 giây, tự động render template HTML tương ứng và gửi qua SMTP (Gmail / SendGrid / Amazon SES).

```text
[Sự Kiện Nghiệp Vụ] ──► [Lưu DB: EmailJobs (Pending)] ──► [EmailJobWorker (Mỗi 10s)] ──► [Gửi SMTP Mail (Sent)]
```

---

## 2. Danh Sách Chi Tiết 6 Mẫu Email (Email Templates Specification)

---

### Mẫu 1: Email Xác Nhận Thanh Toán Thành Công (`PaymentConfirmation`) 🌟 [MỚI FIX]

- **Điều kiện kích hoạt (Trigger)**:
  1. Khi cổng **PayOS bắn Webhook** thông báo thành viên B đã quét QR / chuyển khoản thành công.
  2. Khi Owner A ghi nhận thanh toán thủ công (`POST /api/bills/{id}/members/{memberId}/manual-payments`).
- **Tiêu đề (Subject)**: `Payment confirmed: {BillTitle}` *(Ví dụ: Payment confirmed: Lẩu Haidilao)*
- **Mã HTML Template**:
```html
<!doctype html>
<html>
<body style="font-family:Arial,sans-serif;color:#1f2937;line-height:1.5">
  <div style="max-width:620px;margin:0 auto;padding:24px;border:1px solid #e5e7eb;border-radius:12px">
    <h2 style="color:#059669;margin-bottom:8px">✓ Payment Confirmed</h2>
    <p>Hi {MemberName}, your payment for <strong>{BillTitle}</strong> has been successfully received!</p>
    
    <div style="background:#f3f4f6;padding:16px;border-radius:8px;margin:16px 0">
      <p style="margin:4px 0"><strong>Amount Paid:</strong> {AmountText} VND</p>
      <p style="margin:4px 0"><strong>Payment Method:</strong> {PaymentMethod}</p>
      <p style="margin:4px 0"><strong>Date:</strong> {PaidAtUtc}</p>
    </div>

    <p style="margin-top:20px">
      <a href="{BillUrl}" style="display:inline-block;padding:10px 16px;background:#059669;color:white;text-decoration:none;border-radius:6px">View Updated Bill</a>
    </p>
  </div>
</body>
</html>
```

---

### Mẫu 2: Email Yêu Cầu Thanh Toán PayOS (`PaymentRequest`)

- **Điều kiện kích hoạt (Trigger)**: Khi Owner A hoàn tất Bước 4 và bấm **Phát hành Hóa đơn** (`Publish Bill`).
- **Tiêu đề (Subject)**: `Payment request: {BillTitle}`
- **Mã HTML Template**:
```html
<!doctype html>
<html>
<body style="font-family:Arial,sans-serif;color:#1f2937;line-height:1.5">
  <div style="max-width:620px;margin:0 auto;padding:24px">
    <h2 style="margin-bottom:8px">{BillTitle}</h2>
    <p>Hi {MemberName}, you need to pay <strong>{AmountText} VND</strong>.</p>
    <p>Scan this PayOS/VietQR payment code with your banking app:</p>
    
    <!-- MÃ QR PAYOS NHÚNG TRỰC TIẾP TRONG MAIL -->
    <p style="text-align:center;margin:24px 0">
      <img src="{QrImageUrl}" alt="PayOS VietQR payment code" width="360" style="max-width:100%;height:auto" />
    </p>
    
    <p><strong>Transfer content:</strong> {PaymentCode}</p>
    
    <!-- NÚT BẤM MỞ TRANG CHECKOUT PAYOS -->
    <p style="margin:24px 0">
      <a href="{PaymentUrl}" style="display:inline-block;padding:12px 18px;background:#111827;color:white;text-decoration:none;border-radius:8px">Open PayOS checkout</a>
    </p>
    
    <p>Use this QR or checkout link so PayOS can notify Splitly after payment and your bill status can update automatically.</p>
    <p><a href="{BillUrl}">Open bill details</a></p>
  </div>
</body>
</html>
```

---

### Mẫu 3: Email Nhắc Nhở Thanh Toán (`PaymentReminder`)

- **Điều kiện kích hoạt (Trigger)**: Khi Owner A bấm nút **"Gửi nhắc nhở"** (`POST /api/bills/{billId}/reminders`).
- **Tiêu đề (Subject)**: `Payment reminder: {BillTitle}`
- **Nội dung**: Giống Mẫu 2, đính kèm mã QR PayOS nhúng sẵn và nút checkout PayOS để người nợ bấm trả tiền ngay.

---

### Mẫu 4: Email Mời Tham Gia Hóa Đơn (`BillInvitation`)

- **Điều kiện kích hoạt (Trigger)**: Khi Owner A thêm địa chỉ email của thành viên **chưa có tài khoản trên Splitly**.
- **Tiêu đề (Subject)**: `Bill invitation: {BillTitle}`
- **Nội dung Văn Bản**:
  `You were added to {BillTitle}. View it at http://localhost:3000/bills/{BillId}.`

---

### Mẫu 5: Email Mời Vào Nhóm Chi Tiêu (`GroupInvitation`)

- **Điều kiện kích hoạt (Trigger)**: Khi thêm thành viên mới vào Nhóm (`ExpenseGroup`).
- **Tiêu đề (Subject)**: `Invitation to {GroupName}`
- **Nội dung Văn Bản**:
  `You were invited to {GroupName}. Sign in at http://localhost:3000/login.`

---

### Mẫu 6: Email Thông Báo Hủy Hóa Đơn (`BillCancelled`)

- **Điều kiện kích hoạt (Trigger)**: Khi Owner A hủy hóa đơn.
- **Tiêu đề (Subject)**: `Bill cancelled: {BillTitle}`
- **Nội dung Văn Bản**:
  `The bill {BillTitle} was cancelled.`

---

## 3. Bảng Tóm Tắt Biến Động (Placeholders Mapping)

| Biến Template | Ý Nghĩa / Dữ Liệu | Ví Dụ Trị |
|---|---|---|
| `{BillTitle}` | Tên của hóa đơn | "HaidiLao buffet tháng 8" |
| `{MemberName}` | Tên hiển thị của thành viên | "Nguyễn Văn B" |
| `{AmountText}` | Số tiền được định dạng theo VNĐ | "150.000" |
| `{QrImageUrl}` | Link ảnh mã QR PayOS/VietQR | `https://img.vietqr.io/image/970436-...` |
| `{PaymentUrl}` | Link thanh toán trực tiếp của PayOS | `https://payos.vn/checkout/12345` |
| `{PaymentCode}` | Mã nội dung chuyển khoản | `SL12345678` |
| `{PaymentMethod}` | Phương thức thanh toán | `"PayOS"` / `"Cash"` |
| `{PaidAtUtc}` | Thời gian thanh toán | `2026-08-09 12:45:00 UTC` |
| `{BillUrl}` | Link xem chi tiết trên Frontend | `http://localhost:3000/bills/b07341ea-...` |
