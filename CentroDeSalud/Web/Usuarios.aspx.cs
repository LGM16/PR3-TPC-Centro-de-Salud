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
            get { return (int?)ViewState[nameof(IdEnEdicion)] ?? 0; }
            set { ViewState[nameof(IdEnEdicion)] = value; }
        }

        protected override void OnPreInit(EventArgs e)
        {
            base.OnPreInit(e);
            var usuario = (Usuario)Session["Usuario"];
            if (usuario.Perfil?.Id != UsuarioNegocio.PerfilAdministrador ||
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
                ddlPerfil.DataTextField = nameof(Perfil.Descripcion);
                ddlPerfil.DataValueField = nameof(Perfil.Id);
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
                switch (e.CommandName)
                {
                    case "Editar":
                        Usuario usuario = negocio.listar().Find(item => item.Id == id);
                        if (usuario == null)
                            throw new ArgumentException("El usuario seleccionado no existe.");

                        IdEnEdicion = usuario.Id;
                        txtNombre.Text = usuario.NombreUsuario;
                        txtClave.Text = string.Empty;
                        ddlPerfil.SelectedValue = usuario.Perfil.Id.ToString();
                        string idMedico = usuario.Medico?.Id.ToString();
                        ddlMedico.SelectedValue = ddlMedico.Items.FindByValue(idMedico ?? string.Empty)?.Value ?? string.Empty;
                        litFormulario.Text = "Editar usuario";
                        chkCambiarClave.Checked = false;
                        chkCambiarClave.Visible = true;
                        lblAyudaClave.Text = "Marcá Cambiar contraseña para reemplazar la actual.";
                        btnCancelar.Visible = true;
                        break;

                    case "Alta":
                    case "Baja":
                        negocio.cambiarEstado(id, e.CommandName == "Alta", Administrador.Id);
                        cargarGrilla();
                        break;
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

            var usuario = new Usuario
            {
                Id = IdEnEdicion,
                NombreUsuario = txtNombre.Text,
                Pass = IdEnEdicion == 0 || chkCambiarClave.Checked ? txtClave.Text : null,
                Perfil = new Perfil { Id = idPerfil },
                Medico = idMedico > 0 ? new Medico { Id = idMedico } : null
            };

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
            return medico == null ? string.Empty : medico.Apellido + ", " + medico.Nombre;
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
