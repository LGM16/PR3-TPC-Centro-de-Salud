using System;
using System.Web.UI;
using Dominio.Entidades;

namespace Web
{
    public partial class SiteMaster : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Usuario usuario = Session["Usuario"] as Usuario;
            bool autenticado = usuario != null;
            navegacionAutenticada.Visible = autenticado;
            enlaceLogin.Visible = !autenticado;
            enlaceInicio.Visible = PaginaAutenticada.PuedeAcceder(usuario, typeof(_Default));
            if (enlaceInicio.Visible)
                marcaInicio.HRef = ResolveUrl("~/");

            enlacePacientes.Visible = PaginaAutenticada.PuedeAcceder(usuario, typeof(Pacientes));
            enlaceMedicos.Visible = PaginaAutenticada.PuedeAcceder(usuario, typeof(Medicos));
            enlaceEspecialidades.Visible = PaginaAutenticada.PuedeAcceder(usuario, typeof(Especialidades));
            enlaceTurnosTrabajo.Visible = PaginaAutenticada.PuedeAcceder(usuario, typeof(TurnosTrabajo));
            enlaceTurnos.Visible = PaginaAutenticada.PuedeAcceder(usuario, typeof(Turnos));
            enlaceMisTurnos.Visible = PaginaAutenticada.PuedeAcceder(usuario, typeof(MisTurnos));
            if (enlaceMisTurnos.Visible)
                marcaInicio.HRef = ResolveUrl("~/MisTurnos");

            enlaceUsuarios.Visible = PaginaAutenticada.PuedeAcceder(usuario, typeof(Usuarios));
        }

        protected void btnCerrarSesion_Click(object sender, EventArgs e)
        {
            Session.Clear();
            Session.Abandon();
            Response.Redirect(ResolveUrl("~/Login"));
        }
    }
}
