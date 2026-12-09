using System;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using Dominio.Entidades;
using Negocio;

namespace Web
{
    public partial class Usuarios : PaginaAutenticada
    {
        private readonly UsuarioNegocio negocio = new UsuarioNegocio();

        protected Usuario Administrador { get; private set; }

        private int IdEnEdicion
        {
            get
            {
                if (ViewState["IdEnEdicion"] == null)
                    return 0;
                return (int)ViewState["IdEnEdicion"];
            }
            set { ViewState["IdEnEdicion"] = value; }
        }

        protected override void OnPreInit(EventArgs e)
        {
            base.OnPreInit(e);
            Usuario usuario = (Usuario)Session["Usuario"];
            if (usuario == null || usuario.Perfil == null || usuario.Perfil.Id != UsuarioNegocio.PerfilAdministrador ||
                !negocio.esAdministradorActivo(usuario.Id))
                throw new HttpException(403, "Esta página requiere un administrador activo.");

            Administrador = usuario;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
                return;

            try
            {
                ddlPerfil.DataSource = negocio.listarPerfiles();
                ddlPerfil.DataTextField = "Descripcion";
                ddlPerfil.DataValueField = "Id";
                ddlPerfil.DataBind();
                ddlPerfil.Items.Insert(0, new ListItem("Seleccioná un perfil", string.Empty));

                foreach (Medico medico in new MedicoNegocio().listar().Where(medico => medico.Activo)
                    .OrderBy(medico => medico.Apellido).ThenBy(medico => medico.Nombre))
                {
                    ddlMedico.Items.Add(new ListItem(nombreMedico(medico), medico.Id.ToString()));
                }
                ddlMedico.Items.Insert(0, new ListItem("Seleccioná un médico activo", string.Empty));

                cargarGrilla();
            }
            catch (Exception)
            {
                btnGuardar.Enabled = false;
                mostrarError("No se pudo cargar la administración de usuarios.");
            }
        }

        protected void gvUsuarios_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out int id))
                return;

            lblMensaje.Visible = false;
            try
            {
                if (e.CommandName == "Editar")
                {
                    Usuario usuario = negocio.listar().Find(item => item.Id == id);
                    if (usuario == null)
                        throw new ArgumentException("El usuario seleccionado no existe.");

                    IdEnEdicion = usuario.Id;
                    txtNombre.Text = usuario.NombreUsuario;
                    txtClave.Text = string.Empty;
                    ddlPerfil.SelectedValue = usuario.Perfil.Id.ToString();
                    ddlMedico.SelectedValue = string.Empty;
                    if (usuario.Medico != null)
                    {
                        ListItem itemMedico = ddlMedico.Items.FindByValue(usuario.Medico.Id.ToString());
                        if (itemMedico != null)
                            ddlMedico.SelectedValue = itemMedico.Value;
                    }
                    litFormulario.Text = "Editar usuario";
                    chkCambiarClave.Checked = false;
                    chkCambiarClave.Visible = true;
                    lblAyudaClave.Text = "Marcá Cambiar contraseña para reemplazar la actual.";
                    btnCancelar.Visible = true;
                }
                else if (e.CommandName == "Alta" || e.CommandName == "Baja")
                {
                    negocio.cambiarEstado(id, e.CommandName == "Alta", Administrador.Id);
                    cargarGrilla();
                }
            }
            catch (ArgumentException ex)
            {
                mostrarError(ex.Message);
            }
            catch (Exception)
            {
                mostrarError("No se pudo completar la operación.");
            }
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            lblMensaje.Visible = false;
            int.TryParse(ddlPerfil.SelectedValue, out int idPerfil);
            int.TryParse(ddlMedico.SelectedValue, out int idMedico);

            Usuario usuario = new Usuario();
            usuario.Id = IdEnEdicion;
            usuario.NombreUsuario = txtNombre.Text;
            if (IdEnEdicion == 0 || chkCambiarClave.Checked || txtClave.Text.Length > 0)
                usuario.Pass = txtClave.Text;
            usuario.Perfil = new Perfil();
            usuario.Perfil.Id = idPerfil;
            if (idMedico > 0)
            {
                usuario.Medico = new Medico();
                usuario.Medico.Id = idMedico;
            }

            try
            {
                if (usuario.Id == 0)
                    negocio.agregar(usuario, Administrador.Id);
                else
                    negocio.modificar(usuario, Administrador.Id);
            }
            catch (ArgumentException ex)
            {
                mostrarError(ex.Message);
                return;
            }
            catch (Exception)
            {
                mostrarError("No se pudo guardar el usuario.");
                return;
            }

            limpiarFormulario();
            try
            {
                cargarGrilla();
            }
            catch (Exception)
            {
                mostrarError("Se guardó el usuario, pero no se pudo actualizar el listado.");
            }
        }

        protected void btnCancelar_Click(object sender, EventArgs e)
        {
            limpiarFormulario();
        }

        protected string nombreMedico(Medico medico)
        {
            if (medico == null)
                return string.Empty;
            return medico.Apellido + ", " + medico.Nombre;
        }

        private void cargarGrilla()
        {
            gvUsuarios.DataSource = negocio.listar();
            gvUsuarios.DataBind();
        }

        private void limpiarFormulario()
        {
            IdEnEdicion = 0;
            txtNombre.Text = string.Empty;
            txtClave.Text = string.Empty;
            ddlPerfil.SelectedValue = string.Empty;
            ddlMedico.SelectedValue = string.Empty;
            litFormulario.Text = "Nuevo usuario";
            chkCambiarClave.Checked = false;
            chkCambiarClave.Visible = false;
            lblAyudaClave.Text = "Hasta 100 caracteres.";
            btnCancelar.Visible = false;
            lblMensaje.Visible = false;
        }

        private void mostrarError(string mensaje)
        {
            lblMensaje.Text = HttpUtility.HtmlEncode(mensaje);
            lblMensaje.Visible = true;
        }
    }
}
