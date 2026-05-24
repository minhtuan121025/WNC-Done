# 📱 PhoneShop — Web Bán Điện Thoại
**ASP.NET MVC 5 · SQL Server · ADO.NET · EPPlus · Claude AI**

---

## 🗂️ Cấu trúc project (sau khi tái cấu trúc)

```
PhoneShop/
├── App_Start/
│   ├── FilterConfig.cs           ← Đăng ký global filter
│   └── RouteConfig.cs            ← Cấu hình route URL
│
├── Controllers/
│   ├── AccountController.cs      ← Đăng nhập / Đăng ký / Đăng xuất
│   ├── HomeController.cs         ← Trang chủ + chi tiết sản phẩm
│   ├── ProductController.cs      ← CRUD Admin (phân quyền Admin)
│   ├── CartController.cs         ← Giỏ hàng + Đặt hàng
│   ├── OrderController.cs        ← Quản lý đơn hàng (Admin)
│   ├── MyOrderController.cs      ← Xem đơn của mình (User)
│   └── AIController.cs           ← Chatbot + Tìm kiếm thông minh AI
│
├── Data/
│   ├── DatabaseHelper.cs         ← Product, ProductType, User (partial)
│   ├── OrderDatabaseHelper.cs    ← Order, OrderDetail (partial)
│   └── CartDatabaseHelper.cs     ← CreateOrder, AddOrderDetail (partial)
│
├── Filters/
│   └── SessionAuthorizeFilter.cs ← [SessionAuthorize] attribute
│
├── Models/
│   ├── Product.cs                ← Product, ProductType, PagedResult<T>
│   ├── User.cs                   ← User, LoginViewModel, RegisterViewModel
│   ├── Order.cs                  ← Order, OrderDetailItem
│   └── CartItem.cs               ← CartItem
│
├── Views/
│   ├── Account/
│   │   ├── Login.cshtml
│   │   └── Register.cshtml
│   ├── AI/
│   │   ├── Chatbot.cshtml        ← Chatbot tư vấn AI (có lịch sử hội thoại)
│   │   └── SmartSearch.cshtml    ← Tìm kiếm thông minh AI
│   ├── Cart/
│   │   ├── Index.cshtml          ← Giỏ hàng
│   │   ├── Checkout.cshtml       ← Xác nhận đơn hàng
│   │   └── OrderSuccess.cshtml   ← Đặt hàng thành công
│   ├── Home/
│   │   ├── Index.cshtml          ← Trang chủ (hero + grid sản phẩm)
│   │   └── ProductDetail.cshtml  ← Chi tiết sản phẩm
│   ├── MyOrder/
│   │   ├── Index.cshtml          ← User xem đơn của mình
│   │   └── Details.cshtml        ← Chi tiết đơn hàng của user
│   ├── Order/
│   │   ├── Index.cshtml          ← Admin quản lý đơn hàng
│   │   └── Details.cshtml        ← Admin xem chi tiết đơn
│   ├── Product/
│   │   ├── Index.cshtml          ← Danh sách sản phẩm Admin
│   │   ├── Create.cshtml         ← Thêm sản phẩm
│   │   ├── Edit.cshtml           ← Sửa sản phẩm
│   │   └── Details.cshtml        ← Chi tiết sản phẩm (Admin)
│   └── Shared/
│       └── _Layout.cshtml        ← Layout chung
│
├── Content/
│   ├── css/site.css              ← CSS toàn bộ (dark theme)
│   └── images/products/          ← Ảnh upload sản phẩm
│
├── Scripts/
│   └── site.js                   ← JS chính
│
├── HashHelper.cs                 ← Tiện ích mã hóa SHA256
├── Database_PhoneShop.sql        ← Script tạo CSDL ⭐
├── Web.config                    ← Cấu hình DB + API key
└── Global.asax / .cs
```

---

## ⚡ Hướng dẫn chạy (5 bước)

### Bước 1 — Tạo Database
1. Mở **SQL Server Management Studio (SSMS)**
2. Mở file `Database_PhoneShop.sql`
3. Nhấn **F5** để chạy
4. Kiểm tra database `PhoneShop` đã được tạo ✅

### Bước 2 — Cấu hình Connection String
Mở `Web.config`, sửa `Data Source` theo SQL Server của bạn:
```xml
Data Source=.\SQLEXPRESS   <!-- SQL Express -->
Data Source=localhost       <!-- SQL Server đầy đủ -->
Data Source=TEN_MAY\INSTANCE
```

### Bước 3 — Cấu hình Claude API Key (cho tính năng AI)
Mở `Web.config`, thay giá trị:
```xml
<add key="ClaudeApiKey" value="sk-ant-api03-..." />
```
Lấy key tại: https://console.anthropic.com

### Bước 4 — Mở trong Visual Studio 2022
File → Open → Project/Solution → chọn `PhoneShop.csproj`

### Bước 5 — Restore NuGet + Chạy
- Chuột phải Solution → **Restore NuGet Packages**
- Nhấn **F5**

---

## 🔑 Tài khoản mặc định

| Tài khoản | Mật khẩu   | Vai trò |
|-----------|------------|---------|
| `admin`   | `admin123` | Admin   |
| `user1`   | `user123`  | User    |

---

## ✅ Chức năng

### Admin (`/Product`, `/Order`)
| # | Chức năng |
|---|-----------|
| 1 | Danh sách sản phẩm, phân trang, tìm kiếm, lọc loại |
| 2 | Thêm / Sửa / Xóa 1 sản phẩm |
| 3 | Xóa nhiều / Sao chép nhiều (checkbox) |
| 4 | Upload ảnh sản phẩm |
| 5 | Export Excel / JSON |
| 6 | Import Excel (hỗ trợ cả cột loại SP) |
| 7 | Cấu hình ẩn/hiện cột bảng |
| 8 | Quản lý đơn hàng, cập nhật trạng thái, xóa đơn |

### Khách hàng (`/`)
| # | Chức năng |
|---|-----------|
| 1 | Trang chủ hero banner + grid sản phẩm |
| 2 | Lọc theo danh mục, tìm kiếm |
| 3 | Thêm vào giỏ hàng (cập nhật badge realtime) |
| 4 | Quản lý giỏ hàng, đặt hàng |
| 5 | Xem lịch sử đơn hàng của mình |
| 6 | AI Chatbot tư vấn điện thoại (nhớ ngữ cảnh) |
| 7 | AI Smart Search tìm kiếm bằng ngôn ngữ tự nhiên |

---

## 🐛 Những lỗi đã được sửa

| # | Lỗi | Sửa như thế nào |
|---|-----|-----------------|
| 1 | AccountController nằm trong HomeController.cs | Tách ra file riêng `AccountController.cs` |
| 2 | SQL Injection trong `DeleteMultipleProducts` | Dùng transaction + parameterized query |
| 3 | Không giảm tồn kho khi đặt hàng | Thêm `DecreaseProductQuantity()` trong `PlaceOrder` |
| 4 | Chatbot không nhớ ngữ cảnh | Truyền `history` đầy đủ vào Claude API |
| 5 | `CartDatabaseHelper` thiếu N prefix Unicode | Sửa thành `N'Chờ xử lý'` |
| 6 | `MyOrderController` check Session 2 lần | Bỏ check thừa trong action, giữ filter |
| 7 | Đường dẫn ảnh dùng `/wwwroot/` (ASP.NET Core style) | Đổi thành `/Content/images/products/` |
| 8 | Import Excel bỏ qua cột loại sản phẩm | Map tên loại → ProductTypeID khi import |
| 9 | `OrderController` và `MyOrderController` cùng 1 file | Tách ra 2 file riêng |
| 10 | Quick add cart button không có logic JS | Thêm `quickAddCart()` với feedback visual |
