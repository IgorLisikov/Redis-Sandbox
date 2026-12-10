namespace Redis.Model
{
    public class Company
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int EmployeeCount { get; set; }
        public bool IsActive { get; set; }
        public DateTime? FoundedDate { get; set; } = DateTime.Now;
    }
}
