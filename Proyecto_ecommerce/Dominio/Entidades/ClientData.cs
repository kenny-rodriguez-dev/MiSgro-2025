namespace Dominio.Entidades
{
    // Datos de cliente guardados
    public class ClientData : IDatoDeCliente
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string? CompanyName { get; set; }
        public string Phone { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Identification { get; set; } = null!;
        public string? OrderNotes { get; set; }
    }
}
