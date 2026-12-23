/* global Chart */
// Dashboard: chuyển trang, nút "Xem thêm" và các biểu đồ.
// Dữ liệu lấy từ khối <script id="dashboard-data" type="application/json"> trong view.
(function () {
    'use strict';

    const data = JSON.parse(document.getElementById('dashboard-data').textContent);
    const charts = [];

    // ---- 1. Chuyển giữa hai trang bằng menu bên trái (dùng #thong-ke, #phan-nhom trên địa chỉ) ----
    // Phần 1 và 2 không phụ thuộc Chart.js nên luôn hoạt động, kể cả khi thư viện biểu đồ không tải được.
    const pages = ['thong-ke', 'phan-nhom'];

    function showPage() {
        const hash = location.hash.slice(1);
        const name = pages.includes(hash) ? hash : 'thong-ke';
        pages.forEach(function (p) {
            document.getElementById('page-' + p).hidden = (p !== name);
            document.querySelector('[data-page="' + p + '"]').classList.toggle('active', p === name);
        });
        charts.forEach(function (c) { c.resize(); });   // biểu đồ vừa được hiện ra cần tính lại kích thước
        window.scrollTo(0, 0);
    }

    window.addEventListener('hashchange', showPage);
    showPage();

    // ---- 2. Nút "Xem thêm" của bảng Top 10 ----
    document.querySelectorAll('[data-toggle-more]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            const table = document.getElementById(btn.dataset.toggleMore);
            const expanded = table.classList.toggle('expanded');
            btn.textContent = expanded ? 'Thu gọn' : btn.dataset.label;
        });
    });

    // ---- 3. Biểu đồ (cần Chart.js) ----
    function showChartError(message) {
        document.querySelectorAll('.chart-box').forEach(function (box) {
            box.innerHTML = '';
            const div = document.createElement('div');
            div.className = 'chart-error';
            div.textContent = message;
            box.appendChild(div);
        });
    }

    function drawCharts() {
        const fmt = new Intl.NumberFormat('vi-VN');
        const months = data.months;
        const segments = data.segments;
        const points = data.points;
        const colors = data.colors;

        Chart.defaults.font.family = '"Segoe UI", system-ui, -apple-system, Roboto, Arial, sans-serif';
        Chart.defaults.color = '#64748B';

        // Doanh thu theo tháng (tháng chưa đủ ngày tô màu nhạt)
        charts.push(new Chart(document.getElementById('revenueChart'), {
            type: 'bar',
            data: {
                labels: months.map(function (m) { return m.month; }),
                datasets: [{
                    label: 'Doanh thu',
                    data: months.map(function (m) { return m.revenue; }),
                    backgroundColor: months.map(function (m) { return m.partial ? '#34D399' : '#047857'; }),
                    borderRadius: 4,
                    maxBarThickness: 48
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: { callbacks: { label: function (ctx) { return fmt.format(ctx.parsed.y); } } }
                },
                scales: {
                    x: { grid: { display: false } },
                    y: { grid: { color: '#EEF2F0' }, ticks: { callback: function (v) { return fmt.format(v); } } }
                }
            }
        }));

        // Phân bố khách hàng: mỗi phân khúc một màu, cùng thứ tự với bảng
        charts.push(new Chart(document.getElementById('scatterChart'), {
            type: 'scatter',
            data: {
                datasets: segments.map(function (s, i) {
                    return {
                        label: s.name,
                        data: points
                            .filter(function (p) { return p.segment === s.name; })
                            .map(function (p) { return { x: p.recency, y: p.monetary }; }),
                        backgroundColor: colors[i] + 'B3',
                        pointRadius: 3.5
                    };
                })
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: false,
                plugins: {
                    legend: { position: 'bottom', labels: { usePointStyle: true } },
                    tooltip: {
                        callbacks: {
                            label: function (ctx) {
                                return ctx.dataset.label + ': ' + ctx.parsed.x + ' ngày, ' + fmt.format(ctx.parsed.y);
                            }
                        }
                    }
                },
                scales: {
                    x: { title: { display: true, text: 'Recency (số ngày từ lần mua cuối)' }, grid: { color: '#EEF2F0' } },
                    y: { type: 'logarithmic', title: { display: true, text: 'Monetary (thang log)' }, grid: { color: '#EEF2F0' } }
                }
            }
        }));

        // Tỷ trọng khách hàng
        charts.push(new Chart(document.getElementById('customerShareChart'), {
            type: 'doughnut',
            data: {
                labels: segments.map(function (s) { return s.name; }),
                datasets: [{
                    data: segments.map(function (s) { return s.customerShare; }),
                    backgroundColor: colors,
                    borderWidth: 2,
                    borderColor: '#F8FAF9'
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                cutout: '62%',
                plugins: {
                    legend: { position: 'bottom', labels: { usePointStyle: true } },
                    tooltip: { callbacks: { label: function (ctx) { return ctx.label + ': ' + ctx.parsed.toFixed(1) + '%'; } } }
                }
            }
        }));

        // Tỷ trọng doanh thu
        charts.push(new Chart(document.getElementById('revenueShareChart'), {
            type: 'bar',
            data: {
                labels: segments.map(function (s) { return s.name; }),
                datasets: [{
                    data: segments.map(function (s) { return s.revenueShare; }),
                    backgroundColor: colors,
                    borderRadius: 4,
                    maxBarThickness: 36
                }]
            },
            options: {
                indexAxis: 'y',
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: { callbacks: { label: function (ctx) { return ctx.parsed.x.toFixed(1) + '%'; } } }
                },
                scales: {
                    x: { grid: { color: '#EEF2F0' }, ticks: { callback: function (v) { return v + '%'; } } },
                    y: { grid: { display: false } }
                }
            }
        }));
    }

    if (typeof Chart === 'undefined') {
        showChartError('Không tải được thư viện biểu đồ Chart.js. Hãy kiểm tra file wwwroot/chartjs/chart.umd.js.');
    } else {
        try {
            drawCharts();
            showPage();   // tính lại kích thước biểu đồ theo trang đang hiện
        } catch (e) {
            console.error(e);
            showChartError('Không vẽ được biểu đồ: ' + e.message);
        }
    }
})();
