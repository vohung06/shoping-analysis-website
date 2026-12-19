namespace ShoppingAnalysisWeb.Models;

// Nội dung columns.json do analyze.py --preview ghi ra
public class ColumnsInfo
{
    public List<string> Columns { get; set; } = new();
    public List<List<string>> Sample { get; set; } = new();
}

// Một thông tin cần ánh xạ với một cột trong file của người dùng
public class MappingField
{
    public MappingField(string key, string label, string hint, params string[] synonyms)
    {
        Key = key;
        Label = label;
        Hint = hint;
        Synonyms = synonyms.ToHashSet();
    }

    public string Key { get; }                 // khớp với khóa trong DEFAULT_COL của analyze.py
    public string Label { get; }
    public string Hint { get; }
    public HashSet<string> Synonyms { get; }   // tên cột thường gặp, đã chuẩn hóa (chữ thường, bỏ dấu, bỏ ký tự lạ)
}

public static class MappingFields
{
    public static readonly IReadOnlyList<MappingField> All = new List<MappingField>
    {
        new("customer", "Mã khách hàng", "Mã định danh của khách hàng",
            "customerid", "customer", "custid", "makh", "makhachhang", "khachhang"),
        new("invoice", "Mã hóa đơn", "Mã hóa đơn hoặc mã đơn hàng",
            "invoiceno", "invoice", "invoiceid", "orderid", "orderno", "mahoadon", "sohoadon", "madonhang", "sodonhang"),
        new("date", "Ngày giao dịch", "Ngày giờ phát sinh giao dịch",
            "invoicedate", "date", "orderdate", "ngay", "ngaygiaodich", "ngaymua", "ngayban", "ngaylaphoadon"),
        new("qty", "Số lượng", "Số lượng sản phẩm trong dòng giao dịch",
            "quantity", "qty", "soluong", "sl"),
        new("price", "Đơn giá", "Giá bán của một đơn vị sản phẩm",
            "unitprice", "price", "dongia", "gia", "giaban"),
        new("stock", "Mã sản phẩm", "Mã sản phẩm (SKU)",
            "stockcode", "sku", "productcode", "productid", "masp", "masanpham"),
        new("product", "Tên sản phẩm", "Tên hoặc mô tả sản phẩm",
            "description", "productname", "product", "tensp", "tensanpham", "mota"),
    };
}

public class MappingViewModel
{
    public string Id { get; set; } = "";
    public List<string> Columns { get; set; } = new();
    public List<List<string>> Sample { get; set; } = new();
    public Dictionary<string, string> Selected { get; set; } = new();   // khóa trường -> tên cột đã chọn
    public string? Error { get; set; }
}
