using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace Calendar
{
    public partial class MainCalendarForm : Form
    {
        // Sử dụng Service để xử lý logic nghiệp vụ theo đúng sơ đồ
        private readonly AppointmentService _service = new AppointmentService();

        public MainCalendarForm()
        {
            InitializeComponent();
        }

        private void MainCalendarForm_Load(object sender, EventArgs e)
        {
            // Hiển thị ngày hiện tại lên ô txtSelected khi khởi động
            txtSelected.Text = monthCalendar.SelectionStart.ToShortDateString();
            LoadData();
        }

        /// <summary>
        /// Tải dữ liệu vào DataGridView
        /// </summary>
        private void LoadData()
        {
            // Gọi GetAppointments() từ Service (Eager Loading đã được xử lý ở Service)
            DGV.DataSource = _service.GetAppointments();

            // Định dạng DataGridView để hiển thị đẹp hơn
            if (DGV.Columns["AppointmentID"] != null) DGV.Columns["AppointmentID"].Visible = false;
            if (DGV.Columns["User"] != null) DGV.Columns["User"].Visible = false;

            txtShow.Text = "Tất cả lịch hẹn";
        }

        /// <summary>
        /// Bước 1 trong sơ đồ: chooseAddAppointment() -> ShowWindow
        /// </summary>
        private void btnAdd_Click(object sender, EventArgs e)
        {
            // Khởi tạo form con (AddAppfWindow trong sơ đồ)
            AppointmentForm f = new AppointmentForm();
            f.AppointmentID = -1; // Chế độ thêm mới

            // Nếu lưu thành công (DialogResult.OK), cập nhật lại danh sách
            if (f.ShowDialog() == DialogResult.OK)
            {
                LoadData();
            }
        }

        /// <summary>
        /// Sửa lịch hẹn: Lấy dữ liệu từ dòng đang chọn và truyền vào Form
        /// </summary>
        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (DGV.CurrentRow == null) return;

            // Lấy đối tượng Appointment từ dòng đang chọn
            var ap = DGV.CurrentRow.DataBoundItem as Appointment;
            if (ap == null) return;

            AppointmentForm f = new AppointmentForm();
            f.AppointmentID = ap.AppointmentID;

            // Gán dữ liệu sang Form con (Sử dụng các Property công khai của AppointmentForm)
            f.SetData(ap);

            if (f.ShowDialog() == DialogResult.OK)
            {
                LoadData();
            }
        }

        /// <summary>
        /// Xóa lịch hẹn: Gọi hàm xóa của Service
        /// </summary>
        private void btnDel_Click(object sender, EventArgs e)
        {
            if (DGV.CurrentRow == null) return;

            var ap = DGV.CurrentRow.DataBoundItem as Appointment;
            if (ap == null) return;

            DialogResult rs = MessageBox.Show(
                $"Bạn có chắc muốn xóa lịch hẹn: {ap.Title}?",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (rs == DialogResult.Yes)
            {
                // Gọi Service thực hiện xóa kèm Reminder/Group liên quan
                _service.DeleteAppointment(ap.AppointmentID);
                LoadData();
            }
        }

        /// <summary>
        /// Xử lý lọc dữ liệu khi người dùng chọn ngày trên lịch
        /// </summary>
        private void monthCalendar_DateChanged(object sender, DateRangeEventArgs e)
        {
            DateTime selectedDate = monthCalendar.SelectionStart;
            txtSelected.Text = selectedDate.ToShortDateString();

            // Lọc danh sách lịch hẹn theo ngày đã chọn
            var filteredList = _service.GetAppointments()
                              .Where(x => x.StartTime.HasValue && x.StartTime.Value.Date == selectedDate.Date)
                              .ToList();

            DGV.DataSource = filteredList;
            txtShow.Text = "Lịch hẹn ngày " + selectedDate.ToShortDateString();
        }

        private void DGV_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (DGV.CurrentRow == null) return;
            var ap = DGV.CurrentRow.DataBoundItem as Appointment;
            if (ap != null)
            {
                txtShow.Text = $"Đang chọn: {ap.Title} | Bắt đầu: {ap.StartTime}";
            }
        }
    }
}