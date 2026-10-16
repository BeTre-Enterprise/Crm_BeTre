namespace BeTre.Leads.Application.Auth;

public static class AuthRoles
{
    public const string Admin = "Admin";
    public const string GestorComercial = "GestorComercial";
    public const string Comercial = "Comercial";
    public const string Leitura = "Leitura";
    public const string AuditReaders = Admin + "," + GestorComercial + "," + Leitura;

    public static readonly string[] All = [Admin, GestorComercial, Comercial, Leitura];
}
