namespace ToDoListApp.Api.DTOs.User
{
    public class UserDto
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string UserName { get; set; }
        public string PhoneNumber { get; set; }

        // --- 1. THÊM PASSWORD THEO YÊU CẦU ---
        // Lưu ý: Đây là chuỗi đã mã hóa (Hash), không phải pass thô 123456
        public string PasswordHash { get; set; }

        public IList<string> Roles { get; set; }

        // --- 2. THÊM BIẾN NÀY ĐỂ HIỂN THỊ TRÊN DATAGRIDVIEW ---
        // WinForms sẽ tự động lấy giá trị này để hiển thị cột Role
        public string RoleDisplay
        {
            get
            {
                return Roles != null && Roles.Count > 0
                       ? string.Join(", ", Roles) // Nối các quyền lại: "Admin, Manager"
                       : "N/A";
            }
        }

        public string Status { get; set; }

        public int? DepartmentId { get; set; }

        // --- 3. THÊM TÊN PHÒNG BAN CHO DỄ NHÌN ---
        public string DepartmentName { get; set; }
    }
}