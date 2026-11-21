# 🍎 FRUITBEN - Fruit Store E-commerce & Management Website (ASP.NET MVC)

## 📌 Description

**FruitBen** is a fresh fruit e-commerce website where customers can buy domestic and imported fruits online, sold by the kilogram.

This is the **full-stack version** of the FruitBen web design project. The static HTML/CSS/JavaScript interface was rebuilt as a dynamic web application using **ASP.NET MVC 5**, **Entity Framework 6 (Code First)** and **SQL Server**, with a **Web API** and an **ADO.NET** report added on top.

Customers can browse products, search and filter, manage a shopping cart, apply discount codes, choose a delivery address, pay by **Cash on Delivery (COD)** or **bank transfer via QR code (VietQR)**, and track their orders. Shop owners get an **Admin Dashboard** to manage orders, products, discount codes, news and customers.

This project was developed for the **Web Programming** course (Software Engineering, Faculty of Information Technology, HUIT).

## 🔗 Related Repository

| Version | Description |
|---|---|
| [FruitBen-Store-Management-System](https://github.com/giapchithanh06/FruitBen-Store-Management-System) | Static front-end version (HTML5, CSS3, JavaScript, Bootstrap 4, LocalStorage) from the Web Design course |
| **This repository** | Dynamic version with ASP.NET MVC, Entity Framework, SQL Server and Web API |

## 🔑 Demo Accounts

| Role | Email | Password |
|---|---|---|
| Admin | admin@example.com | admin123 |

Customers can register their own account on the **Register** page, or place an order as a guest.

**Discount codes:** `FRUITBEN10`, `GIAM30K`, `TRAICAYNHAPKHAU`

> The demo accounts and discount codes come with the database. See [Database](#️-database) to set it up.

## 🚀 Features

### 👤 Customer Features

**Authentication**
- User Registration and Login
- Passwords hashed with **PBKDF2** (10,000 iterations, random salt)
- Remember Me (encrypted cookie, keeps you signed in for 30 days)
- Logout
- Role-based access (`Admin` / `KhachHang`)

**Product Browsing**
- Home page with best-selling products, discounted products, a featured discount code, statistics and latest news
- Search by keyword (name, category, description)
- Filter by category, maximum price and discounted items
- Sort by newest, price (low to high / high to low), biggest discount and best-selling
- Pagination (9 products per page)
- "New" label for recently added products
- Product detail page with image gallery, stock status and related products
- Select quantity in kilograms

**Shopping Cart**
- Add to cart or Buy now
- Update quantity (checked against stock)
- Remove products from cart
- Cart is kept in the server session

**Checkout & Orders**
- Recipient information form with validation
- Province / ward selection (34 provinces and cities of Vietnam)
- Automatic shipping fee calculation (AJAX, updates without reloading the page)
- Discount code support
- Payment by COD or bank transfer QR code (VietQR)
- Order success page with a 15-minute QR payment countdown
- Guest checkout supported
- Order history ("My Orders") with filter by status
- Order detail page
- Customers can cancel their own orders while they are still Pending

**Content & Support**
- News list and news detail pages
- About page
- Contact page (messages are saved to the database)
- Shipping policy, return policy and payment guide pages
- Custom 404 page

### 👨‍💼 Admin Features

Access is protected by the `[QuyenAdmin]` authorization filter. Visitors who are not admins are redirected to the login page.

**Dashboard**
- Revenue (total and this month), number of orders, pending and shipping orders
- Revenue chart by day
- Best-selling products
- Low-stock products (10 kg or less)
- New customers and unhandled contact messages
- Badge with the number of pending orders

**Order Management**
- Filter by status, search by keyword, filter by customer
- Pagination
- Change status step by step
- Order detail page
- Cancel orders and return items to stock
- Confirm payment received for QR transfer orders

**Product Management**
- Search and filter by category and selling status
- Add, edit and delete products
- Main image and extra gallery images upload (JPG, PNG, WEBP, GIF, max 2 MB each)
- Original price and sale price

**Discount Code Management**
- Create, edit and delete codes
- Enable / disable codes
- Percentage or fixed-amount discounts

**News Management**
- Search news by title
- Add, edit and delete news with image upload

**Customer Management**
- Search by name, email or phone number
- Sort customers

**ADO.NET Report**
- Revenue by product
- Total number of orders and total revenue
- Product list
- Written with pure ADO.NET (no Entity Framework)

### 🌐 REST API (Web API 2)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/SanPhamApi` | Public | List selling products |
| GET | `/api/SanPhamApi?tatCa=true` | Admin | List all products, including hidden ones |
| GET | `/api/SanPhamApi/{id}` | Public | Product detail |
| GET | `/api/SanPhamApi/loai/{category}` | Public | Products by category |
| POST | `/api/SanPhamApi` | Admin | Create a product |
| PUT | `/api/SanPhamApi/{id}` | Admin | Update a product |
| DELETE | `/api/SanPhamApi/{id}` | Admin | Delete a product |

Responses are JSON. Admin endpoints use the `[ApiQuyenAdmin]` filter and return `401` / `403` when the caller is not an admin.

## 📋 Business Rules

**Shipping fee**
- Ho Chi Minh City: 20,000 VND
- Other provinces: 35,000 VND
- **Free shipping** for orders from 500,000 VND

**Discount codes**
- Checked for: enabled/disabled status, start and end date, usage limit, minimum order value
- Percentage discounts can have a maximum discount amount
- Percentage discounts are rounded to the nearest 1,000 VND

| Code | Discount |
|---|---|
| `FRUITBEN10` | 10% off orders from 200,000 VND |
| `GIAM30K` | 30,000 VND off orders from 300,000 VND |
| `TRAICAYNHAPKHAU` | 15% off (max 100,000 VND) for orders from 500,000 VND |

**Stock**
- Placing an order reduces stock and increases code usage, inside one database transaction
- Cancelling an order returns stock and restores code usage, also in a transaction
- The server always recalculates prices, shipping and discounts, nothing is trusted from the form

**Order status**

```
Pending → Shipping → Completed
```

- Admins can cancel orders while Pending or Shipping; customers can cancel only Pending orders
- Completed COD orders are marked as paid
- QR transfer orders show a 15-minute payment countdown

## 🛠️ Technologies Used

- ASP.NET MVC 5.2 (Razor)
- ASP.NET Web API 2
- Entity Framework 6.4 (Code First)
- ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlDataAdapter`, `DataSet`)
- SQL Server (LocalDB)
- C# / .NET Framework 4.7.2
- HTML5, CSS3, JavaScript, jQuery
- Bootstrap 4, Font Awesome, Google Fonts
- jQuery Validation (Vietnamese messages)
- VietQR (QR payment image)

## ✨ Techniques Applied

| Topic | Where to find it |
|---|---|
| MVC pattern (Models / Views / Controllers) | `Models/`, `Views/`, `Controllers/` |
| Routing (custom route `san-pham/{id}`) | `App_Start/RouteConfig.cs` |
| Razor layouts and partial views | `Views/Shared/` (`_Layout`, `_LayoutAdmin`, `_TheSanPham`, `_TheTinTuc`, ...) |
| Data Annotations and model validation | `Models/` |
| Entity Framework Code First | `Data/ShopHoaQuaContext.cs` |
| Session and Cookie authentication | `Helpers/PhienDangNhap.cs`, `Filters/KhoiPhucDangNhapAttribute.cs` |
| Authorization filters | `Filters/QuyenAdminAttribute.cs`, `Filters/ApiQuyenAdminAttribute.cs` |
| Password hashing (PBKDF2) | `Helpers/MatKhauHelper.cs` |
| File upload with validation | `Helpers/UploadAnhHelper.cs` |
| Business logic service layer | `Services/DonHangService.cs` |
| Database transactions | `Controllers/DonHangController.cs`, `Services/DonHangService.cs` |
| Anti-forgery tokens on POST forms | Controllers and Views |
| Web API with attribute routing | `Controllers/Api/SanPhamApiController.cs` |
| ADO.NET (without Entity Framework) | `Data/AdoNetHelper.cs`, `Controllers/ThongKeAdoController.cs` |
| Custom 404 handling | `Global.asax.cs` |

## 📂 Project Structure

```
FruitBen-Store-Management-ASPNET-MVC-System/
│
├── ShopHoaQua.sln
├── package.json                      # @types/jquery for editor IntelliSense
│
└── ShopHoaQua/
    ├── Global.asax(.cs)              # App start, 404 handling
    ├── Web.config                    # Connection string, QR bank settings, encoding
    │
    ├── App_Start/                    # RouteConfig, WebApiConfig, FilterConfig
    │
    ├── Controllers/
    │   ├── HomeController.cs         # Home, About, Shipping, Return, Payment guide, 404
    │   ├── SanPhamController.cs      # Shop: filter, sort, search, detail
    │   ├── GioHangController.cs      # Cart
    │   ├── DonHangController.cs      # Checkout, order history, cancel
    │   ├── TaiKhoanController.cs     # Register, login, logout
    │   ├── TinTucController.cs       # News
    │   ├── LienHeController.cs       # Contact
    │   ├── QuanTriController.cs      # Admin dashboard
    │   ├── DonHangAdminController.cs
    │   ├── SanPhamAdminController.cs
    │   ├── MaGiamGiaAdminController.cs
    │   ├── TinTucAdminController.cs
    │   ├── KhachHangAdminController.cs
    │   ├── ThongKeAdoController.cs   # ADO.NET report
    │   └── Api/SanPhamApiController.cs
    │
    ├── Models/                       # SanPham, DonHang, MaGiamGia, TaiKhoan, TinTuc, LienHe, ...
    ├── Data/                         # ShopHoaQuaContext (EF), AdoNetHelper (ADO.NET)
    ├── Services/                     # DonHangService: shipping, discounts, order status, QR
    ├── Filters/                      # Admin authorization, remember-me restore
    ├── Helpers/                      # Password hashing, login session, image upload
    │
    ├── Views/                        # Razor views, one folder per controller
    │   └── Shared/                   # Layouts and partial views
    │
    └── assets/
        ├── bootstrap/                # Bootstrap 4
        ├── css/                      # site.css (customer), admin.css (admin), ...
        ├── js/                       # site.js, thanhtoan.js, diachi-vn.js, validation, ...
        ├── img/                      # Products, news, banners, logo-fruitben.svg
        └── webfonts/                 # Font Awesome fonts
```

## 🗄️ Database

The database is named **`QL_TraiCay`** and contains these tables:

| Table | Purpose |
|---|---|
| `SanPhams` | Products |
| `HinhAnhSanPhams` | Extra images of a product |
| `TaiKhoans` | Accounts (Admin / customers) |
| `DonHangs` | Orders |
| `ChiTietDonHangs` | Order items |
| `MaGiamGias` | Discount codes |
| `TinTucs` | News |
| `LienHes` | Contact messages |

The app starts with `Database.SetInitializer(null)`, so it **does not create or change the database by itself**. The database must exist before you run the project.

The database is shared as a SQL Server **`QL_TraiCay.bacpac`** file. It is not stored in this repository because it contains test accounts and orders. Ask the author for the file, then import it:

1. Open **SQL Server Management Studio** and connect to `(localdb)\MSSQLLocalDB`.
2. Right-click **Databases** → **Import Data-tier Application...**
3. Choose `QL_TraiCay.bacpac` and name the new database **`QL_TraiCay`**.

## ▶️ How to Run

**1. Requirements**

- Visual Studio 2019 or 2022 with the **ASP.NET and web development** workload
- .NET Framework 4.7.2 Developer Pack
- SQL Server LocalDB (installed with Visual Studio) or SQL Server Express
- An Internet connection the first time, so NuGet can restore packages

**2. Clone the Repository**

```bash
git clone https://github.com/giapchithanh06/FruitBen-Store-Management-ASPNET-MVC-System.git
```

**3. Set up the database**

Import `QL_TraiCay.bacpac` as described in [Database](#️-database).

If you use SQL Server Express instead of LocalDB, change `Data Source` in `ShopHoaQua/Web.config`:

```xml
<add name="ShopHoaQuaContext"
     connectionString="Data Source=.\SQLEXPRESS;Initial Catalog=QL_TraiCay;Integrated Security=True;TrustServerCertificate=True;"
     providerName="System.Data.SqlClient" />
```

**4. Open and run**

1. Open `ShopHoaQua.sln` in Visual Studio. NuGet packages are restored automatically.
2. Make sure **ShopHoaQua** is the startup project.
3. Press **Ctrl + F5** (or **F5**) to run with IIS Express.

**5. Open the Admin Dashboard**

Log in with the admin account above, then open **Trang quản trị** in the account menu, or go to `/QuanTri`.

> An Internet connection is needed for Google Fonts and QR code images.

## 🔧 Quick Customization

| To change | Edit |
|---|---|
| Database connection | `ShopHoaQua/Web.config` → `connectionStrings` |
| Bank account used for QR payment | `ShopHoaQua/Web.config` → `QR_MaNganHang`, `QR_TenNganHang`, `QR_SoTaiKhoan`, `QR_TenTaiKhoan` |
| Shipping fee and free-shipping threshold | `ShopHoaQua/Services/DonHangService.cs` → `CauHinhVanChuyen` |
| QR payment countdown | `ShopHoaQua/Services/DonHangService.cs` → `QrThanhToan.SO_PHUT_HIEU_LUC` |
| Low-stock threshold | `ShopHoaQua/Controllers/QuanTriController.cs` → `NGUONG_SAP_HET_HANG` |
| Products per page | `ShopHoaQua/Controllers/SanPhamController.cs` → `SO_SAN_PHAM_MOI_TRANG` |
| Customer / admin styles | `assets/css/site.css`, `assets/css/admin.css` |
| Logo | `assets/img/logo-fruitben.svg` |

> The QR bank account in `Web.config` is a sample. Replace it with your own account to test real transfers.

## 🎯 Purpose

This project was developed for educational purposes to practice:
- ASP.NET MVC application development
- Entity Framework Code First and ADO.NET
- Authentication, authorization and session management
- Building and consuming a Web API
- Handling transactions, validation and file uploads
- E-commerce website and admin dashboard development

## 🚀 Future Improvements

- Online payment gateway integration
- Automatic payment confirmation for QR transfers
- Email order notifications
- Product reviews and ratings
- Wishlist functionality
- Admin screen for contact messages
- Migration to ASP.NET Core

## 👨‍💻 Authors

**Giáp Chí Thanh**

Student Project – FruitBen Fruit Store E-commerce Website (ASP.NET MVC).

## 📄 License

This project is intended for educational and learning purposes only.

No real payments are processed.
