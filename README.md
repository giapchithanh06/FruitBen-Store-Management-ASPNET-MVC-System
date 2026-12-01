# 🍎 FRUITBEN - Fruit Store E-commerce & Management Website (ASP.NET MVC)

## 📌 Description

**FruitBen** is a fresh fruit e-commerce website where customers can buy domestic and imported fruits online, sold by the kilogram.

This is the **full-stack version** of the FruitBen web design project. The static HTML/CSS/JavaScript interface was rebuilt as a dynamic web application using **ASP.NET MVC 5**, **ASP.NET Web API 2**, **Entity Framework 6** and **SQL Server**, with an **ADO.NET** report on top.

Customers can browse and search products, manage a cart that is saved to their account, apply discount codes, pay by **Cash on Delivery (COD)** or **bank transfer via VietQR** (payments are matched automatically through **SePay**), sign in with **Google**, review products they bought, keep a wishlist and ask the **AI chat assistant** (Google Gemini) for advice. Shop owners get an **Admin Dashboard** to manage orders, products, stock, discount codes, news, customers, contact messages, reviews and bank transfers.

This project was developed for the **Web Programming** course (Software Engineering, Faculty of Information Technology, HUIT).

## 🔗 Related Repository

| Version | Description |
|---|---|
| [FruitBen-Store-Management-System](https://github.com/giapchithanh06/FruitBen-Store-Management-System) | Static front-end version (HTML5, CSS3, JavaScript, Bootstrap 4, LocalStorage) from the Web Design course |
| **This repository** | Dynamic version with ASP.NET MVC, Web API, Entity Framework, SQL Server and third-party integrations |

## 🔑 Demo Account

| Role | Email |
|---|---|
| Admin | admin@example.com |

If you do not know the password, use **Forgot password** on the login page. While the site runs on `localhost`, the reset link is shown directly on the page (sending email is turned off in this project).

Customers can register an account, sign in with Google, or place an order as a guest.

**Discount codes:** `FRUITBEN10`, `GIAM30K`, `TRAICAYNHAPKHAU`

## 🚀 Features

### 👤 Customer Features

**Account**
- Register, log in, log out, Remember Me (30 days)
- **Sign in with Google** (OAuth 2.0 Authorization Code flow, written with `HttpClient`, `state` check, verified emails only); links to an existing account with the same email or creates a new one
- **Login limit:** 5 wrong passwords in a row lock that email for 10 minutes; the page shows how many tries are left
- **My Account** page: edit name and phone number, see number of orders, total spent and wishlist size
- **Change password** (Google accounts can set a password without the old one); changing it signs out "Remember Me" on other devices
- **Forgot password** with a random reset link valid for 1 hour, without revealing which emails are registered

**Product Browsing**
- Home page with best-selling products, discounted products, a featured discount code and latest news
- Search by keyword with **live suggestions** (image and price, arrow-key navigation)
- Filter by category, maximum price and discounted items; sort by newest, price, biggest discount and best-selling
- Pagination (9 products per page)
- Product detail page with image gallery, stock status, ratings and related products
- **SEO-friendly URLs** such as `/san-pham/12/dau-tay-da-lat` (the old `/san-pham/12` still works) and Open Graph tags for sharing on Facebook / Zalo
- **Recently viewed** products (cookie, up to 8)

**Cart**
- Add to cart with **AJAX** (no page reload), cart badge and toast message
- **Mini-cart** when hovering the cart icon
- Quantity checked against stock
- The cart of a logged-in customer is **saved to the database** and merged with the current cart on the next login

**Checkout & Payment**
- Province / ward selection and automatic shipping fee
- Discount codes (percentage or fixed amount, minimum order, maximum discount, usage limit, validity period)
- **Cash on Delivery:** stock is reduced right away
- **Bank transfer (VietQR + SePay):**
  - each order gets its own VietQR code with the amount and the content `FRUITBEN FBxxxxx` filled in
  - the order waits in **"Awaiting payment"** for 15 minutes, with a countdown on the page, and stock is **not** reduced yet
  - when the money arrives, the order is confirmed automatically, stock is reduced and the page switches to **"Paid"**
  - orders that are not paid within 15 minutes are cancelled automatically
- Guest checkout and **order lookup** by order code + phone number
- Order history with status filter, order detail, cancel while Awaiting payment or Pending

**Reviews, Wishlist & AI Assistant**
- **Product reviews:** only customers with a completed order for that product can rate it (1–5 stars + comment, one review per product, sending again edits it); average score, star distribution and a "Verified purchase" label
- **Wishlist** with a heart button (AJAX) and a wishlist page
- **AI chat assistant "Bé Ben"** (Google Gemini):
  - answers from the shop's real data: products, prices, stock, promotions, shipping / return / payment policies and active discount codes
  - suggested products appear as cards with image, price and an add-to-cart button inside the chat
  - falls back to a lighter model when the main model is overloaded, and to keyword answers when no API key is set
  - limited to 25 messages per 10 minutes per session; all AI text is HTML-escaped

**Content & Support**
- News, About, Contact (saved to the database), shipping / return / payment policy pages, custom 404 page

### 👨‍💼 Admin Features

Access is protected by the `[QuyenAdmin]` authorization filter.

**Dashboard**
- **Date range filter:** last 7 days, last 30 days, this month, this year or custom
- Chart by day (ranges up to 45 days) or by month
- Separate **actual revenue** (completed orders), **expected revenue** (confirmed, not cancelled) and **money received**
- Average order value, cancelled orders, best-selling products, low-stock products, new customers
- **To-do list:** orders waiting for bank transfer, paid orders that are out of stock, and more

**Orders**
- Filter by status and date range, search, warning labels
- Change status step by step, cancel orders
- **"Payment received"** button for QR orders (same logic as SePay; pressing it twice never reduces stock twice)
- **Print delivery note** (A4, shows COD amount or "paid", signature boxes)
- **Export to Excel**

**Products & Stock**
- Add, edit, stop selling; main image and gallery images
- Images wider than 1200 px are resized automatically on upload (JPG quality 85)
- Editing stock only applies the **difference**, so it never overwrites items customers just bought
- **Stock history:** every change (sale, cancellation, admin edit, API) is logged with the amount, stock after, reason, who did it and the related order

**Bank Transfers (QR)**
- History of transactions received from SePay and how each one was matched
- SePay connection status and a **"Check now"** button

**Other**
- Discount codes, news and customers management
- **Contact messages:** filter handled / not handled, search, mark as handled, reply by email, delete; unread count in the menu
- **Review moderation:** filter by stars, hide / show, delete
- **ADO.NET report** (revenue by product, total orders) with **Excel export** of revenue by day and by product

Excel files are tab-separated UTF-16 so Vietnamese text opens correctly in Excel on any computer, and cell values are protected against CSV injection.

### 🌐 REST API (Web API 2)

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/SanPhamApi` | Public | List selling products |
| GET | `/api/SanPhamApi?tatCa=true` | Admin | List all products, including hidden ones |
| GET | `/api/SanPhamApi/{id}` | Public | Product detail |
| GET | `/api/SanPhamApi/loai/{category}` | Public | Products by category |
| POST | `/api/SanPhamApi` | Admin | Create a product |
| PUT | `/api/SanPhamApi/{id}` | Admin | Update a product (including the original price) |
| DELETE | `/api/SanPhamApi/{id}` | Admin | Delete a product |
| POST | `/api/sepay/webhook` | SePay | Receive bank transfer notifications (header `Authorization: Apikey ...`) |

Admin endpoints use the `[ApiQuyenAdmin]` filter and return `401` / `403` when the caller is not an admin. The webhook returns `401` when the API key is wrong.

## 💳 How QR Payment Works

```
Customer places a QR order ──► Order "Awaiting payment" (stock not reduced)
                                   │  VietQR: amount + "FRUITBEN FBxxxxx"
                                   ▼
Customer transfers money ──► SePay sees the transaction
                                   │  1) the site asks the SePay API (QR page every few seconds + background job every minute)
                                   │  2) or SePay calls POST /api/sepay/webhook (when the site is online)
                                   ▼
Transaction saved in GiaoDichNganHangs (MaGiaoDich is UNIQUE → never processed twice)
                                   │
       content has FBxxxxx and amount ≥ order total?
          ├─ yes ──► mark as paid, reduce stock (conditional UPDATE in a transaction) ──► "Pending"
          └─ no  ──► not confirmed, reason saved (paid too little / no matching order)

No money after 15 minutes ──► the background job cancels the order and gives the discount code use back
Money arrives but the items are sold out ──► marked as paid, stock not reduced, admin is warned to refund or swap
```

The QR page works on `localhost` without ngrok because the site asks the SePay API itself. Without a SePay token, admins confirm transfers with the **"Payment received"** button.

## 📋 Business Rules

**Shipping fee**
- Ho Chi Minh City: 20,000 VND
- Other provinces: 35,000 VND
- **Free shipping** for orders from 500,000 VND

**Discount codes**

| Code | Discount |
|---|---|
| `FRUITBEN10` | 10% off orders from 200,000 VND |
| `GIAM30K` | 30,000 VND off orders from 300,000 VND |
| `TRAICAYNHAPKHAU` | 15% off (max 100,000 VND) for orders from 500,000 VND |

**Order status**

```
Awaiting payment (QR only) → Pending → Shipping → Completed
                     └──────────┴──────────┴──► Cancelled
```

- COD orders reduce stock when placed; QR orders reduce stock only when the money arrives
- Customers can cancel while Awaiting payment or Pending; admins can cancel any order that is not completed
- Every status, stock and payment change uses a **conditional `UPDATE` inside a transaction**, so two people cancelling the same order at once never return stock twice (the `DaTruKho` flag records whether stock was taken)
- The server always recalculates prices, shipping and discounts; nothing is trusted from the form

## 🔒 Security

- Passwords hashed with **PBKDF2** (10,000 iterations, 16-byte salt); old plain-text passwords are upgraded on login
- Anti-forgery tokens on every POST form and AJAX call
- Login limit (5 wrong tries → 10-minute lock)
- Conditional updates in transactions for stock, status and payment
- Unique bank transaction IDs and API-key check on the webhook
- Google OAuth `state` check, verified emails only
- All user input (reviews, chat, contact) is HTML-encoded; the chat box also escapes text in the browser
- `HttpOnly` and `SameSite=Lax` cookies, ASP.NET version header hidden
- **Secrets are kept out of the code** in `ShopHoaQua/Secrets.config` (ignored by Git). Without it the site still runs and the matching features turn themselves off

## 🧪 Testing

End-to-end test scripts written in PowerShell send real HTTP requests to the site running on IIS Express and check the data directly in SQL Server (the database is backed up before and restored after each run). All scenarios passed:

1. Register, log in, remaining tries shown after a wrong password
2. AJAX add to cart, mini-cart, cart saved to the database
3. QR order is "Awaiting payment" and stock is not reduced
4. Admin confirms payment → stock reduced exactly once, stock history written; a second click changes nothing
5. COD order reduces stock; cancelling returns it; cancelling again does not add stock again
6. Completed order can be reviewed; `<script>` in a review is encoded; AJAX wishlist
7. Order lookup: wrong phone number refused, right one accepted
8. Chat assistant answers and shows product cards
9. Account page, edit profile, change password, forgot password → reset → log in again, cart restored
10. All 19 admin pages open; order and revenue Excel exports
11. Admin edits stock while a customer buys: result = old stock − bought + added (no overwrite)
12. SePay webhook: payment confirms the order and reduces stock; wrong API key → 401; duplicate call changes nothing; underpayment is not confirmed
13. QR order older than 15 minutes is cancelled automatically without adding stock

## 🛠️ Technologies Used

- ASP.NET MVC 5.2 (Razor), ASP.NET Web API 2
- Entity Framework 6.4, ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlDataAdapter`, `DataSet`)
- SQL Server (LocalDB)
- C# / .NET Framework 4.7.2
- HTML5, CSS3, JavaScript, jQuery, AJAX
- Bootstrap 4.6, Font Awesome, Google Fonts, jQuery Validation (Vietnamese messages)
- **SePay** (bank transaction API and webhook), **VietQR** (QR images)
- **Google OAuth 2.0** (sign in with Google)
- **Google Gemini API** (AI chat assistant)

## ✨ Techniques Applied

| Topic | Where to find it |
|---|---|
| MVC pattern | `Models/`, `Views/`, `Controllers/` |
| Custom routes (`san-pham/{id}/{slug}`) | `App_Start/RouteConfig.cs`, `Helpers/UrlHelperExtensions.cs` |
| Razor layouts and partial views | `Views/Shared/` |
| Entity Framework | `Data/ShopHoaQuaContext.cs` |
| Automatic database update on start | `Data/CapNhatCSDL.cs` |
| ADO.NET (without Entity Framework) | `Data/AdoNetHelper.cs`, `Controllers/ThongKeAdoController.cs` |
| Session and cookie authentication | `Helpers/PhienDangNhap.cs`, `Filters/KhoiPhucDangNhapAttribute.cs` |
| Authorization filters (MVC and Web API) | `Filters/QuyenAdminAttribute.cs`, `Filters/ApiQuyenAdminAttribute.cs` |
| Password hashing, login limit | `Helpers/MatKhauHelper.cs`, `Helpers/GioiHanDangNhap.cs` |
| OAuth 2.0 (Google) | `Helpers/GoogleAuthHelper.cs`, `Controllers/TaiKhoanController.cs` |
| Saved cart | `Helpers/GioHangHelper.cs` |
| Business logic service layer, transactions | `Services/DonHangService.cs` |
| Payment matching, webhook | `Services/SePayService.cs`, `Controllers/Api/SePayWebhookController.cs` |
| AI chat (Gemini) | `Services/GeminiService.cs`, `Controllers/ChatBotController.cs` |
| Background job | `Global.asax.cs` |
| Excel export | `Helpers/CsvHelper.cs` |
| Image upload and resizing | `Helpers/UploadAnhHelper.cs` |
| Reading settings and secrets | `Helpers/CauHinh.cs`, `Secrets.config.example` |

## 📂 Project Structure

```
FruitBen-Store-Management-ASPNET-MVC-System/
│
├── ShopHoaQua.sln
├── package.json                      # @types/jquery for editor IntelliSense
│
└── ShopHoaQua/
    ├── Global.asax(.cs)              # App start, background job, 404 handling
    ├── Web.config                    # Connection string, QR bank settings, public settings
    ├── Secrets.config.example        # Template for SePay / Google / Gemini / SMTP secrets
    │
    ├── App_Start/                    # RouteConfig, WebApiConfig, FilterConfig
    │
    ├── Controllers/
    │   ├── HomeController.cs         # Home, About, policies, 404
    │   ├── SanPhamController.cs      # Shop, product detail, search suggestions, reviews, wishlist
    │   ├── GioHangController.cs      # Cart (AJAX, mini-cart)
    │   ├── DonHangController.cs      # Checkout, QR page, history, lookup, cancel
    │   ├── TaiKhoanController.cs     # Register, login, Google login, account, passwords
    │   ├── ChatBotController.cs      # AI chat assistant
    │   ├── TinTucController.cs, LienHeController.cs
    │   ├── QuanTriController.cs      # Admin dashboard, revenue export
    │   ├── DonHangAdminController.cs # Orders, payment received, delivery note, Excel
    │   ├── SanPhamAdminController.cs # Products, stock history
    │   ├── GiaoDichAdminController.cs# Bank transfers (SePay)
    │   ├── LienHeAdminController.cs, DanhGiaAdminController.cs
    │   ├── MaGiamGiaAdminController.cs, TinTucAdminController.cs, KhachHangAdminController.cs
    │   ├── ThongKeAdoController.cs   # ADO.NET report
    │   └── Api/                      # SanPhamApiController, SePayWebhookController
    │
    ├── Models/                       # SanPham, DonHang, TaiKhoan, MaGiamGia, TinTuc, LienHe, TinhNangMoi (reviews, wishlist, stock history, bank transactions)
    ├── Data/                         # ShopHoaQuaContext, AdoNetHelper, CapNhatCSDL
    ├── Services/                     # DonHangService, SePayService, GeminiService, EmailService
    ├── Filters/                      # Admin authorization, remember-me restore
    ├── Helpers/                      # Passwords, session, Google, cart, login limit, upload, Excel, URLs, settings
    ├── Views/                        # Razor views, one folder per controller
    └── assets/                       # Bootstrap, css, js (site, tinhnang, chatbox, ...), images, fonts
```

## 🗄️ Database

The database is named **`QL_TraiCay`**:

| Table | Purpose |
|---|---|
| `SanPhams`, `HinhAnhSanPhams` | Products and their gallery images |
| `TaiKhoans` | Accounts (Admin / customers), Google link, saved cart, password reset |
| `DonHangs`, `ChiTietDonHangs` | Orders and order items (stock flag, payment time, transaction ID, system notes) |
| `MaGiamGias` | Discount codes |
| `TinTucs`, `LienHes` | News and contact messages |
| `DanhGias` | Product reviews (one per customer per product) |
| `YeuThichs` | Wishlist |
| `LichSuKhos` | Stock history |
| `GiaoDichNganHangs` | Bank transactions received from SePay |

The base database is shared as a **`QL_TraiCay.bacpac`** file. It is not stored in this repository because it contains test accounts and orders. Ask the author for the file, then import it:

1. Open **SQL Server Management Studio** and connect to `(localdb)\MSSQLLocalDB`.
2. Right-click **Databases** → **Import Data-tier Application...**
3. Choose `QL_TraiCay.bacpac` and name the new database **`QL_TraiCay`**.

When the site starts, `Data/CapNhatCSDL.cs` adds any missing new tables and columns automatically. Each step checks first, so it is safe to run many times and no SQL script or migration is needed.

## ▶️ How to Run

**1. Requirements**

- Visual Studio 2022 or 2026 with the **ASP.NET and web development** workload
- .NET Framework 4.7.2 Developer Pack
- SQL Server LocalDB (installed with Visual Studio) or SQL Server Express
- An Internet connection the first time, so NuGet can restore packages

**2. Clone the repository**

```bash
git clone https://github.com/giapchithanh06/FruitBen-Store-Management-ASPNET-MVC-System.git
```

**3. Set up the database**

Import `QL_TraiCay.bacpac` as described in [Database](#️-database). If you use SQL Server Express, change `Data Source` in `ShopHoaQua/Web.config`.

**4. (Optional) Turn on the integrations**

Copy `ShopHoaQua/Secrets.config.example` to `ShopHoaQua/Secrets.config` and fill in what you need:

| Key | Turns on | Without it |
|---|---|---|
| `SePay_ApiToken` | Automatic QR payment confirmation | Admin confirms with "Payment received" |
| `SePay_WebhookApiKey` | Webhook (site online) | Site keeps asking the SePay API |
| `Google_ClientSecret` | Sign in with Google (Client ID is in `Web.config`) | Google button says it is not configured |
| `Gemini_ApiKey` | AI chat answers | Chat answers by keywords |
| `Smtp_Password` | Sending email | Reset link shown on the page (localhost) |

`Secrets.config` is listed in `.gitignore`. Never commit it.

**5. Run**

1. Open `ShopHoaQua.sln` in Visual Studio and wait for NuGet to restore packages.
2. Make sure **ShopHoaQua** is the startup project.
3. Press **F5** or **Ctrl + F5** (IIS Express, `http://localhost:44399`).
4. Log in with the admin account and go to `/QuanTri`.

## 🔧 Quick Customization

| To change | Edit |
|---|---|
| Database connection | `ShopHoaQua/Web.config` → `connectionStrings` |
| Bank account for QR payment | `ShopHoaQua/Web.config` → `QR_MaNganHang`, `QR_TenNganHang`, `QR_SoTaiKhoan`, `QR_TenTaiKhoan` |
| Minutes to hold a QR order | `ShopHoaQua/Web.config` → `QR_SoPhutGiuDon` |
| Gemini model | `ShopHoaQua/Web.config` → `Gemini_Model` |
| Shipping fee and free-shipping threshold | `ShopHoaQua/Services/DonHangService.cs` |
| Low-stock threshold | `ShopHoaQua/Controllers/QuanTriController.cs` → `NGUONG_SAP_HET_HANG` |
| Products per page | `ShopHoaQua/Controllers/SanPhamController.cs` → `SO_SAN_PHAM_MOI_TRANG` |
| Styles | `assets/css/site.css`, `assets/css/admin.css`, `assets/css/tinhnang.css` |

## ⚠️ Known Limitations

- Email sending is written but turned off in this project
- The free SePay plan allows 50 incoming transactions per month (all transactions of the account count)
- QR orders do not reserve stock during the 15-minute wait (selling out before payment is handled with an admin warning)
- The free Gemini plan has a request limit and the main model is sometimes overloaded
- Session state is in memory (InProc), suited to a single server

## 🚀 Future Improvements

- Deploy to a real host with HTTPS and use the SePay webhook
- Turn on order and password emails
- Reserve stock for unpaid QR orders, connect a delivery company
- Product suggestions from purchase history, push notifications
- Multiple warehouses, batches and expiry dates
- Mobile app

## 👨‍💻 Author

**Giáp Chí Thanh** – chithanhgiap0409@gmail.com

Student Project – FruitBen Fruit Store E-commerce Website (ASP.NET MVC), HUIT.

## 📄 License

This project is intended for educational and learning purposes only.
