using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace Calendar
{
    public class AppointmentService
    {
        /// <summary>
        /// Lấy danh sách lịch hẹn kèm thông tin người dùng và nhắc nhở
        /// </summary>
        public List<Appointment> GetAppointments()
        {
            using (var context = new CalendarDBEntities())
            {
                // Eager Loading: Tải trước các quan hệ để tránh lỗi truy vấn sau này
                return context.Appointment
                    .Include(a => a.User)
                    .Include(a => a.Reminder)
                    .ToList();
            }
        }

        /// <summary>
        /// Thêm lịch hẹn mới với đầy đủ quy trình nghiệp vụ (Validation -> Conflict Check -> Group/Reminder)
        /// </summary>
        /// <param name="appointment">Đối tượng lịch hẹn</param>
        /// <param name="reminderMinutes">Số phút báo trước (nếu có)</param>
        public string AddAppointment(Appointment appointment, int? reminderMinutes = null)
        {
            using (var context = new CalendarDBEntities())
            {
                // 1. Validation: Kiểm tra tính hợp lệ của dữ liệu đầu vào
                if (appointment.StartTime == null || appointment.EndTime == null)
                    return "Lỗi: Thời gian không được để trống.";

                if (appointment.StartTime >= appointment.EndTime)
                    return "Lỗi: Thời gian bắt đầu phải trước thời gian kết thúc.";

                // 2. Check Conflict: Kiểm tra trùng lịch (Bước 3 trong sơ đồ tuần tự)
                var hasConflict = context.Appointment.Any(a =>
                    a.UserID == appointment.UserID &&
                    ((appointment.StartTime >= a.StartTime && appointment.StartTime < a.EndTime) ||
                     (appointment.EndTime > a.StartTime && appointment.EndTime <= a.EndTime)));

                if (hasConflict)
                    return "Conflict: Khoảng thời gian này đã có lịch hẹn khác.";

                // 3. Xử lý Group Meeting (Bước 4 trong sơ đồ tuần tự)
                // Nếu là lịch nhóm, khởi tạo thực thể GroupMeeting liên kết
                if (appointment.IsGroup == true)
                {
                    appointment.GroupMeeting.Add(new GroupMeeting());
                }

                // 4. Xử lý Reminder (Bước 6 trong sơ đồ tuần tự)
                if (reminderMinutes.HasValue)
                {
                    appointment.Reminder.Add(new Reminder
                    {
                        ReminderTime = reminderMinutes.Value
                    });
                }

                // 5. Lưu xuống Database
                context.Appointment.Add(appointment);
                context.SaveChanges();

                return "Success";
            }
        }

        /// <summary>
        /// Cập nhật thông tin lịch hẹn và đồng bộ nhắc nhở
        /// </summary>
        public bool UpdateAppointment(Appointment appointment, int? newReminderTime = null)
        {
            using (var context = new CalendarDBEntities())
            {
                var existing = context.Appointment
                    .Include(a => a.Reminder)
                    .FirstOrDefault(a => a.AppointmentID == appointment.AppointmentID);

                if (existing == null) return false;

                // Cập nhật các trường thông tin cơ bản
                existing.Title = appointment.Title;
                existing.Location = appointment.Location;
                existing.StartTime = appointment.StartTime;
                existing.EndTime = appointment.EndTime;
                existing.IsGroup = appointment.IsGroup;

                // Cập nhật hoặc thêm mới nhắc nhở
                if (newReminderTime.HasValue)
                {
                    var reminder = existing.Reminder.FirstOrDefault();
                    if (reminder != null)
                        reminder.ReminderTime = newReminderTime.Value;
                    else
                        existing.Reminder.Add(new Reminder { ReminderTime = newReminderTime.Value });
                }

                context.SaveChanges();
                return true;
            }
        }

        /// <summary>
        /// Xóa lịch hẹn (Xóa kèm theo các bản ghi Reminder/GroupMeeting liên quan)
        /// </summary>
        public void DeleteAppointment(int appointmentId)
        {
            using (var context = new CalendarDBEntities())
            {
                var appointment = context.Appointment.Find(appointmentId);
                if (appointment != null)
                {
                    context.Appointment.Remove(appointment);
                    context.SaveChanges();
                }
            }
        }
    }
}