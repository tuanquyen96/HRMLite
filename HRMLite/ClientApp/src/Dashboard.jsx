
import { useEffect, useState } from "react";
import axios from "axios";
import { Bar } from "react-chartjs-2";
import { Chart as ChartJS, CategoryScale, LinearScale, BarElement, Tooltip, Legend } from "chart.js";
ChartJS.register(CategoryScale, LinearScale, BarElement, Tooltip, Legend);

const api = axios.create({ baseURL: "", withCredentials: true });
export default function Dashboard() {
  const [stats, setStats] = useState(null);
  const [csrf, setCsrf] = useState("");
  const [message, setMessage] = useState("");
  const [leave, setLeave] = useState({ leaveType: "Phép năm", startDate: "", endDate: "", reason: "", isEmergency: false, overtimeHours: 0 });

  useEffect(() => {
    api.get("/api/security/csrf").then(r => setCsrf(r.data.token)).catch(() => {});
    api.get("/api/reports/dashboard").then(r => setStats(r.data)).catch(() => setMessage("Bạn cần đăng nhập bằng tài khoản HR/Admin để xem Dashboard."));
  }, []);

  async function attendance(action) {
    try {
      const r = await api.post(`/api/attendance/${action}`, {}, { headers: { "X-CSRF-TOKEN": csrf } });
      setMessage(r.data.message);
    } catch (e) { setMessage(e.response?.data?.message || "Không thể thực hiện chấm công."); }
  }
  async function submitLeave(e) {
    e.preventDefault();
    try {
      const r = await api.post("/api/leave-requests", leave, { headers: { "X-CSRF-TOKEN": csrf } });
      setMessage(r.data.message || "Đã gửi đơn.");
    } catch (e) { setMessage(e.response?.data?.message || "Không thể gửi đơn nghỉ."); }
  }

  return <main className="container py-4">
    <header className="d-flex justify-content-between align-items-center mb-4"><div><div className="eyebrow">HRM LITE · NHÓM 3 DT13</div><h1>Dashboard nhân sự</h1><p className="text-secondary mb-0">Tổng quan chấm công và quản lý nhân sự</p></div><span className="badge text-bg-primary">ReactJS</span></header>
    {message && <div className="alert alert-info">{message}</div>}
    {stats && <section className="row g-3 mb-4">
      {[["Nhân viên",stats.totalEmployees],["Có chấm công hôm nay",stats.presentToday],["Đi trễ",stats.lateToday],["Đơn chờ duyệt",stats.pendingLeave],["Quỹ lương tháng",Number(stats.payrollCost).toLocaleString("vi-VN")+" đ"]].map(([label,value])=><div className="col-6 col-lg" key={label}><div className="stat-card"><div>{label}</div><strong>{value}</strong></div></div>)}
    </section>}
    {stats && <section className="row g-3 mb-4">
      <div className="col-lg-7"><div className="card p-3 h-100"><h5>Tình hình nhân sự theo phòng ban</h5><Bar data={{labels:stats.departments.map(x=>x.tenPhongBan),datasets:[{label:"Nhân viên",data:stats.departments.map(x=>x.employees)}]}} options={{responsive:true,plugins:{legend:{display:false}}}} /></div></div>
      <div className="col-lg-5"><div className="card p-3 h-100"><h5>Tỷ lệ đi làm / nghỉ hôm nay</h5><Bar data={{labels:["Đi làm","Nghỉ phép","Chưa ghi nhận"],datasets:[{label:"Nhân sự",data:[stats.presentToday,stats.onLeaveToday,Math.max(0,stats.totalEmployees-stats.presentToday-stats.onLeaveToday)]}]}} options={{responsive:true,plugins:{legend:{display:false}}}} /></div></div>
    </section>}
    <section className="row g-3">
      <div className="col-md-5"><div className="card p-3 h-100"><h5>Chấm công nhanh</h5><p className="text-secondary">Sử dụng tài khoản đã liên kết hồ sơ nhân viên.</p><div className="d-flex gap-2"><button className="btn btn-success" onClick={()=>attendance("checkin")}>Check-in</button><button className="btn btn-primary" onClick={()=>attendance("checkout")}>Check-out</button></div></div></div>
      <div className="col-md-7"><div className="card p-3"><h5>Gửi đơn nghỉ phép</h5><form onSubmit={submitLeave} className="row g-2">
        <div className="col-md-6"><select className="form-select" value={leave.leaveType} onChange={e=>setLeave({...leave,leaveType:e.target.value})}><option>Phép năm</option><option>Không lương</option><option>Đi trễ</option><option>Về sớm</option><option>Làm thêm giờ (OT)</option></select></div>
        <div className="col-md-6"><input className="form-control" type="date" required value={leave.startDate} onChange={e=>setLeave({...leave,startDate:e.target.value})}/></div>
        <div className="col-md-6"><input className="form-control" type="date" required value={leave.endDate} onChange={e=>setLeave({...leave,endDate:e.target.value})}/></div>
        <div className="col-md-6"><input className="form-control" type="number" min="0" step="0.5" placeholder="Số giờ OT (nếu là đơn OT)" value={leave.overtimeHours} onChange={e=>setLeave({...leave,overtimeHours:Number(e.target.value)})}/></div>
        <div className="col-12"><textarea className="form-control" required placeholder="Lý do" value={leave.reason} onChange={e=>setLeave({...leave,reason:e.target.value})}/></div>
        <div className="col-12 form-check ms-2"><input className="form-check-input" type="checkbox" checked={leave.isEmergency} onChange={e=>setLeave({...leave,isEmergency:e.target.checked})}/><label className="form-check-label">Đơn đột xuất</label></div>
        <div className="col-12"><button className="btn btn-primary" disabled={!csrf}>Gửi đơn</button></div>
      </form></div></div>
    </section>
  </main>;
}
