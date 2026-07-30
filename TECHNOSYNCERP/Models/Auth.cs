using System.Text.Json.Serialization;

namespace TECHNOSYNCERP.Models
{
    public class Auth
    {
        public AuthData[] Data { get; set; }
        public string UserId { get; set; }

    }
    // Login Model
   
    public class AuthData
    {
        public string MenuId { get; set; }
        public string UserId { get; set; }
        public string Auth { get; set; }
    }
    public class EmployeeWithAttachmentsPayload
    {
        public User FormData { get; set; }
        public List<AttachmentModel> Attachments { get; set; }
        public List<ReportingUserDto> ReportingUsers { get; set; } // Add this

    }

    public class ReportingUserDto
    {
        public int ReportsToEID { get; set; }
        public string ReportsToName { get; set; }
    }


    public class AttachmentModel
    {
        public int AttachmentID { get; set; }
        public int UserId { get; set; }
        public int CompanyID { get; set; }
        public string OBJType { get; set; }
        public string Image { get; set; }
        public string UserImage { get; set; }
        public string CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }

        public string UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
        public DateTime UpdatedDate { get; set; }
    }
    public class User
    {
        public string CompanyID { get; set; }
        public int? UserID { get; set; }
        public string? BranchID { get; set; }
        public string? LinkedCompanyID { get; set; }

        public int? WorkHrs { get; set; }
        public int DefaultUserID { get; set; }
        public string UserCode { get; set; }
        public string EmploymentType { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string IsPerDay { get; set; }
        public string BloodGroup { get; set; }

        public DateTime? DOJ { get; set; }  // Date of Joining
        public DateTime? DOR { get; set; }  // Date of Resignation
        public DateTime? DOB { get; set; }  // Date of Birth

        public string DepartmentID { get; set; }
        public string MobileNo { get; set; }
        public string AdharNo { get; set; }
        public string PanNo { get; set; }
        public string UANNo { get; set; }
        public string Designation { get; set; }
        public string InTime { get; set; }
        public string OutTime { get; set; }
        public string EPayrollType { get; set; }
        public int IsActive { get; set; }

        public DateTime? CreatedOn { get; set; }
        public int CreatedUserID { get; set; }
        public DateTime? UpdatedOn { get; set; }
        public int UpdatedUserID { get; set; }

         public string ShiftId { get; set; }
        public string HolidayID { get; set; }
        public string Status { get; set; }
         public string Gender { get; set; }
        public string Location { get; set; }
        public string LinkedUserID { get; set; }
        public decimal? MonthlyPayAmt { get; set; }



    }
    public class AppUser
    {
        public int UserID { get; set; }
        public string? Mobile { get; set; }
        public string? LinkedUserID { get; set; }
        public string? FristName { get; set; }
        public string? LastName { get; set; }
        public string? DOB { get; set; }
        public string? ActiveFrom { get; set; }
        public string? ActiveTo { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        public string? UserType { get; set; }
        public string? AuthToken { get; set; }
        public string? Plan { get; set; }
        public string? CompanyName { get; set; }
        public string? TokenExpiry { get; set; }
        public string? OTPCode { get; set; }
        public string? ProfileImage { get; set; }
        public string? IsActive { get; set; }

        public DateTime? CreatedDate { get; set; }
        public DateTime? UpdateDate { get; set; }
        public DateTime? LastLogin { get; set; }
    }
    public class ResetPasswordRequest
    {
        public string Username { get; set; }
        public string ExistingPassword { get; set; }
        public string NewPassword { get; set; }
    }

}
