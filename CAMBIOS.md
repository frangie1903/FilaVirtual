# FilaVirtual – Roles (Admin / Cliente) y tickets automáticos

Copia estos archivos sobre tu proyecto respetando las rutas (haz commit antes).
No pude compilar aquí (sin SDK de .NET): compila y avísame de cualquier error.

## Usuarios de prueba (se crean solos la primera vez)
| Correo                  | Contraseña | Rol     |
|-------------------------|------------|---------|
| admin@filavirtual.com   | Admin123   | Admin   |
| demo@filavirtual.com    | Fila123    | Cliente |  <- tu usuario de siempre

## Archivos NUEVOS
Models/   Usuario, Sucursal, NegocioServicio, ContadorTicket, EstadoTurno
Services/ ISesionService, SesionService, AuthService, TicketService
ViewModels/ RegistroNegocioViewModel (Admin), NuevoTicketViewModel (Cliente)
Pages/    RegistroNegocioPage(.xaml/.cs), NuevoTicketPage(.xaml/.cs)

## Archivos MODIFICADOS (cambios pequeños)
- AppShell.xaml        AppMenu -> ClienteMenu + AdminMenu
- AppShell.xaml.cs     ahora recibe ISesionService; menú por rol + guardia OnNavigating
- App.xaml.cs          crea AppShell desde DI
- MauiProgram.cs       registra servicios, VMs y páginas nuevas
- Data/SQLiteDataService.cs  tablas nuevas + ObtenerDondeAsync + EjecutarEnTransaccionAsync
- Models/Turno.cs      columnas nuevas (UsuarioId, NegocioId, SucursalId, ServicioId, Sucursal, Secuencia)
- Pages/LoginPage.xaml.cs    valida contra la tabla Usuario
- Pages/HomePage.xaml.cs     "//AppMenu/..." -> "//ClienteMenu/..." y "Nuevo turno" -> NuevoTicketPage
- Pages/TurnosPage.xaml.cs   "+ Nuevo" depende del rol
- Pages/NegociosPage.cs      "+ Nuevo negocio" abre RegistroNegocioPage
- ViewModels/TurnoViewModel.cs  filtra por usuario, EsAdmin, y la edición ya no borra columnas nuevas

## Probar
1. Entra como admin -> Negocios -> "+ Nuevo negocio": datos, sucursal(es) con horario, servicios.
2. Cierra sesión, entra como demo -> "Nuevo ticket": negocio, sucursal, diligencia, "Generar ticket".
   Ajusta el horario de la sucursal para que incluya la hora actual, o dirá "cerrada".
3. Genera otro con otro usuario/sucursal: la numeración es A-001, A-002... por sucursal y día.

## Pendiente / a tener en cuenta
- Base local: cada dispositivo tiene su propio SQLite. Admin y Cliente en teléfonos distintos
  NO comparten datos. Para producción hace falta un backend/API; TicketService es el
  único lugar donde habría que mover la lógica del contador.
- En TurnosPage.xaml los botones Editar/Eliminar siguen visibles para el Cliente (Eliminar ya
  no hace nada y Editar queda bloqueado por la guardia). Para ocultarlos, en cada Button:
  IsVisible="{Binding Source={RelativeSource AncestorType={x:Type vm:TurnoViewModel}}, Path=EsAdmin}"
  (con xmlns:vm="clr-namespace:FilaVirtual.ViewModels").
- Al eliminar un negocio (NegocioViewModel) quedan sus Sucursales/NegocioServicio huérfanas.
- "Crear cuenta" del login sigue sin función; AuthService.RegistrarClienteAsync ya existe
  y siempre crea rol Cliente.
- Cambia/elimina las contraseñas de demo en AuthService antes de publicar.

## Rol Negocio (operador POR SUCURSAL)
- El Admin crea/edita el acceso dentro de cada sucursal (Nuevo/Editar negocio -> cada sucursal
  tiene "Acceso de esta sucursal": correo + contraseña de mínimo 6 caracteres).
- El operador ve la cola de HOY solo de SU sucursal: Atender (En espera -> Atendiendo),
  Finalizar (Atendiendo -> Completado) y Cancelar. Se guardan AtendidoEn / FinalizadoEn.
- Al quitar una sucursal se elimina también su acceso.
- Accesos antiguos "de todo el negocio" (SucursalId = 0) siguen viendo todas las sucursales;
  no aparecen en el formulario: créales un acceso por sucursal y deja de usarse.

## Crear cuenta (clientes)
- Login -> "Crear cuenta": nombre, correo, teléfono, contraseña (mín. 6) y confirmación.
  Crea Usuario (rol Cliente) + ficha Cliente en una transacción e inicia sesión directo.
- Admin -> Clientes: se quitó "+ Nuevo cliente". Sigue pudiendo EDITAR (el correo cambia también
  el usuario de acceso) y ELIMINAR (borra también la cuenta).
- Cliente.UsuarioId vincula la ficha con su cuenta. Las cuentas Cliente que ya existían (p. ej. demo)
  reciben su ficha automáticamente. Clientes antiguos creados a mano no tienen cuenta (UsuarioId = 0).
- Pendiente: el Admin aún no puede restablecer la contraseña de un cliente.

## Actividad 5 – Editar y eliminar (checklist)
1. Tocar un registro abre el formulario en modo edición con los datos cargados
   (Negocios -> RegistroNegocioPage, Servicios, Clientes, Turnos). Ya no hay botón "Editar".
2. Modo dual en cada ViewModel: `Id == 0` = crear, `Id > 0` = editar (`EstaEditando`).
3. Título dinámico ("Nuevo X" / "Editar X") en el encabezado y en la barra de la pantalla.
4. Botón "Eliminar" en cada formulario, visible solo en modo edición (`IsVisible = EstaEditando`).
5. Botón 🗑 pequeño en cada fila de la lista.
6. Confirmación (DisplayAlert Eliminar/Cancelar) en el formulario y en la lista.
7. Formularios vacíos al entrar en "crear nuevo" (los ViewModels de formulario son Transient;
   TurnoViewModel es Singleton, por eso la lista llama a LimpiarFormulario antes de abrir "Nuevo").

Extras: borrar un negocio elimina también sus sucursales, servicios asignados y accesos (se niega si hay
tickets activos); borrar un servicio quita sus vínculos; borrar un cliente borra su cuenta.
Clientes: "+ Nuevo cliente" vuelve a existir para el Admin y, al crear, pide contraseña (crea la cuenta).

## Escáner QR con cámara (crea el negocio y el turno)
Paquetes NuGet nuevos: BarcodeScanning.Native.Maui 3.0.2 (lectura) y QRCoder 1.6.0 (dibujar el QR).
Permisos: CAMERA/VIBRATE (Android) y NSCameraUsageDescription (iOS/Mac).
- Cliente: Inicio -> "Escanear código QR" -> cámara real. Al leer un QR de FilaVirtual:
  1) crea el NEGOCIO (y la SUCURSAL/servicios) si aún no existen en el teléfono (busca por nombre),
  2) pide el tipo de diligencia (si el QR trae uno solo, no pregunta) y 3) genera el TURNO
  con las mismas reglas de siempre (sucursal abierta, un ticket activo por sucursal).
- Admin: Negocios -> Editar -> en cada sucursal guardada, "Ver código QR de esta sucursal"
  (imagen del QR + "Copiar contenido" para generarlo en cualquier generador online).
- Contenido del QR: JSON corto {"app":"filavirtual","v":1,"neg":...,"suc":...,"hor":...,"srv":[...]}.
