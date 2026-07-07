using Microsoft.Data.SqlClient;

namespace GestionDeRadios.Web.Services;

public record EmpleadoInfo(
    string ClaveNomina,
    string? EmpClave,
    string? Empresa,
    string? Paterno,
    string? Materno,
    string? Nombre,
    string? Departamento,
    string? Puesto,
    DateTime? FechaBaja)
{
    public string NombreCompleto =>
        string.Join(" ", new[] { Nombre, Paterno, Materno }
            .Where(s => !string.IsNullOrWhiteSpace(s))).Trim();
}

/// <summary>
/// Consulta SOLO LECTURA al origen externo de colaboradores.
/// NUNCA escribe en esa base. Se conecta directo a la vista VV_SRD_EMPLEADOS_EMPRESAS.
/// </summary>
public class EmpleadoService
{
    private readonly string _connString;
    private readonly ILogger<EmpleadoService> _log;

    public EmpleadoService(IConfiguration config, ILogger<EmpleadoService> log)
    {
        _connString = config.GetConnectionString("Empleados")
            ?? throw new InvalidOperationException("Falta la cadena de conexion 'Empleados'.");
        _log = log;
    }

    public async Task<EmpleadoInfo?> BuscarPorClaveNominaAsync(string claveNomina, CancellationToken ct = default)
    {
        claveNomina = (claveNomina ?? "").Trim();
        if (string.IsNullOrEmpty(claveNomina)) return null;

        const string sql = @"
SELECT TOP 1 [ClaveNomina],[EmpClave],[Empresa],[Paterno],[Materno],[Nombre],
       [DepartamentoNom],[PuestoNom],[FechaBaja]
FROM [Moper].[dbo].[VV_SRD_EMPLEADOS_EMPRESAS]
WHERE CONVERT(NVARCHAR(20),[ClaveNomina]) = @clave";

        try
        {
            await using var cn = new SqlConnection(_connString);
            await cn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, cn);
            cmd.Parameters.AddWithValue("@clave", claveNomina);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return null;

            string? S(int i) => r.IsDBNull(i) ? null : Convert.ToString(r.GetValue(i))?.Trim();
            DateTime? D(int i)
            {
                if (r.IsDBNull(i)) return null;
                var v = r.GetValue(i);
                if (v is DateTime dt) return dt;
                return DateTime.TryParse(Convert.ToString(v), out var p) ? p : null;
            }

            return new EmpleadoInfo(
                ClaveNomina: S(0) ?? claveNomina,
                EmpClave: S(1), Empresa: S(2), Paterno: S(3), Materno: S(4),
                Nombre: S(5), Departamento: S(6), Puesto: S(7), FechaBaja: D(8));
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Error consultando colaborador {Clave} en el origen externo.", claveNomina);
            return null;
        }
    }
}
