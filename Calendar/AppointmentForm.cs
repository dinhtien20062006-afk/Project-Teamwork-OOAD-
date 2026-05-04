using System;
using System.Windows.Forms;

namespace Calendar
{
    public partial class AppointmentForm : Form
    {
        // ID để xác định chế độ Thêm mới (-1) hoặc Chỉnh sửa (>=0)
        public int AppointmentID = -1;
        private AppointmentService _service;

        public AppointmentForm()
        {
            InitializeComponent();
            _service = new AppointmentService();
            SetupComboBox();
        }

        private void SetupComboBox()
        {
            // Khởi tạo dữ liệu mẫu cho ComboBox nhắc hẹn (Bước 6 trong sơ đồ)
            comboBox1.Items.Add("15");
            comboBox1.Items.Add("30");
            comboBox1.Items.Add("60");
            comboBox1.SelectedIndex = 0;
        }

        private void AppointmentForm_Load(object sender, EventArgs e)
        {
            // Thiết lập giá trị mặc định khi mở cửa sổ (Bước 1: ShowWindow)
            if (AppointmentID == -1)
            {
                DTPStart.Value = DateTime.Now;
                DTPEnd.Value = DateTime.Now.AddHours(1);
            }
            // Chế độ sửa sẽ được gán dữ liệu từ bên ngoài trước khi gọi ShowDialog()
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            // 1. Thu thập dữ liệu (Bước 2: enterDetails)
            Appointment ap = new Appointment()
            {
                Title = txtName.Text.Trim(),
                Location = txtLocation.Text.Trim(),
                StartTime = DTPStart.Value,
                EndTime = DTPEnd.Value,
                IsGroup = checkBox.Checked, 
                UserID = 1 // Giả định ID người dùng hiện tại
            };

            // Kiểm tra nếu người dùng chọn thời gian nhắc nhở (Bước 6: addReminder)
            int? reminderMinutes = null;
            if (!string.IsNullOrEmpty(comboBox1.Text))
            {
                if (int.TryParse(comboBox1.Text, out int minutes))
                {
                    reminderMinutes = minutes;
                }
            }

            if (AppointmentID == -1)
            {
                // 2. Thực hiện nghiệp vụ qua Service (Bước 3 & 5: CheckConflict & addAppointment)
                string result = _service.AddAppointment(ap, reminderMinutes);

                if (result == "Success")
                {
                    // Bước 7: showSuccessConfirmation
                    MessageBox.Show("Lịch hẹn đã được lưu thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else if (result.StartsWith("Conflict"))
                {
                    // Kịch bản Alt: Xử lý trùng lịch (showConflict Warning)
                    MessageBox.Show(result + "\nVui lòng chọn thời gian khác.",
                                    "Xung đột lịch trình", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    // Kịch bản Validation Error (Bước 2: showValidationError)
                    MessageBox.Show(result, "Lỗi dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                // Chế độ cập nhật (Update logic)
                ap.AppointmentID = AppointmentID;
                bool isUpdated = _service.UpdateAppointment(ap, reminderMinutes);

                if (isUpdated)
                {
                    MessageBox.Show("Cập nhật thành công!", "Thông báo");
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            // Bước 7: dismiss / close window
            this.Close();
        }

        public void SetData(Appointment ap)
        {
            txtName.Text = ap.Title;
            txtLocation.Text = ap.Location;
            DTPStart.Value = ap.StartTime ?? DateTime.Now;
            DTPEnd.Value = ap.EndTime ?? DateTime.Now;
            checkBox.Checked = ap.IsGroup ?? false;
        }
    }
}