using System;
using Dominio.Entidades;

namespace Negocio
{
    public class UsuarioNegocio
    {
        public Usuario autenticar(string nombreUsuario, string clave)
        {
            nombreUsuario = nombreUsuario?.Trim();
            if (string.IsNullOrEmpty(nombreUsuario) || nombreUsuario.Length > 50 ||
                string.IsNullOrEmpty(clave) || clave.Length > 100)
                return null;

            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.setearConsulta(
                    @"SELECT U.Id, U.NombreUsuario, U.Pass, U.IdMedico, P.Id AS IdPerfil, P.Descripcion
                      FROM USUARIOS U
                      INNER JOIN PERFILES P ON P.Id = U.IdPerfil
                      WHERE U.NombreUsuario = @nombreUsuario AND U.Activo = 1");
                datos.setearParametro("@nombreUsuario", nombreUsuario);
                datos.ejecutarLectura();

                var lector = datos.Lector;
                // La clave en texto plano corresponde solo a las cuentas de demo del TPC.
                if (!lector.Read() || !string.Equals((string)lector["Pass"], clave, StringComparison.Ordinal))
                    return null;

                return new Usuario
                {
                    Id = (int)lector["Id"],
                    NombreUsuario = (string)lector["NombreUsuario"],
                    Perfil = new Perfil
                    {
                        Id = (int)lector["IdPerfil"],
                        Descripcion = (string)lector["Descripcion"]
                    },
                    Medico = lector["IdMedico"] == DBNull.Value
                        ? null
                        : new Medico { Id = (int)lector["IdMedico"] }
                };
            }
            finally
            {
                datos.cerrarConexion();
            }
        }
    }
}
