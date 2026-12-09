using Dominio.Entidades;
using Dominio.Enums;
using Negocio;
using System;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace Web
{
    public partial class Turnos : PaginaAutenticada
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                txtObservaciones.Attributes["maxlength"] = txtObservaciones.MaxLength.ToString();
                cargarGrilla();
                cargarPacientes();
                cargarEspecialidades();
                cargarMedicos();
            }
        }

        private void cargarGrilla()
        {
            TurnoNegocio negocio = new TurnoNegocio();

            try
            {
                gvTurnos.DataSource = negocio.listar();
                gvTurnos.DataBind();
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudo leer la lista de turnos.";
                lblMensaje.CssClass = "alert alert-danger d-block";
                lblMensaje.Visible = true;
            }
        }

        protected void gvTurnos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if ((e.CommandName != "CancelarTurno" && e.CommandName != "ReprogramarTurno") ||
                !(e.CommandSource is Control control) ||
                !(control.NamingContainer is GridViewRow fila))
                return;

            int id = (int)gvTurnos.DataKeys[fila.RowIndex]["Id"];
            if (e.CommandName == "ReprogramarTurno")
            {
                abrirReprogramacion(id);
                return;
            }

            TurnoNegocio negocio = new TurnoNegocio();
            lblMensaje.Visible = true;
            lblMensaje.CssClass = "alert alert-danger d-block";

            try
            {
                negocio.cancelar(id);
            }
            catch (ArgumentException ex)
            {
                lblMensaje.Text = ex.Message;
                return;
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudo cancelar el turno.";
                return;
            }

            if (ViewState["IdTurnoReprogramar"] is int idEnEdicion && idEnEdicion == id)
                cerrarReprogramacion();

            lblMensaje.Text = "Turno cancelado. El horario quedó liberado.";
            lblMensaje.CssClass = "alert alert-success d-block";
            cargarGrilla();

            try
            {
                cargarHorariosDisponibles();
                if (pnlReprogramar.Visible)
                    cargarHorariosReprogramacion();
            }
            catch (Exception)
            {
                lblMensaje.Text = "El turno se canceló, pero no se pudieron actualizar los horarios.";
                lblMensaje.CssClass = "alert alert-warning d-block";
            }
        }

        private void abrirReprogramacion(int id)
        {
            try
            {
                Turno turno = new TurnoNegocio().obtenerPorId(id);
                if (turno == null || (turno.Estado != EstadoTurno.Nuevo && turno.Estado != EstadoTurno.Reprogramado))
                    throw new ArgumentException("El turno no existe o su estado actual no permite reprogramarlo.");

                ViewState["IdTurnoReprogramar"] = turno.Id;
                ViewState["MedicoTurnoOriginal"] = turno.Medico.Id;
                ViewState["FechaTurnoOriginal"] = turno.Fecha;
                ViewState["HoraTurnoOriginal"] = turno.Hora;
                ViewState["EstadoTurnoOriginal"] = (int)turno.Estado;
                lblTituloReprogramar.Text = "Reprogramar turno " + turno.Id;
                txtNuevaFecha.Text = turno.Fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                pnlAlta.Visible = false;
                pnlReprogramar.Visible = true;
                lblMensaje.Visible = false;
                cargarHorariosReprogramacion();
            }
            catch (ArgumentException ex)
            {
                mostrarMensajeReprogramacion(ex.Message, "danger");
            }
            catch (Exception)
            {
                mostrarMensajeReprogramacion("No se pudieron cargar los datos u horarios del turno.", "danger");
            }
        }

        private void cerrarReprogramacion()
        {
            ViewState.Remove("IdTurnoReprogramar");
            ViewState.Remove("MedicoTurnoOriginal");
            ViewState.Remove("FechaTurnoOriginal");
            ViewState.Remove("HoraTurnoOriginal");
            ViewState.Remove("EstadoTurnoOriginal");
            pnlReprogramar.Visible = false;
            pnlAlta.Visible = true;
        }

        private void mostrarMensajeReprogramacion(string mensaje, string tipo)
        {
            lblMensaje.Text = mensaje;
            lblMensaje.CssClass = "alert alert-" + tipo + " d-block";
            lblMensaje.Visible = true;
        }

        private void cargarHorariosReprogramacion()
        {
            ddlNuevoHorario.Items.Clear();
            if (!(ViewState["MedicoTurnoOriginal"] is int idMedico) ||
                !DateTime.TryParseExact(txtNuevaFecha.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime fecha))
                return;

            cargarHorariosDisponibles(ddlNuevoHorario, idMedico, fecha);
            ddlNuevoHorario.Items.Insert(0, new ListItem("-- Elegir horario --", ""));
        }

        protected void txtNuevaFecha_TextChanged(object sender, EventArgs e)
        {
            lblMensaje.Visible = false;
            try
            {
                cargarHorariosReprogramacion();
            }
            catch (Exception)
            {
                mostrarMensajeReprogramacion("No se pudieron actualizar los horarios disponibles.", "danger");
            }
        }

        protected void btnSalirReprogramacion_Click(object sender, EventArgs e)
        {
            cerrarReprogramacion();
            lblMensaje.Visible = false;
            try
            {
                cargarHorariosDisponibles();
            }
            catch (Exception)
            {
                mostrarMensajeReprogramacion("No se pudieron actualizar los horarios disponibles.", "warning");
            }
        }

        protected void btnConfirmarReprogramacion_Click(object sender, EventArgs e)
        {
            if (!(ViewState["IdTurnoReprogramar"] is int id))
                return;

            try
            {
                if (!DateTime.TryParseExact(txtNuevaFecha.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out DateTime fecha) ||
                    !TimeSpan.TryParse(ddlNuevoHorario.SelectedValue, CultureInfo.InvariantCulture, out TimeSpan hora))
                    throw new ArgumentException("Elegí una fecha y un horario disponibles.");

                TurnoNegocio negocio = new TurnoNegocio();
                negocio.reprogramar(id, fecha, hora, (DateTime)ViewState["FechaTurnoOriginal"],
                    (TimeSpan)ViewState["HoraTurnoOriginal"], (EstadoTurno)(int)ViewState["EstadoTurnoOriginal"]);
            }
            catch (ArgumentException ex)
            {
                mostrarMensajeReprogramacion(ex.Message, "danger");
                return;
            }
            catch (Exception)
            {
                mostrarMensajeReprogramacion("No se pudo reprogramar el turno.", "danger");
                return;
            }

            cerrarReprogramacion();
            mostrarMensajeReprogramacion("Turno reprogramado. El horario anterior quedó libre.", "success");
            cargarGrilla();
            try
            {
                cargarHorariosDisponibles();
            }
            catch (Exception)
            {
                mostrarMensajeReprogramacion("El turno se reprogramó, pero no se pudieron actualizar los horarios.", "warning");
            }
        }

        private void cargarHorariosDisponibles()
        {
            ddlHorario.Items.Clear();
            if (!int.TryParse(ddlMedico.SelectedValue, out int medicoSeleccionado) || medicoSeleccionado <= 0 ||
                !DateTime.TryParse(txtFecha.Text, out DateTime fecha))
                return;

            cargarHorariosDisponibles(ddlHorario, medicoSeleccionado, fecha);
        }

        private void cargarHorariosDisponibles(DropDownList control, int idMedico, DateTime fecha)
        {
            control.DataSource = new TurnoNegocio().horariosDisponibles(idMedico, fecha);
            control.DataBind();
        }

        protected void ddlMedico_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargarHorariosDisponibles();
        }
        protected void txtFecha_TextChanged(object sender, EventArgs e)
        {
            cargarHorariosDisponibles();
        }

        private void cargarMedicos()
        {
            ddlMedico.Items.Clear();
            ddlHorario.Items.Clear();

            if (int.TryParse(ddlEspecialidad.SelectedValue,
                out int idEspecialidad) && idEspecialidad > 0)
            {
                MedicoNegocio negocio = new MedicoNegocio();

                ddlMedico.DataSource = negocio.listar()
                    .FindAll(m => m.Activo &&
                        m.Especialidades.Exists(e => e.Id == idEspecialidad));

                ddlMedico.DataTextField = "NombreCompleto";
                ddlMedico.DataValueField = "Id";
                ddlMedico.DataBind();
            }

            ddlMedico.Items.Insert(0,
                new ListItem("-- Elegir médico --", "0"));
        }

        private void cargarPacientes()
        {
            PacienteNegocio negocio = new PacienteNegocio();

            ddlPaciente.DataSource = negocio.listar()
                    .FindAll(p => p.Activo); 
            ddlPaciente.DataTextField = "NombreCompleto";
            ddlPaciente.DataValueField = "Id";
            ddlPaciente.DataBind();
            ddlPaciente.Items.Insert(0,
                new ListItem("-- Elegir paciente --", "0"));
        }

        private void cargarEspecialidades()
        {
            EspecialidadNegocio negocio = new EspecialidadNegocio();
            ddlEspecialidad.DataSource = negocio.listar()
                    .FindAll(e => e.Activo);
            ddlEspecialidad.DataTextField = "Descripcion";
            ddlEspecialidad.DataValueField = "Id";
            ddlEspecialidad.DataBind();
            ddlEspecialidad.Items.Insert(0,
                new ListItem("-- Elegir especialidad --", "0"));
        }

        protected void ddlEspecialidad_SelectedIndexChanged(
            object sender, EventArgs e)
        {
            cargarMedicos();
        }


        protected void btnAceptar_Click(object sender, EventArgs e)
        {
            if (ViewState["IdTurnoReprogramar"] != null)
                return;

            try
            {
                lblMensaje.Visible = false;

                if (!int.TryParse(ddlPaciente.SelectedValue, out int idPaciente) ||
                    idPaciente <= 0 ||
                    !int.TryParse(ddlEspecialidad.SelectedValue, out int idEspecialidad) ||
                    idEspecialidad <= 0 ||
                    !int.TryParse(ddlMedico.SelectedValue, out int idMedico) ||
                    idMedico <= 0 ||
                    !DateTime.TryParse(txtFecha.Text, out DateTime fecha) ||
                    !TimeSpan.TryParse(ddlHorario.SelectedValue, out TimeSpan hora))
                {
                    throw new ArgumentException("Completá todos los campos.");
                }

                Turno nuevo = new Turno();

                nuevo.Paciente = new Paciente();
                nuevo.Paciente.Id = idPaciente;

                nuevo.Medico = new Medico();
                nuevo.Medico.Id = idMedico;

                nuevo.Especialidad = new Especialidad();
                nuevo.Especialidad.Id = idEspecialidad;

                nuevo.Fecha = fecha;
                nuevo.Hora = hora;
                nuevo.Observaciones = txtObservaciones.Text;

                TurnoNegocio negocio = new TurnoNegocio();
                negocio.agregar(nuevo);

                cargarGrilla();
                cargarHorariosDisponibles();

                txtObservaciones.Text = "";

                lblMensaje.Text = "Turno registrado correctamente.";
                lblMensaje.CssClass = "alert alert-success d-block";
                lblMensaje.Visible = true;
            }
            catch (ArgumentException ex)
            {
                lblMensaje.Text = ex.Message;
                lblMensaje.CssClass = "alert alert-danger d-block";
                lblMensaje.Visible = true;
            }
            catch (Exception)
            {
                lblMensaje.Text = "No se pudo registrar el turno.";
                lblMensaje.CssClass = "alert alert-danger d-block";
                lblMensaje.Visible = true;
            }
        }
    }
}
