namespace TECHNOSYNCERP.Models
{
    public class Web
    {
    }
    public class ContactUsModel
    {
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Department { get; set; }
        public string? Message { get; set; }
    }
    public class PlanModel

    {

        public int PlanID { get; set; }

        public string PlanName { get; set; }

        public string PlanType { get; set; }

        public decimal PlanPrice { get; set; }

        public string PriceText { get; set; }

        public string PlanDescription { get; set; }

        public bool IsActive { get; set; }

        public string CretedByUId { get; set; }

        public string CretedByUName { get; set; }

        public DateTime? CreatedDate { get; set; }

        public string UpdatedByUId { get; set; }

        public string UpdatedByUName { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public int? NoOfUser { get; set; }

        public int? NoOfWhs { get; set; }

        public int? NoOfBranches { get; set; }

        public int? NoOfCompany { get; set; }

    }
    public class RegisterModel
    {
        public string FullName { get; set; }
        public string Email { get; set; }
        public string MobileNo { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string UserCode { get; set; }
    }

}
