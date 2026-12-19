namespace ShoppingAnalysisWeb.Models;

// Khớp với cấu trúc result.json do analyze.py ghi ra.
// Tên thuộc tính PascalCase tự khớp với khóa camelCase trong JSON.
public class AnalysisResult
{
    public ResultMeta Meta { get; set; } = new();
    public List<CleaningStep> Cleaning { get; set; } = new();
    public KpiSet Kpi { get; set; } = new();
    public List<MonthRevenue> RevenueByMonth { get; set; } = new();
    public List<ProductStat> TopProductsByRevenue { get; set; } = new();
    public List<ProductStat> TopProductsByQuantity { get; set; } = new();
    public ClusteringResult Clustering { get; set; } = new();
}

public class ResultMeta
{
    public int RowsRaw { get; set; }
    public int RowsClean { get; set; }
    public int RowsWithCustomer { get; set; }
    public string DateFrom { get; set; } = "";
    public string DateTo { get; set; } = "";
    public string SnapshotDate { get; set; } = "";
    public string GeneratedAt { get; set; } = "";
}

public class CleaningStep
{
    public string Step { get; set; } = "";
    public int Removed { get; set; }
    public int Remaining { get; set; }
}

public class KpiSet
{
    public double TotalRevenue { get; set; }
    public int Orders { get; set; }
    public int Customers { get; set; }
    public double AvgOrderValue { get; set; }
    public long TotalUnits { get; set; }
    public int Products { get; set; }
    public double IdentifiedRevenueShare { get; set; }
}

public class MonthRevenue
{
    public string Month { get; set; } = "";
    public double Revenue { get; set; }
    public int Orders { get; set; }
    public bool Partial { get; set; }
}

public class ProductStat
{
    public string Code { get; set; } = "";
    public string? Name { get; set; }
    public double Revenue { get; set; }
    public long Quantity { get; set; }
}

public class ClusteringResult
{
    public int K { get; set; }
    public double Inertia { get; set; }
    public List<ElbowPoint> Elbow { get; set; } = new();
    public List<SegmentStat> Segments { get; set; } = new();
    public List<ScatterPoint> Scatter { get; set; } = new();
}

public class ElbowPoint
{
    public int K { get; set; }
    public double Inertia { get; set; }
}

public class SegmentStat
{
    public string Name { get; set; } = "";
    public int Customers { get; set; }
    public double CustomerShare { get; set; }   // đơn vị %
    public double RevenueShare { get; set; }    // đơn vị %
    public double AvgRecency { get; set; }
    public double AvgFrequency { get; set; }
    public double AvgMonetary { get; set; }
}

public class ScatterPoint
{
    public int Recency { get; set; }
    public double Monetary { get; set; }
    public string Segment { get; set; } = "";
}

