""" Đọc raw.csv hoặc raw.xlsx rồi làm sạch dữ liệu, thống kê, tính RFM và phân cụm bằng K-Means. Ghi result.json và customers.csv."""
import json
import sys
import traceback
from datetime import datetime
from pathlib import Path

import numpy as np
import pandas as pd

# Khóa là tên ngắn dùng trong code, giá trị là tên cột trong file dữ liệu.
# Trang Mapping sau này sẽ ghi mapping.json để thay các giá trị này.

DEFAULT_COL = {
    "customer": "CustomerID",
    "invoice": "InvoiceNo",
    "date": "InvoiceDate", 
    "qty": "Quantity",
    "price": "UnitPrice",
    "stock": "StockCode",
    "product": "Description",
}

# Các mã không phải là mã sản phẩm
NON_PRODUCT_CODES = {"POST", "DOT", "M", "BANK CHARGES", "AMAZONFEE", "CRUK", "D" , "S", "C2", "B"}

K = 4                 # số phân khúc
MIN_CUSTOMERS = 50    # số khách tối thiểu để phân cụm


class AnalysisError(Exception):
    """Lỗi có thông báo thân thiện để hiển thị cho người dùng."""


# ============================================================ 1. Đọc dữ liệu
def read_csv(path: Path, nrows=None):
    for encoding in ("utf-8-sig", "cp1258", "latin-1"):
        try:
            with open(path, encoding=encoding) as f:
                header = f.readline()

            sep = max([",", ";", "\t", "|"], key=header.count)

            return pd.read_csv(
                path,
                encoding=encoding,
                sep=sep,
                nrows=nrows
            )
        except UnicodeDecodeError:
            continue

    raise AnalysisError("Không đọc được file CSV (sai bảng mã).")

def load_raw(workspace: Path, nrows=None) -> pd.DataFrame:
    xlsx_path = workspace / "raw.xlsx"
    csv_path = workspace / "raw.csv"

    if xlsx_path.exists():
        return pd.read_excel(xlsx_path, nrows=nrows)

    if csv_path.exists():
        return read_csv(csv_path, nrows)

    raise AnalysisError("Không tìm thấy file dữ liệu trong workspace.")

def load_mapping(workspace: Path) -> dict:
    path = workspace / "mapping.json"
    if path.exists():
        return {**DEFAULT_COL, **json.loads(path.read_text(encoding="utf-8"))}
    return dict(DEFAULT_COL)


# ========================================================= 2. Làm sạch dữ liệu
def find_reversed_purchases(df):
    """Các dòng MUA đã bị hủy toàn bộ về sau: có một dòng hủy khớp
    (cùng khách, cùng mã sản phẩm, cùng số lượng) xảy ra sau đó"""
    is_cancel = df["invoice"].str.upper().str.startswith("C").fillna(False)
    has_cust = df["customer"].notna()
    work = df.assign(qabs=df["qty"].abs())
    keys = ["customer", "stock", "qabs"]

    canc = work[is_cancel & has_cust & (work["qty"] < 0)][keys + ["date"]].copy()
    buy = work[~is_cancel & has_cust & (work["qty"] > 0)][keys + ["date"]].copy()
    canc["n"] = canc.groupby(keys).cumcount()
    buy["n"] = buy.groupby(keys).cumcount()

    buy = buy.rename_axis("row").reset_index()
    m = buy.merge(canc.rename(columns={"date": "cancel_date"}), on=keys + ["n"])
    m = m[m["cancel_date"] >= m["date"]]
    return pd.Index(m["row"].unique())

def parse_dates(values):
    dates = pd.to_datetime(values, errors="coerce")

    if dates.isna().mean() > 0.01:
        dayfirst = pd.to_datetime(
            values, errors="coerce", dayfirst=True
        )

        if dayfirst.isna().sum() < dates.isna().sum():
            return dayfirst

    return dates


def clean_data(raw: pd.DataFrame, col: dict):
    """Trả về (sales, customers, log).
    sales: mọi dòng hợp lệ (cho thống kê). 
    customers: chỉ dòng có mã khách (cho RFM)."""
    # 1. Kiểm tra đủ cột, đổi tên về tên ngắn và chỉ giữ các cột cần dùng
    missing = [name for name in col.values() if name not in raw.columns]
    if missing:
        raise AnalysisError(
            f"File thiếu cột: {', '.join(missing)}. "
            f"Các cột hiện có: {', '.join(map(str, raw.columns))}."
        )
    df = raw.rename(columns={v: k for k, v in col.items()})[list(col)].copy()

    # 2. Chuẩn hóa kiểu dữ liệu
    df["date"] = parse_dates(df["date"])
    df["qty"] = pd.to_numeric(df["qty"], errors="coerce")
    df["price"] = pd.to_numeric(df["price"], errors="coerce")
    df["invoice"] = df["invoice"].astype("string").str.strip()
    if pd.api.types.is_float_dtype(df["customer"]):
        df["customer"] = df["customer"].astype("Int64")
    df["customer"] = df["customer"].astype("string").str.strip()
    df["customer"] = df["customer"].mask(df["customer"].isin(["", "nan", "NaN", "<NA>"]))
    df["stock"] = df["stock"].astype("string").str.strip()
    df["product"] = df["product"].astype("string").str.strip()

    # 3. Làm sạch tuần tự, ghi lại số dòng bị loại ở mỗi bước
    log = [{"step": "Dữ liệu ban đầu", "removed": 0, "remaining": len(df)}]

    def drop(rule, condition):
        nonlocal df
        removed = int(condition.sum())
        df = df[~condition]
        log.append({"step": rule, "removed": removed, "remaining": len(df)})

    drop("Dòng trùng lặp hoàn toàn", df.duplicated())
    drop("Ngày giờ không đọc được", df["date"].isna())
    drop("Số lượng hoặc đơn giá không đọc được", df["qty"].isna() | df["price"].isna())
    reversed_rows = find_reversed_purchases(df)     # phải tính trước khi bỏ hóa đơn hủy
    drop("Hóa đơn hủy (mã bắt đầu bằng 'C')", df["invoice"].str.upper().str.startswith("C").fillna(False))
    drop("Số lượng <= 0", df["qty"] <= 0)
    drop("Đơn giá <= 0", df["price"] <= 0)
    drop("Mã đặc biệt (phí ship, phí ngân hàng...)", df["stock"].str.upper().isin(NON_PRODUCT_CODES))
    drop("Đơn mua bị hủy toàn bộ sau đó", df.index.isin(reversed_rows))
    df["total"] = df["qty"] * df["price"]

    # 4. Tạo bộ dữ liệu
    sales = df.reset_index(drop=True)
    customers = sales.dropna(subset=["customer"]).reset_index(drop=True)
    log.append({"step": "Chỉ giữ dòng có mã khách (cho RFM)",
                "removed": len(sales) - len(customers), "remaining": len(customers)})
    return sales, customers, log


# ============================================================== 3. Thống kê
def compute_kpi(sales, customers):
    total_revenue = float(sales["total"].sum())
    total_orders = int(sales["invoice"].nunique())
    return {
        "totalRevenue": round(total_revenue, 2),
        "orders": total_orders,
        "customers": int(customers["customer"].nunique()),
        "avgOrderValue": round(total_revenue / total_orders, 2) if total_orders else 0.0,
        "totalUnits": int(sales["qty"].sum()),
        "products": int(sales["stock"].nunique()),
        "identifiedRevenueShare": round(float(customers["total"].sum()) / total_revenue, 4)
                                  if total_revenue else 0.0,
    }


def compute_revenue_by_month(sales):
    monthly = sales.groupby(sales["date"].dt.to_period("M")).agg(
        revenue=("total", "sum"), orders=("invoice", "nunique"))
    first, last = sales["date"].min().normalize(), sales["date"].max().normalize()
    rows = []
    for period, r in monthly.iterrows():
        # tháng đầu hoặc cuối chưa đủ ngày thì đánh dấu để dashboard ghi chú
        partial = ((period == monthly.index[0] and first > period.start_time.normalize())
                   or (period == monthly.index[-1] and last < period.end_time.normalize()))
        rows.append({"month": str(period), "revenue": round(float(r["revenue"]), 2),
                     "orders": int(r["orders"]), "partial": bool(partial)})
    return rows


def compute_top_products(sales, n=10):
    # Gộp theo mã sản phẩm; tên hiển thị là mô tả xuất hiện nhiều nhất của mã đó
    products = sales.groupby("stock").agg(
        product=("product", lambda s: s.mode().iat[0] if s.notna().any() else None),
        revenue=("total", "sum"),
        quantity=("qty", "sum"),
    )

    def to_rows(frame):
        return [{"code": str(code),
                 "name": None if pd.isna(r["product"]) else str(r["product"]),
                 "revenue": round(float(r["revenue"]), 2),
                 "quantity": int(r["quantity"])}
                for code, r in frame.iterrows()]

    return to_rows(products.nlargest(n, "revenue")), to_rows(products.nlargest(n, "quantity"))


# ================================================================== 4. RFM
def compute_rfm(customers):
    # Ngày mốc: 1 ngày sau giao dịch cuối cùng trong dữ liệu
    snapshot = customers["date"].max() + pd.Timedelta(days=1)
    rfm = customers.groupby("customer").agg(
        last_purchase=("date", "max"),
        frequency=("invoice", "nunique"),
        monetary=("total", "sum"),
    )
    rfm["recency"] = (snapshot - rfm["last_purchase"]).dt.days
    return rfm[["recency", "frequency", "monetary"]], snapshot


# ======================================================== 5. K-Means tự xây dựng
def prepare_features(rfm):
    # Lấy log cho F và M (lệch mạnh), rồi chuẩn hóa về trung bình 0, độ lệch chuẩn 1
    X = rfm[["recency", "frequency", "monetary"]].copy()
    X[["frequency", "monetary"]] = np.log1p(X[["frequency", "monetary"]])
    X = X.to_numpy()
    std = X.std(axis=0)
    std[std == 0] = 1          # cột không đổi thì không chia cho 0
    return (X - X.mean(axis=0)) / std


def assign(X, centers):
    """Gán mỗi điểm vào tâm gần nhất. Trả về (nhãn cụm, inertia)."""
    dist = ((X[:, None, :] - centers[None, :, :]) ** 2).sum(axis=2)
    return dist.argmin(axis=1), dist.min(axis=1).sum()


def kmeans(X, k, n_init=10, max_iter=100, seed=42):
    """K-Means. Trả về (nhãn cụm, tâm cụm, inertia) của lần chạy tốt nhất."""
    rng = np.random.default_rng(seed)
    best = None

    for _ in range(n_init):
        # Bước 1: chọn ngẫu nhiên k điểm làm tâm ban đầu
        centers = X[rng.choice(len(X), k, replace=False)]

        for _ in range(max_iter):
            # Bước 2: gán mỗi điểm vào tâm gần nhất
            labels, _ = assign(X, centers)

            # Bước 3: tâm mới = trung bình các điểm trong cụm (cụm rỗng thì giữ tâm cũ)
            new_centers = np.array([
                X[labels == j].mean(axis=0) if np.any(labels == j) else centers[j]
                for j in range(k)
            ])

            # Bước 4: dừng khi tâm không còn thay đổi
            if np.allclose(new_centers, centers):
                break
            centers = new_centers

        labels, inertia = assign(X, centers)
        if best is None or inertia < best[2]:
            best = (labels, centers, inertia)

    return best


def name_segments(rfm):
    """Tính đặc điểm từng cụm và đặt tên theo quy tắc (số thứ tự cụm có thể khác giữa các lần chạy)."""
    profile = rfm.groupby("cluster").agg(
        customers=("recency", "size"),
        recency=("recency", "mean"),
        frequency=("frequency", "mean"),
        monetary=("monetary", "mean"),
        revenue=("monetary", "sum"),
    )
    profile["customer_share"] = profile["customers"] / profile["customers"].sum() * 100
    profile["revenue_share"] = profile["revenue"] / profile["revenue"].sum() * 100

    if len(profile) < K:
        raise AnalysisError("Dữ liệu chưa đủ đa dạng để chia thành 4 phân khúc khách hàng.")

    vip = profile["monetary"].idxmax()          # chi nhiều nhất
    churn = profile["recency"].idxmax()         # lâu chưa mua nhất
    rest = profile.drop([vip, churn], errors="ignore")
    if len(rest) < 2:
        raise AnalysisError("Dữ liệu chưa đủ đa dạng để chia thành 4 phân khúc khách hàng.")
    loyal = rest["monetary"].idxmax()           # trong 2 cụm còn lại: chi nhiều hơn
    new = rest["monetary"].idxmin()             # chi ít hơn
    names = {vip: "Khách VIP", loyal: "Khách trung thành",
             new: "Khách mới / mua ít", churn: "Khách có nguy cơ rời bỏ"}

    profile["segment"] = profile.index.map(names)
    return profile.sort_values("monetary", ascending=False)


def run_clustering(rfm):
    X_scaled = prepare_features(rfm)

    elbow = [{"k": k, "inertia": round(float(kmeans(X_scaled, k)[2]), 1)} for k in range(2, 9)]

    labels, _, inertia = kmeans(X_scaled, K)
    rfm["cluster"] = labels
    profile = name_segments(rfm)
    rfm["segment"] = rfm["cluster"].map(profile["segment"])

    segments = [{
        "name": r["segment"],
        "customers": int(r["customers"]),
        "customerShare": round(float(r["customer_share"]), 1),
        "revenueShare": round(float(r["revenue_share"]), 1),
        "avgRecency": round(float(r["recency"]), 1),
        "avgFrequency": round(float(r["frequency"]), 1),
        "avgMonetary": round(float(r["monetary"]), 1),
    } for _, r in profile.iterrows()]

    # Mẫu tối đa 2.000 khách để vẽ biểu đồ phân tán cho nhẹ
    sample = rfm.sample(min(len(rfm), 2000), random_state=42)
    scatter = [{"recency": int(r["recency"]), "monetary": round(float(r["monetary"]), 2),
                "segment": r["segment"]} for _, r in sample.iterrows()]

    return {"k": K, "inertia": round(float(inertia), 1), "elbow": elbow,
            "segments": segments, "scatter": scatter}


# ============================================================ 6. Ghi kết quả
def write_json(path: Path, data: dict):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2, allow_nan=False),
                    encoding="utf-8")


def run(workspace: Path):
    (workspace / "error.json").unlink(missing_ok=True)
    (workspace / "result.json").unlink(missing_ok=True)

    raw = load_raw(workspace)
    sales, customers, log = clean_data(raw, load_mapping(workspace))
    if sales.empty:
        raise AnalysisError("Không còn dòng dữ liệu hợp lệ sau khi làm sạch.")

    rfm, snapshot = compute_rfm(customers)
    if len(rfm) < MIN_CUSTOMERS:
        raise AnalysisError(
            f"Chỉ có {len(rfm)} khách hàng có mã, cần ít nhất {MIN_CUSTOMERS} để phân khúc khách hàng.")
    clustering = run_clustering(rfm)

    top_by_revenue, top_by_quantity = compute_top_products(sales)
    result = {
        "meta": {
            "rowsRaw": int(len(raw)),
            "rowsClean": int(len(sales)),
            "rowsWithCustomer": int(len(customers)),
            "dateFrom": sales["date"].min().strftime("%Y-%m-%d"),
            "dateTo": sales["date"].max().strftime("%Y-%m-%d"),
            "snapshotDate": snapshot.strftime("%Y-%m-%d"),
            "generatedAt": datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
        },
        "cleaning": log,
        "kpi": compute_kpi(sales, customers),
        "revenueByMonth": compute_revenue_by_month(sales),
        "topProductsByRevenue": top_by_revenue,
        "topProductsByQuantity": top_by_quantity,
        "clustering": clustering,
    }
    write_json(workspace / "result.json", result)

    # Danh sách khách hàng kèm phân khúc, để người dùng tải về
    rfm.reset_index()[["customer", "recency", "frequency", "monetary", "segment"]].to_csv(
        workspace / "customers.csv", index=False, encoding="utf-8-sig")

def preview(workspace: Path):
    (workspace / "error.json").unlink(missing_ok=True)

    raw = load_raw(workspace, nrows=5)

    if raw.shape[1] < 2:
        raise AnalysisError(
            "File chỉ có một cột. Hãy kiểm tra lại dấu phân cách hoặc định dạng file."
        )

    write_json(workspace / "columns.json", {
        "columns": [str(c) for c in raw.columns],
        "sample": raw.fillna("").astype(str).values.tolist()
    })

def main():
    if len(sys.argv) < 2:
        print(
            "Cách dùng: python analyze.py <thư_mục_workspace> [--preview]",
            file=sys.stderr
        )
        sys.exit(2)

    workspace = Path(sys.argv[1])

    try:
        if "--preview" in sys.argv[2:]:
            preview(workspace)
        else:
            run(workspace)

    except AnalysisError as e:
        write_json(workspace / "error.json", {"message": str(e)})
        sys.exit(1)

    except Exception as e:
        traceback.print_exc()
        write_json(
            workspace / "error.json",
            {"message": f"Lỗi không mong đợi: {e}"}
        )
        sys.exit(1)


if __name__ == "__main__":
    main()
