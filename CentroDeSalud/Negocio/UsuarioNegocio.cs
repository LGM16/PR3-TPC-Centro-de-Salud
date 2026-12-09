using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Dominio.Entidades;

namespace Negocio
{
    public class UsuarioNegocio
    {
        public const int PerfilAdministrador = 1;
        public const int PerfilMedico = 3;

        public List<Usuario> listar()
        {
            var usuarios = new List<Usuario>();
            var datos = new AccesoDatos();
            try
            {
                datos.setearConsulta(
                    @"SELECT U.Id, U.NombreUsuario, U.Activo, P.Id AS IdPerfil, P.Descripcion,
                             M.Id AS IdMedico, M.Nombre, M.Apellido
                      FROM USUARIOS U
                      INNER JOIN PERFILES P ON P.Id = U.IdPerfil
                      LEFT JOIN MEDICOS M ON M.Id = U.IdMedico
                      ORDER BY U.NombreUsuario");
                datos.ejecutarLectura();
                var lector = datos.Lector;
                while (lector.Read())
                {
                    usuarios.Add(new Usuario
                    {
                        Id = (int)lector["Id"],
                        NombreUsuario = (string)lector["NombreUsuario"],
                        Activo = (bool)lector["Activo"],
                        Perfil = new Perfil
                        {
                            Id = (int)lector["IdPerfil"],
                            Descripcion = (string)lector["Descripcion"]
                        },
                        Medico = lector["IdMedico"] == DBNull.Value ? null : new Medico
                        {
                            Id = (int)lector["IdMedico"],
                            Nombre = (string)lector["Nombre"],
                            Apellido = (string)lector["Apellido"]
                        }
                    });
                }

                return usuarios;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public List<Perfil> listarPerfiles()
        {
            var perfiles = new List<Perfil>();
            var datos = new AccesoDatos();
            try
            {
                datos.setearConsulta("SELECT Id, Descripcion FROM PERFILES ORDER BY Id");
                datos.ejecutarLectura();
                while (datos.Lector.Read())
                {
                    perfiles.Add(new Perfil
                    {
                        Id = (int)datos.Lector["Id"],
                        Descripcion = (string)datos.Lector["Descripcion"]
                    });
                }

                return perfiles;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public bool esAdministradorActivo(int id)
        {
            var datos = new AccesoDatos();
            try
            {
                datos.setearConsulta("SELECT 1 FROM USUARIOS WHERE Id = @id AND IdPerfil = @admin AND Activo = 1");
                datos.setearParametro("@id", id);
                datos.setearParametro("@admin", PerfilAdministrador);
                return datos.ejecutarEscalar() != null;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public void agregar(Usuario usuario, int idAdministrador)
        {
            guardar(usuario, idAdministrador, esAlta: true);
        }

        public void modificar(Usuario usuario, int idAdministrador)
        {
            guardar(usuario, idAdministrador, esAlta: false);
        }

        public void cambiarEstado(int id, bool activo, int idAdministrador)
        {
            ejecutarCambio(idAdministrador, @"
                    IF @activo = 0 AND @id = @actor
                        THROW 50001, N'No podés dar de baja tu propia cuenta.', 1;

                    IF @activo = 1 AND EXISTS (
                        SELECT 1 FROM USUARIOS U
                        WHERE U.Id = @id AND U.IdPerfil = @perfilMedico
                          AND NOT EXISTS (
                              SELECT 1 FROM MEDICOS M WITH (HOLDLOCK)
                              WHERE M.Id = U.IdMedico AND M.Activo = 1))
                        THROW 50001, N'Vinculá un médico activo antes de reactivar el usuario.', 1;

                    UPDATE USUARIOS SET Activo = @activo WHERE Id = @id;",
                datos =>
                {
                    datos.setearParametro("@id", id);
                    datos.setearParametro("@activo", activo);
                });
        }

        private void guardar(Usuario usuario, int idAdministrador, bool esAlta)
        {
            string nombre = usuario.NombreUsuario?.Trim();
            string clave = usuario.Pass;
            int idPerfil = usuario.Perfil?.Id ?? 0;
            int? idMedico = idPerfil == PerfilMedico ? usuario.Medico?.Id : null;

            if (string.IsNullOrEmpty(nombre) || nombre.Length > 50)
                throw new ArgumentException("Ingresá un nombre de usuario de hasta 50 caracteres.");
            if (esAlta || clave != null)
                validarClave(clave);
            if (!esAlta && usuario.Id <= 0)
                throw new ArgumentException("El usuario seleccionado no existe.");

            string operacion = esAlta
                ? @"INSERT INTO USUARIOS (NombreUsuario, Pass, IdPerfil, IdMedico)
                    VALUES (@nombre, @clave, @perfil, @medico);"
                : @"IF @id = @actor AND @perfil <> @admin
                        THROW 50001, N'No podés cambiar el perfil de tu propia cuenta.', 1;

                    UPDATE USUARIOS SET NombreUsuario = @nombre, Pass = COALESCE(@clave, Pass),
                                        IdPerfil = @perfil, IdMedico = @medico
                    WHERE Id = @id;";

            ejecutarCambio(idAdministrador, @"
                    IF NOT EXISTS (SELECT 1 FROM PERFILES WITH (HOLDLOCK) WHERE Id = @perfil)
                        THROW 50001, N'Seleccioná un perfil válido.', 1;

                    IF @perfil = @perfilMedico AND NOT EXISTS (
                        SELECT 1 FROM MEDICOS WITH (HOLDLOCK) WHERE Id = @medico AND Activo = 1)
                        THROW 50001, N'Seleccioná un médico activo para este perfil.', 1;

                    IF EXISTS (SELECT 1 FROM USUARIOS WHERE NombreUsuario = @nombre AND Id <> @id)
                        THROW 50001, N'El nombre de usuario ya está en uso.', 1;"
                + operacion,
                datos =>
                {
                    datos.setearParametro("@id", esAlta ? 0 : usuario.Id);
                    datos.setearParametro("@nombre", nombre);
                    datos.setearParametro("@clave", string.IsNullOrEmpty(clave) ? (object)DBNull.Value : clave);
                    datos.setearParametro("@perfil", idPerfil);
                    datos.setearParametro("@medico", (object)idMedico ?? DBNull.Value);
                });
        }

        private static void validarClave(string clave)
        {
            if (string.IsNullOrWhiteSpace(clave))
                throw new ArgumentException("Ingresá una contraseña que no esté vacía ni tenga solo espacios.");
            if (clave.Length > 100)
                throw new ArgumentException("La contraseña puede tener hasta 100 caracteres.");
        }

        private void ejecutarCambio(int idAdministrador, string operacion, Action<AccesoDatos> parametros)
        {
            var datos = new AccesoDatos();
            try
            {
                // Serializa las escrituras del ABM para validar el administrador y el resultado en la misma transacción.
                datos.setearConsulta(@"
                    SET XACT_ABORT ON;
                    BEGIN TRANSACTION;
                    IF NOT EXISTS (
                        SELECT 1 FROM USUARIOS WITH (TABLOCKX, HOLDLOCK)
                        WHERE Id = @actor AND IdPerfil = @admin AND Activo = 1)
                        THROW 50001, N'Solo un administrador activo puede modificar usuarios.', 1;"
                    + operacion + @"
                    IF @@ROWCOUNT = 0
                        THROW 50001, N'El usuario seleccionado no existe.', 1;

                    IF NOT EXISTS (SELECT 1 FROM USUARIOS WHERE IdPerfil = @admin AND Activo = 1)
                        THROW 50001, N'Debe quedar al menos un administrador activo.', 1;
                    COMMIT TRANSACTION;");
                datos.setearParametro("@actor", idAdministrador);
                datos.setearParametro("@admin", PerfilAdministrador);
                datos.setearParametro("@perfilMedico", PerfilMedico);
                parametros(datos);
                datos.ejecutarAccion();
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new ArgumentException(ex.Message, ex);
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                throw new ArgumentException("El nombre de usuario ya está en uso.", ex);
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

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
