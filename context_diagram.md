# Sơ đồ ngữ cảnh hệ thống (System Context Diagram)

Tài liệu này mô tả sơ đồ ngữ cảnh (DFD Level 0) của **Hệ Thống Quản Lý Bán Hàng Northwind** theo mô hình Client-Server. Sơ đồ này xác định ranh giới hệ thống, các tác nhân bên ngoài (Actors) và luồng trao đổi thông tin chính với hệ thống.

---

## 1. Sơ đồ ngữ cảnh (Mermaid Diagram)

```mermaid
graph TD
    %% Định nghĩa các Tác nhân ngoài
    Admin["👤 Admin (Quản trị viên)"]
    User["👥 User (Khách hàng)"]

    %% Ranh giới Hệ thống
    subgraph System Boundary ["HỆ THỐNG QUẢN LÝ BÁN HÀNG NORTHWIND"]
        App["💻 Ứng dụng Client-Server <br/> (WPF Client + ASP.NET Core API)"]
    end

    %% Luồng dữ liệu của Admin
    Admin -->|"1. Đăng nhập (Username/Password)"| App
    Admin -->|"2. Truy vấn dữ liệu (User, Sản phẩm, Đơn hàng...)"| App
    Admin -->|"3. Yêu cầu khóa / mở khóa tài khoản"| App
    Admin -->|"4. Yêu cầu đổi Role (Admin <=> User)"| App
    Admin -->|"5. Thao tác CRUD Sản phẩm & Cập nhật đơn hàng"| App
    Admin -->|"6. Xem báo cáo doanh thu & dashboard"| App

    App -->|"a. Trả về Token JWT & Quyền hạn Admin"| Admin
    App -->|"b. Danh sách & Chi tiết dữ liệu quản trị"| Admin
    App -->|"c. Kết quả thực thi (Thành công / Lỗi)"| Admin
    App -->|"d. Dữ liệu báo cáo số liệu & Biểu đồ doanh thu"| Admin

    %% Luồng dữ liệu của User
    User -->|"1. Đăng ký & Đăng nhập tài khoản"| App
    User -->|"2. Xem & Lọc sản phẩm theo danh mục"| App
    User -->|"3. Quản lý giỏ hàng (Thêm/Sửa/Xóa)"| App
    User -->|"4. Yêu cầu Đặt hàng (Checkout)"| App
    User -->|"5. Xem lịch sử & Gửi yêu cầu Hủy đơn hàng"| App
    User -->|"6. Yêu cầu tự Đổi mật khẩu cá nhân"| App

    App -->|"a. Trả về Token JWT & Quyền hạn User"| User
    App -->|"b. Danh sách sản phẩm, danh mục & chi tiết"| User
    App -->|"c. Trạng thái giỏ hàng & Số lượng mặt hàng (Badge)"| User
    App -->|"d. Xác nhận đơn hàng & Lịch sử giao dịch"| User
    App -->|"e. Kết quả thao tác & Đổi mật khẩu thành công"| User
```

---

## 2. Mô tả các dòng dữ liệu (Data Flows)

### 2.1. Tác nhân: Admin (Quản trị viên)

| Dòng dữ liệu vào (Inputs to System) | Dòng dữ liệu ra (Outputs to Admin) | Mô tả chi tiết |
| :--- | :--- | :--- |
| **Yêu cầu đăng nhập** | **Token JWT & Quyền Admin** | Admin gửi thông tin xác thực để lấy Token bảo mật sử dụng cho các yêu cầu sau. |
| **Yêu cầu khóa / mở khóa tài khoản** | **Kết quả thực thi (Thành công/Thất bại)** | Admin thay đổi trạng thái hoạt động (`IsActive`) của các tài khoản người dùng khác. |
| **Yêu cầu đổi Role** | **Kết quả thực thi (Thành công/Thất bại)** | Admin nâng quyền hoặc hạ quyền một tài khoản (`Admin` <-> `User`). |
| **Thao tác CRUD Sản phẩm & Đơn hàng**| **Thông tin cập nhật & Phản hồi thành công**| Thêm/Sửa/Xóa sản phẩm, xử lý thông tin đơn hàng của khách hàng. |
| **Yêu cầu xem thống kê** | **Dữ liệu báo cáo & Biểu đồ** | Hệ thống truy xuất doanh thu, số lượng đơn hàng, biểu đồ tăng trưởng để hiển thị. |

### 2.2. Tác nhân: User (Khách hàng)

| Dòng dữ liệu vào (Inputs to System) | Dòng dữ liệu ra (Outputs to User) | Mô tả chi tiết |
| :--- | :--- | :--- |
| **Đăng ký / Đăng nhập** | **Token JWT & Quyền User** | Khách hàng tạo tài khoản mới hoặc đăng nhập tài khoản hiện tại. |
| **Xem & Lọc sản phẩm** | **Danh sách sản phẩm & Chi tiết** | Khách hàng duyệt qua sản phẩm, tìm kiếm, lọc theo Category. |
| **Quản lý giỏ hàng** | **Trạng thái giỏ hàng & Số lượng** | Thêm sản phẩm vào giỏ, điều chỉnh số lượng tồn kho ảo trên client. |
| **Gửi yêu cầu đặt hàng** | **Xác nhận đơn hàng** | Khách hàng thực hiện checkout giỏ hàng để tạo hóa đơn mới. |
| **Yêu cầu hủy đơn hàng & Lịch sử** | **Lịch sử giao dịch & Thông báo hủy** | Xem danh sách đơn hàng cá nhân đã đặt, hủy đơn hàng nếu chưa xử lý. |
| **Yêu cầu tự đổi mật khẩu** | **Phản hồi đổi mật khẩu thành công** | Người dùng tự cập nhật mật khẩu mới của bản thân bằng cách xác thực mật khẩu cũ. |
