using Aplicacion.Puertos.Salida;

namespace Infraestructura.Servicios
{
    // Con BCrypt la contraseña original no se puede recuperar, ni siquiera leyendo la base de datos
    public class ProtectorDeClaves : IProtectorDeClaves
    {
        public string Proteger(string clave) => BCrypt.Net.BCrypt.HashPassword(clave);
        public bool Coincide(string clave, string cifrada) => BCrypt.Net.BCrypt.Verify(clave, cifrada);
    }
}
