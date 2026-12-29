using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Datos
{
    // Pone al día una base de datos creada con una versión anterior de la tienda.
    // Solo agrega las columnas y tablas que falten: nunca borra datos y se puede ejecutar muchas veces.
    public static class ActualizacionBase
    {
        // Columnas nuevas: tabla, nombre y tipo
        private static readonly (string Tabla, string Columna, string Tipo)[] Columnas =
        {
            ("Orders", "Subtotal", "decimal(18,2) NULL"),
            ("Orders", "DiscountAmount", "decimal(18,2) NULL"),
            ("Orders", "TaxRate", "decimal(18,2) NULL"),
            ("Orders", "TaxAmount", "decimal(18,2) NULL"),
            ("Orders", "ExtraTaxTotal", "decimal(18,2) NULL"),
            ("Orders", "ExtraTaxesDetail", "nvarchar(max) NULL"),
            ("Orders", "ShippingCost", "decimal(18,2) NULL"),
            ("Orders", "CouponCode", "nvarchar(30) NULL"),
            ("Orders", "PaymentMethod", "nvarchar(50) NULL"),
            ("Orders", "PaymentReference", "nvarchar(100) NULL"),
            // Las cuentas que ya existían quedan confirmadas (valor 1) para que nadie pierda el acceso
            ("Users", "EmailConfirmed", "bit NOT NULL CONSTRAINT DF_Users_EmailConfirmed DEFAULT 1"),
            ("Users", "ConfirmationCodeHash", "nvarchar(100) NULL"),
            ("Users", "ConfirmationExpiresAt", "datetime2 NULL"),
            ("Users", "ConfirmationAttempts", "int NOT NULL CONSTRAINT DF_Users_ConfirmationAttempts DEFAULT 0"),
            ("Users", "DeletedAt", "datetime2 NULL"),
        };

        // Tablas nuevas
        private static readonly string[] Tablas =
        {
            @"IF OBJECT_ID('dbo.Coupons') IS NULL
              CREATE TABLE dbo.Coupons (
                  Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                  Code nvarchar(30) NOT NULL CONSTRAINT UQ_Coupons_Code UNIQUE,
                  DiscountPercent decimal(18,2) NOT NULL,
                  MinSubtotal decimal(18,2) NOT NULL,
                  MaxUses int NULL,
                  UsedCount int NOT NULL,
                  ExpiresAt datetime2 NULL,
                  IsActive bit NOT NULL,
                  CreatedAt datetime2 NOT NULL
              );",
            @"IF OBJECT_ID('dbo.Reviews') IS NULL
              CREATE TABLE dbo.Reviews (
                  Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                  ProductId int NOT NULL CONSTRAINT FK_Reviews_Products REFERENCES dbo.Products(Id) ON DELETE CASCADE,
                  UserId int NOT NULL CONSTRAINT FK_Reviews_Users REFERENCES dbo.Users(Id) ON DELETE CASCADE,
                  Rating int NOT NULL,
                  Comment nvarchar(1000) NOT NULL,
                  ImageUrl nvarchar(300) NULL,
                  CreatedAt datetime2 NOT NULL,
                  CONSTRAINT UQ_Reviews_ProductId_UserId UNIQUE (ProductId, UserId)
              );",
        };

        // Agrega lo que falte
        public static async Task AplicarAsync(AppDbContext db, CancellationToken cancelar = default)
        {
            foreach (var (tabla, columna, tipo) in Columnas)
            {
                // Los tres textos salen de la lista de arriba, no de un usuario: no hay riesgo de inyección SQL
                var sql = $"IF COL_LENGTH('dbo.{tabla}', '{columna}') IS NULL ALTER TABLE dbo.{tabla} ADD {columna} {tipo};";
                await db.Database.ExecuteSqlRawAsync(sql, cancelar);
            }
            foreach (var sql in Tablas)
                await db.Database.ExecuteSqlRawAsync(sql, cancelar);

            await CompletarDesglosesAsync(db, cancelar);
        }

        // Los pedidos anteriores solo guardaban el total. Si el total coincide con el IVA y el envío actuales, se guarda su desglose
        private static async Task CompletarDesglosesAsync(AppDbContext db, CancellationToken cancelar)
        {
            var ajustes = await db.Settings.FirstOrDefaultAsync(cancelar);
            if (ajustes == null) return;

            var pedidos = await db.Orders.Include(o => o.OrderItems).Where(o => o.Subtotal == null).ToListAsync(cancelar);
            foreach (var pedido in pedidos)
            {
                var subtotal = pedido.OrderItems.Sum(i => i.Price * i.Quantity);
                var iva = Math.Round(subtotal * ajustes.TaxRate / 100m, 2, MidpointRounding.AwayFromZero);
                // Si no cuadra (diferencia mayor a 2 centavos), se deja sin desglose en vez de inventarlo
                if (Math.Abs(subtotal + iva + ajustes.ShippingCost - pedido.TotalAmount) > 0.02m) continue;

                pedido.Subtotal = subtotal;
                pedido.DiscountAmount = 0;
                pedido.TaxRate = ajustes.TaxRate;
                pedido.TaxAmount = pedido.TotalAmount - subtotal - ajustes.ShippingCost;
                pedido.ExtraTaxTotal = 0;
                pedido.ShippingCost = ajustes.ShippingCost;
            }
            await db.SaveChangesAsync(cancelar);
        }
    }
}
