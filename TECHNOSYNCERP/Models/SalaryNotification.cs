namespace TECHNOSYNCERP.Models
{
    public class SalaryNotification
    {
    }

    public class SalaryNotifications
    {
        public int ID { get; set; }
        public string EmployeeStatus { get; set; }  // 'A' or 'R'
        public string Remarks { get; set; }
        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int CreatedByUId { get; set; }
        public int UpdatedByUId { get; set; }
        public string? CreatedByUName { get; set; }

    }

}
