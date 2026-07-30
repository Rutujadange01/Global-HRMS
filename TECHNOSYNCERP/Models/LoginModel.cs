namespace TECHNOSYNCERP.Models
{

    // Updated Models for new Users table
    public class UserLogin
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }
    // New Models for additional methods
    public class ResetPasswordModel
    {
        public string Username { get; set; }
        public string NewPassword { get; set; }
    }

    public class UpdateProfileModel
    {
        public string FullName { get; set; }
        public string Email { get; set; }
        public string MobileNo { get; set; }
        public string Department { get; set; }
        public string Designation { get; set; }
        public DateTime? DOB { get; set; }
    }

    public class ChangePasswordModel
    {
        public string OldPassword { get; set; }
        public string NewPassword { get; set; }
    }

    public class CheckUsernameModel
    {
        public string Username { get; set; }
    }

    // Auth Model
    public class AuthModel
    {
        public List<Dictionary<string, string>> MenuAuth { get; set; }
    }
}