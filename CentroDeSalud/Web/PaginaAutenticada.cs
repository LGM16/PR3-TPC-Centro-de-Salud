using System;
using System.Web;
using System.Web.UI;
using Dominio.Entidades;

namespace Web
{
    public abstract class PaginaAutenticada : Page
    {
        protected override void OnPreInit(EventArgs e)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();

            // La redirección debe interrumpir el ciclo antes de Load y de los eventos del formulario.
            if (!(Session["Usuario"] is Usuario))
                Response.Redirect(ResolveUrl("~/Login"));

            ViewStateUserKey = Session.SessionID;
            base.OnPreInit(e);
            // FriendlyUrls puede elegir otra plantilla en PreInit. La compartida contiene el cierre de sesión.
            MasterPageFile = "~/Site.Master";
        }
    }
}
