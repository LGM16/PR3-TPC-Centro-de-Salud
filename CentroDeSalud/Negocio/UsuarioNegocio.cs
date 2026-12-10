using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Dominio.Entidades;

namespace Negocio
{
    public class UsuarioNegocio
    {
        public const int PerfilAdministrador = 1;
        public const int PerfilRecepcionista = 2;
        public const int PerfilMedico = 3;

        public List<Usuario> listar()
        {
            List<Usuario> usuarios = new List<Usuario>();
            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.setearConsulta(@"
                    SELECT U.Id, U.NombreUsuario, U.Activo, P.Id AS IdPerfil, P.Descripcion,
                           M.Id AS IdMedico, M.Nombre, M.Apellido
                    FROM USUARIOS U
                    INNER JOIN PERFILES P ON P.Id = U.IdPerfil
                    LEFT JOIN MEDICOS M ON M.Id = U.IdMedico
                    ORDER BY U.NombreUsuario");
                datos.ejecutarLectura();
                while (datos.Lector.Read())
                {
                    Usuario usuario = leerUsuario(datos.Lector);
                    if (usuario.Medico != null)
                    {
                        usuario.Medico.Nombre = (string)datos.Lector["Nombre"];
                        usuario.Medico.Apellido = (string)datos.Lector["Apellido"];
                    }
                    usuarios.Add(usuario);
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
            List<Perfil> perfiles = new List<Perfil>();
            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.setearConsulta("SELECT Id, Descripcion FROM PERFILES ORDER BY Id");
                datos.ejecutarLectura();
                while (datos.Lector.Read())
                {
                    Perfil perfil = new Perfil();
                    perfil.Id = (int)datos.Lector["Id"];
                    perfil.Descripcion = (string)datos.Lector["Descripcion"];
                    perfiles.Add(perfil);
                }
                return perfiles;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public void agregar(Usuario usuario, int idAdministrador)
        {
            validarUsuario(usuario);
            validarClave(usuario.Pass);
            string claveGuardada = SeguridadClave.GenerarHash(usuario.Pass);

            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.iniciarTransaccion();
                validarAdministrador(datos, idAdministrador);
                validarPerfilYMedico(datos, usuario);
                validarNombreDisponible(datos, usuario.NombreUsuario, 0);

                datos.setearConsulta(@"
                    INSERT INTO USUARIOS (NombreUsuario, Pass, IdPerfil, IdMedico)
                    VALUES (@nombre, @clave, @perfil, @medico)");
                cargarParametros(datos, usuario, claveGuardada);
                comprobarCambio(datos.ejecutarAccion());
                datos.confirmarTransaccion();
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public void modificar(Usuario usuario, int idAdministrador)
        {
            validarUsuario(usuario);
            if (usuario.Id == idAdministrador && usuario.Perfil.Id != PerfilAdministrador)
                throw new ArgumentException("No podés cambiar el perfil de tu propia cuenta.");

            string claveGuardada = null;
            if (usuario.Pass != null)
            {
                validarClave(usuario.Pass);
                claveGuardada = SeguridadClave.GenerarHash(usuario.Pass);
            }

            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.iniciarTransaccion();
                validarAdministrador(datos, idAdministrador);
                validarPerfilYMedico(datos, usuario);
                validarNombreDisponible(datos, usuario.NombreUsuario, usuario.Id);

                datos.setearConsulta(@"
                    UPDATE USUARIOS
                    SET NombreUsuario = @nombre, Pass = COALESCE(@clave, Pass), IdPerfil = @perfil, IdMedico = @medico
                    WHERE Id = @id");
                cargarParametros(datos, usuario, claveGuardada);
                datos.setearParametro("@id", usuario.Id);
                comprobarCambio(datos.ejecutarAccion());
                datos.confirmarTransaccion();
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public void cambiarEstado(int id, bool activo, int idAdministrador)
        {
            if (id == idAdministrador && !activo)
                throw new ArgumentException("No podés dar de baja tu propia cuenta.");

            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.iniciarTransaccion();
                validarAdministrador(datos, idAdministrador);
                if (activo)
                {
                    datos.setearConsulta("SELECT IdMedico FROM USUARIOS WHERE Id = @id AND IdPerfil = @perfilMedico");
                    datos.setearParametro("@id", id);
                    datos.setearParametro("@perfilMedico", PerfilMedico);
                    object medico = datos.ejecutarEscalar();
                    if (medico != null)
                        validarMedico(datos, medico);
                }

                datos.setearConsulta("UPDATE USUARIOS SET Activo = @activo WHERE Id = @id");
                datos.setearParametro("@id", id);
                datos.setearParametro("@activo", activo);
                comprobarCambio(datos.ejecutarAccion());
                datos.confirmarTransaccion();
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public Usuario autenticar(string nombreUsuario, string clave)
        {
            if (nombreUsuario == null || string.IsNullOrEmpty(clave) || clave.Length > 100)
                return null;
            nombreUsuario = nombreUsuario.Trim();
            if (nombreUsuario.Length == 0 || nombreUsuario.Length > 50)
                return null;

            Usuario usuario;
            string hashGuardado;
            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.setearConsulta(@"
                    SELECT U.Id, U.NombreUsuario, U.Activo, U.Pass, U.IdMedico, P.Id AS IdPerfil, P.Descripcion
                    FROM USUARIOS U
                    INNER JOIN PERFILES P ON P.Id = U.IdPerfil
                    WHERE U.NombreUsuario = @nombre AND U.Activo = 1");
                datos.setearParametro("@nombre", nombreUsuario);
                datos.ejecutarLectura();
                if (!datos.Lector.Read())
                    return null;
                hashGuardado = (string)datos.Lector["Pass"];
                usuario = leerUsuario(datos.Lector);
            }
            finally
            {
                datos.cerrarConexion();
            }

            if (!SeguridadClave.VerificarClave(clave, hashGuardado))
                return null;
            return usuario;
        }

        public Usuario obtenerActivo(int id)
        {
            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.setearConsulta(@"
                    SELECT U.Id, U.NombreUsuario, U.Activo, U.IdMedico, P.Id AS IdPerfil, P.Descripcion
                    FROM USUARIOS U
                    INNER JOIN PERFILES P ON P.Id = U.IdPerfil
                    WHERE U.Id = @id AND U.Activo = 1");
                datos.setearParametro("@id", id);
                datos.ejecutarLectura();
                if (datos.Lector.Read())
                    return leerUsuario(datos.Lector);
                return null;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        private static void validarUsuario(Usuario usuario)
        {
            if (usuario == null || string.IsNullOrWhiteSpace(usuario.NombreUsuario) || usuario.NombreUsuario.Trim().Length > 50)
                throw new ArgumentException("Ingresá un nombre de usuario de hasta 50 caracteres.");
            if (usuario.Perfil == null)
                throw new ArgumentException("Seleccioná un perfil válido.");
        }

        private static void validarClave(string clave)
        {
            if (string.IsNullOrWhiteSpace(clave))
                throw new ArgumentException("Ingresá una contraseña que no esté vacía ni tenga solo espacios.");
            if (clave.Length > 100)
                throw new ArgumentException("La contraseña puede tener hasta 100 caracteres.");
        }

        private static void validarAdministrador(AccesoDatos datos, int idAdministrador)
        {
            // Serializa las modificaciones de usuarios hasta confirmar la transacción.
            datos.setearConsulta(@"
                SELECT 1 FROM USUARIOS WITH (TABLOCKX, HOLDLOCK)
                WHERE Id = @id AND IdPerfil = @perfilAdmin AND Activo = 1");
            datos.setearParametro("@id", idAdministrador);
            datos.setearParametro("@perfilAdmin", PerfilAdministrador);
            if (datos.ejecutarEscalar() == null)
                throw new ArgumentException("Solo un administrador activo puede modificar usuarios.");
        }

        private static void validarPerfilYMedico(AccesoDatos datos, Usuario usuario)
        {
            datos.setearConsulta("SELECT 1 FROM PERFILES WITH (HOLDLOCK) WHERE Id = @id");
            datos.setearParametro("@id", usuario.Perfil.Id);
            if (datos.ejecutarEscalar() == null)
                throw new ArgumentException("Seleccioná un perfil válido.");
            if (usuario.Perfil.Id == PerfilMedico)
            {
                if (usuario.Medico == null)
                    throw new ArgumentException("Seleccioná un médico activo para este perfil.");
                validarMedico(datos, usuario.Medico.Id);
            }
        }

        private static void validarMedico(AccesoDatos datos, object id)
        {
            datos.setearConsulta("SELECT 1 FROM MEDICOS WITH (HOLDLOCK) WHERE Id = @id AND Activo = 1");
            datos.setearParametro("@id", id);
            if (datos.ejecutarEscalar() == null)
                throw new ArgumentException("Seleccioná un médico activo para este perfil.");
        }

        private static void validarNombreDisponible(AccesoDatos datos, string nombre, int idUsuario)
        {
            datos.setearConsulta("SELECT 1 FROM USUARIOS WHERE NombreUsuario = @nombre AND Id <> @id");
            datos.setearParametro("@nombre", nombre.Trim());
            datos.setearParametro("@id", idUsuario);
            if (datos.ejecutarEscalar() != null)
                throw new ArgumentException("El nombre de usuario ya está en uso.");
        }

        private static void cargarParametros(AccesoDatos datos, Usuario usuario, string claveGuardada)
        {
            datos.setearParametro("@nombre", usuario.NombreUsuario.Trim());
            datos.setearParametro("@perfil", usuario.Perfil.Id);
            if (claveGuardada == null)
                datos.setearParametro("@clave", DBNull.Value);
            else
                datos.setearParametro("@clave", claveGuardada);
            if (usuario.Perfil.Id == PerfilMedico)
                datos.setearParametro("@medico", usuario.Medico.Id);
            else
                datos.setearParametro("@medico", DBNull.Value);
        }

        private static void comprobarCambio(int filasAfectadas)
        {
            if (filasAfectadas == 0)
                throw new ArgumentException("El usuario seleccionado no existe.");
        }

        private static Usuario leerUsuario(SqlDataReader lector)
        {
            Perfil perfil = new Perfil();
            perfil.Id = (int)lector["IdPerfil"];
            perfil.Descripcion = (string)lector["Descripcion"];

            Usuario usuario = new Usuario();
            usuario.Id = (int)lector["Id"];
            usuario.NombreUsuario = (string)lector["NombreUsuario"];
            usuario.Activo = (bool)lector["Activo"];
            usuario.Perfil = perfil;

            if (lector["IdMedico"] != DBNull.Value)
            {
                usuario.Medico = new Medico();
                usuario.Medico.Id = (int)lector["IdMedico"];
            }
            return usuario;
        }
    }
}
