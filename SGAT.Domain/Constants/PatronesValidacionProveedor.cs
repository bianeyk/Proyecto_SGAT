namespace SGAT.Domain.Constants
{
    public static class PatronesValidacionProveedor
    {
        public const string Nombre = @"[\p{L}\p{M}0-9 .,'’&()+/-]+";

        public const string Nit = @"[A-Za-z0-9]+(?:[./-][A-Za-z0-9]+)*";

        public const string Contacto = @"[\p{L}\p{M}0-9 .,'’()-]+";

        public const string Telefono = @"\+?[0-9](?:[ -]?[0-9]){6,14}";

        public const string Direccion = @"[\p{L}\p{M}0-9 #.,'’()/°-]+";
    }
}