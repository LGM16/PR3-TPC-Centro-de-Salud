# Validación del circuito del recuperatorio

Ejecutada el 10 de diciembre de 2026 en PCTOTO, desde la carpeta original del repositorio. La aplicación verificada corresponde al SHA `510b3276d1c7f4e781c1be02f8a7bb01adc53df2` del [PR #15](https://github.com/LGM16/PR3-TPC-Centro-de-Salud/pull/15). La rama `feature/turnos` de GitHub estaba en `4b3b3faa8c67315ca5f42974857c5823c6915512`. Para reproducir los casos de Médico se requiere la versión del PR #15 o una integración que la incluya.

## Entorno y datos

- Windows, MSBuild de Visual Studio Community 18, .NET Framework 4.8, IIS Express y SQL Server Express con la conexión de `Web.config`. Se usaron las cuentas de demostración del script `Database/CLINICA_DB.sql`.
- El checkout del SHA probado estaba limpio antes de la restauración de paquetes y la recompilación. MSBuild terminó con cero errores y un aviso preexistente `CS0162` en `Web/Medicos.aspx.cs:220`. La precompilación de páginas con `aspnet_compiler` también terminó con código 0.
- Las comprobaciones de escritura en Negocio usaron un usuario temporal y tres turnos etiquetados con un identificador exclusivo de la corrida. Los turnos futuros usaron dos horarios disponibles. Para cierre e inasistencia se prepararon dos turnos de fecha pasada dentro de la transacción. Se verificó la reversión de las filas de prueba. La secuencia de columnas `IDENTITY` puede avanzar aunque la transacción se revierta. Se reutilizó la base existente.

## Resultados

Pasaron 52 comprobaciones HTTP y 24 de Negocio y SQL Server, incluidas las verificaciones de rollback.

| Área | Comprobaciones y resultado |
| --- | --- |
| Arranque y autenticación HTTP | Aprobado. El formulario respondió 200. Credenciales inválidas mostraron el mensaje del formulario. Administrador y Recepción iniciaron sesión en Inicio, y Médico en Mis turnos. Cerrar sesión en los tres perfiles devolvió al login y el siguiente acceso privado volvió a redirigir. |
| Acceso directo por URL | Aprobado. Siete pantallas privadas redirigieron al login sin sesión. Con sesión, Administrador abrió Usuarios, Pacientes, Médicos, Especialidades, Turnos de trabajo y Turnos. Recepción abrió Pacientes, Médicos y Turnos. Médico abrió Mis turnos. Los otros cruces de esas pantallas devolvieron 403. Se siguió primero la redirección canónica de la URL con extensión `.aspx`. |
| Administrador | Aprobado. Negocio listó usuarios y perfiles, dio de alta una cuenta ficticia con PBKDF2, conservó su clave al editar el nombre, bloqueó el login tras la baja lógica y lo permitió tras reactivarla. Una cuenta de Recepción no pudo desactivarla. En HTTP, los filtros de Pacientes, Médicos, Especialidades y Turnos de trabajo devolvieron una coincidencia, mostraron el estado sin resultados y restauraron el listado al limpiar cada consulta. |
| Recepción | Aprobado. El formulario vacío mostró un error. En Negocio se guardó un turno Nuevo, se rechazó un choque con el mismo horario, se reprogramó conservando el ID y liberando el horario anterior, se rechazó una reprogramación con datos desactualizados y se canceló liberando el segundo horario. |
| Médico | Aprobado. El formulario de agenda conservó la fecha consultada. Negocio separó los turnos por fecha y médico, rechazó un turno ajeno, datos desactualizados y ambas acciones antes del horario. El cierre exigió diagnóstico y guardó el texto sin espacios alrededor. La inasistencia guardó el estado No asistió con diagnóstico `NULL`. |
| Sesión vencida | Aprobado con el timeout de prueba a un minuto. La URL privada devolvió 200 con sesión activa. Tras 105 segundos sin actividad, la misma sesión recibió 302 a Login. Se verificó que `Web.config` recuperó su contenido original byte a byte. |
| Reversión | Aprobado. Las consultas posteriores al rollback devolvieron cero filas con el identificador de cada prueba. |

## Reproducción manual

1. Abrir `CentroDeSalud/CentroDeSalud.slnx` en el SHA indicado o en la versión integrada que se vaya a mostrar. Restaurar paquetes, compilar Debug y ejecutar con F5 con Web como proyecto de inicio. Usar una base de prueba ya preparada con las cuentas del script. El script completo borra `CLINICA_DB` si existe en la instancia elegida.
2. Entrar como Administrador. Abrir Usuarios y crear una cuenta de Recepción ficticia. Editar el nombre sin marcar el cambio de contraseña y comprobar el login con la misma clave. Darla de baja, comprobar que se rechaza el login, y reactivarla. Abrir también Pacientes, Médicos, Especialidades y Turnos de trabajo. Para revisar un filtro, elegir una entrada conocida, comprobar que aparece al buscarla y que se recupera el listado al limpiar el filtro.
3. Entrar como Recepción. En Turnos, intentar guardar en blanco. Luego elegir paciente, especialidad, médico, fecha futura y un horario libre. Guardar y anotar el ID. Comprobar que el horario desaparece de la selección. Para reproducir un choque al guardar, abrir dos formularios con la misma selección antes de confirmar el primero. El segundo guardado debe fallar. Reprogramar a otro horario y cancelar. El ID se conserva y cada horario anterior vuelve a quedar libre.
4. Entrar con dos cuentas de Médico y consultar la misma fecha. Cada una debe ver sus propios turnos. Con un turno ficticio que ya alcanzó su horario, probar Cerrar sin diagnóstico y luego guardar un diagnóstico. En otro turno vencido, marcar No asistió. Con un turno futuro las acciones no deben estar disponibles. Si se prueba concurrencia, conservar la agenda abierta, reprogramar el turno futuro desde Recepción y consultar la agenda nuevamente.
5. En una ventana privada, abrir directamente `/Usuarios`, `/Turnos` y `/MisTurnos` y comprobar la redirección a Login. Desde Recepción abrir `/Usuarios` y desde Médico abrir `/Turnos`. Ambas peticiones deben devolver 403. Cerrar sesión y repetir el acceso. Para verificar inactividad con la configuración normal, dejar una sesión quieta durante todo el timeout de la aplicación y volver a una URL privada con la misma ventana.

## Pendientes para la demo

- El PR #15 sigue en borrador. Después de incorporarlo, volver a compilar y repetir la matriz en el SHA de integración que se usará en la demo.
- Repetir con F5 en Visual Studio. Esta ejecución usó IIS Express directamente y paquetes disponibles en la máquina.
- Completar el recorrido manual de altas, bajas y modificaciones de los ABM de Pacientes, Médicos, Especialidades y Turnos de trabajo. Se comprobó que las páginas cargan para los perfiles habilitados y que funcionan los filtros existentes. Usuarios y Turnos tienen listados en esta versión. El filtro por fecha del médico pertenece a Mis turnos. Las mutaciones exitosas del usuario y de los turnos se ejercitaron en Negocio con SQL Server y el recorrido HTTP cubrió los accesos y formularios indicados.
- Repetir el vencimiento con la duración normal configurada para la demo.

## Para defender el código

- Seguir un guardado de Turnos desde el evento de Web Forms hasta `TurnoNegocio`, `AccesoDatos` y el SQL parametrizado. Explicar qué valida cada capa y cómo vuelve el error al formulario.
- Explicar el ciclo `Nuevo → Reprogramado → Cancelado/Cerrado/NoAsistio`, en qué casos se libera el horario y por qué un `UPDATE` comprueba fecha, hora y estado originales.
- Mostrar dónde `PaginaAutenticada.OnPreInit` comprueba sesión y perfil y por qué también se ejecuta al enviar un formulario. Diferenciar redirección al login de HTTP 403.
- Explicar el vínculo usuario–médico y cómo restringe la agenda y las transiciones en SQL. En Usuarios, explicar PBKDF2, la baja lógica y la edición con clave opcional.
