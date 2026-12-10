#requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Base,
    [string]$Servidor = '.\SQLEXPRESS',
    [string]$Ensamblado = (Join-Path $PSScriptRoot '..\CentroDeSalud\Negocio\bin\Debug\Negocio.dll')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Data
Add-Type -Path (Resolve-Path -LiteralPath $Ensamblado).Path

$cadena = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$cadena["Data Source"] = $Servidor
$cadena["Initial Catalog"] = $Base
$cadena["Integrated Security"] = $true
$conexion = New-Object System.Data.SqlClient.SqlConnection $cadena.ConnectionString

try {
    $conexion.Open()
    $transaccion = $conexion.BeginTransaction()
    try {
        $consulta = $conexion.CreateCommand()
        $consulta.Transaction = $transaccion
        $consulta.CommandText = 'SELECT Id, Pass FROM dbo.USUARIOS WITH (TABLOCKX, HOLDLOCK)'
        $pendientes = New-Object 'System.Collections.Generic.List[object]'
        $lector = $consulta.ExecuteReader()
        try {
            while ($lector.Read()) {
                $clave = $lector.GetString(1)
                if ($clave -cnotmatch '^pbkdf2\$600000\$[A-Za-z0-9+/]{22}==\$[A-Za-z0-9+/]{43}=$') {
                    $pendientes.Add([pscustomobject]@{
                        Id = $lector.GetInt32(0)
                        Hash = [Negocio.SeguridadClave]::GenerarHash($clave)
                    })
                }
            }
        }
        finally {
            $lector.Dispose()
        }

        $consulta.CommandText = 'UPDATE dbo.USUARIOS SET Pass = @hash WHERE Id = @id'
        $id = $consulta.Parameters.Add('@id', [System.Data.SqlDbType]::Int)
        $hash = $consulta.Parameters.Add('@hash', [System.Data.SqlDbType]::VarChar, 100)
        foreach ($usuario in $pendientes) {
            $id.Value = $usuario.Id
            $hash.Value = $usuario.Hash
            if ($consulta.ExecuteNonQuery() -ne 1) {
                throw "No se pudo migrar el usuario con ID $($usuario.Id)."
            }
        }

        $consulta.CommandText = @'
IF OBJECT_ID(N'dbo.CK_USUARIOS_PassHash', N'C') IS NULL
    ALTER TABLE dbo.USUARIOS WITH CHECK ADD CONSTRAINT CK_USUARIOS_PassHash
        CHECK (LEN(Pass) = 83 AND Pass COLLATE Latin1_General_100_BIN2 LIKE 'pbkdf2$600000$%');
'@
        $consulta.Parameters.Clear()
        [void]$consulta.ExecuteNonQuery()
        $transaccion.Commit()
        Write-Output ("Credenciales migradas en {0}: {1}" -f $Base, $pendientes.Count)
    }
    finally {
        $transaccion.Dispose()
    }
}
finally {
    $conexion.Dispose()
}
