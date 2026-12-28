namespace Proyecto_ecommerce.Services
{
    // La base guarda las fechas en hora universal (UTC). Esto las pasa a la hora de Ecuador
    public static class HoraEcuador
    {
        private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time") /* Bogotá, Lima, Quito */;

        public static DateTime Desde(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zona);
    }
}
