using System;
using System.Web;
using System.Web.SessionState;
using System.Web.UI;
using Dominio.Entidades;
using Negocio;

namespace Web
{
    public abstract class PaginaAutenticada : Page
    {
        protected override void OnPreInit(EventArgs e)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();

            // PreInit se ejecuta también en los postbacks, antes de cargar los datos o procesar eventos.
            Usuario usuario = ActualizarUsuarioSesion(Session);
            if (usuario == null)
                Response.Redirect(ResolveUrl("~/Login"));

            if (!PuedeAcceder(usuario, GetType()))
                throw new HttpException(403, "Tu perfil no tiene permiso para acceder a esta página.");

            ViewStateUserKey = Session.SessionID;
            base.OnPreInit(e);
            // FriendlyUrls puede elegir otra plantilla en PreInit. La compartida contiene el cierre de sesión.
            MasterPageFile = "~/Site.Master";
        }

        internal static Usuario ActualizarUsuarioSesion(HttpSessionState sesion)
        {
            Usuario usuarioSesion = sesion["Usuario"] as Usuario;
            if (usuarioSesion == null)
                return null;

            Usuario usuario = new UsuarioNegocio().obtenerActivo(usuarioSesion.Id);
            if (usuario == null)
                sesion.Remove("Usuario");
            else
                sesion["Usuario"] = usuario;

            return usuario;
        }

        internal static bool PuedeAcceder(Usuario usuario, Type pagina)
        {
            if (usuario == null || usuario.Perfil == null)
                return false;

            int perfil = usuario.Perfil.Id;
            if (typeof(MisTurnos).IsAssignableFrom(pagina))
                return perfil == UsuarioNegocio.PerfilMedico;

            if (typeof(_Default).IsAssignableFrom(pagina) || typeof(Pacientes).IsAssignableFrom(pagina) ||
                typeof(Medicos).IsAssignableFrom(pagina) || typeof(Turnos).IsAssignableFrom(pagina))
            {
                return perfil == UsuarioNegocio.PerfilAdministrador ||
                    perfil == UsuarioNegocio.PerfilRecepcionista;
            }

            if (typeof(Especialidades).IsAssignableFrom(pagina) || typeof(TurnosTrabajo).IsAssignableFrom(pagina) ||
                typeof(Usuarios).IsAssignableFrom(pagina))
            {
                return perfil == UsuarioNegocio.PerfilAdministrador;
            }

            return false;
        }
    }
}
