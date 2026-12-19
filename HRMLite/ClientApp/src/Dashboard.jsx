import { useCallback, useEffect, useMemo, useState } from "react";
import axios from "axios";
import { Bar, Line } from "react-chartjs-2";
import {
  Chart as ChartJS,
  CategoryScale,
  LinearScale,
  BarElement,
  PointElement,
  LineElement,
  Tooltip,
  Legend,
  Filler
} from "chart.js";

ChartJS.register(CategoryScale, LinearScale, BarElement, PointElement, LineElement, Tooltip, Legend, Filler);

const api = axios.create({ baseURL: "", withCredentials: true });
const localNow = new Date();
const monthValue = `${localNow.getFullYear()}-${String(localNow.getMonth() + 1).padStart(2, "0")}`;
const formatDateTime = value => value ? new Date(value).toLocaleString("vi-VN") : "—";
const formatMoney = value => Number(value || 0).toLocaleString("vi-VN") + " đ";

export default function Dashboard() {
  const [stats, setStats] = useState(null);
  const [csrf, setCsrf] = useState("");
  const [message, setMessage] = useState("");
  const [today, setToday] = useState(null);
  const [clock, setClock] = useState(new Date());
  const [serverOffset, setServerOffset] = useState(0);
  const [month, setMonth] = useState(monthValue);
  const [departmentId, setDepartmentId] = useState("");
  const [timesheet, setTimesheet] = useState(null);
  const [loadingTimesheet, setLoadingTimesheet] = useState(false);
  const [leave, setLeave] = useState({
    leaveType: "Phép năm",
    startDate: "",
    endDate: "",
    reason: "",
    isEmergency: false,
    overtimeHours: 0,
    proposedCheckIn: "",
    proposedCheckOut: ""
  });
  const [requests, setRequests] = useState([]);
  const [isHr, setIsHr] = useState(false);

  const refreshToday = useCallback(async () => {
    try {
      const result = await api.get("/api/attendance/today");
      setToday(result.data);
      if (result.data.serverTime) setServerOffset(new Date(result.data.serverTime).getTime() - Date.now());
    } catch {
      setToday(null);
    }
  }, []);

  const refreshTimesheet = useCallback(async selectedMonth => {
    setLoadingTimesheet(true);
    try {
      const [year, selected] = selectedMonth.split("-").map(Number);
      const result = await api.get("/api/timesheet/monthly", { params: { month: selected, year, departmentId: departmentId || undefined } });
      setTimesheet(result.data);
    } catch (error) {
      setTimesheet(null);
      setMessage(error.response?.data?.message || "Không tải được bảng chấm công tháng.");
    } finally {
      setLoadingTimesheet(false);
    }
  }, [departmentId]);

  const refreshRequests = useCallback(async () => {
    try {
      const result = await api.get("/api/leave-requests");
      setRequests(result.data);
    } catch {
      setRequests([]);
    }
  }, []);

  useEffect(() => {
    api.get("/api/security/csrf").then(result => setCsrf(result.data.token)).catch(() => {});
    refreshToday();
    refreshTimesheet(month);
    refreshRequests();
    api.get("/api/reports/dashboard").then(result => {
      setStats(result.data);
      setIsHr(true);
    }).catch(() => setIsHr(false));
    const refresh = window.setInterval(() => {
      refreshToday();
      refreshTimesheet(month);
      refreshRequests();
    }, 60000);
    return () => {
      window.clearInterval(refresh);
    };
  }, [month, refreshToday, refreshTimesheet, refreshRequests]);

  useEffect(() => {
    const tick = window.setInterval(() => setClock(new Date(Date.now() + serverOffset)), 1000);
    return () => window.clearInterval(tick);
  }, [serverOffset]);

  async function attendance(action) {
    try {
      const result = await api.post(`/api/attendance/${action}`, {}, { headers: { "X-CSRF-TOKEN": csrf } });
      setMessage(result.data.message);
      await refreshToday();
      await refreshTimesheet(month);
    } catch (error) {
      setMessage(error.response?.data?.message || "Không thể thực hiện chấm công.");
    }
  }

  async function submitLeave(event) {
    event.preventDefault();
    const payload = {
      ...leave,
      proposedCheckIn: leave.proposedCheckIn ? `${leave.proposedCheckIn}:00` : null,
      proposedCheckOut: leave.proposedCheckOut ? `${leave.proposedCheckOut}:00` : null
    };
    try {
      const result = await api.post("/api/leave-requests", payload, { headers: { "X-CSRF-TOKEN": csrf } });
      setMessage(result.data.message || "Đã gửi đơn.");
      setLeave({ ...leave, reason: "", overtimeHours: 0, proposedCheckIn: "", proposedCheckOut: "" });
      await refreshRequests();
    } catch (error) {
      setMessage(error.response?.data?.message || "Không thể gửi đơn.");
    }
  }

  async function reviewRequest(id, approve) {
    const reason = window.prompt(approve ? "Ghi chú phê duyệt (có thể để trống):" : "Nhập lý do từ chối đơn:");
    if (reason === null || (!approve && !reason.trim())) return;
    try {
      const result = await api.put(`/api/leave-requests/${id}/approve`, { approve, reason }, { headers: { "X-CSRF-TOKEN": csrf } });
      setMessage(result.data.message || "Đã cập nhật đơn.");
      await refreshRequests();
    } catch (error) {
      setMessage(error.response?.data?.message || "Không thể duyệt đơn.");
    }
  }

  const clockText = useMemo(() => clock.toLocaleTimeString("vi-VN"), [clock]);
  const departmentData = useMemo(() => ({
    labels: stats?.departments?.map(item => item.tenPhongBan) || [],
    datasets: [{ label: "Nhân viên", data: stats?.departments?.map(item => item.employees) || [] }]
  }), [stats]);
  const attendanceData = useMemo(() => ({
    labels: ["Đúng giờ", "Đi trễ", "Nghỉ phép"],
    datasets: [{ label: "Tỷ lệ (%)", data: [stats?.monthlyAttendance?.onTimeRate || 0, stats?.monthlyAttendance?.lateRate || 0, stats?.monthlyAttendance?.leaveRate || 0] }]
  }), [stats]);
  const salaryData = useMemo(() => ({
    labels: stats?.salaryTrend?.map(item => item.period) || [],
    datasets: [{ label: "Tổng quỹ lương", data: stats?.salaryTrend?.map(item => item.total) || [], tension: 0.25 }]
  }), [stats]);

  return <main className="container-fluid py-3">
    <header className="d-flex flex-wrap justify-content-between align-items-center mb-4 gap-3">
      <div><div className="eyebrow">HRM LITE · NHÓM 3</div><h1>Bảng điều khiển HRM Lite</h1><p className="text-secondary mb-0">Chấm công, theo dõi bảng công và các nghiệp vụ nhân sự.</p></div>
      <div className="text-end"><div className="small text-secondary">Đồng hồ hệ thống</div><div className="fs-3 fw-semibold">{clockText}</div><div className="small text-secondary">Đồng bộ theo thời gian máy chủ: {formatDateTime(today?.serverTime)}</div></div>
    </header>

    {message && <div className="alert alert-info alert-dismissible">{message}<button type="button" className="btn-close" onClick={() => setMessage("")}></button></div>}

    {isHr && stats && <>
      <section className="row g-3 mb-4">
        {[["Nhân viên đang làm", stats.totalEmployees], ["Có chấm công hôm nay", stats.presentToday], ["Đi trễ hôm nay", stats.lateToday], ["Đơn chờ duyệt", stats.pendingLeave], ["Quỹ lương tháng", formatMoney(stats.payrollCost)]].map(([label, value]) => <div className="col-6 col-xl" key={label}><div className="stat-card h-100"><div>{label}</div><strong>{value}</strong></div></div>)}
      </section>
      <section className="row g-3 mb-4">
        <div className="col-lg-4"><div className="card p-3 h-100"><h5>Cơ cấu nhân sự theo phòng ban</h5><Bar data={departmentData} options={{ responsive: true, plugins: { legend: { display: false } } }} /></div></div>
        <div className="col-lg-4"><div className="card p-3 h-100"><h5>Tỷ lệ chuyên cần trong tháng</h5><Bar data={attendanceData} options={{ responsive: true, plugins: { legend: { display: false }, tooltip: { callbacks: { label: context => `${context.parsed.y}%` } } }, scales: { y: { beginAtZero: true, max: 100, ticks: { callback: value => `${value}%` } } } }} /></div></div>
        <div className="col-lg-4"><div className="card p-3 h-100"><h5>Biến động quỹ lương</h5><Line data={salaryData} options={{ responsive: true, plugins: { legend: { display: false } }, scales: { y: { ticks: { callback: value => Number(value).toLocaleString("vi-VN") } } } }} /></div></div>
      </section>
    </>}

    {!isHr && <section className="row g-3 mb-4">
      <div className="col-lg-5"><div className="card p-3 h-100">
        <h5>Chấm công trực tuyến</h5>
        <div className="text-secondary small mb-2">{today?.employee?.maNhanVien} · {today?.employee?.hoTen}</div>
        <div className="mb-2">Ca làm: <strong>{today?.shift?.tenCa || "Chưa được phân ca"}</strong></div>
        <div className="mb-2">Khung giờ: <strong>{today?.shift ? `${today.shift.start} – ${today.shift.end}` : "—"}</strong></div>
        <div className="mb-2">Trạng thái: <span className="badge text-bg-info">{today?.status || "Chưa tải trạng thái"}</span></div>
        <div className="small text-secondary mb-3">Check-in: {formatDateTime(today?.checkIn)}<br/>Check-out: {formatDateTime(today?.checkOut)}</div>
        <div className="d-flex gap-2"><button className="btn btn-success" disabled={!csrf || !today?.employee || Boolean(today?.checkIn)} onClick={() => attendance("checkin")}>Check-in</button><button className="btn btn-primary" disabled={!csrf || !today?.employee || !today?.checkIn || Boolean(today?.checkOut)} onClick={() => attendance("checkout")}>Check-out</button></div>
      </div></div>
      <div className="col-lg-7"><div className="card p-3 h-100">
        <h5>Gửi đơn nghỉ phép / OT / giải trình</h5>
        <form onSubmit={submitLeave} className="row g-2">
          <div className="col-md-6"><label className="form-label">Loại đơn</label><select className="form-select" value={leave.leaveType} onChange={event => setLeave({ ...leave, leaveType: event.target.value })}><option>Phép năm</option><option>Không lương</option><option>Làm thêm giờ (OT)</option><option>Giải trình quên chấm công</option></select></div>
          <div className="col-md-3"><label className="form-label">Từ ngày</label><input className="form-control" type="date" required value={leave.startDate} onChange={event => setLeave({ ...leave, startDate: event.target.value })}/></div>
          <div className="col-md-3"><label className="form-label">Đến ngày</label><input className="form-control" type="date" required value={leave.endDate} onChange={event => setLeave({ ...leave, endDate: event.target.value })}/></div>
          {leave.leaveType.includes("OT") && <div className="col-md-4"><label className="form-label">Số giờ OT</label><input className="form-control" type="number" min="0.5" step="0.5" required value={leave.overtimeHours} onChange={event => setLeave({ ...leave, overtimeHours: Number(event.target.value) })}/></div>}
          {leave.leaveType.includes("Giải trình") && <><div className="col-md-6"><label className="form-label">Giờ vào đề xuất</label><input className="form-control" type="datetime-local" value={leave.proposedCheckIn} onChange={event => setLeave({ ...leave, proposedCheckIn: event.target.value })}/></div><div className="col-md-6"><label className="form-label">Giờ ra đề xuất</label><input className="form-control" type="datetime-local" value={leave.proposedCheckOut} onChange={event => setLeave({ ...leave, proposedCheckOut: event.target.value })}/></div></>}
          <div className="col-12"><label className="form-label">Lý do</label><textarea className="form-control" required value={leave.reason} onChange={event => setLeave({ ...leave, reason: event.target.value })}/></div>
          <div className="col-12 form-check ms-2"><input className="form-check-input" type="checkbox" checked={leave.isEmergency} onChange={event => setLeave({ ...leave, isEmergency: event.target.checked })}/><label className="form-check-label">Đơn đột xuất</label></div>
          <div className="col-12"><button className="btn btn-primary" disabled={!csrf}>Gửi đơn</button></div>
        </form>
      </div></div>
    </section>}

    <section className="card p-3 mb-4">
      <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3"><div><h5 className="mb-1">Bảng chấm công tổng hợp tháng</h5><div className="small text-secondary">Nhân viên chỉ xem dữ liệu của mình; HR có thể lọc theo phòng ban.</div></div><div className="d-flex flex-wrap gap-2">{isHr && <select className="form-select" style={{ maxWidth: "220px" }} value={departmentId} onChange={event => { setDepartmentId(event.target.value); }}><option value="">Tất cả phòng ban</option>{stats?.departments?.map(item => <option key={item.id} value={item.id}>{item.tenPhongBan}</option>)}</select>}<input className="form-control" type="month" style={{ maxWidth: "190px" }} value={month} onChange={event => setMonth(event.target.value)}/><a className="btn btn-outline-success" href={`/ChamCong/ExportExcel?month=${Number(month.split("-")[1])}&year=${Number(month.split("-")[0])}${departmentId ? `&departmentId=${departmentId}` : ""}`}>Xuất Excel</a></div></div>
      {loadingTimesheet && <div className="text-secondary">Đang tải bảng công...</div>}
      {timesheet && <div className="table-responsive"><table className="table table-sm table-bordered text-center align-middle"><thead className="table-light"><tr><th className="text-start">Nhân viên</th>{Array.from({ length: timesheet.daysInMonth }, (_, index) => <th key={index + 1}>{index + 1}</th>)}</tr></thead><tbody>{timesheet.items.map(item => <tr key={item.employeeId}><th className="text-start text-nowrap">{item.employeeCode}<br/><span className="fw-normal">{item.employeeName}</span></th>{item.days.map(day => <td key={day.date} title={`${new Date(day.date).toLocaleDateString("vi-VN")} · ${day.status} · ${day.workingUnits} công`} className="small">{day.status === "Đúng giờ" ? "✓" : day.status.includes("trễ") ? "T" : day.status.includes("Nghỉ") ? "P" : day.status.includes("Thiếu") ? "?" : day.workingUnits > 0 ? day.workingUnits : "·"}</td>)}</tr>)}</tbody></table></div>}
      {!loadingTimesheet && !timesheet && <div className="text-secondary">Chưa có dữ liệu bảng công.</div>}
      <div className="small text-secondary">Ký hiệu: ✓ đúng giờ · T đi trễ · P nghỉ phép · ? thiếu giờ ra · số là công quy đổi.</div>
    </section>

    <section className="card p-3">
      <h5>Đơn nghỉ phép, OT và giải trình</h5>
      {requests.length === 0 ? <div className="text-secondary">Chưa có đơn.</div> : <div className="table-responsive"><table className="table table-striped align-middle"><thead><tr><th>Nhân viên</th><th>Loại đơn</th><th>Thời gian</th><th>Lý do</th><th>Trạng thái</th>{isHr && <th>Thao tác</th>}</tr></thead><tbody>{requests.map(request => <tr key={request.id}><td>{request.employeeName}</td><td>{request.loaiNghi}</td><td>{new Date(request.tuNgay).toLocaleDateString("vi-VN")} – {new Date(request.denNgay).toLocaleDateString("vi-VN")}</td><td>{request.lyDo}</td><td>{request.trangThai}</td>{isHr && <td>{request.trangThai === "Pending" && <div className="d-flex gap-1"><button className="btn btn-sm btn-success" onClick={() => reviewRequest(request.id, true)}>Duyệt</button><button className="btn btn-sm btn-outline-danger" onClick={() => reviewRequest(request.id, false)}>Từ chối</button></div>}</td>}</tr>)}</tbody></table></div>}
    </section>
  </main>;
}
