# Splitly FE - Tự động tra cứu tên chủ tài khoản ngân hàng

## 1. Mục tiêu

Khi người dùng chọn ngân hàng và nhập số tài khoản, FE gọi backend để tra cứu tên chủ tài khoản.
Nếu tra cứu thành công, FE tự động điền `accountHolderName` và không cho sửa thủ công đối với
ngân hàng có hỗ trợ lookup.

`accountHolderName` là tên người thụ hưởng do ngân hàng/VietQR trả về, không phải tên hồ sơ Splitly.

## 2. Trạng thái triển khai hiện tại

### API đã có

```http
GET /api/vietqr/banks
Authorization: Bearer <JWE access token>
```

Mỗi ngân hàng có các trường quan trọng:

```json
{
  "name": "Ngân hàng TMCP Ngoại thương Việt Nam",
  "code": "VCB",
  "bin": "970436",
  "shortName": "Vietcombank",
  "logo": "https://...",
  "transferSupported": true,
  "lookupSupported": true
}
```

FE chỉ bật tự động tra cứu khi `lookupSupported === true`.

### API tra cứu tên chủ tài khoản

Endpoint đã được triển khai trong backend:

```http
POST /api/vietqr/account-lookup
Authorization: Bearer <JWE access token>
Content-Type: application/json
```

Request:

```json
{
  "bankBin": "970436",
  "accountNumber": "1027464105"
}
```

Response thành công:

```json
{
  "success": true,
  "message": null,
  "data": {
    "bankBin": "970436",
    "bankCode": "VCB",
    "bankName": "Vietcombank",
    "accountNumber": "1027464105",
    "accountName": "TRAN DUY ANH",
    "verified": true
  },
  "errors": [],
  "traceId": "..."
}
```

Backend sẽ gọi VietQR `POST /v2/lookup` bằng credential chỉ lưu trên server. FE không được gọi
VietQR trực tiếp và không được chứa `x-client-id` hoặc `x-api-key` trong biến `NEXT_PUBLIC_*`.

## 3. Luồng FE

1. Tải danh sách ngân hàng bằng `GET /api/vietqr/banks`.
2. Người dùng chọn một ngân hàng.
3. Người dùng nhập số tài khoản.
4. FE chuẩn hóa số tài khoản bằng cách loại bỏ khoảng trắng.
5. Khi đủ điều kiện, FE debounce 500-700 ms rồi gọi `/api/vietqr/account-lookup`.
6. Trong lúc gọi API, hiển thị loading trong ô tên chủ tài khoản.
7. Thành công: điền `data.accountName`, đặt field thành read-only và đánh dấu đã xác minh.
8. Thất bại: xóa tên cũ, hiển thị lỗi ngay dưới số tài khoản và không cho lưu dữ liệu sai.
9. Khi đổi ngân hàng hoặc sửa số tài khoản, phải xóa ngay kết quả lookup trước đó và lookup lại.

Không gọi lookup khi:

- Chưa chọn ngân hàng.
- `lookupSupported === false`.
- Số tài khoản ngắn hơn 6 hoặc dài hơn 19 ký tự.
- Số tài khoản chứa ký tự không hợp lệ đối với API lookup.

## 4. Trạng thái UI đề xuất

```ts
type AccountLookupState =
  | { status: "idle" }
  | { status: "loading" }
  | { status: "verified"; accountName: string }
  | { status: "unsupported" }
  | { status: "error"; message: string };
```

Quy tắc hiển thị:

| Trạng thái | Ô tên chủ tài khoản | Nút Lưu |
|---|---|---|
| `idle` | Trống, read-only | Disable |
| `loading` | Hiển thị đang kiểm tra | Disable |
| `verified` | Hiện tên ngân hàng trả về | Enable |
| `unsupported` | Hiện cảnh báo ngân hàng chưa hỗ trợ xác minh | Disable |
| `error` | Trống và hiện lỗi | Disable |

Không cho lưu bằng nhập tay nếu ngân hàng không hỗ trợ lookup hoặc lookup thất bại. Điều này giảm
rủi ro chuyển tiền sai người.

## 5. Chống race condition

FE phải hủy request cũ hoặc bỏ qua response cũ. Ví dụ người dùng nhập `1027`, sau đó nhập tiếp
`1027464105`; response của request trước không được ghi đè response mới.

```ts
let lookupSequence = 0;

async function lookupAccount(bankBin: string, accountNumber: string) {
  const sequence = ++lookupSequence;

  const response = await api.post("/api/vietqr/account-lookup", {
    bankBin,
    accountNumber: accountNumber.replace(/\s+/g, ""),
  });

  if (sequence !== lookupSequence) return;
  setLookupState({
    status: "verified",
    accountName: response.data.data.accountName,
  });
}
```

Khi component unmount hoặc input thay đổi, nên dùng thêm `AbortController` để hủy request đang chạy.

## 6. Lưu payout account

API hiện tại:

```http
POST /api/payout-accounts
```

Payload tương thích hiện tại:

```json
{
  "bankBin": "970436",
  "accountNumber": "1027464105",
  "isDefault": true
}
```

FE hiển thị `accountName` từ response lookup nhưng không gửi tên này trong request lưu. Backend lookup
lại khi lưu và dùng kết quả provider làm `accountHolderName`. Việc lookup trên FE chỉ phục vụ UX;
việc xác minh trên backend mới là kiểm soát bảo mật.

## 7. Xử lý lỗi

FE xử lý tối thiểu các mã lỗi sau khi backend bổ sung endpoint:

| Error code | Cách hiển thị |
|---|---|
| `InvalidBankBin` | Ngân hàng không hợp lệ, yêu cầu chọn lại |
| `InvalidAccountNumber` | Số tài khoản không đúng định dạng |
| `BankLookupUnsupported` | Ngân hàng chưa hỗ trợ tự động tra cứu |
| `AccountNotFound` | Không tìm thấy tài khoản, yêu cầu kiểm tra lại |
| `AccountLookupRateLimited` | Thử lại sau, không gọi liên tục |
| `AccountLookupUnavailable` | Dịch vụ xác minh tạm thời gián đoạn |

Không hiển thị lỗi kỹ thuật, API key, provider payload hoặc stack trace cho người dùng.

## 8. Acceptance criteria

- Chọn ngân hàng có `lookupSupported: true` và nhập số tài khoản hợp lệ sẽ tự điền tên chủ tài khoản.
- Tên tự điền là read-only và được chuẩn hóa theo response backend.
- Đổi ngân hàng hoặc số tài khoản sẽ xóa tên đã lookup trước đó.
- Không có response cũ nào được ghi đè dữ liệu của input mới.
- Không thể bấm Lưu khi lookup đang chạy hoặc thất bại.
- FE không chứa credential VietQR.
- Backend lookup lại trước khi đánh dấu payout account là `Verified`.
