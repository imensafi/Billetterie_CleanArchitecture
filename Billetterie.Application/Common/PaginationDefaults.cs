namespace Billetterie.Application.Common
{
    // Valeurs de pagination partagées par les controllers et les repositories
    public static class PaginationDefaults
    {
        public const int DefaultPageSize = 10;
        public const int MaxPageSize = 50;
    }
}
