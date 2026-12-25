# Shopping Analysis Website

**Hệ thống hỗ trợ phân tích hành vi mua sắm và phân khúc khách hàng sử dụng thuật toán K-Means.**

## 1. Giới thiệu

Shopping Analysis Website là ứng dụng web hỗ trợ phân tích dữ liệu giao dịch mua sắm và phân khúc khách hàng dựa trên thuật toán K-Means.

Hệ thống cho phép người dùng tải lên dữ liệu giao dịch từ tệp CSV hoặc Excel, thực hiện ánh xạ các cột dữ liệu, làm sạch dữ liệu và phân tích các chỉ số kinh doanh. Bên cạnh đó, hệ thống sử dụng mô hình RFM kết hợp với thuật toán K-Means để phân nhóm khách hàng dựa trên hành vi mua sắm.

Kết quả phân tích được trình bày thông qua các bảng thống kê, biểu đồ và dashboard trực quan, giúp người dùng dễ dàng theo dõi tình hình kinh doanh cũng như đặc điểm của từng nhóm khách hàng.

## 2. Chức năng chính

- **Tải dữ liệu:** Tiếp nhận dữ liệu giao dịch từ tệp CSV và Excel (.xlsx).
- **Ánh xạ dữ liệu:** Cho phép người dùng lựa chọn các cột tương ứng với những trường dữ liệu cần phân tích.
- **Làm sạch dữ liệu:** Kiểm tra, loại bỏ các bản ghi không hợp lệ và xử lý dữ liệu trước khi phân tích.
- **Thống kê kinh doanh:** Tổng hợp các chỉ số như doanh thu, số lượng khách hàng, số đơn hàng, giá trị đơn hàng trung bình và các thống kê sản phẩm.
- **Phân khúc khách hàng:** Áp dụng thuật toán K-Means để phân nhóm khách hàng dựa trên các đặc trưng RFM.
- **Trực quan hóa:** Hiển thị kết quả phân tích thông qua biểu đồ và dashboard.

## 3. Công nghệ sử dụng

| Thành phần | Công nghệ |
|---|---|
| Backend và giao diện web | ASP.NET Core MVC |
| Ngôn ngữ lập trình web | C# |
| Phân tích dữ liệu | Python |
| Xử lý dữ liệu | Pandas, NumPy |
| Xuất dữ liệu Excel | OpenPyXL |
| Trực quan hóa dữ liệu | Matplotlib, Chart.js |
| Giao diện | HTML, CSS, JavaScript |
| Môi trường phát triển | Visual Studio / Visual Studio Code |

### Kiến trúc hệ thống

Ứng dụng được xây dựng theo mô hình ASP.NET Core MVC kết hợp với Python. ASP.NET Core đảm nhiệm giao diện và điều phối các chức năng, trong khi Python thực hiện các tác vụ làm sạch, thống kê và phân cụm dữ liệu.

Hai thành phần trao đổi dữ liệu thông qua các tệp JSON và CSV trong thư mục Workspace của từng phiên phân tích.

## 4. Giao diện hệ thống

### 4.1. Trang chủ

![Giao diện trang chủ](docs/images/home-page.png)

### 4.2. Trang tải dữ liệu

![Giao diện tải dữ liệu](docs/images/upload.png)

### 4.3. Trang ánh xạ dữ liệu

![Giao diện ánh xạ dữ liệu](docs/images/mapping1.png)
![Giao diện ánh xạ dữ liệu](docs/images/mapping2.png)

### 4.4. Dashboard thống kê kinh doanh

![Dashboard thống kê kinh doanh](docs/images/business-dashboard1.png)
![Dashboard thống kê kinh doanh](docs/images/business-dashboard2.png)

### 4.5. Dashboard phân nhóm khách hàng

![Dashboard phân nhóm khách hàng](docs/images/customer-segmentation1.png)
![Dashboard phân nhóm khách hàng](docs/images/customer-segmentation2.png)


## 5. Hướng dẫn cài đặt

### 5.1. Yêu cầu môi trường

- Windows 10/11.
- .NET SDK 10.0 trở lên.
- Python 3.11 trở lên.
- Trình duyệt web hiện đại như Google Chrome, Microsoft Edge hoặc Firefox.

Tải các công cụ tại:

- [.NET SDK](https://dotnet.microsoft.com/download)
- [Python](https://www.python.org/downloads/)
- [Git](https://git-scm.com/downloads)

Kiểm tra phiên bản sau khi cài đặt:

```powershell
dotnet --version
python --version
```

### 5.2. Lấy mã nguồn

Clone repository từ GitHub:

```bash
git clone https://github.com/vohung06/shoping-analysis-website.git
```

Di chuyển vào thư mục dự án:

```bash
cd shoping-analysis-website
```

### 5.3. Cài đặt môi trường Python

Di chuyển vào thư mục chứa mã nguồn Python:

```powershell
cd ShoppingAnalysisWeb/PythonScripts
```

Tạo môi trường ảo:

```powershell
python -m venv .venv
```

Cài đặt các thư viện cần thiết:

```powershell
.venv\Scripts\python.exe -m pip install pandas numpy scikit-learn openpyxl matplotlib
```

### 5.4. Chạy ứng dụng

Di chuyển đến thư mục chứa file `ShoppingAnalysisWeb.csproj`:

```powershell
cd ..
```

Chạy ứng dụng:

```powershell
dotnet run
```

Mở địa chỉ được hiển thị trong Terminal bằng trình duyệt để truy cập hệ thống.

