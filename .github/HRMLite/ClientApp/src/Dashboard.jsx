import { useEffect, useState } from "react";
import axios from "axios";
import { Bar, Doughnut, Line } from "react-chartjs-2";
import {
  Chart as ChartJS,
  CategoryScale,
  LinearScale,
  BarElement,
  PointElement,
  LineElement,
  ArcElement,
  Tooltip,
  Legend
} from "chart.js";

ChartJS.register(
  CategoryScale,
  LinearScale,
  BarElement,
  PointElement,
  LineElement,
  ArcElement,
  Tooltip,
  Legend
);

const api = axios.create({ baseURL: "", withCredentials: true });

const money = value => `${Number(value || 0).toLocaleString("vi-VN")} đ`;

export default function Dashboard() {
  const [stats, setStats] = useState(null);
  const [csrf, setCsrf] = useState("");
  const [message, setMessage] = useState("");
  const [leave, setLeave] = useState({
    leaveType: "Phép năm",
    startDate: "",
    endDate: "",
    reason: "",
    isEmergency: false,
    overtimeHours: 0
  });

  async function loadDashboard() {
    try {
      const response = await api.get("/api/reports/dashboard");
      setStats(response.data);
      setMessage("");
    } catch {
      setMessage("Bạn cần đăng nhập bằng tài khoản HR/Admin để xem Dashboard.");
    }
  }

  useEffect(() => {
    api.get("/api/security/csrf")
      .then(response => setCsrf(response.data.token))
      .catch(() => {});
    loadDashboard();
  }, []);

  async function attendance(action) {
    try {
      const response = await api.post(
        `/api/attendance/${action}`,
        {},
        { headers: { "X-CSRF-TOKEN": csrf } }
      );
      setMessage(response.data.message);
      await loadDashboard();
    } catch (error) {
      setMessage(error.response?.data?.message || "Không thể thực hiện chấm công.");
    }
  }

  async function submitLeave(event) {
    event.preventDefault();
    try {
      const response = await api.post(
        "/api/leave-requests",
        leave,
        { headers: { "X-CSRF-TOKEN": csrf } }
      );
      setMessage(response.data.message || "Đã gửi đơn.");
    } catch (error) {
      setMessage(error.response?.data?.message || "Không thể gửi đơn nghỉ.");
    }
  }

  const departmentChart = stats ? {
    labels: stats.departments.map(item => item.tenPhongBan),
    datasets: [{
      label: "Nhân viên",
      data: stats.departments.map(item => item.employees)
    }]
  } : null;

  const attendanceTrendChart = stats ? {
    labels: stats.attendanceTrend.map(item => item.month),
    datasets: [{
      label: "Tỷ lệ chuyên cần (%)",
      data: stats.attendanceTrend.map(item => item.rate),
      tension: 0.3
    }]
  } : null;

  const payrollTrendChart = stats ? {
    labels: stats.payrollTrend.map(item => item.month),
    datasets: [{
      label: "Tổng quỹ lương",
      data: stats.payrollTrend.map(item => item.total),
      tension: 0.3
    }]
  } : null;

  const todayAttendanceChart = stats ? {
    labels: ["Có chấm công", "Nghỉ phép", "Chưa ghi nhận"],
    datasets: [{
      data: [
        stats.presentToday,
        stats.onLeaveToday,
        Math.max(0, stats.totalEmployees - stats.presentToday - stats.onLeaveToday)
      ]
    }]
  } : null;

  return (
    <main className="container py-4">
      <header className="d-flex justify-content-between align-items-center mb-4">
        <div>
          <div className="eyebrow">HRM LITE · NHÓM 3 DT13</div>
          <h1>Dashboard nhân sự</h1>
          <p className="text-secondary mb-0">Tổng quan nhân sự, chuyên cần và quỹ lương</p>
        </div>
        <span className="badge text-bg-primary">ReactJS</span>
      </header>

      {message && <div className="alert alert-info">{message}</div>}

      {stats && (
        <>
          <section className="row g-3 mb-4">
            {[
              ["Nhân viên", stats.totalEmployees],
              ["Có chấm công hôm nay", stats.presentToday],
              ["Đi trễ", stats.lateToday],
              ["Đơn chờ duyệt", stats.pendingLeave],
              ["Quỹ lương tháng", money(stats.payrollCost)]
            ].map(([label, value]) => (
              <div className="col-6 col-lg" key={label}>
                <div className="stat-card">
                  <div>{label}</div>
                  <strong>{value}</strong>
                </div>
              </div>
            ))}
          </section>

          <section className="row g-3 mb-4">
            <div className="col-lg-6">
              <div className="card p-3 h-100">
                <h5>Cơ cấu nhân sự theo phòng ban</h5>
                <Bar
                  data={departmentChart}
                  options={{
                    responsive: true,
                    maintainAspectRatio: true,
                    plugins: { legend: { display: false } }
                  }}
                />
              </div>
            </div>
            <div className="col-lg-6">
              <div className="card p-3 h-100">
                <h5>Tình hình chấm công hôm nay</h5>
                <Doughnut
                  data={todayAttendanceChart}
                  options={{ responsive: true }}
                />
              </div>
            </div>
          </section>

          <section className="row g-3 mb-4">
            <div className="col-lg-6">
              <div className="card p-3 h-100">
                <h5>Tỷ lệ chuyên cần theo tháng</h5>
                <Line
                  data={attendanceTrendChart}
                  options={{
                    responsive: true,
                    scales: { y: { beginAtZero: true, max: 100 } }
                  }}
                />
              </div>
            </div>
            <div className="col-lg-6">
              <div className="card p-3 h-100">
                <h5>Biến động tổng quỹ lương</h5>
                <Line
                  data={payrollTrendChart}
                  options={{
                    responsive: true,
                    scales: {
                      y: {
                        beginAtZero: true,
                        ticks: {
                          callback: value => Number(value).toLocaleString("vi-VN")
                        }
                      }
                    }
                  }}
                />
              </div>
            </div>
          </section>
        </>
      )}

      <section className="row g-3">
        <div className="col-md-5">
          <div className="card p-3 h-100">
            <h5>Chấm công nhanh</h5>
            <p className="text-secondary">Sử dụng tài khoản đã liên kết hồ sơ nhân viên.</p>
            <div className="d-flex gap-2">
              <button className="btn btn-success" onClick={() => attendance("checkin")}>Check-in</button>
              <button className="btn btn-primary" onClick={() => attendance("checkout")}>Check-out</button>
            </div>
          </div>
        </div>
        <div className="col-md-7">
          <div className="card p-3">
            <h5>Gửi đơn nghỉ phép</h5>
            <form onSubmit={submitLeave} className="row g-2">
              <div className="col-md-6">
                <select
                  className="form-select"
                  value={leave.leaveType}
                  onChange={event => setLeave({ ...leave, leaveType: event.target.value })}
                >
                  <option>Phép năm</option>
                  <option>Không lương</option>
                  <option>Đi trễ</option>
                  <option>Về sớm</option>
                  <option>Làm thêm giờ (OT)</option>
                </select>
              </div>
              <div className="col-md-6">
                <input
                  className="form-control"
                  type="date"
                  required
                  value={leave.startDate}
                  onChange={event => setLeave({ ...leave, startDate: event.target.value })}
                />
              </div>
              <div className="col-md-6">
                <input
                  className="form-control"
                  type="date"
                  required
                  value={leave.endDate}
                  onChange={event => setLeave({ ...leave, endDate: event.target.value })}
                />
              </div>
              <div className="col-md-6">
                <input
                  className="form-control"
                  type="number"
                  min="0"
                  step="0.5"
                  placeholder="Số giờ OT (nếu là đơn OT)"
                  value={leave.overtimeHours}
                  onChange={event => setLeave({ ...leave, overtimeHours: Number(event.target.value) })}
                />
              </div>
              <div className="col-12">
                <textarea
                  className="form-control"
                  required
                  placeholder="Lý do"
                  value={leave.reason}
                  onChange={event => setLeave({ ...leave, reason: event.target.value })}
                />
              </div>
              <div className="col-12 form-check ms-2">
                <input
                  className="form-check-input"
                  type="checkbox"
                  checked={leave.isEmergency}
                  onChange={event => setLeave({ ...leave, isEmergency: event.target.checked })}
                />
                <label className="form-check-label">Đơn đột xuất</label>
              </div>
              <div className="col-12">
                <button className="btn btn-primary" disabled={!csrf}>Gửi đơn</button>
              </div>
            </form>
          </div>
        </div>
      </section>
    </main>
  );
}
