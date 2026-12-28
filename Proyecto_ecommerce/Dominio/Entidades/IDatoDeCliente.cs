namespace Dominio.Entidades
{
    // Lo que una persona guarda en su cuenta para no escribirlo en cada compra: dirección, facturación, etc.
    public interface IDatoDeCliente
    {
        int Id { get; set; }
        int UserId { get; set; }
    }
}
