# Coding Conventions

Tài liệu này là quy ước mặc định khi phát triển Bill Split Service. Khi convention mâu thuẫn
với business rule đã được chấp thuận, business rule có ưu tiên cao hơn và convention cần được
cập nhật trong cùng pull request.

## 1. Nguyên tắc chung

- Code và tên kỹ thuật dùng tiếng Anh; tài liệu nghiệp vụ có thể dùng tiếng Việt.
- Ưu tiên code rõ nghĩa hơn comment. Chỉ comment cho quyết định hoặc quy tắc không thể hiện rõ bằng code.
- Không commit secret, connection string production, token, OTP hoặc dữ liệu cá nhân thật.
- Một thay đổi chỉ giải quyết một mục tiêu; không refactor phần không liên quan.
- Bật nullable reference types và xử lý cảnh báo, không dùng `null!` ngoài trường hợp framework yêu cầu.
- Không thêm abstraction hoặc package nếu chưa có nhu cầu thực tế.

## 2. Quy tắc dependency

```text
API ------------> Application <------------ Infrastructure
                       |
                       v
                     Domain

Infrastructure ---------------------------> Domain
```

- `Domain` không tham chiếu project khác, EF Core, ASP.NET hoặc dịch vụ bên ngoài.
- `Application` chỉ tham chiếu `Domain`; khai báo use case và interface cần từ hạ tầng.
- `Infrastructure` triển khai interface của `Application` và chứa EF Core, email, payment provider.
- `API` là composition root: đăng ký DI, middleware, authentication và HTTP endpoints.
- Không truyền `HttpContext`, `DbContext`, EF entity query hoặc provider SDK qua boundary của layer.

## 3. Tổ chức source code

Use case mới trong Application được nhóm theo feature:

```text
Application/
  Features/
    Bills/
      CreateBill/
        CreateBillRequest.cs
        CreateBillResponse.cs
        CreateBillHandler.cs
```

- Một file chứa một public type chính và tên file trùng tên type.
- Interface dùng tiền tố `I`: `IBillRepository`, `IPaymentGateway`.
- Request/response đặt theo hành động: `CreateBillRequest`, `GetBillResponse`.
- Không dùng tên chung chung như `Helper`, `Manager`, `CommonService`, `DataModel`.
- Namespace phải phản ánh đường dẫn thư mục và dùng file-scoped namespace.

## 4. Domain

- Entity bảo vệ invariant qua constructor và method nghiệp vụ; không public setter tùy ý.
- Hành động dùng động từ nghiệp vụ: `Activate`, `RecordPayment`, `Cancel`.
- Không chỉnh trạng thái trực tiếp từ controller hoặc repository.
- Collection navigation được khởi tạo rỗng và không trả về `null`.
- Enum có giá trị số tường minh, bắt đầu từ `1`; không đổi giá trị đã lưu trong database.
- Quy tắc cần transaction hoặc giao tiếp bên ngoài thuộc Application/Infrastructure, không thuộc entity.

Ví dụ đúng:

```csharp
split.RecordPayment(amount, paidByMemberId);
bill.RefreshPaymentStatus();
```

Không làm:

```csharp
split.Status = BillSplitStatus.Paid;
```

## 5. Tiền và thời gian

- Dùng `decimal`, không dùng `float` hoặc `double` cho tiền.
- Database hiện dùng `decimal(18,2)`. Mọi phép làm tròn đi qua calculator/domain rule chung.
- Luôn lưu kèm mã tiền tệ ISO viết hoa, ví dụ `VND`, `USD`.
- Tổng các phần chia phải bằng chính xác tổng hóa đơn trước khi publish/activate.
- Phần dư do làm tròn được phân bổ xác định, không phụ thuộc thứ tự từ database.
- Dùng `DateTimeOffset` và hậu tố `Utc` cho timestamp; dùng `DateOnly` cho ngày không có múi giờ.
- Không dùng `DateTime.Now` trong business logic. Logic phụ thuộc thời gian phải nhận clock abstraction.

## 6. Application

- Mỗi handler/service xử lý một use case và không chứa chi tiết HTTP hoặc EF Core.
- Dependency được truyền qua constructor; không dùng service locator.
- Method có I/O phải async và nhận `CancellationToken` ở tham số cuối.
- Không thêm hậu tố `Async` cho interface/type; method async phải có hậu tố `Async`.
- `IReadRepository<TEntity>` dùng cho query chỉ đọc; `IRepository<TEntity>` bổ sung thao tác ghi.
- Hai repository generic chỉ dùng cho aggregate root.
- Repository đặc thù kế thừa generic repository và bổ sung query theo ngôn ngữ nghiệp vụ.
- Repository trả về domain entity hoặc projection rõ ràng, không trả `IQueryable` ra Application.
- Repository không gọi `SaveChanges`; use case commit qua `IUnitOfWork`.
- Gọi `IUnitOfWork.SaveChangesAsync` một lần tại cuối transaction của use case.
- Validation input nằm ở boundary; invariant quan trọng vẫn phải được kiểm tra trong Domain.

### Generic repository

Chỉ các type triển khai `IAggregateRoot` mới được dùng với `IRepository<TEntity>`. Không thêm
`BillSplit` hoặc `Payment` vào generic repository chỉ để update nhanh; chúng thuộc aggregate `Bill`.

```csharp
public interface IBillRepository : IRepository<Bill>
{
    Task<Bill?> GetWithSplitsByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
```

- `GetByIdAsync` là query chỉ đọc và không tracking. Dùng `GetByIdForUpdateAsync` khi aggregate sẽ bị thay đổi.
- Filter, include và sort có thể đóng gói trong `Specification<TEntity>` để tái sử dụng mà không lộ `IQueryable`.
- Danh sách public phải dùng `ListPageAsync` và `PageRequest`; page size tối đa là `200`.
- Specification dùng cho pagination bắt buộc khai báo `ApplyOrderBy` hoặc `ApplyOrderByDescending`.
- Query phức tạp, projection hoặc báo cáo phải có read service/repository đặc thù với tên rõ nghĩa.
- Không mở rộng generic repository thành một API truy vấn tổng quát bằng `IQueryable` hoặc chuỗi include.
- Specification mặc định dùng no-tracking. Chỉ gọi `UseTracking()` trong specification phục vụ command.

### Unit of Work

Luồng chỉ có một lần ghi dữ liệu dùng:

```csharp
await billRepository.AddAsync(bill, cancellationToken);
await unitOfWork.SaveChangesAsync(cancellationToken);
```

Luồng cần transaction tường minh dùng:

```csharp
await unitOfWork.ExecuteInTransactionAsync(
    async token =>
    {
        await billRepository.AddAsync(bill, token);
        await auditRepository.AddAsync(audit, token);
    },
    cancellationToken);
```

`ExecuteInTransactionAsync` tự gọi `SaveChangesAsync` trước khi commit. Không gọi save thêm bên
trong delegate. SQL execution strategy có thể chạy delegate nhiều hơn một lần, vì vậy delegate
chỉ được chứa database work có thể retry; gửi email, gọi payment provider và publish message phải
thực hiện qua Outbox hoặc sau khi transaction thành công.

- Isolation mặc định là `ReadCommitted`; chỉ truyền isolation level khác khi use case có lý do nghiệp vụ rõ ràng.
- Transaction gọi lồng nhau tham gia transaction hiện tại. Chỉ transaction ngoài cùng được save và commit.
- Không chạy song song nhiều repository operation trên cùng một scope vì `DbContext` không thread-safe.

## 7. API

- Controller phải kế thừa `AbstractApiAsyncController` hoặc generic variant của nó.
- Controller chỉ map HTTP request sang use case và map kết quả; không chứa business logic.
- Route dùng danh từ số nhiều, chữ thường và kebab-case: `/api/bills/{billId}/manual-payments`.
- Dùng HTTP status đúng ngữ nghĩa: `200`, `201`, `204`, `400`, `401`, `403`, `404`, `409`.
- Response công khai dùng DTO và `ApiResponse<T>`; không serialize trực tiếp domain entity.
- Validation lỗi đầu vào phải đi qua ModelState/abstract controller. Không tự tạo format lỗi khác.
- Không catch `Exception` trong controller. Lỗi ngoài dự kiến đi qua global exception handler.
- Không đưa exception message, stack trace, secret hoặc provider payload nhạy cảm ra response production.

Controller mẫu:

```csharp
[Route("api/bills")]
public sealed class CreateBillController : AbstractApiAsyncController
{
    [HttpPost]
    public Task<ActionResult<ApiResponse<CreateBillResponse>>> CreateAsync(
        CreateBillRequest request,
        CancellationToken cancellationToken) =>
        HandleRequestAsync(request, ExecuteCoreAsync, cancellationToken);
}
```

### Authentication và authorization

- API policy xác minh role hệ thống; handler vẫn phải kiểm tra quyền theo resource như Bill Owner, Bill Member hoặc Group Owner.
- Không tin role, member ID hoặc ownership do client gửi lên. Actor ID phải lấy từ identity đã xác thực.
- Tài khoản `Blocked` hoặc `Deleted` phải bị từ chối ngay cả khi session chưa hết hạn.
- Thay đổi role, khóa/mở khóa user phải qua use case quản trị, chống tự khóa/tự hạ quyền và ghi audit log.
- Administrator đầu tiên chỉ được bootstrap bằng email đã xác minh từ cấu hình ngoài source code.

## 8. EF Core và database

- Mỗi entity có một `IEntityTypeConfiguration<T>` riêng.
- Tên bảng số nhiều; khóa ngoại dùng `{Entity}Id`; index unique phải phản ánh business rule.
- Khai báo rõ precision, max length, enum conversion và delete behavior.
- Không dùng cascade delete cho dữ liệu tài chính hoặc quan hệ có lịch sử cần giữ lại.
- Migration đặt tên theo mục đích, ví dụ `AddPaymentProviderReference`, không dùng `UpdateDb`.
- Không chỉnh tay migration đã chạy trên môi trường dùng chung; tạo migration bù.
- Query chỉ đọc nên dùng `AsNoTracking`; tránh N+1 và chỉ `Include` dữ liệu use case cần.
- `DbContext`, repositories và `UnitOfWork` phải có cùng scoped lifetime trong một request.
- Không tạo DbContext mới bên trong repository hoặc Unit of Work.
- Payment callback phải idempotent và có unique constraint theo provider transaction ID.

## 9. Thanh toán và bảo mật

- Frontend không có quyền tự xác nhận giao dịch online là thành công.
- Chỉ cập nhật `Paid` sau khi callback/webhook được xác minh hoặc owner xác nhận thủ công có audit.
- Mọi webhook phải kiểm tra chữ ký, amount, currency và chống xử lý trùng.
- Không ghi OTP gốc, token, authorization header hoặc payment secret vào log.
- Log dùng structured logging và có `TraceId`, entity ID; tránh ghi toàn bộ request body nhạy cảm.
- Thao tác tài chính phải chạy trong transaction và tạo audit record.

## 10. Error handling

- Input không hợp lệ: `400 Bad Request`.
- Không tìm thấy resource: `404 Not Found`.
- Resource đang ở trạng thái không cho phép thao tác hoặc xung đột idempotency: `409 Conflict`.
- Không dùng exception cho flow thành công/thất bại thông thường khi use case có thể biểu diễn rõ kết quả.
- Domain exception không được phụ thuộc HTTP status; mapping sang HTTP đặt tại API.
- Error code ổn định và dùng PascalCase, ví dụ `BillNotFound`, `PaymentAlreadyProcessed`.

## 11. Testing

- Domain/Application dùng unit test; Infrastructure dùng integration test với database thật hoặc container.
- Tên test theo mẫu `Method_Scenario_ExpectedResult`.
- Test theo Arrange, Act, Assert và chỉ kiểm tra một hành vi chính.
- Business rule về tiền phải test cả số chia hết, có phần dư, số lớn và input không hợp lệ.
- Payment phải test duplicate callback, partial payment, overpayment và concurrent processing.
- Bug fix phải có regression test trước hoặc trong cùng thay đổi.
- Test không phụ thuộc thứ tự chạy, thời gian hệ thống, network thật hoặc dữ liệu test khác.

## 12. Definition of Done cho code

Trước khi merge:

```powershell
dotnet build BillSplitService.slnx
dotnet test BillSplitService.slnx
```

- Build không có error hoặc warning mới.
- Test mới bao phủ business rule thay đổi.
- Migration và database constraint được thêm nếu model persistence thay đổi.
- API contract/user story và tài liệu được cập nhật nếu hành vi công khai thay đổi.
- Không còn secret, code tạm, endpoint debug hoặc dữ liệu cá nhân trong diff.
