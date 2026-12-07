# ChachaWillka

Tienda ASP.NET Core MVC para licores y cremas artesanales. El cliente arma su cesta, confirma el pedido, envía su evidencia de pago por Yape y consulta cuándo puede recogerlo. El personal verifica el pago y registra el recojo. El administrador gestiona el catálogo, las existencias, los usuarios y los reportes.

## Arranque local

Requiere un SDK compatible con .NET 10 y SQL Server. En Windows puedes usar la instancia LocalDB instalada con Visual Studio. Estos comandos preparan una **base nueva de desarrollo** y crean el primer administrador. Ejecuta todo desde la raíz del repositorio, en la misma ventana de PowerShell.

```powershell
$env:ConnectionStrings__CadenaSQL = 'Server=(localdb)\MSSQLLocalDB;Database=ChachaWillka_Desarrollo;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=5'
$credencial = Get-Credential -Message 'Correo y contraseña (al menos 12 caracteres) del administrador local'
$env:Tienda__Admin__Correo = $credencial.UserName
$env:Tienda__Admin__Clave = $credencial.GetNetworkCredential().Password
dotnet run --no-launch-profile -- --inicializar-tienda
Remove-Item Env:Tienda__Admin__Clave
Remove-Item Env:Tienda__Admin__Correo
dotnet run --launch-profile http
```

Abre [la tienda local](http://localhost:5280). El inicializador aplica las migraciones, crea los roles y carga 12 productos con los precios del prototipo. Las existencias iniciales son cero. Registra el stock real desde **Administración → Catálogo e inventario**. Para aplicar la migración a una base anterior, haz un respaldo y pruébala primero en una copia. La migración invalida las antiguas contraseñas en texto plano. Administración puede recuperar cada cuenta histórica con una contraseña nueva después de verificar al titular.

Configura el número de Yape del negocio en **Administración → Ajustes de la tienda** para habilitar nuevos pedidos. Cada pedido nuevo conserva el número y el titular que estaban configurados al confirmar. Si un pedido anterior a la migración sigue pendiente, su detalle pide verificar el número con el local y permite enviar el comprobante de un pago ya realizado. Revisa también el horario y WhatsApp. Las cajas admiten cuatro sabores distintos por defecto y solo ofrecen el armado cuando hay existencias suficientes.

Los pedidos nuevos reservan unidades durante 60 minutos. Define `Tienda__Reserva__Minutos` en el entorno de la aplicación para ajustar el plazo de los pedidos nuevos y los pagos rechazados. Operación conserva la reserva mientras revisa un comprobante. Si rechaza el pago, el cliente recibe un plazo nuevo para reenviarlo. La aplicación revisa las reservas cada 30 segundos mientras está en ejecución. Los pedidos anteriores a la migración siguen disponibles para su gestión manual.

## Validación

`dotnet build` comprueba la solución. En una base aislada, el script `tests/flujo_pedidos.py` simula el proceso de compra con cuentas y referencias ficticias. Solo admite una URL local. Usa **una base de pruebas distinta** de la base del negocio, inicia la aplicación y configura estas variables en la sesión donde ejecutarás el script.

```powershell
$env:TIENDA_QA_URL = 'http://127.0.0.1:5280'
$env:TIENDA_QA_ADMIN_CORREO = '<correo del administrador ficticio>'
$env:TIENDA_QA_ADMIN_CLAVE = '<contraseña del administrador ficticio>'
python tests/flujo_pedidos.py
```

## Fotografías

Las fotos de productos provienen del [prototipo de ChachaWillka](https://chachawillkasite.netlify.app/). El logo de perfil proviene del [Instagram de la marca](https://www.instagram.com/chachawillka/). Las dos imágenes referenciales de cajas se generaron a partir de las botellas y el empaque del prototipo y se sirven como WebP.

## Estructura del proyecto

- `Controllers/`: controladores de la tienda, pedidos y administración.
- `Models/` y `ViewModels/`: entidades y datos para las vistas.
- `Views/`: páginas Razor de ASP.NET Core MVC.
- `Services/`: lógica de la tienda, carrito, pedidos e inicialización.
- `Data/` y `Migrations/`: contexto de Entity Framework Core y migraciones de SQL Server.
- `wwwroot/`: estilos, scripts, fuentes e imágenes.
- `tests/`: prueba automatizada del flujo de pedidos.

La aplicación usa **ASP.NET Core MVC con .NET 10**, Entity Framework Core y **SQL Server**.

## Configuración de SQL Server

La cadena `ConnectionStrings:CadenaSQL` se encuentra en `appsettings.json`. El valor incluido apunta a una instancia LocalDB de otra computadora; cada integrante puede configurar la suya mediante la variable de entorno mostrada en **Arranque local**, sin subir contraseñas al repositorio. Si usan SQL Server en lugar de LocalDB, adapten el servidor, la base y el método de autenticación a su instalación.

El comando `--inicializar-tienda` aplica las migraciones y carga los datos iniciales en la base configurada. Crea el primer administrador solo si se proporcionan sus credenciales y todavía no existe uno activo. Comprueben la base de destino antes de ejecutarlo. Para una base existente, hagan una copia de seguridad y ensayen primero en una copia.

## Flujo de trabajo con Git

Ejecuten los comandos desde la raíz del repositorio, donde están `ChachaWilka.csproj` y `Program.cs`. Antes de empezar, revisen su rama y los cambios locales:

```bash
git status
git branch
```

Actualicen su rama cuando sea seguro hacerlo y coordinen con el equipo si hay cambios locales o conflictos. La rama clonada actualmente se llama `master`; comprueben siempre la rama en la que están trabajando antes de hacer `pull` o `push`.

Para guardar un avance, revisen los archivos y creen un commit con un mensaje descriptivo:

```bash
git status
git diff
git add <archivos>
git commit -m "Mejorar panel de administración"
git push
```

No usen `git push --force`, no reescriban el historial ni ejecuten `git init` dentro del repositorio. Si ocurre un conflicto o tienen dudas, coordinen con el grupo antes de continuar.
