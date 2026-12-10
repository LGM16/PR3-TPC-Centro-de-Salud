using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Dominio.Entidades;
using Dominio.Enums;

namespace Negocio
{
    public class TurnoNegocio
    {
        private const string ConsultaTurnos =
            @"SELECT T.Id, T.Fecha, T.Hora, T.Observaciones, T.Diagnostico, T.IdEstado, T.FechaAlta,
                             P.Id AS IdPaciente, P.Nombre AS NombrePaciente, P.Apellido AS ApellidoPaciente,
                             M.Id AS IdMedico, M.Nombre AS NombreMedico, M.Apellido AS ApellidoMedico,
                             E.Id AS IdEspecialidad, E.Descripcion AS Especialidad
                      FROM TURNOS T
                      INNER JOIN PACIENTES P ON T.IdPaciente = P.Id
                      INNER JOIN MEDICOS M ON T.IdMedico = M.Id
                      INNER JOIN ESPECIALIDADES E ON T.IdEspecialidad = E.Id";

        private const string VinculoMedicoActivo =
            @"EXISTS (SELECT 1 FROM USUARIOS U
                       INNER JOIN MEDICOS MV ON MV.Id = U.IdMedico
                       WHERE U.Id = @idUsuario AND U.Activo = 1 AND U.IdPerfil = @perfilMedico
                         AND MV.Id = @idMedico AND MV.Activo = 1)";

        public List<Turno> listarPorMedico(int idUsuario, int idMedico, DateTime fecha)
        {
            List<Turno> turnos = new List<Turno>();
            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.setearConsulta(ConsultaTurnos + " WHERE T.IdMedico = @idMedico AND T.Fecha = @fecha AND " +
                    VinculoMedicoActivo + " ORDER BY T.Hora, T.Id");
                cargarIdentidadMedico(datos, idUsuario, idMedico);
                datos.setearParametro("@fecha", fecha.Date);
                datos.ejecutarLectura();

                while (datos.Lector.Read())
                    turnos.Add(mapearTurno(datos.Lector));

                return turnos;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public static bool horarioAlcanzado(DateTime fecha, TimeSpan hora)
        {
            return fecha.Date.Add(hora) <= DateTime.Now;
        }

        public void cerrarConDiagnostico(int idTurno, int idUsuario, int idMedico,
            DateTime fechaOriginal, TimeSpan horaOriginal, EstadoTurno estadoOriginal, string diagnostico)
        {
            if (string.IsNullOrWhiteSpace(diagnostico))
                throw new ArgumentException("Ingresá el diagnóstico.");

            diagnostico = diagnostico.Trim();
            if (diagnostico.Length > 1000)
                throw new ArgumentException("El diagnóstico admite hasta 1000 caracteres.");

            finalizarTurno(idTurno, idUsuario, idMedico, fechaOriginal, horaOriginal, estadoOriginal,
                EstadoTurno.Cerrado, diagnostico);
        }

        public void marcarInasistencia(int idTurno, int idUsuario, int idMedico,
            DateTime fechaOriginal, TimeSpan horaOriginal, EstadoTurno estadoOriginal)
        {
            finalizarTurno(idTurno, idUsuario, idMedico, fechaOriginal, horaOriginal, estadoOriginal,
                EstadoTurno.NoAsistio, null);
        }

        private void finalizarTurno(int idTurno, int idUsuario, int idMedico,
            DateTime fechaOriginal, TimeSpan horaOriginal, EstadoTurno estadoOriginal,
            EstadoTurno estado, string diagnostico)
        {
            if (!horarioAlcanzado(fechaOriginal, horaOriginal))
                throw new ArgumentException("Todavía no llegó el horario del turno.");

            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.setearConsulta(
                    @"DECLARE @ahora datetime2 = SYSDATETIME();
                      UPDATE TURNOS SET IdEstado = @estado, Diagnostico = @diagnostico
                      WHERE Id = @idTurno AND IdMedico = @idMedico
                        AND IdEstado IN (@nuevo, @reprogramado)
                        AND Fecha = @fechaOriginal AND Hora = @horaOriginal AND IdEstado = @estadoOriginal
                        AND (Fecha < CAST(@ahora AS date)
                             OR (Fecha = CAST(@ahora AS date) AND Hora <= CAST(@ahora AS time)))
                        AND " + VinculoMedicoActivo);
                cargarIdentidadMedico(datos, idUsuario, idMedico);
                datos.setearParametro("@idTurno", idTurno);
                datos.setearParametro("@estado", (int)estado);
                datos.setearParametro("@diagnostico", (object)diagnostico ?? DBNull.Value);
                datos.setearParametro("@fechaOriginal", fechaOriginal.Date);
                datos.setearParametro("@horaOriginal", horaOriginal);
                datos.setearParametro("@estadoOriginal", (int)estadoOriginal);
                datos.setearParametro("@nuevo", (int)EstadoTurno.Nuevo);
                datos.setearParametro("@reprogramado", (int)EstadoTurno.Reprogramado);

                if (datos.ejecutarAccion() != 1)
                    throw new ArgumentException("El turno cambió o ya no está disponible. Actualizá la agenda.");
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        private void cargarIdentidadMedico(AccesoDatos datos, int idUsuario, int idMedico)
        {
            datos.setearParametro("@idUsuario", idUsuario);
            datos.setearParametro("@idMedico", idMedico);
            datos.setearParametro("@perfilMedico", UsuarioNegocio.PerfilMedico);
        }

        public List<Turno> listar()
        {
            List<Turno> lista = new List<Turno>();
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    ConsultaTurnos + " ORDER BY T.Fecha, T.Hora, T.Id");
                datos.ejecutarLectura();

                while (datos.Lector.Read())
                    lista.Add(mapearTurno(datos.Lector));

                return lista;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public Turno obtenerPorId(int id)
        {
            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.setearConsulta(ConsultaTurnos + " WHERE T.Id = @id");
                datos.setearParametro("@id", id);
                datos.ejecutarLectura();

                return datos.Lector.Read() ? mapearTurno(datos.Lector) : null;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        private Turno mapearTurno(SqlDataReader lector)
        {
            Turno aux = new Turno();
            aux.Id = (int)lector["Id"];
            aux.Fecha = (DateTime)lector["Fecha"];
            aux.Hora = (TimeSpan)lector["Hora"];
            aux.Observaciones = (string)lector["Observaciones"];
            aux.Diagnostico = lector["Diagnostico"] as string;
            aux.Estado = (EstadoTurno)(int)lector["IdEstado"];
            aux.FechaAlta = (DateTime)lector["FechaAlta"];

            aux.Paciente = new Paciente();
            aux.Paciente.Id = (int)lector["IdPaciente"];
            aux.Paciente.Nombre = (string)lector["NombrePaciente"];
            aux.Paciente.Apellido = (string)lector["ApellidoPaciente"];

            aux.Medico = new Medico();
            aux.Medico.Id = (int)lector["IdMedico"];
            aux.Medico.Nombre = (string)lector["NombreMedico"];
            aux.Medico.Apellido = (string)lector["ApellidoMedico"];

            aux.Especialidad = new Especialidad();
            aux.Especialidad.Id = (int)lector["IdEspecialidad"];
            aux.Especialidad.Descripcion = (string)lector["Especialidad"];
            return aux;
        }

        public List<TimeSpan> horariosDisponibles(int idMedico, DateTime fecha)
        {
            DateTime ahora = DateTime.Now;
            if (idMedico <= 0 || fecha.Date < ahora.Date)
                return new List<TimeSpan>();

            List<TimeSpan> horarios = obtenerHorariosDeJornada(idMedico);
            if (horarios.Count == 0)
                return horarios;

            List<TimeSpan> ocupados = obtenerHorariosOcupados(idMedico, fecha, porMedico: true);
            horarios.RemoveAll(hora => fecha.Date.Add(hora) <= ahora || ocupados.Contains(hora));
            return horarios;
        }

        private List<TimeSpan> obtenerHorariosDeJornada(int idMedico)
        {
            List<TimeSpan> horarios = new List<TimeSpan>();
            TimeSpan duracion = TimeSpan.FromHours(1);
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"SELECT TT.HoraEntrada, TT.HoraSalida
                      FROM MEDICOS M
                      INNER JOIN TURNOS_TRABAJO TT ON TT.Id = M.IdTurnoTrabajo
                      WHERE M.Id = @idMedico AND M.Activo = 1 AND TT.Activo = 1");
                datos.setearParametro("@idMedico", idMedico);
                datos.ejecutarLectura();

                if (datos.Lector.Read())
                {
                    TimeSpan entrada = (TimeSpan)datos.Lector["HoraEntrada"];
                    TimeSpan salida = (TimeSpan)datos.Lector["HoraSalida"];

                    for (TimeSpan hora = entrada; hora + duracion <= salida; hora += duracion)
                        horarios.Add(hora);
                }

                return horarios;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        private List<TimeSpan> obtenerHorariosOcupados(int id, DateTime fecha, bool porMedico, int? idExcluido = null)
        {
            List<TimeSpan> horarios = new List<TimeSpan>();
            AccesoDatos datos = new AccesoDatos();

            try
            {
                string filtro;
                if (porMedico)
                    filtro = "IdMedico = @id";
                else
                    filtro = "IdPaciente = @id";

                datos.setearConsulta(
                    @"SELECT Hora FROM TURNOS
                      WHERE Fecha = @fecha AND IdEstado <> @cancelado AND " + filtro +
                    (idExcluido.HasValue ? " AND Id <> @idExcluido" : ""));
                if (idExcluido.HasValue)
                    datos.setearParametro("@idExcluido", idExcluido.Value);
                datos.setearParametro("@id", id);
                datos.setearParametro("@fecha", fecha.Date);
                datos.setearParametro("@cancelado", (int)EstadoTurno.Cancelado);
                datos.ejecutarLectura();

                while (datos.Lector.Read())
                    horarios.Add((TimeSpan)datos.Lector["Hora"]);

                return horarios;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        private void validarPacienteYEspecialidad(Turno turno)
        {
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"SELECT
                          (
                              SELECT COUNT(*) FROM PACIENTES WHERE Id = @paciente AND Activo = 1
                          ) AS CantidadPacientesActivos,
                          (
                              SELECT COUNT(*)
                              FROM MEDICOS_ESPECIALIDADES ME
                              INNER JOIN ESPECIALIDADES E ON E.Id = ME.IdEspecialidad
                              WHERE ME.IdMedico = @medico AND E.Id = @especialidad AND E.Activo = 1
                          ) AS CantidadEspecialidadesHabilitadas");
                datos.setearParametro("@paciente", turno.Paciente.Id);
                datos.setearParametro("@medico", turno.Medico.Id);
                datos.setearParametro("@especialidad", turno.Especialidad.Id);
                datos.ejecutarLectura();
                datos.Lector.Read();

                if ((int)datos.Lector["CantidadPacientesActivos"] == 0)
                    throw new ArgumentException("Seleccioná un paciente activo.");

                if ((int)datos.Lector["CantidadEspecialidadesHabilitadas"] == 0)
                    throw new ArgumentException("El médico debe atender en la especialidad activa seleccionada.");
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        private string validarAlta(Turno turno)
        {
            if (turno == null || turno.Paciente == null || turno.Paciente.Id <= 0)
                throw new ArgumentException("Seleccioná un paciente válido.");
            if (turno.Medico == null || turno.Medico.Id <= 0)
                throw new ArgumentException("Seleccioná un médico válido.");
            if (turno.Especialidad == null || turno.Especialidad.Id <= 0)
                throw new ArgumentException("Seleccioná una especialidad válida.");

            validarFechaYHora(turno.Fecha, turno.Hora);

            if (string.IsNullOrWhiteSpace(turno.Observaciones))
                throw new ArgumentException("Ingresá el motivo de la consulta.");

            string motivo = turno.Observaciones.Trim();
            if (motivo.Length > 500)
                throw new ArgumentException("El motivo de la consulta admite hasta 500 caracteres.");

            validarPacienteYEspecialidad(turno);
            validarDisponibilidad(turno, turno.Fecha, turno.Hora);
            return motivo;
        }

        private void validarFechaYHora(DateTime fecha, TimeSpan hora)
        {
            if (hora < TimeSpan.Zero || hora >= TimeSpan.FromHours(24) || hora != TimeSpan.FromHours(hora.Hours))
                throw new ArgumentException("El turno debe empezar en una hora entera.");
            if (fecha.Date.Add(hora) <= DateTime.Now)
                throw new ArgumentException("Elegí una fecha y hora futuras para el turno.");
        }

        private void validarDisponibilidad(Turno turno, DateTime fecha, TimeSpan hora, int? idExcluido = null)
        {
            List<TimeSpan> horarios = obtenerHorariosDeJornada(turno.Medico.Id);
            if (horarios.Count == 0)
                throw new ArgumentException("El médico debe estar activo y tener un turno de trabajo activo.");
            if (!horarios.Contains(hora))
                throw new ArgumentException("El turno debe quedar dentro del horario de trabajo del médico.");

            if (obtenerHorariosOcupados(turno.Medico.Id, fecha, porMedico: true, idExcluido: idExcluido).Contains(hora))
                throw new ArgumentException("El médico ya tiene un turno en ese horario.");
            if (obtenerHorariosOcupados(turno.Paciente.Id, fecha, porMedico: false, idExcluido: idExcluido).Contains(hora))
                throw new ArgumentException("El paciente ya tiene un turno en ese horario.");
        }

        public void reprogramar(int id, DateTime fecha, TimeSpan hora, DateTime fechaOriginal,
            TimeSpan horaOriginal, EstadoTurno estadoOriginal)
        {
            validarFechaYHora(fecha, hora);

            Turno turno = obtenerPorId(id);
            if (turno == null || (turno.Estado != EstadoTurno.Nuevo && turno.Estado != EstadoTurno.Reprogramado))
                throw new ArgumentException("El turno no existe o su estado actual no permite reprogramarlo.");

            const string mensajeCambio = "El turno cambió mientras lo editabas. Volvé a abrirlo para reprogramarlo.";
            if (turno.Fecha.Date != fechaOriginal.Date || turno.Hora != horaOriginal || turno.Estado != estadoOriginal)
                throw new ArgumentException(mensajeCambio);

            if (turno.Fecha.Date == fecha.Date && turno.Hora == hora)
                throw new ArgumentException("Elegí una fecha u hora distinta a la del turno actual.");

            validarPacienteYEspecialidad(turno);
            validarDisponibilidad(turno, fecha, hora, idExcluido: id);

            AccesoDatos datos = new AccesoDatos();
            try
            {
                datos.setearConsulta(
                    @"UPDATE TURNOS
                      SET Fecha = @fecha, Hora = @hora, IdEstado = @reprogramado
                      WHERE Id = @id AND IdEstado = @estadoOriginal
                        AND Fecha = @fechaOriginal AND Hora = @horaOriginal");
                datos.setearParametro("@id", id);
                datos.setearParametro("@fecha", fecha.Date);
                datos.setearParametro("@hora", hora);
                datos.setearParametro("@reprogramado", (int)EstadoTurno.Reprogramado);
                datos.setearParametro("@estadoOriginal", (int)estadoOriginal);
                datos.setearParametro("@fechaOriginal", fechaOriginal.Date);
                datos.setearParametro("@horaOriginal", horaOriginal);

                if (datos.ejecutarAccion() == 0)
                    throw new ArgumentException(mensajeCambio);
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                throw new ArgumentException("El médico o el paciente ya tiene un turno en ese horario. Elegí otro.", ex);
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public void cancelar(int id)
        {
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"UPDATE TURNOS
                      SET IdEstado = @cancelado
                      WHERE Id = @id AND IdEstado IN (@nuevo, @reprogramado)");
                datos.setearParametro("@id", id);
                datos.setearParametro("@cancelado", (int)EstadoTurno.Cancelado);
                datos.setearParametro("@nuevo", (int)EstadoTurno.Nuevo);
                datos.setearParametro("@reprogramado", (int)EstadoTurno.Reprogramado);

                if (datos.ejecutarAccion() == 0)
                    throw new ArgumentException("El turno no existe o su estado actual no permite cancelarlo.");
            }
            finally
            {
                datos.cerrarConexion();
            }
        }

        public void agregar(Turno nuevo)
        {
            string motivo = validarAlta(nuevo);
            AccesoDatos datos = new AccesoDatos();

            try
            {
                datos.setearConsulta(
                    @"INSERT INTO TURNOS
                      (IdPaciente, IdMedico, IdEspecialidad, Fecha, Hora, Observaciones)
                      VALUES (@IdPaciente, @IdMedico, @IdEspecialidad, @Fecha, @Hora, @Observaciones)");

                datos.setearParametro("@IdPaciente", nuevo.Paciente.Id);
                datos.setearParametro("@IdMedico", nuevo.Medico.Id);
                datos.setearParametro("@IdEspecialidad", nuevo.Especialidad.Id);
                datos.setearParametro("@Fecha", nuevo.Fecha.Date);
                datos.setearParametro("@Hora", nuevo.Hora);
                datos.setearParametro("@Observaciones", motivo);

                datos.ejecutarAccion();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627)
                    throw new ArgumentException("El médico o el paciente ya tiene un turno en ese horario. Elegí otro.", ex);

                throw;
            }
            finally
            {
                datos.cerrarConexion();
            }
        }
    }
}
