namespace SIM.SimsDB.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string Uername { get; set; } = null!;
        public string? DisplayName { get; set; }
        public string Email { get; set; } =null!;
        public string Passwork { get; set; } = null!;
        public string? Phone {  get; set; }
        public string ?Address { get; set; }
        public string Role { get; set; } = "student";
        public byte Status { get; set; } = 0;
        public DateTime? CretedAt { get; set; }
        public DateTime? UpdatedAt { get;set; }
    }
}
