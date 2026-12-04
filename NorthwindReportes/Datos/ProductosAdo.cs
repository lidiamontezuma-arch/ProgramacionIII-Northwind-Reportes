using MySql.Data.MySqlClient;
using NorthwindReportes.Modelos;

namespace NorthwindReportes.Datos;

public class ProductosAdo
{
    private readonly string cadenaConexion;

    public ProductosAdo(IConfiguration configuracion)
    {
        cadenaConexion = configuracion.GetConnectionString("Northwind") ?? "";
    }

    public async Task<List<Producto>> ListarAsync()
    {
        const string sql = """
            SELECT p.ProductID, p.ProductName, p.UnitsInStock,
                   p.CategoryID, c.CategoryName, p.Discontinued
            FROM Products AS p
            LEFT JOIN Categories AS c ON p.CategoryID = c.CategoryID
            ORDER BY p.ProductID;
            """;
        using MySqlConnection conexion = new MySqlConnection(cadenaConexion);
        using MySqlCommand comando = new MySqlCommand(sql, conexion);
        await conexion.OpenAsync();
        using MySqlDataReader lector = await comando.ExecuteReaderAsync(System.Data.CommandBehavior.Default);
        List<Producto> productos = new List<Producto>();
        while (await lector.ReadAsync())
        {
            Producto producto = LeerProducto(lector);
            productos.Add(producto);
        }
        return productos;
    }

    // Versión original de la guía, se conserva para no romper nada
    public async Task<List<Producto>> ConsultarReporteAsync(int limite)
    {
        return await ConsultarReporteAsync(limite, null, false);
    }

    // Ampliación individual
    // categoriaId = null + filtrarSinCategoria = false => Todas
    // categoriaId = null + filtrarSinCategoria = true  => Sin categoría (CategoryID IS NULL)
    // categoriaId = 1..n => Esa categoría específica
    public async Task<List<Producto>> ConsultarReporteAsync(int limite, int? categoriaId, bool filtrarSinCategoria)
    {
        if (limite < 0 || limite > 32767)
        {
            throw new ArgumentOutOfRangeException(nameof(limite));
        }

        string filtroCategoria = "";
        if (filtrarSinCategoria)
        {
            filtroCategoria = " AND p.CategoryID IS NULL";
        }
        else if (categoriaId.HasValue)
        {
            filtroCategoria = " AND p.CategoryID = @categoriaId";
        }

        string sql = $"""
            SELECT p.ProductID, p.ProductName, p.UnitsInStock,
                   p.CategoryID, c.CategoryName, p.Discontinued
            FROM Products AS p
            LEFT JOIN Categories AS c ON p.CategoryID = c.CategoryID
            WHERE p.Discontinued = 0 AND p.UnitsInStock < @limite
            {filtroCategoria}
            ORDER BY c.CategoryName, p.CategoryID,
                     p.UnitsInStock, p.ProductName, p.ProductID;
            """;

        using MySqlConnection conexion = new MySqlConnection(cadenaConexion);
        using MySqlCommand comando = new MySqlCommand(sql, conexion);
        comando.Parameters.Add("@limite", MySqlDbType.Int32).Value = limite;
        if (categoriaId.HasValue)
        {
            comando.Parameters.Add("@categoriaId", MySqlDbType.Int32).Value = categoriaId.Value;
        }
        await conexion.OpenAsync();
        using MySqlDataReader lector = await comando.ExecuteReaderAsync(System.Data.CommandBehavior.Default);
        List<Producto> productos = new List<Producto>();
        while (await lector.ReadAsync())
        {
            Producto producto = LeerProducto(lector);
            productos.Add(producto);
        }
        return productos;
    }

    public async Task<List<(int Id, string Nombre)>> ListarCategoriasAsync()
    {
        const string sql = "SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryName;";
        using MySqlConnection conexion = new MySqlConnection(cadenaConexion);
        using MySqlCommand comando = new MySqlCommand(sql, conexion);
        await conexion.OpenAsync();
        using MySqlDataReader lector = await comando.ExecuteReaderAsync(System.Data.CommandBehavior.Default);
        List<(int Id, string Nombre)> categorias = new List<(int, string)>();
        while (await lector.ReadAsync())
        {
            categorias.Add((lector.GetInt32(0), lector.GetString(1)));
        }
        return categorias;
    }

    private static Producto LeerProducto(MySqlDataReader lector)
    {
        Producto producto = new Producto();
        producto.Id = lector.GetInt32("ProductID");
        producto.Nombre = lector.GetString("ProductName");
        producto.Existencias = lector.GetInt32("UnitsInStock");
        producto.Activo = lector.GetInt32("Discontinued") == 0;
        if (!lector.IsDBNull(lector.GetOrdinal("CategoryID")))
        {
            producto.CategoriaId = lector.GetInt32("CategoryID");
        }
        if (!lector.IsDBNull(lector.GetOrdinal("CategoryName")))
        {
            producto.Categoria = lector.GetString("CategoryName");
        }
        return producto;
    }
}